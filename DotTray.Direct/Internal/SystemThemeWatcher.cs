namespace DotTray.Direct.Internal;

using DotTray.Direct.Styling;

internal static class SystemThemeWatcher
{
    private static readonly Lock SyncRoot = new Lock();
    private static readonly List<WeakReference<PopupStyle>> Adapting = [];
    private static SystemAppearance? current;

    public static SystemAppearance Current
    {
        get
        {
            lock (SyncRoot)
            {
                return current ??= SystemAppearance.Read();
            }
        }
    }

    public static void Register(PopupStyle style)
    {
        lock (SyncRoot)
        {
            Prune();

            foreach (var reference in Adapting)
            {
                if (reference.TryGetTarget(out var target) && ReferenceEquals(target, style)) return;
            }

            Adapting.Add(new WeakReference<PopupStyle>(style));
        }
    }

    public static void Unregister(PopupStyle style)
    {
        lock (SyncRoot)
        {
            Adapting.RemoveAll(reference => !reference.TryGetTarget(out var target) || ReferenceEquals(target, style));
        }
    }

    public static void Refresh()
    {
        var next = SystemAppearance.Read();
        List<PopupStyle> targets;

        lock (SyncRoot)
        {
            if (next.Equals(current)) return;
            current = next;

            Prune();

            targets = new List<PopupStyle>(Adapting.Count);
            foreach (var reference in Adapting)
            {
                if (reference.TryGetTarget(out var target)) targets.Add(target);
            }
        }

        foreach (var style in targets)
        {
            style.OnSystemAppearanceChanged(next);
        }
    }

    private static void Prune() => Adapting.RemoveAll(static reference => !reference.TryGetTarget(out _));
}
