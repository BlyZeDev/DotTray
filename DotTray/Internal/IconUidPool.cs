namespace DotTray.Internal;

using System.Collections.Generic;
using System.Threading;

internal static class IconUidPool
{
    private static readonly Lock SyncRoot = new Lock();
    private static readonly HashSet<uint> InUse = [];

    public static uint Acquire()
    {
        lock (SyncRoot)
        {
            var uid = 1u;
            while (!InUse.Add(uid)) uid++;

            return uid;
        }
    }

    public static void Release(uint uid)
    {
        if (uid == 0) return;

        lock (SyncRoot)
        {
            InUse.Remove(uid);
        }
    }
}