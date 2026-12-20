namespace DotTray.Direct.Internal.COM;

using DotTray.Direct.Internal.Models;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("2cd90691-12e2-11dc-9fed-001143a055f9")]
internal partial interface ID2D1Resource
{
    [PreserveSig]
    void GetFactory(out nint factory);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("2cd906a8-12e2-11dc-9fed-001143a055f9")]
internal partial interface ID2D1Brush : ID2D1Resource
{
    [PreserveSig]
    void SetOpacity(float opacity);
    [PreserveSig]
    void SetTransform(in Matrix3x2 transform);
    void GetOpacity_Unbound();
    void GetTransform_Unbound();
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("2cd906a9-12e2-11dc-9fed-001143a055f9")]
internal partial interface ID2D1SolidColorBrush : ID2D1Brush
{
    void SetColor_Unbound();
    void GetColor_Unbound();
}

[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16, Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("2cd90694-12e2-11dc-9fed-001143a055f9")]
internal unsafe partial interface ID2D1RenderTarget : ID2D1Resource
{
    void CreateBitmap(SizeU size, nint sourceData, uint pitch, in BitmapProperties properties, out nint bitmap);
    void CreateBitmapFromWicBitmap_Unbound();
    void CreateSharedBitmap_Unbound();
    void CreateBitmapBrush_Unbound();
    void CreateSolidColorBrush(in ColorF color, nint brushProperties, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<ID2D1SolidColorBrush>))] out ID2D1SolidColorBrush brush);
    [PreserveSig]
    int CreateGradientStopCollection(GradientStopF* stops, uint stopsCount, uint gamma, uint extendMode, out nint collection);
    [PreserveSig]
    int CreateLinearGradientBrush(in LinearGradientBrushProperties properties, nint brushProperties, nint stopCollection, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<ID2D1Brush>))] out ID2D1Brush brush);
    [PreserveSig]
    int CreateRadialGradientBrush(in RadialGradientBrushProperties properties, nint brushProperties, nint stopCollection, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<ID2D1Brush>))] out ID2D1Brush brush);
    void CreateCompatibleRenderTarget_Unbound();
    void CreateLayer_Unbound();
    void CreateMesh_Unbound();

    [PreserveSig]
    void DrawLine(PointF p0, PointF p1, ID2D1Brush brush, float strokeWidth, nint strokeStyle);
    [PreserveSig]
    void DrawRectangle(in RECTF rect, ID2D1Brush brush, float strokeWidth, nint strokeStyle);
    [PreserveSig]
    void FillRectangle(in RECTF rect, ID2D1Brush brush);
    [PreserveSig]
    void DrawRoundedRectangle(in RoundedRectF rect, ID2D1Brush brush, float strokeWidth, nint strokeStyle);
    [PreserveSig]
    void FillRoundedRectangle(in RoundedRectF rect, ID2D1Brush brush);
    [PreserveSig]
    void DrawEllipse(in EllipseF ellipse, ID2D1Brush brush, float strokeWidth, nint strokeStyle);
    [PreserveSig]
    void FillEllipse(in EllipseF ellipse, ID2D1Brush brush);

    [PreserveSig]
    void DrawGeometry(ID2D1Geometry geometry, ID2D1Brush brush, float strokeWidth, ID2D1StrokeStyle? strokeStyle);
    void FillGeometry_Unbound();
    void FillMesh_Unbound();
    void FillOpacityMask_Unbound();
    [PreserveSig]
    void DrawBitmap(nint bitmap, in RECTF destination, float opacity, uint interpolationMode, nint sourceRect);

    [PreserveSig]
    void DrawText(string text, uint length, IDWriteTextFormat format, in RECTF layoutRect, ID2D1Brush brush, uint options, uint measuringMode);
    [PreserveSig]
    void DrawTextLayout(PointF origin, IDWriteTextLayout layout, ID2D1Brush brush, uint options);

    void DrawGlyphRun_Unbound();
    [PreserveSig]
    void SetTransform(in Matrix3x2 transform);
    [PreserveSig]
    void GetTransform(out Matrix3x2 transform);
    [PreserveSig]
    void SetAntialiasMode(uint mode);
    void GetAntialiasMode_Unbound();
    [PreserveSig]
    void SetTextAntialiasMode(uint mode);
    void GetTextAntialiasMode_Unbound();
    void SetTextRenderingParams_Unbound();
    void GetTextRenderingParams_Unbound();
    void SetTags_Unbound();
    void GetTags_Unbound();
    void PushLayer_Unbound();
    [PreserveSig]
    void PopLayer();
    void Flush_Unbound();
    void SaveDrawingState_Unbound();
    void RestoreDrawingState_Unbound();
    [PreserveSig]
    void PushAxisAlignedClip(in RECTF clipRect, uint antialiasMode);
    [PreserveSig]
    void PopAxisAlignedClip();
    [PreserveSig]
    void Clear(in ColorF clearColor);
    [PreserveSig]
    void BeginDraw();
    [PreserveSig]
    int EndDraw(nint tag1, nint tag2);
    void GetPixelFormat_Unbound();
    [PreserveSig]
    void SetDpi(float dpiX, float dpiY);
    void GetDpi_Unbound();
    void GetSize_Unbound();
    void GetPixelSize_Unbound();
    void GetMaximumBitmapSize_Unbound();
    void IsSupported_Unbound();
}

