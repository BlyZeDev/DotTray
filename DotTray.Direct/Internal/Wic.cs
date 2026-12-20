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
    private static readonly Guid ContainerFormatIco = new Guid("a3a860c4-338f-4c17-919a-fba4b5628f21");

    public static ImageFrame[] Load(string path) => Decode((factory, _) =>
    {
        factory.CreateDecoderFromFilename(path, nint.Zero, GenericRead, MetadataCacheOnDemand, out var decoder);
        return decoder;
    });

    public static ImageFrame[] Load(ReadOnlySpan<byte> data)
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
            });
        }
    }

    public static ImageFrame LoadIcon(nint hIcon)
    {
        var uninitialize = InitializeCom();
        IWICImagingFactory? factory = null;
        IWICBitmapSource? bitmap = null;

        try
        {
            factory = CreateFactory();
            factory.CreateBitmapFromHICON(hIcon, out bitmap);

            return CopyPremultiplied(factory, bitmap);
        }
        finally
        {
            Com.Release(bitmap);
            Com.Release(factory);
            if (uninitialize) PInvoke.CoUninitialize();
        }
    }

    private static ImageFrame[] Decode(Func<IWICImagingFactory, List<object>, IWICBitmapDecoder> createDecoder)
    {
        var uninitialize = InitializeCom();
        var owned = new List<object>();
        IWICImagingFactory? factory = null;
        IWICBitmapDecoder? decoder = null;

        try
        {
            factory = CreateFactory();
            decoder = createDecoder(factory, owned);

            decoder.GetContainerFormat(out var container);
            decoder.GetFrameCount(out var count);

            var frames = new ImageFrame[container == ContainerFormatIco ? (int)count : Math.Min((int)count, 1)];
            if (frames.Length == 0) throw new InvalidDataException("The image has no frames");

            for (var i = 0; i < frames.Length; i++)
            {
                IWICBitmapFrameDecode? frame = null;

                try
                {
                    decoder.GetFrame((uint)i, out frame);
                    frames[i] = CopyPremultiplied(factory, frame);
                }
                finally
                {
                    Com.Release(frame);
                }
            }

            return frames;
        }
        catch (Exception ex) when (ex is COMException or ArgumentException)
        {
            throw new InvalidDataException("Windows could not decode the image", ex);
        }
        finally
        {
            Com.Release(decoder);

            foreach (var item in owned)
            {
                Com.Release(item);
            }

            Com.Release(factory);
            if (uninitialize) PInvoke.CoUninitialize();
        }
    }

    private static ImageFrame CopyPremultiplied(IWICImagingFactory factory, IWICBitmapSource frame)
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

            return new ImageFrame(pixels, (int)w, (int)h);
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
            return UniqueComInterfaceMarshaller<IWICImagingFactory>.ConvertToManaged((void*)pointer)!;
        }
        finally
        {
            UniqueComInterfaceMarshaller<IWICImagingFactory>.Free((void*)pointer);
        }
    }
}