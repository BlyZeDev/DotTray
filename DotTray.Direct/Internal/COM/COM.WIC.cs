namespace DotTray.Direct.Internal.COM;

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16, Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("ec5ec8a9-c395-4314-9c77-54d7a935ff70")]
internal partial interface IWICImagingFactory
{
    void CreateDecoderFromFilename(string fileName, nint vendor, uint desiredAccess, uint metadataOptions, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IWICBitmapDecoder>))] out IWICBitmapDecoder decoder);
    void CreateDecoderFromStream(IWICStream stream, nint vendor, uint metadataOptions, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IWICBitmapDecoder>))] out IWICBitmapDecoder decoder);
    void CreateDecoderFromFileHandle_Unbound();
    void CreateComponentInfo_Unbound();
    void CreateDecoder_Unbound();
    void CreateEncoder(in Guid containerFormat, nint vendor, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IWICBitmapEncoder>))] out IWICBitmapEncoder encoder);
    void CreatePalette_Unbound();
    void CreateFormatConverter([MarshalUsing(typeof(UniqueComInterfaceMarshaller<IWICFormatConverter>))] out IWICFormatConverter converter);
    void CreateBitmapScaler_Unbound();
    void CreateBitmapClipper_Unbound();
    void CreateBitmapFlipRotator_Unbound();
    void CreateStream([MarshalUsing(typeof(UniqueComInterfaceMarshaller<IWICStream>))] out IWICStream stream);
    void CreateColorContext_Unbound();
    void CreateColorTransformer_Unbound();
    void CreateBitmap_Unbound();
    void CreateBitmapFromSource_Unbound();
    void CreateBitmapFromSourceRect_Unbound();
    void CreateBitmapFromMemory_Unbound();
    void CreateBitmapFromHBITMAP_Unbound();
    void CreateBitmapFromHICON(nint hIcon, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IWICBitmapSource>))] out IWICBitmapSource bitmap);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("9edde9e7-8dee-47ea-99df-e6faf2ed44bf")]
internal partial interface IWICBitmapDecoder
{
    void QueryCapability_Unbound();
    void Initialize_Unbound();
    void GetContainerFormat(out Guid containerFormat);
    void GetDecoderInfo_Unbound();
    void CopyPalette_Unbound();
    void GetMetadataQueryReader_Unbound();
    void GetPreview_Unbound();
    void GetColorContexts_Unbound();
    void GetThumbnail_Unbound();
    void GetFrameCount(out uint count);
    void GetFrame(uint index, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IWICBitmapFrameDecode>))] out IWICBitmapFrameDecode frame);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("00000120-a8f2-4877-ba0a-fd2b6645fb94")]
internal unsafe partial interface IWICBitmapSource
{
    void GetSize(out uint width, out uint height);
    void GetPixelFormat(out Guid pixelFormat);
    void GetResolution_Unbound();
    void CopyPalette_Unbound();
    void CopyPixels(nint rect, uint stride, uint bufferSize, byte* buffer);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("3b16811b-6a43-4ec9-a813-3d930c13b940")]
internal unsafe partial interface IWICBitmapFrameDecode : IWICBitmapSource;

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("00000301-a8f2-4877-ba0a-fd2b6645fb94")]
internal unsafe partial interface IWICFormatConverter : IWICBitmapSource
{
    void Initialize(IWICBitmapSource source, in Guid destinationFormat, uint dither, nint palette, double alphaThresholdPercent, uint paletteTranslate);
}

[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16, Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("135ff860-22b7-4ddf-b0f6-218f4f299a43")]
internal partial interface IWICStream
{
    void Read_Unbound();
    void Write_Unbound();

    void Seek(long move, uint origin, out ulong position);
    void SetSize_Unbound();
    void CopyTo_Unbound();
    void Commit_Unbound();
    void Revert_Unbound();
    void LockRegion_Unbound();
    void UnlockRegion_Unbound();
    void Stat_Unbound();
    void Clone_Unbound();

    void InitializeFromIStream_Unbound();
    void InitializeFromFilename_Unbound();
    void InitializeFromMemory(nint buffer, uint size);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("00000103-a8f2-4877-ba0a-fd2b6645fb94")]
internal partial interface IWICBitmapEncoder
{
    void Initialize(IWICStream stream, uint cacheOption);
    void GetContainerFormat_Unbound();
    void GetEncoderInfo_Unbound();
    void SetColorContexts_Unbound();
    void SetPalette_Unbound();
    void SetThumbnail_Unbound();
    void SetPreview_Unbound();
    void CreateNewFrame([MarshalUsing(typeof(UniqueComInterfaceMarshaller<IWICBitmapFrameEncode>))] out IWICBitmapFrameEncode frame, nint encoderOptions);
    void Commit();
    void GetMetadataQueryWriter_Unbound();
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("00000105-a8f2-4877-ba0a-fd2b6645fb94")]
internal unsafe partial interface IWICBitmapFrameEncode
{
    void Initialize(nint encoderOptions);
    void SetSize(uint width, uint height);
    void SetResolution_Unbound();
    void SetPixelFormat(ref Guid pixelFormat);
    void SetColorContexts_Unbound();
    void SetPalette_Unbound();
    void SetThumbnail_Unbound();
    void WritePixels(uint lineCount, uint stride, uint bufferSize, byte* pixels);
    void WriteSource_Unbound();
    void Commit();
}