[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16, Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("e8f7fe7a-191c-466d-ad95-975678bda998")]
internal unsafe partial interface ID2D1DeviceContext : ID2D1RenderTarget
{
    void CreateBitmapDc_Unbound();
    void CreateBitmapFromWicBitmapDc_Unbound();
    void CreateColorContext_Unbound();
    void CreateColorContextFromFilename_Unbound();
    void CreateColorContextFromWicColorContext_Unbound();

    void CreateBitmapFromDxgiSurface(nint surface, in BitmapProperties1 properties, out nint bitmap);

    void CreateEffect_Unbound();
    void CreateGradientStopCollectionDc_Unbound();
    void CreateImageBrush_Unbound();
    void CreateBitmapBrushDc_Unbound();
    void CreateCommandList_Unbound();
    void IsDxgiFormatSupported_Unbound();
    void IsBufferPrecisionSupported_Unbound();
    void GetImageLocalBounds_Unbound();
    void GetImageWorldBounds_Unbound();
    void GetGlyphRunWorldBounds_Unbound();
    void GetDevice_Unbound();

    [PreserveSig]
    void SetTarget(nint image);

    void GetTarget_Unbound();
    void SetRenderingControls_Unbound();
    void GetRenderingControls_Unbound();
    void SetPrimitiveBlend_Unbound();
    void GetPrimitiveBlend_Unbound();
    void SetUnitMode_Unbound();
    void GetUnitMode_Unbound();
    void DrawGlyphRunDc_Unbound();
    [PreserveSig]
    void DrawImage(nint image, nint targetOffset, in RECTF imageRectangle, uint interpolationMode, uint compositeMode);
    void DrawGdiMetafile_Unbound();

    [PreserveSig]
    void DrawBitmapDc(nint bitmap, in RECTF destination, float opacity, uint interpolationMode, nint sourceRect, nint perspectiveTransform);
    [PreserveSig]
    void PushLayerDc(in LayerParameters1 layerParameters, nint layer);
    void InvalidateEffectInputRectangle_Unbound();
    void GetEffectInvalidRectangleCount_Unbound();
    void GetEffectInvalidRectangles_Unbound();
    void GetEffectRequiredInputRectangles_Unbound();
    void FillOpacityMaskDc_Unbound();
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("47dd575d-ac05-4cdd-8049-9b02cd16f44c")]
internal partial interface ID2D1Device : ID2D1Resource
{
    void CreateDeviceContext(uint options, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<ID2D1DeviceContext>))] out ID2D1DeviceContext deviceContext);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("06152247-6f50-465a-9245-118bfd3b6007")]
internal partial interface ID2D1Factory
{
    void ReloadSystemMetrics_Unbound();
    void GetDesktopDpi_Unbound();
    void CreateRectangleGeometry_Unbound();
    void CreateRoundedRectangleGeometry(in RoundedRectF roundedRectangle, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<ID2D1RoundedRectangleGeometry>))] out ID2D1RoundedRectangleGeometry geometry);
    void CreateEllipseGeometry_Unbound();
    void CreateGeometryGroup_Unbound();
    void CreateTransformedGeometry_Unbound();

    void CreatePathGeometry([MarshalUsing(typeof(UniqueComInterfaceMarshaller<ID2D1PathGeometry>))] out ID2D1PathGeometry geometry);
    void CreateStrokeStyle(in StrokeStyleProperties properties, nint dashes, uint dashesCount, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<ID2D1StrokeStyle>))] out ID2D1StrokeStyle strokeStyle);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("2cd9069d-12e2-11dc-9fed-001143a055f9")]
internal partial interface ID2D1StrokeStyle : ID2D1Resource;

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("2cd906a1-12e2-11dc-9fed-001143a055f9")]
internal partial interface ID2D1Geometry : ID2D1Resource
{
    void GetBounds_Unbound();
    void GetWidenedBounds_Unbound();
    void StrokeContainsPoint_Unbound();
    void FillContainsPoint_Unbound();
    void CompareWithGeometry_Unbound();
    void Simplify_Unbound();
    void Tessellate_Unbound();
    void CombineWithGeometry_Unbound();
    void Outline_Unbound();
    void ComputeArea_Unbound();
    void ComputeLength_Unbound();
    void ComputePointAtLength_Unbound();
    void Widen_Unbound();
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("2cd906a5-12e2-11dc-9fed-001143a055f9")]
internal partial interface ID2D1PathGeometry : ID2D1Geometry
{
    void Open([MarshalUsing(typeof(UniqueComInterfaceMarshaller<ID2D1GeometrySink>))] out ID2D1GeometrySink sink);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("2cd9069f-12e2-11dc-9fed-001143a055f9")]
internal partial interface ID2D1GeometrySink
{
    void SetFillMode_Unbound();
    void SetSegmentFlags_Unbound();
    [PreserveSig]
    void BeginFigure(PointF startPoint, uint figureBegin);
    void AddLines_Unbound();
    void AddBeziers_Unbound();
    [PreserveSig]
    void EndFigure(uint figureEnd);
    [PreserveSig]
    int Close();

    [PreserveSig]
    void AddLine(PointF point);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("2cd906a3-12e2-11dc-9fed-001143a055f9")]
internal partial interface ID2D1RoundedRectangleGeometry : ID2D1Geometry
{
    void GetRoundedRect_Unbound();
}