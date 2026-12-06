namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Internal.Rendering;
using DotTray.Direct.Primitives;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using OpenRequest = (Primitives.Pos Anchor, nint Owner);
using DispatcherInfo = (System.Runtime.InteropServices.GCHandle Handle, nint HWnd, bool IsAlive);

internal sealed class PopupThread : IDisposable
{
    private const uint WM_APP_OPEN = PInvoke.WM_APP + 0x2100;
    private const uint WM_APP_CLOSE = PInvoke.WM_APP + 0x2101;
    private const uint WM_APP_FORCEUPDATE = PInvoke.WM_APP + 0x2102;
    private const uint WM_APP_DISPOSE = PInvoke.WM_APP + 0x2103;

    [ThreadStatic]
    private static PopupThread? current;

    private readonly Thread _thread;
    private readonly ManualResetEventSlim _ready;
    private readonly ConcurrentQueue<OpenRequest> _openRequests;

    private DispatcherInfo dispatcherInfo;
    private PopupSession? session;
    private DirectDevice? device;
    private List<Exception>? failures;
    private Exception? startupFailure;
    private bool disposed;

    public DirectPopupMenuHandler Handler { get; }

    public DirectDevice Device => device ?? throw new InvalidOperationException("The popup thread has no device");

    public bool IsOpen
    {
        get
        {
            var active = Volatile.Read(ref session);
            return active is not null && active.IsActive;
        }
    }

    public PopupThread(DirectPopupMenuHandler handler)
    {
        Handler = handler;

        _openRequests = new ConcurrentQueue<OpenRequest>();
        _ready = new ManualResetEventSlim(false);
        _thread = new Thread(Run)
        {
            IsBackground = true,
            Name = $"{nameof(DotTray)}.{nameof(Direct)} popup"
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();

        _ready.Wait();

        if (startupFailure is not null) ExceptionDispatchInfo.Throw(startupFailure);
    }

    public static void Fail(Exception exception)
    {
        if (current is null) ExceptionDispatchInfo.Throw(exception);

        current.RecordFailure(exception);
    }

    public void Open(Pos anchor, nint ownerHWnd)
    {
        if (Volatile.Read(ref disposed)) return;

        _openRequests.Enqueue((anchor, ownerHWnd));
        Post(WM_APP_OPEN, nint.Zero, nint.Zero);
    }

    public void Close() => Post(WM_APP_CLOSE, nint.Zero, nint.Zero);

    public void ForceUpdate() => Post(WM_APP_FORCEUPDATE, nint.Zero, nint.Zero);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, true)) return;

        var hWnd = Volatile.Read(ref dispatcherInfo.HWnd);
        if (hWnd != nint.Zero) PInvoke.PostMessage(hWnd, WM_APP_DISPOSE, nint.Zero, nint.Zero);

        if (Thread.CurrentThread != _thread) _thread.Join(TimeSpan.FromSeconds(5));
    }

    public void OnSessionEnded(PopupSession ended) => Interlocked.CompareExchange(ref session, null, ended);

    public nint HandleDispatcherMessage(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        switch (msg)
        {
            case WM_APP_OPEN: OpenLatest(); return 0;
            case WM_APP_CLOSE: session?.Dismiss(); return 0;

            case WM_APP_FORCEUPDATE: session?.RequestRelayoutAll(); return 0;

            case WM_APP_DISPOSE:
                session?.Abort();
                PInvoke.DestroyWindow(hWnd);
                return 0;

            case PInvoke.WM_DESTROY: PInvoke.PostQuitMessage(0); return 0;
            case PInvoke.WM_NCDESTROY:
                dispatcherInfo.IsAlive = false;
                PInvoke.SetWindowLongPtr(hWnd, PInvoke.GWLP_USERDATA, nint.Zero);
                if (dispatcherInfo.Handle.IsAllocated) dispatcherInfo.Handle.Free();
                return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
        }

        return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private void Post(uint msg, nint wParam, nint lParam)
    {
        if (Volatile.Read(ref disposed)) return;

        var hWnd = Volatile.Read(ref dispatcherInfo.HWnd);
        if (hWnd != nint.Zero) PInvoke.PostMessage(hWnd, msg, wParam, lParam);
    }

    private void OpenLatest()
    {
        OpenRequest? latest = null;

        while (_openRequests.TryDequeue(out var request))
        {
            latest = request;
        }

        if (latest.HasValue) OpenCore(latest.Value.Anchor, latest.Value.Owner);
    }

    private void OpenCore(Pos anchor, nint ownerHWnd)
    {
        if (Volatile.Read(ref disposed)) return;

        session?.Abort();

        if (device is null || device.IsLost)
        {
            device?.Dispose();
            device = new DirectDevice();
        }

        var opened = new PopupSession(this);
        Volatile.Write(ref session, opened);

        opened.TryOpen(new Rect(anchor.X, anchor.Y, 0, 0), ownerHWnd);
    }

    private void Run()
    {
        current = this;

        try
        {
            PInvoke.SetThreadDpiAwarenessContext(PInvoke.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

            dispatcherInfo.Handle = GCHandle.Alloc(this);
            var hWnd = PopupWindowClass.CreateDispatcherWindow(GCHandle.ToIntPtr(dispatcherInfo.Handle));
            dispatcherInfo.IsAlive = true;
            dispatcherInfo.HWnd = hWnd;

            device = new DirectDevice();

            Volatile.Write(ref dispatcherInfo.HWnd, hWnd);
        }
        catch (Exception ex)
        {
            startupFailure = ex;
            Teardown();
            _ready.Set();
            return;
        }

        _ready.Set();

        try
        {
            while (PInvoke.GetMessage(out var message, nint.Zero, 0, 0))
            {
                PInvoke.TranslateMessage(ref message);
                PInvoke.DispatchMessage(ref message);

                ThrowIfFailed();
            }
        }
        finally
        {
            Teardown();
        }

        ThrowIfFailed();
    }

    private void RecordFailure(Exception exception)
    {
        var list = failures ??= [];
        var first = list.Count == 0;
        list.Add(exception);

        if (!first) return;

        try
        {
            session?.Abort();
        }
        catch (Exception inner)
        {
            list.Add(inner);
        }
    }

    private void ThrowIfFailed()
    {
        if (failures is null || failures.Count == 0) return;

        var all = failures;
        failures = null;

        if (all.Count == 1) ExceptionDispatchInfo.Throw(all[0]);
        else throw new AggregateException(all);
    }

    private void Teardown()
    {
        try
        {
            session?.Abort();
        }
        catch (Exception ex)
        {
            failures ??= [];
            failures.Add(ex);
        }

        if (dispatcherInfo.IsAlive)
        {
            dispatcherInfo.IsAlive = false;
            PInvoke.DestroyWindow(dispatcherInfo.HWnd);
        }

        device?.Dispose();
        device = null;

        current = null;
    }
}