namespace DotTray.Direct.Internal;

using DotTray.Direct.Coloring;
using DotTray.Direct.Internal.COM;
using DotTray.Direct.Internal.Rendering;
using System.Collections.Frozen;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using ContainerInfo = (Guid Container, bool HasAlpha);

internal static unsafe class Wic
{
    private const uint ClsctxInprocServer = 0x1;
    private const uint CoinitMultithreaded = 0x0;
    private const int RpcEChangedMode = unchecked((int)0x80010106);
    private const uint GenericRead = 0x80000000;
    private const uint StreamSeekCurrent = 1;
    private const uint EncoderNoCache = 2;
    private const uint MetadataCacheOnDemand = 0;
    private const uint DitherTypeNone = 0;
    private const uint PaletteTypeCustom = 0;

    private static readonly Guid ClsidImagingFactory = new Guid("cacaf262-9370-4615-a13b-9f5539da4c0a");
    private static readonly Guid IidImagingFactory = new Guid("ec5ec8a9-c395-4314-9c77-54d7a935ff70");
    private static readonly Guid PixelFormat32bppPBGRA = new Guid("6fddc324-4e03-4bfe-b185-3d77768dc910");
    private static readonly Guid PixelFormat32bppBGRA = new Guid("6fddc324-4e03-4bfe-b185-3d77768dc90f");
    private static readonly Guid PixelFormat24bppBGR = new Guid("6fddc324-4e03-4bfe-b185-3d77768dc90c");

    private static readonly Guid ContainerFormatPng = new Guid("1b7cfaf4-713f-473c-bbcd-6137425faeaf");
    private static readonly Guid ContainerFormatJpeg = new Guid("19e4a5aa-5662-4fc5-a0c0-1758028e1057");
    private static readonly Guid ContainerFormatBmp = new Guid("0af1d87e-fcfe-4188-bdeb-a7906471cbe3");

    private static readonly FrozenDictionary<string, ContainerInfo> Formats = new Dictionary<string, ContainerInfo>
    {
        [".png"] = (ContainerFormatPng, true),
        [".jpg"] = (ContainerFormatJpeg, false),
        [".jpeg"] = (ContainerFormatJpeg, false),
        [".bmp"] = (ContainerFormatBmp, false)
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    public static byte[] Load(string path, out int width, out int height) => Decode((factory, _) =>
    {
        factory.CreateDecoderFromFilename(path, nint.Zero, GenericRead, MetadataCacheOnDemand, out var decoder);
        return decoder;
    }, out width, out height);

    public static byte[] Load(ReadOnlySpan<byte> data, out int width, out int height)
    {
        if (data.IsEmpty) throw new InvalidDataException("The image data is empty");

        fixed (byte* buffer = data)
        {
            var pointer = (nint)buffer;
            var length = (uint)data.Length;

            return Decode((factory, owned) =>
            {
                factory.CreateStream(out var stream);
                owned.Add(stream);

                stream.InitializeFromMemory(pointer, length);
                factory.CreateDecoderFromStream(stream, nint.Zero, MetadataCacheOnDemand, out var decoder);

                return decoder;
            }, out width, out height);
        }
    }

    public static byte[] LoadIcon(nint hIcon, out int width, out int height)
    {
        var uninitialize = InitializeCom();
        IWICImagingFactory? factory = null;
        IWICBitmapSource? bitmap = null;

        try
        {
            factory = CreateFactory();
            factory.CreateBitmapFromHICON(hIcon, out bitmap);

            return CopyPremultiplied(factory, bitmap, out width, out height);
        }
        finally
        {
            Com.Release(bitmap);
            Com.Release(factory);
            if (uninitialize) PInvoke.CoUninitialize();
        }
    }

    private static byte[] Decode(Func<IWICImagingFactory, List<object>, IWICBitmapDecoder> createDecoder, out int width, out int height)
    {
        var uninitialize = InitializeCom();
        var owned = new List<object>();
        IWICImagingFactory? factory = null;
        IWICBitmapDecoder? decoder = null;
        IWICBitmapFrameDecode? frame = null;

        try
        {
            factory = CreateFactory();
            decoder = createDecoder(factory, owned);
            decoder.GetFrame(0, out frame);

            return CopyPremultiplied(factory, frame, out width, out height);
        }
        catch (Exception ex) when (ex is COMException or ArgumentException)
        {
            throw new InvalidDataException("Windows could not decode the image", ex);
        }
        finally
        {
            Com.Release(frame);
            Com.Release(decoder);

            foreach (var item in owned)
            {
                Com.Release(item);
            }

            Com.Release(factory);
            if (uninitialize) PInvoke.CoUninitialize();
        }
    }

    private static byte[] CopyPremultiplied(IWICImagingFactory factory, IWICBitmapSource frame, out int width, out int height)
    {
        IWICFormatConverter? converter = null;

        try
        {
            IWICBitmapSource source = frame;

            frame.GetPixelFormat(out var format);
            if (format != PixelFormat32bppPBGRA)
            {
                factory.CreateFormatConverter(out converter);
                converter.Initialize(frame, PixelFormat32bppPBGRA, DitherTypeNone, nint.Zero, 0.0, PaletteTypeCustom);
                source = converter;
            }

            source.GetSize(out var w, out var h);
            if (w == 0 || h == 0) throw new InvalidDataException("The image is empty");

            var size = (long)w * h * 4;
            if (size > int.MaxValue) throw new InvalidDataException("The image is too large");

            var pixels = GC.AllocateUninitializedArray<byte>((int)size);

            fixed (byte* buffer = pixels)
            {
                source.CopyPixels(nint.Zero, w * 4, (uint)size, buffer);
            }

            width = (int)w;
            height = (int)h;
            return pixels;
        }
        finally
        {
            Com.Release(converter);
        }
    }

    public static void Save(string path, byte[] pixels, int width, int height, Rgba? background)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var fullPath = Path.GetFullPath(path);
        var extension = Path.GetExtension(fullPath);

        if (!Formats.TryGetValue(extension, out var info))
            throw new ArgumentException($"The file extension '{extension}' is not supported, use .png, .jpg, .jpeg or .bmp", nameof(path));

        var data = info.HasAlpha ? ToStraightBgra(pixels) : ToOpaqueBgr(pixels, background ?? Rgba.White);
        var format = info.HasAlpha ? PixelFormat32bppBGRA : PixelFormat24bppBGR;
        var stride = width * (info.HasAlpha ? 4 : 3);

        var output = new byte[data.Length + data.Length / 16 + 65536];
        var length = 0;

        var uninitialize = InitializeCom();

        IWICImagingFactory? factory = null;
        IWICStream? stream = null;
        IWICBitmapEncoder? encoder = null;
        IWICBitmapFrameEncode? frame = null;

        try
        {
            factory = CreateFactory();

            factory.CreateStream(out stream);

            fixed (byte* target = output)
            {
                stream.InitializeFromMemory((nint)target, (uint)output.Length);

                factory.CreateEncoder(in info.Container, nint.Zero, out encoder);
                encoder.Initialize(stream, EncoderNoCache);
                encoder.CreateNewFrame(out frame, nint.Zero);

                frame.Initialize(nint.Zero);
                frame.SetSize((uint)width, (uint)height);

                var negotiated = format;
                frame.SetPixelFormat(ref negotiated);
                if (negotiated != format) throw new InvalidDataException("The encoder does not support the required pixel format");

                fixed (byte* buffer = data)
                {
                    frame.WritePixels((uint)height, (uint)stride, (uint)data.Length, buffer);
                }

                frame.Commit();
                encoder.Commit();

                stream.Seek(0, StreamSeekCurrent, out var written);
                length = (int)written;
            }
        }
        finally
        {
            Com.Release(frame);
            Com.Release(encoder);
            Com.Release(stream);
            Com.Release(factory);

            if (uninitialize) PInvoke.CoUninitialize();
        }

        File.WriteAllBytes(fullPath, output.AsSpan(0, length));
    }

