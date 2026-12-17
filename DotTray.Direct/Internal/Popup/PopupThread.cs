namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Internal.Rendering;
using DotTray.Direct.Primitives;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using OpenRequest = (Primitives.Pos Anchor, Primitives.Rect? Exclude, nint Owner);

internal sealed class PopupThread : IDisposable
{
    private const uint WM_APP_OPEN = PInvoke.WM_APP + 0x2100;
    private const uint WM_APP_CLOSE = PInvoke.WM_APP + 0x2101;
    private const uint WM_APP_FORCEUPDATE = PInvoke.WM_APP + 0x2102;
    private const uint WM_APP_DISPOSE = PInvoke.WM_APP + 0x2103;
    private const uint WM_APP_DEFERRED = PInvoke.WM_APP + 0x2104;

    private const nint IdleTimerId = 1;
    private const uint IdleTimeoutMilliseconds = 60_000;

    [ThreadStatic]
    private static PopupThread? current;

    private readonly Lock _startLock = new Lock();
    private readonly ConcurrentQueue<OpenRequest> _openRequests = new ConcurrentQueue<OpenRequest>();
    private readonly ConcurrentQueue<Action> _deferred = new ConcurrentQueue<Action>();
    private readonly TaskCompletionSource _stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    private Thread? thread;
    private GCHandle dispatcherHandle;
    private nint dispatcherHWnd;
    private PopupSession? session;
    private DirectDevice? device;
    private List<Exception>? failures;
    private bool disposed;
    private int waiters;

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

    public PopupThread(DirectPopupMenuHandler handler) => Handler = handler;

    public static void Fail(Exception exception)
    {
        if (current is null) ExceptionDispatchInfo.Throw(exception);

        current.RecordFailure(exception);
    }

    public void Open(Pos anchor, Rect? exclude, nint ownerHWnd)
    {
        if (Volatile.Read(ref disposed)) return;

        EnsureStarted();

        _openRequests.Enqueue((anchor, exclude, ownerHWnd));
        Post(WM_APP_OPEN);
    }

    public void Close() => Post(WM_APP_CLOSE);

    public void ForceUpdate() => Post(WM_APP_FORCEUPDATE);

    public void Defer(Action action)
    {
        _deferred.Enqueue(action);
        Post(WM_APP_DEFERRED);
    }

