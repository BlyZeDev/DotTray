namespace DotTray;

using DotTray.Internal;
using DotTray.Internal.Models;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

public sealed partial class NotifyIcon<THandler>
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
    private readonly CancellationToken _cancellationToken;

    private volatile nint hWnd;
    private volatile string? toolTip;
    private volatile bool isVisible;

    private nint hIcon;
    private nint balloonIcon;
    private volatile IconSource iconSource;

    private nint pendingIcon;
    private BalloonNotification? pendingBalloon;

    private bool disposed;

    internal Task Started => _started.Task;

    internal NotifyIcon(nint hIcon, IconSource source, THandler handler, Guid id, CancellationToken cancellationToken)
    {
        Id = id;
        Handler = handler;

        this.hIcon = hIcon;
        iconSource = source;
        isVisible = true;

        _cancellationToken = cancellationToken;
        _started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        _thread = new Thread(ThreadMain)
        {
            Name = $"{nameof(NotifyIcon)}::{id}"
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    private void ThreadMain()
    {
        var hInstance = NativeLibrary.GetMainProgramHandle();
        var className = nint.Zero;
        var classRegistered = false;
        PInvoke.WndProc wndProc = WndProcFunc;

        try
        {
            try
            {
                _ = PInvoke.SetThreadDpiAwarenessContext(PInvoke.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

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

                if (!TryAddIcon() && PInvoke.FindWindow("Shell_TrayWnd", null) != nint.Zero)
                    throw new InvalidOperationException($"Windows refused to add the notification icon '{Id}'. A fixed id can't be used by two running instances and is bound to the executable path that first used it");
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
                }
            }
        }
        finally
        {
            Teardown(className, hInstance, classRegistered);
            GC.KeepAlive(wndProc);
        }
    }

    private void Teardown(nint className, nint hInstance, bool classRegistered)
    {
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
    }

    private void RequestStop()
    {
        var window = hWnd;
        if (window != nint.Zero) PInvoke.PostMessage(window, PInvoke.WM_CLOSE, nint.Zero, nint.Zero);
    }

    private nint WndProcFunc(nint hWnd, uint msg, nint wParam, nint lParam)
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

    private bool TryAddIcon()
    {
        var data = CreateData(FullState);
        if (!PInvoke.Shell_NotifyIcon(PInvoke.NIM_ADD, ref data)) return false;

        data.uTimeoutOrVersion = PInvoke.NOTIFYICON_VERSION_4;
        PInvoke.Shell_NotifyIcon(PInvoke.NIM_SETVERSION, ref data);

        return true;
    }

    private void RestoreIcon()
    {
        if (!ModifyIcon(FullState)) TryAddIcon();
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

        var data = CreateData(PInvoke.NIF_INFO);
        data.dwInfoFlags = (uint)balloon.Icon;

        if (balloon.NoSound) data.dwInfoFlags |= PInvoke.NIIF_NOSOUND;

        if (largeIcon != nint.Zero)
        {
            data.hBalloonIcon = largeIcon;
            data.dwInfoFlags |= PInvoke.NIIF_LARGE_ICON;
        }
        else if (isUserIcon)
        {
            data.hBalloonIcon = hIcon;
        }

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
            guidItem = Id,
            uFlags = flags | PInvoke.NIF_GUID
        };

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
}