    private static bool InitializeCom()
    {
        var init = PInvoke.CoInitializeEx(nint.Zero, CoinitMultithreaded);
        if (init < 0 && init != RpcEChangedMode) HR.ThrowIfError(init);

        return init >= 0;
    }

    private static IWICImagingFactory CreateFactory()
    {
        HR.ThrowIfError(PInvoke.CoCreateInstance(ClsidImagingFactory, nint.Zero, ClsctxInprocServer, IidImagingFactory, out var pointer));

        try
        {
            return ComInterfaceMarshaller<IWICImagingFactory>.ConvertToManaged((void*)pointer)!;
        }
        finally
        {
            ComInterfaceMarshaller<IWICImagingFactory>.Free((void*)pointer);
        }
    }

    private static byte[] ToStraightBgra(byte[] premultiplied)
    {
        var result = new byte[premultiplied.Length];

        for (var i = 0; i < premultiplied.Length; i += 4)
        {
            var a = premultiplied[i + 3];
            if (a == 0) continue;

            result[i + 3] = a;

            if (a == 255)
            {
                result[i] = premultiplied[i];
                result[i + 1] = premultiplied[i + 1];
                result[i + 2] = premultiplied[i + 2];
                continue;
            }

            result[i] = (byte)Math.Min(255, (premultiplied[i] * 255 + a / 2) / a);
            result[i + 1] = (byte)Math.Min(255, (premultiplied[i + 1] * 255 + a / 2) / a);
            result[i + 2] = (byte)Math.Min(255, (premultiplied[i + 2] * 255 + a / 2) / a);
        }

        return result;
    }

    private static byte[] ToOpaqueBgr(byte[] premultiplied, Rgba background)
    {
        var count = premultiplied.Length / 4;
        var result = new byte[count * 3];

        for (var i = 0; i < count; i++)
        {
            var inverse = 255 - premultiplied[i * 4 + 3];

            result[i * 3] = (byte)Math.Min(255, premultiplied[i * 4] + (background.B * inverse + 127) / 255);
            result[i * 3 + 1] = (byte)Math.Min(255, premultiplied[i * 4 + 1] + (background.G * inverse + 127) / 255);
            result[i * 3 + 2] = (byte)Math.Min(255, premultiplied[i * 4 + 2] + (background.R * inverse + 127) / 255);
        }

        return result;
    }
}