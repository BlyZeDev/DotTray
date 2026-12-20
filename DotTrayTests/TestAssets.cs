namespace DotTrayTests;

using DotTray;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static partial class TestAssets
{
    public static readonly int[] FrameSizes = [16, 20, 24, 32, 40, 48, 64];

    private const uint NotifyIconCallbackMessage = 0x8000 + 1;
    private const uint NIM_MODIFY = 0x00000001;
    private const uint NIF_GUID = 0x00000020;

    private static readonly Color[] FrameColors =
    [
        Color.FromArgb(220, 40, 40),
        Color.FromArgb(240, 140, 0),
        Color.FromArgb(230, 200, 0),
        Color.FromArgb(40, 170, 70),
        Color.FromArgb(0, 160, 170),
        Color.FromArgb(40, 100, 220),
        Color.FromArgb(140, 60, 200)
    ];

    public static string FrameColorLegend => "16 red, 20 orange, 24 yellow, 32 green, 40 teal, 48 blue, 64 purple";

    public static byte[] StockIco(StockIconId id, StockIconOptions options = StockIconOptions.SmallIcon)
    {
        using (var icon = SystemIcons.GetStockIcon(id, options))
        using (var stream = new MemoryStream())
        {
            icon.Save(stream);
            return stream.ToArray();
        }
    }

    public static byte[] MultiSizeIco() => MultiSizeIco(FrameSizes);

    public static byte[] MultiSizeIco(IReadOnlyList<int> sizes)
    {
        var frames = sizes.Select(RenderFrame).ToArray();

        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)frames.Length);

            var offset = 6 + 16 * frames.Length;

            for (var i = 0; i < frames.Length; i++)
            {
                var dimension = (byte)(sizes[i] >= 256 ? 0 : sizes[i]);

                writer.Write(dimension);
                writer.Write(dimension);
                writer.Write((byte)0);
                writer.Write((byte)0);
                writer.Write((ushort)1);
                writer.Write((ushort)32);
                writer.Write(frames[i].Length);
                writer.Write(offset);

                offset += frames[i].Length;
            }

            foreach (var frame in frames)
            {
                writer.Write(frame);
            }

            writer.Flush();
            return stream.ToArray();
        }
    }

    public static string WriteTempFile(byte[] data, string extension)
    {
        var path = Path.Combine(Path.GetTempPath(), $"DotTrayTest-{Guid.NewGuid():N}{extension}");
        File.WriteAllBytes(path, data);
        return path;
    }

    public static void SimulateInteraction(NotifyIcon icon, IconInteractionType type, int x = 0, int y = 0)
    {
        var position = (nint)((y & 0xFFFF) << 16 | (x & 0xFFFF));
        PostMessage(icon.NativeWindowHandle, NotifyIconCallbackMessage, position, (nint)type);
    }

    public static unsafe bool IconExists(nint hWnd, Guid id)
    {
        var data = new NotifyIconData
        {
            cbSize = (uint)sizeof(NotifyIconData),
            hWnd = hWnd,
            uFlags = NIF_GUID,
            guidItem = id
        };

        return Shell_NotifyIcon(NIM_MODIFY, ref data);
    }

    private static byte[] RenderFrame(int size)
    {
        var index = Array.IndexOf(FrameSizes, size);
        var color = index >= 0 ? FrameColors[index] : Color.Gray;

        using (var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            using (var graphics = Graphics.FromImage(bitmap))
            using (var fill = new SolidBrush(color))
            using (var pen = new Pen(Color.White, 1f))
            {
                graphics.Clear(Color.Transparent);
                graphics.FillRectangle(fill, 0, 0, size, size);

                for (var x = 2; x < size - 2; x += 2)
                {
                    graphics.DrawLine(pen, x, 2, x, size - 3);
                }
            }

            using (var stream = new MemoryStream())
            {
                bitmap.Save(stream, ImageFormat.Png);
                return stream.ToArray();
            }
        }
    }

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessage(nint hWnd, uint msg, nint wParam, nint lParam);

    [LibraryImport("shell32.dll", EntryPoint = "Shell_NotifyIconW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool Shell_NotifyIcon(uint message, ref NotifyIconData data);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DestroyIcon(nint hIcon);

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct NotifyIconData
    {
        public uint cbSize;
        public nint hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public nint hIcon;
        public fixed char szTip[128];
        public uint dwState;
        public uint dwStateMask;
        public fixed char szInfo[256];
        public uint uTimeoutOrVersion;
        public fixed char szInfoTitle[64];
        public uint dwInfoFlags;
        public Guid guidItem;
        public nint hBalloonIcon;
    }
}