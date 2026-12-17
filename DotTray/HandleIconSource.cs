namespace DotTray;

using DotTray.Internal;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

/// <summary>
/// An icon from an existing icon handle (<c>HICON</c>)
/// </summary>
/// <remarks>
/// The handle is copied whenever the icon is applied and is never destroyed, so it has to stay valid as long as this source is used
/// </remarks>
public sealed class HandleIconSource : IconSource
{
    /// <summary>
    /// The icon handle
    /// </summary>
    public nint Handle { get; }

    /// <summary>
    /// Creates a source from <paramref name="handle"/>
    /// </summary>
    /// <param name="handle">The icon handle</param>
    /// <exception cref="ArgumentException"></exception>
    public HandleIconSource(nint handle)
    {
        if (handle == nint.Zero) throw new ArgumentException("The handle must not be zero", nameof(handle));

        Handle = handle;
    }

    private protected override nint CreateHandleCore(int size)
    {
        var copy = PInvoke.CopyImage(Handle, PInvoke.IMAGE_ICON, size, size, 0);
        return copy != nint.Zero ? copy : throw new Win32Exception(Marshal.GetLastPInvokeError());
    }
}