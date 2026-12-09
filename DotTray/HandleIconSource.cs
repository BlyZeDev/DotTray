namespace DotTray;

using DotTray.Internal;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

/// <summary>
/// Represents an icon created from an existing icon handle (<c>HICON</c>)
/// </summary>
/// <remarks>
/// The handle is copied every time the icon is applied and is never destroyed by this library.
/// The caller keeps the ownership and has to keep the handle valid as long as this source is used
/// </remarks>
public sealed class HandleIconSource : IconSource
{
    /// <summary>
    /// The icon handle
    /// </summary>
    public nint Handle { get; }

    /// <summary>
    /// Initializes a new <see cref="HandleIconSource"/> instance
    /// </summary>
    /// <param name="handle">The icon handle</param>
    /// <exception cref="ArgumentException"></exception>
    public HandleIconSource(nint handle)
    {
        if (handle == nint.Zero) throw new ArgumentException("The handle must not be zero", nameof(handle));

        Handle = handle;
    }

    private protected override nint CreateHandle(int size)
    {
        var copy = PInvoke.CopyImage(Handle, PInvoke.IMAGE_ICON, size, size, 0);
        return copy != nint.Zero ? copy : throw new Win32Exception(Marshal.GetLastPInvokeError());
    }
}