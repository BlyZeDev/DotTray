namespace DotTray;

using DotTray.Internal;
using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;

public sealed partial class NotifyIcon
{
    /// <summary>
    /// Creates a <see cref="NotifyIcon"/> and waits until it is shown
    /// </summary>
    /// <remarks>
    /// Windows identifies the icon by the path of your executable and a small number that is unique within your process.
    /// The first icon of your process gets the number 1, the second one 2 and so on, the lowest free number is reused after an icon is disposed.
    /// As long as your application creates its icons in the same order, user settings like "always show this icon" are kept across restarts and nothing piles up in the registry.<br/>
    /// This is the right choice for almost every application. Use <see cref="Create(IconSource, INotifyIconHandler, Guid, CancellationToken)"/> only if you need a fixed identity that doesn't depend on the order of creation
    /// </remarks>
    /// <param name="source">The source of the icon to display</param>
    /// <param name="handler">The handler to use for interaction with this <see cref="NotifyIcon"/> instance</param>
    /// <param name="cancellationToken">Cancels waiting for the icon and stops it afterwards, the same as calling <see cref="Dispose"/></param>
    /// <returns>The shown <see cref="NotifyIcon"/></returns>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    /// <exception cref="Win32Exception"></exception>
    public static NotifyIcon Create(IconSource source, INotifyIconHandler handler, CancellationToken cancellationToken = default) => CreateCore(source, handler, null, cancellationToken);

    /// <summary>
    /// Creates a <see cref="NotifyIcon"/> identified by <paramref name="id"/> and waits until it is shown
    /// </summary>
    /// <remarks>
    /// Windows binds a fixed <paramref name="id"/> to the path of the executable that first used it and allows only one icon per id at a time.
    /// If Windows refuses the id, eg. because a second instance of your application is running or the executable was moved,
    /// the icon is identified the same way as <see cref="Create(IconSource, INotifyIconHandler, CancellationToken)"/> does instead and <see cref="Id"/> is <see langword="null"/>
    /// </remarks>
    /// <param name="source">The source of the icon to display</param>
    /// <param name="handler">The handler to use for interaction with this <see cref="NotifyIcon"/> instance</param>
    /// <param name="id">The fixed identifier of the icon, must not be <see cref="Guid.Empty"/></param>
    /// <param name="cancellationToken">Cancels waiting for the icon and stops it afterwards, the same as calling <see cref="Dispose"/></param>
    /// <returns>The shown <see cref="NotifyIcon"/></returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    /// <exception cref="Win32Exception"></exception>
    public static NotifyIcon Create(IconSource source, INotifyIconHandler handler, Guid id, CancellationToken cancellationToken = default) => CreateCore(source, handler, ValidateId(id), cancellationToken);

    /// <summary>
    /// Creates a <see cref="NotifyIcon"/>, completing when it is shown
    /// </summary>
    /// <remarks>
    /// <inheritdoc cref="Create(IconSource, INotifyIconHandler, CancellationToken)"/>
    /// </remarks>
    /// <param name="source">The source of the icon to display</param>
    /// <param name="handler">The handler to use for interaction with this <see cref="NotifyIcon"/> instance</param>
    /// <param name="cancellationToken">Cancels waiting for the icon and stops it afterwards, the same as calling <see cref="Dispose"/></param>
    /// <returns>The shown <see cref="NotifyIcon"/></returns>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    /// <exception cref="Win32Exception"></exception>
    public static Task<NotifyIcon> CreateAsync(IconSource source, INotifyIconHandler handler, CancellationToken cancellationToken = default) => CreateCoreAsync(source, handler, null, cancellationToken);

    /// <summary>
    /// Creates a <see cref="NotifyIcon"/> identified by <paramref name="id"/>, completing when it is shown
    /// </summary>
    /// <remarks>
    /// <inheritdoc cref="Create(IconSource, INotifyIconHandler, Guid, CancellationToken)"/>
    /// </remarks>
    /// <param name="source">The source of the icon to display</param>
    /// <param name="handler">The handler to use for interaction with this <see cref="NotifyIcon"/> instance</param>
    /// <param name="id">The fixed identifier of the icon, must not be <see cref="Guid.Empty"/></param>
    /// <param name="cancellationToken">Cancels waiting for the icon and stops it afterwards, the same as calling <see cref="Dispose"/></param>
    /// <returns>The shown <see cref="NotifyIcon"/></returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    /// <exception cref="Win32Exception"></exception>
    public static Task<NotifyIcon> CreateAsync(IconSource source, INotifyIconHandler handler, Guid id, CancellationToken cancellationToken = default) => CreateCoreAsync(source, handler, ValidateId(id), cancellationToken);

    private static NotifyIcon CreateCore(IconSource source, INotifyIconHandler handler, Guid? id, CancellationToken cancellationToken)
    {
        var icon = Start(source, handler, id, cancellationToken);

        try
        {
            icon.Started.WaitAsync(cancellationToken).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            icon.Stopped.GetAwaiter().GetResult();
            throw;
        }

        return icon;
    }

    private static async Task<NotifyIcon> CreateCoreAsync(IconSource source, INotifyIconHandler handler, Guid? id, CancellationToken cancellationToken)
    {
        var icon = Start(source, handler, id, cancellationToken);

        try
        {
            await icon.Started.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            await icon.Stopped.ConfigureAwait(false);
            throw;
        }

        return icon;
    }

    private static Guid ValidateId(Guid id) => id != Guid.Empty ? id : throw new ArgumentException("The id must not be empty", nameof(id));

    private static NotifyIcon Start(IconSource source, INotifyIconHandler handler, Guid? id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var hIcon = source.CreateHandle();

        try
        {
            return new NotifyIcon(hIcon, source, handler, id, cancellationToken);
        }
        catch
        {
            PInvoke.DestroyIcon(hIcon);
            throw;
        }
    }
}