    public async Task WaitForCompletionAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref waiters);

        try
        {
            await _stopped.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            Interlocked.Decrement(ref waiters);
        }
    }

    public bool IsCurrentThread => thread is not null && Thread.CurrentThread == thread;

    public void Dispose()
    {
        lock (_startLock)
        {
            if (disposed) return;
            Volatile.Write(ref disposed, true);

            if (thread is null)
            {
                _stopped.TrySetResult();
                return;
            }
        }

        var hWnd = Volatile.Read(ref dispatcherHWnd);
        if (hWnd != nint.Zero) PInvoke.PostMessage(hWnd, WM_APP_DISPOSE, nint.Zero, nint.Zero);
    }

    public void OnSessionEnded(PopupSession ended)
    {
        if (Interlocked.CompareExchange(ref session, null, ended) != ended) return;

        var hWnd = dispatcherHWnd;
        if (hWnd != nint.Zero && device is not null) PInvoke.SetTimer(hWnd, IdleTimerId, IdleTimeoutMilliseconds, nint.Zero);
    }

    public nint HandleDispatcherMessage(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        switch (msg)
        {
            case WM_APP_OPEN: OpenLatest(); return 0;
            case WM_APP_CLOSE: session?.Dismiss(); return 0;
            case WM_APP_FORCEUPDATE: session?.RequestRelayoutAll(); return 0;
            case WM_APP_DEFERRED: RunDeferred(); return 0;

            case WM_APP_DISPOSE:
                session?.Abort();
                PInvoke.DestroyWindow(hWnd);
                return 0;

            case PInvoke.WM_TIMER when wParam == IdleTimerId:
                PInvoke.KillTimer(hWnd, IdleTimerId);
                if (session is null) ReleaseDevice();
                return 0;

            case PInvoke.WM_SETTINGCHANGE:
            case PInvoke.WM_THEMECHANGED:
            case PInvoke.WM_SYSCOLORCHANGE:
                SystemThemeWatcher.Refresh();
                return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);

            case PInvoke.WM_DESTROY: PInvoke.PostQuitMessage(0); return 0;
            case PInvoke.WM_NCDESTROY:
                Volatile.Write(ref dispatcherHWnd, nint.Zero);
                PInvoke.SetWindowLongPtr(hWnd, PInvoke.GWLP_USERDATA, nint.Zero);
                if (dispatcherHandle.IsAllocated) dispatcherHandle.Free();
                return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
        }

        return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private void EnsureStarted()
    {
        lock (_startLock)
        {
            if (thread is not null || disposed) return;

            var startup = new Startup();

            thread = new Thread(() => Run(startup))
            {
                IsBackground = true,
                Name = $"{nameof(DotTray)}.{nameof(Direct)} popup"
            };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();

            startup.Ready.Wait();
            startup.Ready.Dispose();

            var startupFailure = startup.Failure;
            if (startupFailure is null) return;

            Volatile.Write(ref disposed, true);
            _stopped.TrySetException(startupFailure);

            ExceptionDispatchInfo.Throw(startupFailure);
        }
    }

    private void Post(uint msg)
    {
        if (Volatile.Read(ref disposed) && msg != WM_APP_DEFERRED) return;

        var hWnd = Volatile.Read(ref dispatcherHWnd);
        if (hWnd != nint.Zero) PInvoke.PostMessage(hWnd, msg, nint.Zero, nint.Zero);
    }

    private void OpenLatest()
    {
        OpenRequest? latest = null;

        while (_openRequests.TryDequeue(out var request))
        {
            latest = request;
        }

        if (latest.HasValue) OpenCore(latest.Value);
    }

    private void OpenCore(OpenRequest request)
    {
        if (Volatile.Read(ref disposed)) return;

        session?.Abort();

        PInvoke.KillTimer(dispatcherHWnd, IdleTimerId);
        SystemThemeWatcher.Refresh();

        if (device is null || device.IsLost)
        {
            ReleaseDevice();
            device = new DirectDevice();
        }

        var opened = new PopupSession(this);
        Volatile.Write(ref session, opened);

        opened.TryOpen(new Rect(request.Anchor.X, request.Anchor.Y, 0, 0), request.Exclude, request.Owner);
    }

    private void RunDeferred()
    {
        while (_deferred.TryDequeue(out var action))
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                RecordFailure(ex);
            }
        }
    }

    private void Run(Startup startup)
    {
        current = this;

        try
        {
            PInvoke.SetThreadDpiAwarenessContext(PInvoke.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

            dispatcherHandle = GCHandle.Alloc(this);
            Volatile.Write(ref dispatcherHWnd, PopupWindowClass.CreateDispatcherWindow(GCHandle.ToIntPtr(dispatcherHandle)));
        }
        catch (Exception ex)
        {
            startup.Failure = ex;
            Teardown();
            startup.Ready.Set();
            return;
        }

        startup.Ready.Set();

        try
        {
            while (PInvoke.GetMessage(out var message, nint.Zero, 0, 0))
            {
                PInvoke.TranslateMessage(ref message);
                PInvoke.DispatchMessage(ref message);

                ThrowIfFailed();
            }

            ThrowIfFailed();
        }
        catch (Exception ex)
        {
            Volatile.Write(ref disposed, true);
            Teardown();

            _stopped.TrySetException(ex);
            if (Volatile.Read(ref waiters) > 0) return;

            throw;
        }
        finally
        {
            Teardown();
            _stopped.TrySetResult();
        }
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

    private void ReleaseDevice()
    {
        device?.Dispose();
        device = null;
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

        var hWnd = Volatile.Read(ref dispatcherHWnd);
        if (hWnd != nint.Zero) PInvoke.DestroyWindow(hWnd);
        if (dispatcherHandle.IsAllocated) dispatcherHandle.Free();

        ReleaseDevice();

        current = null;
    }

    private sealed class Startup
    {
        public ManualResetEventSlim Ready { get; } = new ManualResetEventSlim(false);

        public Exception? Failure { get; set; }
    }
}
