namespace DotTray.Direct.Animation;

using DotTray.Direct.Primitives;

/// <summary>
/// Describes the popup window an <see cref="IAnimation"/> is applied to and holds the values it can animate
/// </summary>
/// <remarks>
/// All positions and sizes are in DIPs, relative to the top left corner of the menu (the shadow is outside of it).<br/>
/// The animated values are relative to the final state of the window: an offset of zero and a scale of one is where the window really is.
/// After a show animation every value goes back to its default, so a track only has to describe the way there
/// </remarks>
public sealed class PopupAnimationContext
{
    private AnimationTrack[] Tracks => [Opacity, OffsetX, OffsetY, ScaleX, ScaleY, ClipLeft, ClipTop, ClipRight, ClipBottom];

    internal TimeSpan Duration
    {
        get
        {
            var end = TimeSpan.Zero;

            foreach (var track in Tracks)
            {
                if (track.End > end) end = track.End;
            }

            return end;
        }
    }

    internal bool HasAnimations
    {
        get
        {
            foreach (var track in Tracks)
            {
                if (track.Keyframe.HasValue) return true;
            }

            return false;
        }
    }

    internal bool HasClip => ClipLeft.Keyframe.HasValue || ClipTop.Keyframe.HasValue || ClipRight.Keyframe.HasValue || ClipBottom.Keyframe.HasValue;

    /// <summary>
    /// Whether the window is opening or closing
    /// </summary>
    public PopupAnimationPhase Phase { get; }

    /// <summary>
    /// <see langword="true"/> if the window is a submenu, otherwise <see langword="false"/>
    /// </summary>
    public bool IsSubmenu { get; }

    /// <summary>
    /// The size of the menu
    /// </summary>
    public Dim Size { get; }

    /// <summary>
    /// The direction the menu extends to from what it is anchored to
    /// </summary>
    /// <remarks>
    /// <see cref="Direction.Up"/> or <see cref="Direction.Down"/> for the root menu, <see cref="Direction.Left"/> or <see cref="Direction.Right"/> for a submenu
    /// </remarks>
    public Direction Direction { get; }

    /// <summary>
    /// The point of the menu closest to what it is anchored to, the mouse position for the root menu and the item for a submenu
    /// </summary>
    public PosF AnchorPoint { get; }

    /// <summary>
    /// The opacity of the window, <c>1</c> by default
    /// </summary>
    public AnimationTrack Opacity { get; } = new AnimationTrack();

    /// <summary>
    /// The horizontal offset of the window, <c>0</c> by default
    /// </summary>
    public AnimationTrack OffsetX { get; } = new AnimationTrack();

    /// <summary>
    /// The vertical offset of the window, <c>0</c> by default
    /// </summary>
    public AnimationTrack OffsetY { get; } = new AnimationTrack();

    /// <summary>
    /// The horizontal scale of the window around <see cref="ScaleOrigin"/>, <c>1</c> by default
    /// </summary>
    public AnimationTrack ScaleX { get; } = new AnimationTrack();

    /// <summary>
    /// The vertical scale of the window around <see cref="ScaleOrigin"/>, <c>1</c> by default
    /// </summary>
    public AnimationTrack ScaleY { get; } = new AnimationTrack();

    /// <summary>
    /// The left edge of the visible area. Without an animation that side is not clipped
    /// </summary>
    /// <remarks>
    /// The clip stays in place while the offset moves the window, so a clip together with an offset reveals the window like a native sliding menu
    /// </remarks>
    public AnimationTrack ClipLeft { get; } = new AnimationTrack();

    /// <summary>
    /// The top edge of the visible area. Without an animation that side is not clipped
    /// </summary>
    /// <remarks>
    /// The clip stays in place while the offset moves the window, so a clip together with an offset reveals the window like a native sliding menu
    /// </remarks>
    public AnimationTrack ClipTop { get; } = new AnimationTrack();

    /// <summary>
    /// The right edge of the visible area. Without an animation that side is not clipped
    /// </summary>
    /// <remarks>
    /// The clip stays in place while the offset moves the window, so a clip together with an offset reveals the window like a native sliding menu
    /// </remarks>
    public AnimationTrack ClipRight { get; } = new AnimationTrack();

    /// <summary>
    /// The bottom edge of the visible area. Without an animation that side is not clipped
    /// </summary>
    /// <remarks>
    /// The clip stays in place while the offset moves the window, so a clip together with an offset reveals the window like a native sliding menu
    /// </remarks>
    public AnimationTrack ClipBottom { get; } = new AnimationTrack();

    /// <summary>
    /// The point <see cref="ScaleX"/> and <see cref="ScaleY"/> scale around, <see cref="AnchorPoint"/> by default
    /// </summary>
    public PosF ScaleOrigin { get; set; }

    internal PopupAnimationContext(PopupAnimationPhase phase, bool isSubmenu, Dim size, Direction direction, PosF anchorPoint)
    {
        Phase = phase;
        IsSubmenu = isSubmenu;
        Size = size;
        Direction = direction;
        AnchorPoint = anchorPoint;
        ScaleOrigin = anchorPoint;
    }
}