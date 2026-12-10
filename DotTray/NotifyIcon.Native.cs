namespace DotTray;

using DotTray.Internal;
using DotTray.Internal.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

public sealed partial class NotifyIcon
{
    private const uint WM_APP_TRAYICON_CALLBACK = PInvoke.WM_APP + 1;
    private const uint WM_APP_TRAYICON_TOOLTIP = PInvoke.WM_APP + 2;
    private const uint WM_APP_TRAYICON_VISIBILITY = PInvoke.WM_APP + 3;
    private const uint WM_APP_TRAYICON_BALLOON = PInvoke.WM_APP + 4;
    private const uint WM_APP_TRAYICON_ICON = PInvoke.WM_APP + 5;

    private const uint FullState = PInvoke.NIF_MESSAGE | PInvoke.NIF_ICON | PInvoke.NIF_TIP | PInvoke.NIF_SHOWTIP | PInvoke.NIF_STATE;

    private static readonly uint WM_TASKBARCREATED = PInvoke.RegisterWindowMessage("TaskbarCreated");

    private readonly Thread _thread;
    private readonly TaskCompletionSource _started;
    private readonly TaskCompletionSource _stopped;
    private readonly CancellationToken _cancellationToken;

    private volatile nint hWnd;
    private volatile string? toolTip;
    private volatile bool isVisible;

    private volatile StrongBox<Guid>? guid;
    private uint uid;
    private uint pooledUid;

    private nint hIcon;
    private nint balloonIcon;
    private volatile IconSource iconSource;

    private nint pendingIcon;
    private BalloonNotification? pendingBalloon;

    private List<Exception>? failures;

    private bool disposed;
    private int waiters;

    internal Task Started => _started.Task;

    internal Task Stopped => _stopped.Task;

