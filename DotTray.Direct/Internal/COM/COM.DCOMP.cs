namespace DotTray.Direct.Internal.COM;

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("c37ea93a-e7aa-450d-b16f-9746cb0407f3")]
internal partial interface IDCompositionDevice
{
    void Commit();
    void WaitForCommitCompletion_Unbound();
    void GetFrameStatistics_Unbound();
    void CreateTargetForHwnd(nint hwnd, int topmost, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IDCompositionTarget>))] out IDCompositionTarget target);
    void CreateVisual([MarshalUsing(typeof(UniqueComInterfaceMarshaller<IDCompositionVisual>))] out IDCompositionVisual visual);
    void CreateSurface_Unbound();
    void CreateVirtualSurface_Unbound();
    void CreateSurfaceFromHandle_Unbound();
    void CreateSurfaceFromHwnd_Unbound();
    void CreateTranslateTransform([MarshalUsing(typeof(UniqueComInterfaceMarshaller<IDCompositionTranslateTransform>))] out IDCompositionTranslateTransform transform);
    void CreateScaleTransform([MarshalUsing(typeof(UniqueComInterfaceMarshaller<IDCompositionScaleTransform>))] out IDCompositionScaleTransform transform);
    void CreateRotateTransform_Unbound();
    void CreateSkewTransform_Unbound();
    void CreateMatrixTransform_Unbound();
    void CreateTransformGroup_Unbound();
    void CreateTranslateTransform3D_Unbound();
    void CreateScaleTransform3D_Unbound();
    void CreateRotateTransform3D_Unbound();
    void CreateMatrixTransform3D_Unbound();
    void CreateTransform3DGroup_Unbound();
    void CreateEffectGroup([MarshalUsing(typeof(UniqueComInterfaceMarshaller<IDCompositionEffectGroup>))] out IDCompositionEffectGroup effectGroup);
    void CreateRectangleClip([MarshalUsing(typeof(UniqueComInterfaceMarshaller<IDCompositionRectangleClip>))] out IDCompositionRectangleClip clip);
    void CreateAnimation([MarshalUsing(typeof(UniqueComInterfaceMarshaller<IDCompositionAnimation>))] out IDCompositionAnimation animation);
    void CheckDeviceState_Unbound();
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("eacdd04c-117e-4e17-88f4-d1b12b0e3d89")]
internal partial interface IDCompositionTarget
{
    void SetRoot(IDCompositionVisual visual);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("4d93059d-097b-4651-9a60-f0f25116e2f3")]
internal partial interface IDCompositionVisual
{
    void SetOffsetXAnimation_Unbound();
    void SetOffsetX_Unbound();
    void SetOffsetYAnimation_Unbound();
    void SetOffsetY_Unbound();

    void SetTransform(nint transform);
    void SetTransformMatrix_Unbound();
    void SetTransformParent_Unbound();

    void SetEffect(nint effect);
    void SetBitmapInterpolationMode_Unbound();
    void SetBorderMode_Unbound();
    void SetClip(IDCompositionRectangleClip? clip);
    void SetClipRect_Unbound();
    void SetContent(IDXGISwapChain1 content);
    void AddVisual(IDCompositionVisual visual, int insertAbove, IDCompositionVisual? referenceVisual);
    void RemoveVisual_Unbound();
    void RemoveAllVisuals_Unbound();
    void SetCompositeMode_Unbound();
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("9842ad7d-d9cf-4908-aed7-48b51da5e7c2")]
internal partial interface IDCompositionRectangleClip
{
    void SetLeftAnimation(IDCompositionAnimation animation);
    void SetLeft(float left);
    void SetTopAnimation(IDCompositionAnimation animation);
    void SetTop(float top);
    void SetRightAnimation(IDCompositionAnimation animation);
    void SetRight(float right);
    void SetBottomAnimation(IDCompositionAnimation animation);
    void SetBottom(float bottom);
    void SetTopLeftRadiusXAnimation_Unbound();
    void SetTopLeftRadiusX_Unbound();
    void SetTopLeftRadiusYAnimation_Unbound();
    void SetTopLeftRadiusY_Unbound();
    void SetTopRightRadiusXAnimation_Unbound();
    void SetTopRightRadiusX_Unbound();
    void SetTopRightRadiusYAnimation_Unbound();
    void SetTopRightRadiusY_Unbound();
    void SetBottomLeftRadiusXAnimation_Unbound();
    void SetBottomLeftRadiusX_Unbound();
    void SetBottomLeftRadiusYAnimation_Unbound();
    void SetBottomLeftRadiusY_Unbound();
    void SetBottomRightRadiusXAnimation_Unbound();
    void SetBottomRightRadiusX_Unbound();
    void SetBottomRightRadiusYAnimation_Unbound();
    void SetBottomRightRadiusY_Unbound();
}


[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("06791122-c6f0-417d-8323-269e987f5954")]
internal partial interface IDCompositionTranslateTransform
{
    void SetOffsetXAnimation(IDCompositionAnimation animation);
    void SetOffsetX(float offsetX);
    void SetOffsetYAnimation(IDCompositionAnimation animation);
    void SetOffsetY(float offsetY);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("71fde914-40ef-45ef-bd51-68b037c339f9")]
internal partial interface IDCompositionScaleTransform
{
    void SetScaleXAnimation(IDCompositionAnimation animation);
    void SetScaleX(float scaleX);
    void SetScaleYAnimation(IDCompositionAnimation animation);
    void SetScaleY(float scaleY);
    void SetCenterXAnimation_Unbound();
    void SetCenterX(float centerX);
    void SetCenterYAnimation_Unbound();
    void SetCenterY(float centerY);
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("a7929a74-e6b2-4bd6-8b95-4040119ca34d")]
internal partial interface IDCompositionEffectGroup
{
    void SetOpacityAnimation(IDCompositionAnimation animation);
    void SetOpacity(float opacity);
    void SetTransform3D_Unbound();
}

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("cbfd91d9-51b2-45e4-b3de-d19ccfb863c5")]
internal partial interface IDCompositionAnimation
{
    void Reset();
    void SetAbsoluteBeginTime_Unbound();
    void AddCubic(double beginOffset, float constantCoefficient, float linearCoefficient, float quadraticCoefficient, float cubicCoefficient);
    void AddSinusoidal_Unbound();
    void AddRepeat_Unbound();
    void End(double endOffset, float endValue);
}