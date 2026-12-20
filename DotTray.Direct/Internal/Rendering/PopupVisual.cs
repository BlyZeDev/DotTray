namespace DotTray.Direct.Internal.Rendering;

using DotTray.Direct.Animation;
using DotTray.Direct.Internal.COM;
using System.Runtime.InteropServices.Marshalling;

internal sealed class PopupVisual : IDisposable
{
    private const float Unbounded = 1_000_000f;

    private readonly IDCompositionDevice _device;
    private readonly IDCompositionTarget _target;
    private readonly IDCompositionVisual _outer;
    private readonly IDCompositionVisual _inner;
    private readonly IDCompositionScaleTransform _scale;
    private readonly IDCompositionTranslateTransform _translate;

    private IDCompositionEffectGroup? effect;
    private IDCompositionRectangleClip? clip;
    private bool effectAttached;
    private bool clipAttached;
    private bool disposed;

    public PopupVisual(IDCompositionDevice device, nint hWnd, IDXGISwapChain1 swapChain)
    {
        _device = device;

        try
        {
            _device.CreateTargetForHwnd(hWnd, 1, out _target);
            _device.CreateVisual(out _outer);
            _device.CreateVisual(out _inner);
            _device.CreateScaleTransform(out _scale);
            _device.CreateTranslateTransform(out _translate);

            _inner.SetContent(swapChain);
            SetTransform(_inner, _translate);
            SetTransform(_outer, _scale);

            _outer.AddVisual(_inner, 0, null);
            _target.SetRoot(_outer);

            _device.Commit();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Apply(PopupAnimationContext context, float scale, float contentX, float contentY)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (context.Opacity.Keyframe.HasValue)
        {
            effect ??= CreateEffect();
            if (!effectAttached)
            {
                SetEffect(_outer, effect);
                effectAttached = true;
            }

            Play(context.Opacity.Keyframe.Value, 1f, 0f, effect.SetOpacity, effect.SetOpacityAnimation);
        }

        if (context.OffsetX.Keyframe.HasValue) Play(context.OffsetX.Keyframe.Value, scale, 0f, _translate.SetOffsetX, _translate.SetOffsetXAnimation);
        if (context.OffsetY.Keyframe.HasValue) Play(context.OffsetY.Keyframe.Value, scale, 0f, _translate.SetOffsetY, _translate.SetOffsetYAnimation);

        if (context.ScaleX.Keyframe.HasValue || context.ScaleY.Keyframe.HasValue)
        {
            _scale.SetCenterX(contentX + context.ScaleOrigin.X * scale);
            _scale.SetCenterY(contentY + context.ScaleOrigin.Y * scale);

            if (context.ScaleX.Keyframe.HasValue) Play(context.ScaleX.Keyframe.Value, 1f, 0f, _scale.SetScaleX, _scale.SetScaleXAnimation);
            if (context.ScaleY.Keyframe.HasValue) Play(context.ScaleY.Keyframe.Value, 1f, 0f, _scale.SetScaleY, _scale.SetScaleYAnimation);
        }

        if (context.HasClip)
        {
            clip ??= CreateClip();

            PlayEdge(context.ClipLeft, scale, contentX, -Unbounded, clip.SetLeft, clip.SetLeftAnimation);
            PlayEdge(context.ClipTop, scale, contentY, -Unbounded, clip.SetTop, clip.SetTopAnimation);
            PlayEdge(context.ClipRight, scale, contentX, Unbounded, clip.SetRight, clip.SetRightAnimation);
            PlayEdge(context.ClipBottom, scale, contentY, Unbounded, clip.SetBottom, clip.SetBottomAnimation);

            if (!clipAttached)
            {
                _outer.SetClip(clip);
                clipAttached = true;
            }
        }

        _device.Commit();
    }

    public void Reset()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        _translate.SetOffsetX(0f);
        _translate.SetOffsetY(0f);
        _scale.SetScaleX(1f);
        _scale.SetScaleY(1f);

        if (effect is not null)
        {
            effect.SetOpacity(1f);

            if (effectAttached)
            {
                _outer.SetEffect(nint.Zero);
                effectAttached = false;
            }
        }

        if (clipAttached)
        {
            _outer.SetClip(null);
            clipAttached = false;
        }

        _device.Commit();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;

        Com.Release(clip);
        Com.Release(effect);
        Com.Release(_translate);
        Com.Release(_scale);
        Com.Release(_inner);
        Com.Release(_outer);
        Com.Release(_target);
    }

    private IDCompositionEffectGroup CreateEffect()
    {
        _device.CreateEffectGroup(out var created);
        return created;
    }

    private IDCompositionRectangleClip CreateClip()
    {
        _device.CreateRectangleClip(out var created);
        return created;
    }

    private void PlayEdge(AnimationTrack track, float scale, float origin, float unbounded, Action<float> set, Action<IDCompositionAnimation> animate)
    {
        if (track.Keyframe.HasValue) Play(track.Keyframe.Value, scale, origin, set, animate);
        else set(unbounded);
    }

    private void Play(Keyframe keyframe, float factor, float bias, Action<float> set, Action<IDCompositionAnimation> animate)
    {
        if (keyframe.Duration <= TimeSpan.Zero && keyframe.Delay <= TimeSpan.Zero)
        {
            set(bias + factor * keyframe.To);
            return;
        }

        _device.CreateAnimation(out var animation);

        try
        {
            foreach (var segment in AnimationCurve.Build(keyframe, factor, bias))
            {
                animation.AddCubic(segment.Begin, segment.Constant, segment.Linear, segment.Quadratic, segment.Cubic);
            }

            animation.End((keyframe.Delay + keyframe.Duration).TotalSeconds, bias + factor * keyframe.To);
            animate(animation);
        }
        finally
        {
            Com.Release(animation);
        }
    }

    private static unsafe void SetTransform<T>(IDCompositionVisual visual, T transform) where T : class
    {
        var pointer = ComInterfaceMarshaller<T>.ConvertToUnmanaged(transform);

        try
        {
            visual.SetTransform((nint)pointer);
        }
        finally
        {
            ComInterfaceMarshaller<T>.Free(pointer);
        }
    }

    private static unsafe void SetEffect(IDCompositionVisual visual, IDCompositionEffectGroup group)
    {
        var pointer = ComInterfaceMarshaller<IDCompositionEffectGroup>.ConvertToUnmanaged(group);

        try
        {
            visual.SetEffect((nint)pointer);
        }
        finally
        {
            ComInterfaceMarshaller<IDCompositionEffectGroup>.Free(pointer);
        }
    }
}