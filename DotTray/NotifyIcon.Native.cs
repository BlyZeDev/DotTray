namespace DotTray;

using DotTray.Internal;
using DotTray.Internal.Models;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

public sealed partial class NotifyIcon
{
    private const uint WM_APP_TRAYICON_CALLBACK = PInvoke.WM_APP + 1;
    private const uint WM_APP_TRAYICON_TOOLTIP = PInvoke.WM_APP + 2;
    private const uint WM_APP_TRAYICON_VISIBILITY = PInvoke.WM_APP + 3;
    private const uint WM_APP_TRAYICON_BALLOON = PInvoke.WM_APP + 4;
    private const uint WM_APP_TRAYICON_ICON = PInvoke.WM_APP + 5;
    private const uint WM_APP_TRAYICON_INVOKE = PInvoke.WM_APP + 6;

    private const uint FullState = PInvoke.NIF_MESSAGE | PInvoke.NIF_ICON | PInvoke.NIF_TIP | PInvoke.NIF_SHOWTIP | PInvoke.NIF_STATE;

    private static readonly uint WM_TASKBARCREATED = PInvoke.RegisterWindowMessage("TaskbarCreated");
    private static readonly WindowClass Class = CreateWindowClass();

    private readonly Thread _thread;
    private readonly TaskCompletionSource _started;
    private readonly TaskCompletionSource _stopped;

    private volatile nint hWnd;
    private volatile string? toolTip;
    private volatile bool isVisible;

    private volatile StrongBox<Guid>? guid;
    private uint uid;
    private uint pooledUid;

    private EventWaitHandle? guidClaim;

    private nint hIcon;
    private int hIconSize;
    private nint balloonIcon;
    private volatile IconSource iconSource;
    private bool rightButtonReleased;

    private PendingIcon? pendingIcon;
    private BalloonNotification? pendingBalloon;

    private readonly ConcurrentQueue<Action> _invocations = new ConcurrentQueue<Action>();

    private List<Exception>? failures;

    private bool disposed;

    internal Task Started => _started.Task;

    internal Task Stopped => _stopped.Task;

