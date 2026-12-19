namespace DotTray;

using DotTray.Internal;
using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;

public sealed partial class NotifyIcon
{
    /// <summary>
    /// Creates an icon and blocks until it is shown
    /// </summary>
    /// <remarks>
    /// Windows identifies the icon by the path of the executable and a number that is unique within the process: the first icon gets 1, the second 2, and so on, and the lowest free number is reused. As long as the icons are created in the same order, settings like "always show this icon" are kept across restarts.<br/>
    /// Use <see cref="Create(IconSource, INotifyIconHandler, Guid, CancellationToken)"/> only if the icon needs an identity that doesn't depend on the order of creation
    /// </remarks>
    /// <param name="source">The image of the icon</param>
    /// <param name="handler">Handles the interactions with the icon</param>
    /// <param name="cancellationToken">Cancels the creation and stops the icon afterwards, like <see cref="Dispose"/></param>
    /// <returns>The shown icon</returns>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException">Windows refused to add the icon</exception>
    /// <exception cref="Win32Exception"></exception>
    public static NotifyIcon Create(IconSource source, INotifyIconHandler handler, CancellationToken cancellationToken = default) => CreateCore(source, handler, null, cancellationToken);

    /// <summary>
    /// Creates an icon identified by <paramref name="id"/> and blocks until it is shown
    /// </summary>
    /// <remarks>
    /// Windows binds <paramref name="id"/> to the path of the executable that used it first and allows one icon per id. If Windows refuses it, eg. for a second instance or a moved executable, the icon is identified like with <see cref="Create(IconSource, INotifyIconHandler, CancellationToken)"/> and <see cref="Id"/> is <see langword="null"/>
    /// </remarks>
    /// <param name="source">The image of the icon</param>
    /// <param name="handler">Handles the interactions with the icon</param>
    /// <param name="id">The fixed identifier, not <see cref="Guid.Empty"/></param>
    /// <param name="cancellationToken">Cancels the creation and stops the icon afterwards, like <see cref="Dispose"/></param>
    /// <returns>The shown icon</returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException">Windows refused to add the icon</exception>
    /// <exception cref="Win32Exception"></exception>
    public static NotifyIcon Create(IconSource source, INotifyIconHandler handler, Guid id, CancellationToken cancellationToken = default) => CreateCore(source, handler, ValidateId(id), cancellationToken);

    /// <summary>
    /// Creates an icon, completing when it is shown
    /// </summary>
    /// <remarks>
    /// <inheritdoc cref="Create(IconSource, INotifyIconHandler, CancellationToken)"/>
    /// </remarks>
    /// <param name="source">The image of the icon</param>
    /// <param name="handler">Handles the interactions with the icon</param>
    /// <param name="cancellationToken">Cancels the creation and stops the icon afterwards, like <see cref="Dispose"/></param>
    /// <returns>The shown icon</returns>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException">Windows refused to add the icon</exception>
    /// <exception cref="Win32Exception"></exception>
    public static Task<NotifyIcon> CreateAsync(IconSource source, INotifyIconHandler handler, CancellationToken cancellationToken = default) => CreateCoreAsync(source, handler, null, cancellationToken);

    /// <summary>
    /// Creates an icon identified by <paramref name="id"/>, completing when it is shown
    /// </summary>
    /// <remarks>
    /// <inheritdoc cref="Create(IconSource, INotifyIconHandler, Guid, CancellationToken)"/>
    /// </remarks>
    /// <param name="source">The image of the icon</param>
    /// <param name="handler">Handles the interactions with the icon</param>
    /// <param name="id">The fixed identifier, not <see cref="Guid.Empty"/></param>
    /// <param name="cancellationToken">Cancels the creation and stops the icon afterwards, like <see cref="Dispose"/></param>
    /// <returns>The shown icon</returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException">Windows refused to add the icon</exception>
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

        var size = IconMetrics.SmallIconSize;
        var hIcon = source.CreateSmallHandle(size);

        try
        {
            return new NotifyIcon(hIcon, size, source, handler, id, cancellationToken);
        }
        catch
        {
            PInvoke.DestroyIcon(hIcon);
            throw;
        }
    }
}