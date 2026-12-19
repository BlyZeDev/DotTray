namespace DotTray.Direct.Internal;

using DotTray.Direct.Internal.COM;
using DotTray.Direct.Internal.Rendering;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

internal static unsafe class Wic
{
    private const uint ClsctxInprocServer = 0x1;
    private const uint CoinitMultithreaded = 0x0;
    private const int RpcEChangedMode = unchecked((int)0x80010106);
    private const uint GenericRead = 0x80000000;
    private const uint MetadataCacheOnDemand = 0;
    private const uint DitherTypeNone = 0;
    private const uint PaletteTypeCustom = 0;

    private static readonly Guid ClsidImagingFactory = new Guid("cacaf262-9370-4615-a13b-9f5539da4c0a");
    private static readonly Guid IidImagingFactory = new Guid("ec5ec8a9-c395-4314-9c77-54d7a935ff70");
    private static readonly Guid PixelFormat32bppPBGRA = new Guid("6fddc324-4e03-4bfe-b185-3d77768dc910");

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
}