    internal NotifyIcon(nint hIcon, int hIconSize, IconSource source, INotifyIconHandler handler, Guid? id, CancellationToken cancellationToken)
    {
        guid = id.HasValue ? new StrongBox<Guid>(id.Value) : null;
        Handler = handler;

        this.hIcon = hIcon;
        this.hIconSize = hIconSize;
        iconSource = source;
        isVisible = true;

        _started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        _thread = new Thread(() => ThreadMain(cancellationToken))
        {
            Name = $"{nameof(NotifyIcon)}::{id?.ToString() ?? "0"}",
            IsBackground = true
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    internal void BeginInvoke(Action action)
    {
        _invocations.Enqueue(action);

        try
        {
            Post(WM_APP_TRAYICON_INVOKE);
        }
        catch
        {
            _invocations.Clear();
            throw;
        }
    }

    internal bool TryHandleException(Exception exception)
    {
        var handlers = UnhandledException;
        if (handlers is null) return false;

        var args = new NotifyIconUnhandledExceptionEventArgs
        {
            Exception = exception
        };
        handlers(args);

        return args.Handled;
    }

    private void ThreadMain(CancellationToken cancellationToken)
    {
        var self = GCHandle.Alloc(this);
        var tornDown = false;

        try
        {
            try
            {
                _ = PInvoke.SetThreadDpiAwarenessContext(PInvoke.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

                if (guid is null) uid = pooledUid = IconUidPool.Acquire();
                else guidClaim = TryClaimGuid(guid.Value);

                hWnd = PInvoke.CreateWindowEx(0, Class.Ensure(), nint.Zero, 0, 0, 0, 0, 0, nint.Zero, nint.Zero, WindowClass.HInstance, GCHandle.ToIntPtr(self));
                if (hWnd == nint.Zero) throw new Win32Exception(Marshal.GetLastPInvokeError());

                _ = PInvoke.ChangeWindowMessageFilterEx(hWnd, WM_TASKBARCREATED, PInvoke.MSGFLT_ALLOW, nint.Zero);

                if (cancellationToken.IsCancellationRequested)
                {
                    _started.TrySetCanceled(cancellationToken);
                    return;
                }

                var added = AddIcon();

                if (Volatile.Read(ref disposed))
                {
                    DeleteIcon();
                    _started.TrySetCanceled(cancellationToken);
                    return;
                }

                if (!added && IsTaskbarRunning()) throw new InvalidOperationException("Windows refused to add the notification icon");

                AppDomain.CurrentDomain.ProcessExit += OnProcessEnding;
                AppDomain.CurrentDomain.UnhandledException += OnProcessEnding;
            }
            catch (Exception ex)
            {
                _started.TrySetException(ex);
                return;
            }

            _started.TrySetResult();

            while (PInvoke.GetMessage(out var message, nint.Zero, 0, 0) > 0)
            {
                PInvoke.TranslateMessage(ref message);
                PInvoke.DispatchMessage(ref message);

                HandleFailures();

                if (hWnd == nint.Zero) break;
            }

            HandleFailures();
        }
        catch (Exception)
        {
            Teardown();
            tornDown = true;

            _stopped.TrySetResult();
            throw;
        }
        finally
        {
            if (!tornDown) Teardown();
            self.Free();
            _stopped.TrySetResult();
        }
    }

    private void Teardown()
    {
        AppDomain.CurrentDomain.ProcessExit -= OnProcessEnding;
        AppDomain.CurrentDomain.UnhandledException -= OnProcessEnding;

        var window = hWnd;
        if (window != nint.Zero) PInvoke.DestroyWindow(window);

        if (hIcon != nint.Zero)
        {
            PInvoke.DestroyIcon(hIcon);
            hIcon = nint.Zero;
        }

        if (balloonIcon != nint.Zero)
        {
            PInvoke.DestroyIcon(balloonIcon);
            balloonIcon = nint.Zero;
        }

        var pending = Interlocked.Exchange(ref pendingIcon, null);
        if (pending is not null) PInvoke.DestroyIcon(pending.Handle);

        _invocations.Clear();

        ReleaseUid();
        ReleaseGuidClaim();
    }

    private void RunInvocations()
    {
        while (_invocations.TryDequeue(out var action))
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failures ??= [];
                failures.Add(ex);
            }
        }
    }

    private void OnProcessEnding(object? sender, EventArgs e) => Dispose();

    private void ReleaseUid() => IconUidPool.Release(Interlocked.Exchange(ref pooledUid, 0));

    private void ReleaseGuidClaim() => Interlocked.Exchange(ref guidClaim, null)?.Dispose();

    private static EventWaitHandle? TryClaimGuid(Guid id)
    {
        EventWaitHandle claim;
        bool createdNew;

        try
        {
            claim = new EventWaitHandle(false, EventResetMode.ManualReset, $@"Local\{nameof(DotTray)}.{nameof(NotifyIcon)}.{id:N}", out createdNew);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or WaitHandleCannotBeOpenedException or IOException)
        {
            return null;
        }

        if (createdNew) return claim;

        claim.Dispose();
        return null;
    }

    private void RequestStop()
    {
        var window = hWnd;
        if (window != nint.Zero) PInvoke.PostMessage(window, PInvoke.WM_CLOSE, nint.Zero, nint.Zero);
    }

    private nint HandleMessage(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        if (msg == WM_TASKBARCREATED)
        {
            RestoreIcon();
            return 0;
        }

        switch (msg)
        {
            case PInvoke.WM_POWERBROADCAST when wParam is PInvoke.PBT_APMRESUMEAUTOMATIC or PInvoke.PBT_APMRESUMESUSPEND: RestoreIcon(); return 1;

            case PInvoke.WM_DPICHANGED or PInvoke.WM_DISPLAYCHANGE or PInvoke.WM_SETTINGCHANGE:
                RefreshIconScale();
                return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);

            case WM_APP_TRAYICON_CALLBACK: HandleCallback(wParam, lParam); return 0;
            case WM_APP_TRAYICON_TOOLTIP: ModifyIcon(PInvoke.NIF_TIP | PInvoke.NIF_SHOWTIP); return 0;
            case WM_APP_TRAYICON_VISIBILITY: ModifyIcon(PInvoke.NIF_STATE); return 0;
            case WM_APP_TRAYICON_ICON: HandleIcon(); return 0;
            case WM_APP_TRAYICON_BALLOON: HandleBalloon(); return 0;
            case WM_APP_TRAYICON_INVOKE: RunInvocations(); return 0;

            case PInvoke.WM_CLOSE: PInvoke.DestroyWindow(hWnd); return 0;

            case PInvoke.WM_DESTROY:
                if (!Volatile.Read(ref disposed)) DeleteIcon();
                this.hWnd = nint.Zero;
                PInvoke.PostQuitMessage(0);
                return 0;
        }

        return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private void HandleFailures()
    {
        if (failures is null || failures.Count == 0) return;

        var all = failures;
        failures = null;

        foreach (var exception in all)
        {
            if (!TryHandleException(exception)) ExceptionDispatchInfo.Throw(exception);
        }
    }

    private bool AddIcon()
    {
        if (TryAddIcon()) return true;

        if (Volatile.Read(ref disposed) || guid is null || !IsTaskbarRunning()) return false;

        if (guidClaim is not null)
        {
            DeleteIcon();
            if (TryAddIcon()) return true;
        }

        ReleaseGuidClaim();

        var acquired = IconUidPool.Acquire();
        uid = acquired;
        Volatile.Write(ref pooledUid, acquired);
        guid = null;

        return TryAddIcon();
    }

    private bool TryAddIcon()
    {
        if (Volatile.Read(ref disposed)) return false;

        var data = CreateData(FullState);

        if (!PInvoke.Shell_NotifyIcon(PInvoke.NIM_ADD, ref data) && Marshal.GetLastPInvokeError() != PInvoke.ERROR_TIMEOUT) return false;

        if (Volatile.Read(ref disposed))
        {
            DeleteIcon();
            return false;
        }

        data.uTimeoutOrVersion = PInvoke.NOTIFYICON_VERSION_4;
        PInvoke.Shell_NotifyIcon(PInvoke.NIM_SETVERSION, ref data);

        return true;
    }

    private void RestoreIcon()
    {
        if (Volatile.Read(ref disposed)) return;

        RefreshIconScale();
        if (!ModifyIcon(FullState)) AddIcon();
    }

    private void RefreshIconScale()
    {
        if (Volatile.Read(ref disposed) || Volatile.Read(ref pendingIcon) is not null) return;

        var size = IconMetrics.SmallIconSize;
        if (size == hIconSize) return;

        nint next;
        try
        {
            next = iconSource.CreateSmallHandle(size);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or Win32Exception)
        {
            return;
        }

        ApplyIcon(next, size);
    }

    private void ApplyIcon(nint next, int size)
    {
        var previous = hIcon;
        hIcon = next;
        hIconSize = size;

        ModifyIcon(PInvoke.NIF_ICON);

        if (previous != nint.Zero) PInvoke.DestroyIcon(previous);
    }

    private bool ModifyIcon(uint flags)
    {
        var data = CreateData(flags);
        return Notify(PInvoke.NIM_MODIFY, ref data);
    }

    private void DeleteIcon()
    {
        var data = CreateData(0);
        PInvoke.Shell_NotifyIcon(PInvoke.NIM_DELETE, ref data);
    }

    private bool Notify(uint message, ref NOTIFYICONDATA data) => !Volatile.Read(ref disposed) && PInvoke.Shell_NotifyIcon(message, ref data);

    private void HandleCallback(nint wParam, nint lParam)
    {
        var type = (IconInteractionType)(uint)(lParam & 0xFFFF);

        var interaction = new NotifyIconInteractedEventArgs
        {
            Type = type,
            MousePosition = new MousePosition((short)(wParam & 0xFFFF), (short)((wParam >> 16) & 0xFFFF)),
            FromKeyboard = IsFromKeyboard(type)
        };

        Interacted?.Invoke(interaction);
        Handler.HandleInteraction(this, interaction);
    }

    private bool IsFromKeyboard(IconInteractionType type)
    {
        switch (type)
        {
            case IconInteractionType.ContextMenu:
                var fromMouse = rightButtonReleased;
                rightButtonReleased = false;
                return !fromMouse;

            case IconInteractionType.KeySelect:
                rightButtonReleased = false;
                return true;

            case IconInteractionType.RightButtonUp: rightButtonReleased = true; return false;

            case IconInteractionType.LeftButtonDown:
            case IconInteractionType.RightButtonDown:
            case IconInteractionType.MiddleButtonDown:
                rightButtonReleased = false;
                return false;

            default: return false;
        }
    }

    private void HandleIcon()
    {
        var next = Interlocked.Exchange(ref pendingIcon, null);
        if (next is null) return;

        ApplyIcon(next.Handle, next.Size);

        RefreshIconScale();
    }

    private unsafe void HandleBalloon()
    {
        var balloon = Interlocked.Exchange(ref pendingBalloon, null);
        if (balloon is null) return;

        var isUserIcon = balloon.Icon is BalloonNotificationIcon.User;
        var largeIcon = isUserIcon ? TryCreateLargeIcon() : nint.Zero;

        var data = CreateData(balloon.Realtime ? PInvoke.NIF_INFO | PInvoke.NIF_REALTIME : PInvoke.NIF_INFO);
        data.dwInfoFlags = (uint)balloon.Icon;

        if (balloon.NoSound) data.dwInfoFlags |= PInvoke.NIIF_NOSOUND;
        if (balloon.RespectQuietTime) data.dwInfoFlags |= PInvoke.NIIF_RESPECT_QUIET_TIME;

        if (largeIcon != nint.Zero)
        {
            data.hBalloonIcon = largeIcon;
            data.dwInfoFlags |= PInvoke.NIIF_LARGE_ICON;
        }
        else if (isUserIcon) data.hBalloonIcon = hIcon;

        NativeString.WriteFixed(data.szInfoTitle, NOTIFYICONDATA.SZINFOTITLE_LENGTH, balloon.Title);
        NativeString.WriteFixed(data.szInfo, NOTIFYICONDATA.SZINFO_LENGTH, balloon.Message);

        Notify(PInvoke.NIM_MODIFY, ref data);

        var previous = balloonIcon;
        balloonIcon = largeIcon;

        if (previous != nint.Zero) PInvoke.DestroyIcon(previous);
    }

    private bool TryGetBoundsCore(out IconBounds bounds)
    {
        bounds = default;

        var window = hWnd;
        if (window == nint.Zero) return false;

        var identifier = new NOTIFYICONIDENTIFIER
        {
            cbSize = (uint)Unsafe.SizeOf<NOTIFYICONIDENTIFIER>(),
            hWnd = window
        };

        var id = guid;
        if (id is not null) identifier.guidItem = id.Value;
        else identifier.uID = uid;

        if (PInvoke.Shell_NotifyIconGetRect(ref identifier, out var rect) < 0) return false;

        bounds = new IconBounds(rect.Left, rect.Top, rect.Right, rect.Bottom);
        return !bounds.IsEmpty;
    }

    private unsafe NOTIFYICONDATA CreateData(uint flags)
    {
        var data = new NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
            hWnd = hWnd,
            uFlags = flags
        };

        var id = guid;
        if (id is not null)
        {
            data.guidItem = id.Value;
            data.uFlags |= PInvoke.NIF_GUID;
        }
        else
        {
            data.uID = uid;
        }

        if ((flags & PInvoke.NIF_MESSAGE) != 0) data.uCallbackMessage = WM_APP_TRAYICON_CALLBACK;
        if ((flags & PInvoke.NIF_ICON) != 0) data.hIcon = hIcon;
        if ((flags & PInvoke.NIF_TIP) != 0)
        {
            var tip = toolTip;
            NativeString.WriteFixed(data.szTip, NOTIFYICONDATA.SZTIP_LENGTH, tip);

            if (tip is null) data.uFlags &= ~PInvoke.NIF_SHOWTIP;
        }

        if ((flags & PInvoke.NIF_STATE) != 0)
        {
            data.dwState = isVisible ? 0 : PInvoke.NIS_HIDDEN;
            data.dwStateMask = PInvoke.NIS_HIDDEN;
        }

        return data;
    }

    private nint TryCreateLargeIcon()
    {
        try
        {
            return iconSource.CreateLargeHandle();
        }
        catch (Exception)
        {
            return nint.Zero;
        }
    }

    private static bool IsTaskbarRunning() => PInvoke.FindWindow("Shell_TrayWnd", null) != nint.Zero;

    private static unsafe WindowClass CreateWindowClass() => new WindowClass($"{nameof(DotTray)}.{nameof(NotifyIcon)}", &WndProc);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint WndProc(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        if (msg == PInvoke.WM_NCCREATE)
        {
            PInvoke.SetWindowLongPtr(hWnd, PInvoke.GWLP_USERDATA, Marshal.ReadIntPtr(lParam));
            return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
        }

        var state = PInvoke.GetWindowLongPtr(hWnd, PInvoke.GWLP_USERDATA);
        if (state == nint.Zero || GCHandle.FromIntPtr(state).Target is not NotifyIcon icon) return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);

        try
        {
            return icon.HandleMessage(hWnd, msg, wParam, lParam);
        }
        catch (Exception ex)
        {
            icon.failures ??= [];
            icon.failures.Add(ex);
            return 0;
        }
    }

    private sealed record PendingIcon(nint Handle, int Size);
}