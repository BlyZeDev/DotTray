namespace DotTray;

using DotTray.Internal;
using DotTray.Internal.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Provides factory methods for creating Notification Icons
/// </summary>
public static class NotifyIcon
{
    /// <summary>
    /// The maximum length of <see cref="NotifyIcon{THandler}.ToolTip"/>, longer texts are truncated
    /// </summary>
    public const int MaxToolTipLength = NOTIFYICONDATA.SZTIP_LENGTH - 1;

    /// <summary>
    /// Creates and runs a <see cref="NotifyIcon{THandler}"/> instance with a random <see cref="NotifyIcon{THandler}.Id"/> and waits until it is shown
    /// </summary>
    /// <remarks>
    /// Windows remembers user settings like "always show this icon" by <see cref="NotifyIcon{THandler}.Id"/>.
    /// Use <see cref="Run{THandler}(IconSource, THandler, Guid, CancellationToken)"/> with a fixed id to keep them across restarts of your application
    /// </remarks>
    /// <param name="source">The source of the icon to display</param>
    /// <param name="handler">The handler to use for interaction with this <see cref="NotifyIcon{THandler}"/> instance</param>
    /// <param name="cancellationToken">Stops the icon when cancelled, the same as calling <see cref="NotifyIcon{THandler}.Dispose"/> without waiting</param>
    /// <returns>The running <see cref="NotifyIcon{THandler}"/></returns>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException">Windows refused to add the icon</exception>
    /// <exception cref="System.ComponentModel.Win32Exception"></exception>
    public static NotifyIcon<THandler> Run<THandler>(IconSource source, THandler handler, CancellationToken cancellationToken = default)
        where THandler : class, INotifyIconHandler => Run(source, handler, Guid.CreateVersion7(), cancellationToken);

    /// <summary>
    /// Creates and runs a <see cref="NotifyIcon{THandler}"/> instance with the given <paramref name="id"/> and waits until it is shown
    /// </summary>
    /// <remarks>
    /// Windows binds a fixed <paramref name="id"/> to the path of the executable that first used it. Using the same id from another path, or from two running instances, fails with an <see cref="InvalidOperationException"/>
    /// </remarks>
    /// <param name="source">The source of the icon to display</param>
    /// <param name="handler">The handler to use for interaction with this <see cref="NotifyIcon{THandler}"/> instance</param>
    /// <param name="id">The fixed identifier of the icon, must not be <see cref="Guid.Empty"/></param>
    /// <param name="cancellationToken">Stops the icon when cancelled, the same as calling <see cref="NotifyIcon{THandler}.Dispose"/> without waiting</param>
    /// <returns>The running <see cref="NotifyIcon{THandler}"/></returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException">Windows refused to add the icon</exception>
    /// <exception cref="System.ComponentModel.Win32Exception"></exception>
    public static NotifyIcon<THandler> Run<THandler>(IconSource source, THandler handler, Guid id, CancellationToken cancellationToken = default) where THandler : class, INotifyIconHandler
    {
        var icon = Start(source, handler, id, cancellationToken);
        icon.Started.GetAwaiter().GetResult();

        return icon;
    }

    /// <summary>
    /// Creates and runs a <see cref="NotifyIcon{THandler}"/> instance with a random <see cref="NotifyIcon{THandler}.Id"/>, completing when it is shown
    /// </summary>
    /// <remarks>
    /// Windows remembers user settings like "always show this icon" by <see cref="NotifyIcon{THandler}.Id"/>.
    /// Use <see cref="RunAsync{THandler}(IconSource, THandler, Guid, CancellationToken)"/> with a fixed id to keep them across restarts of your application
    /// </remarks>
    /// <param name="source">The source of the icon to display</param>
    /// <param name="handler">The handler to use for interaction with this <see cref="NotifyIcon{THandler}"/> instance</param>
    /// <param name="cancellationToken">Stops the icon when cancelled, the same as calling <see cref="NotifyIcon{THandler}.Dispose"/> without waiting</param>
    /// <returns>The running <see cref="NotifyIcon{THandler}"/></returns>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException">Windows refused to add the icon</exception>
    /// <exception cref="System.ComponentModel.Win32Exception"></exception>
    public static Task<NotifyIcon<THandler>> RunAsync<THandler>(IconSource source, THandler handler, CancellationToken cancellationToken = default)
        where THandler : class, INotifyIconHandler => RunAsync(source, handler, Guid.CreateVersion7(), cancellationToken);

    /// <summary>
    /// Creates and runs a <see cref="NotifyIcon{THandler}"/> instance with the given <paramref name="id"/>, completing when it is shown
    /// </summary>
    /// <remarks>
    /// Windows binds a fixed <paramref name="id"/> to the path of the executable that first used it. Using the same id from another path, or from two running instances, fails with an <see cref="InvalidOperationException"/>
    /// </remarks>
    /// <param name="source">The source of the icon to display</param>
    /// <param name="handler">The handler to use for interaction with this <see cref="NotifyIcon{THandler}"/> instance</param>
    /// <param name="id">The fixed identifier of the icon, must not be <see cref="Guid.Empty"/></param>
    /// <param name="cancellationToken">Stops the icon when cancelled, the same as calling <see cref="NotifyIcon{THandler}.Dispose"/> without waiting</param>
    /// <returns>The running <see cref="NotifyIcon{THandler}"/></returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException">Windows refused to add the icon</exception>
    /// <exception cref="System.ComponentModel.Win32Exception"></exception>
    public static async Task<NotifyIcon<THandler>> RunAsync<THandler>(IconSource source, THandler handler, Guid id, CancellationToken cancellationToken = default) where THandler : class, INotifyIconHandler
    {
        var icon = Start(source, handler, id, cancellationToken);
        await icon.Started.ConfigureAwait(false);

        return icon;
    }

    private static NotifyIcon<THandler> Start<THandler>(IconSource source, THandler handler, Guid id, CancellationToken cancellationToken)
        where THandler : class, INotifyIconHandler
    {
        if (id == Guid.Empty) throw new ArgumentException("The id must not be empty", nameof(id));
        
        cancellationToken.ThrowIfCancellationRequested();

        var hIcon = source.CreateHandle();

        try
        {
            return new NotifyIcon<THandler>(hIcon, source, handler, id, cancellationToken);
        }
        catch
        {
            PInvoke.DestroyIcon(hIcon);
            throw;
        }
    }
}