    internal NotifyIcon(nint hIcon, IconSource source, INotifyIconHandler handler, Guid? id, CancellationToken cancellationToken)
    {
        guid = id.HasValue ? new StrongBox<Guid>(id.Value) : null;
        Handler = handler;

        this.hIcon = hIcon;
        iconSource = source;
        isVisible = true;

        _cancellationToken = cancellationToken;
        _started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        _thread = new Thread(ThreadMain)
        {
            Name = $"{nameof(NotifyIcon)}::{id?.ToString() ?? "0"}",
            IsBackground = true
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    internal void ReturnFocusToNotificationArea()
    {
        if (hWnd == nint.Zero) return;

        var data = CreateData(0);
        PInvoke.Shell_NotifyIcon(PInvoke.NIM_SETFOCUS, ref data);
    }

    private void ThreadMain()
    {
        var hInstance = NativeLibrary.GetMainProgramHandle();
        var className = nint.Zero;
        var classRegistered = false;
        PInvoke.WndProc wndProc = WndProcFunc;
        var tornDown = false;

        try
        {
            try
            {
                _ = PInvoke.SetThreadDpiAwarenessContext(PInvoke.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

                if (guid is null) uid = pooledUid = IconUidPool.Acquire();

                className = Marshal.StringToHGlobalUni($"{nameof(DotTray)}{nameof(NotifyIcon)}Window{Guid.CreateVersion7():N}");

                var wndClass = new WNDCLASS
                {
                    lpfnWndProc = Marshal.GetFunctionPointerForDelegate(wndProc),
                    hInstance = hInstance,
                    lpszClassName = className
                };
                if (PInvoke.RegisterClass(ref wndClass) == 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
                classRegistered = true;

                hWnd = PInvoke.CreateWindowEx(0, className, nint.Zero, 0, 0, 0, 0, 0, nint.Zero, nint.Zero, hInstance, nint.Zero);
                if (hWnd == nint.Zero) throw new Win32Exception(Marshal.GetLastPInvokeError());

                _ = PInvoke.ChangeWindowMessageFilterEx(hWnd, WM_TASKBARCREATED, PInvoke.MSGFLT_ALLOW, nint.Zero);

                if (_cancellationToken.IsCancellationRequested)
                {
                    _started.TrySetCanceled(_cancellationToken);
                    return;
                }

                if (!AddIcon() && IsTaskbarRunning()) throw new InvalidOperationException("Windows refused to add the notification icon");

                AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
            }
            catch (Exception ex)
            {
                _started.TrySetException(ex);
                return;
            }

            _started.TrySetResult();

            using (_cancellationToken.Register(RequestStop))
            {
                while (PInvoke.GetMessage(out var message, nint.Zero, 0, 0))
                {
                    PInvoke.TranslateMessage(ref message);
                    PInvoke.DispatchMessage(ref message);

                    ThrowIfFailed();

                    if (hWnd == nint.Zero) break;
                }
            }

            ThrowIfFailed();
        }
        catch (Exception ex)
        {
            Teardown(className, hInstance, classRegistered);
            tornDown = true;

            _stopped.TrySetException(ex);
            if (Volatile.Read(ref waiters) > 0) return;

            throw;
        }
        finally
        {
            if (!tornDown) Teardown(className, hInstance, classRegistered);
            _stopped.TrySetResult();
            GC.KeepAlive(wndProc);
        }
    }

    private void Teardown(nint className, nint hInstance, bool classRegistered)
    {
        AppDomain.CurrentDomain.ProcessExit -= OnProcessExit;

        var window = hWnd;
        if (window != nint.Zero) PInvoke.DestroyWindow(window);

        if (classRegistered) PInvoke.UnregisterClass(className, hInstance);
        if (className != nint.Zero) Marshal.FreeHGlobal(className);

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

        var pending = Interlocked.Exchange(ref pendingIcon, nint.Zero);
        if (pending != nint.Zero) PInvoke.DestroyIcon(pending);

        ReleaseUid();
    }

    private void OnProcessExit(object? sender, EventArgs e) => Dispose();

    private void ReleaseUid() => IconUidPool.Release(Interlocked.Exchange(ref pooledUid, 0));

    private void RequestStop()
    {
        var window = hWnd;
        if (window != nint.Zero) PInvoke.PostMessage(window, PInvoke.WM_CLOSE, nint.Zero, nint.Zero);
    }

    private nint WndProcFunc(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        try
        {
            return HandleMessage(hWnd, msg, wParam, lParam);
        }
        catch (Exception ex)
        {
            failures ??= [];
            failures.Add(ex);
            return 0;
        }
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

            case WM_APP_TRAYICON_CALLBACK: HandleCallback(wParam, lParam); return 0;
            case WM_APP_TRAYICON_TOOLTIP: ModifyIcon(PInvoke.NIF_TIP | PInvoke.NIF_SHOWTIP); return 0;
            case WM_APP_TRAYICON_VISIBILITY: ModifyIcon(PInvoke.NIF_STATE); return 0;
            case WM_APP_TRAYICON_ICON: HandleIcon(); return 0;
            case WM_APP_TRAYICON_BALLOON: HandleBalloon(); return 0;

            case PInvoke.WM_CLOSE: PInvoke.DestroyWindow(hWnd); return 0;

            case PInvoke.WM_DESTROY:
                DeleteIcon();
                this.hWnd = nint.Zero;
                PInvoke.PostQuitMessage(0);
                return 0;
        }

        return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private void ThrowIfFailed()
    {
        if (failures is null || failures.Count == 0) return;

        var all = failures;
        failures = null;

        if (all.Count == 1) ExceptionDispatchInfo.Throw(all[0]);
        throw new AggregateException(all);
    }

    private bool AddIcon()
    {
        if (TryAddIcon()) return true;

        if (guid is null || !IsTaskbarRunning()) return false;

        var acquired = IconUidPool.Acquire();
        uid = acquired;
        Volatile.Write(ref pooledUid, acquired);
        guid = null;

        return TryAddIcon();
    }

    private bool TryAddIcon()
    {
        var data = CreateData(FullState);

        if (!PInvoke.Shell_NotifyIcon(PInvoke.NIM_ADD, ref data) && Marshal.GetLastPInvokeError() != PInvoke.ERROR_TIMEOUT) return false;

        data.uTimeoutOrVersion = PInvoke.NOTIFYICON_VERSION_4;
        PInvoke.Shell_NotifyIcon(PInvoke.NIM_SETVERSION, ref data);

        return true;
    }

    private void RestoreIcon()
    {
        if (Volatile.Read(ref disposed)) return;

        if (!ModifyIcon(FullState)) AddIcon();
    }

    private bool ModifyIcon(uint flags)
    {
        var data = CreateData(flags);
        return PInvoke.Shell_NotifyIcon(PInvoke.NIM_MODIFY, ref data);
    }

    private void DeleteIcon()
    {
        var data = CreateData(0);
        PInvoke.Shell_NotifyIcon(PInvoke.NIM_DELETE, ref data);
    }

    private void HandleCallback(nint wParam, nint lParam)
    {
        var interaction = new NotifyIconInteractedEventArgs
        {
            Type = (IconInteractionType)(uint)(lParam & 0xFFFF),
            MousePosition = new MousePosition((short)(wParam & 0xFFFF), (short)((wParam >> 16) & 0xFFFF))
        };

        Interacted?.Invoke(interaction);
        Handler.HandleInteraction(this, interaction);
    }

    private void HandleIcon()
    {
        var next = Interlocked.Exchange(ref pendingIcon, nint.Zero);
        if (next == nint.Zero) return;

        var previous = hIcon;
        hIcon = next;

        ModifyIcon(PInvoke.NIF_ICON);

        if (previous != nint.Zero) PInvoke.DestroyIcon(previous);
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

        PInvoke.Shell_NotifyIcon(PInvoke.NIM_MODIFY, ref data);

        var previous = balloonIcon;
        balloonIcon = largeIcon;

        if (previous != nint.Zero) PInvoke.DestroyIcon(previous);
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
        if ((flags & PInvoke.NIF_TIP) != 0) NativeString.WriteFixed(data.szTip, NOTIFYICONDATA.SZTIP_LENGTH, toolTip);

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
}