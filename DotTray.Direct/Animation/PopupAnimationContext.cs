namespace DotTray.Direct.Animation;

using DotTray.Direct.Primitives;

/// <summary>
/// The popup window an <see cref="IAnimation"/> is applied to, with the values it can animate
/// </summary>
/// <remarks>
/// Positions and sizes are in DIPs, relative to the top left corner of the menu without its shadow.<br/>
/// The values are relative to where the window really is: an offset of 0 and a scale of 1 is the final state. After opening, every value goes back to its default, so a track only has to describe the way there
/// </remarks>
public sealed class PopupAnimationContext
{
    private readonly AnimationTrack[] _tracks;

    internal TimeSpan Duration
    {
        get
        {
            var end = TimeSpan.Zero;

            foreach (var track in _tracks)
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
            foreach (var track in _tracks)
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
    /// Whether the window is a submenu
    /// </summary>
    public bool IsSubmenu { get; }

    /// <summary>
    /// The size of the menu
    /// </summary>
    public Dim Size { get; }

    /// <summary>
    /// The direction the menu extends from its anchor
    /// </summary>
    /// <remarks>
    /// <see cref="Direction.Up"/> or <see cref="Direction.Down"/> for the root menu, <see cref="Direction.Left"/> or <see cref="Direction.Right"/> for a submenu
    /// </remarks>
    public Direction Direction { get; }

    /// <summary>
    /// The point of the menu closest to its anchor, which is the mouse position for the root menu and the item for a submenu
    /// </summary>
    public PosF AnchorPoint { get; }

    /// <summary>
    /// The opacity, 1 by default
    /// </summary>
    public AnimationTrack Opacity { get; } = new AnimationTrack();

    /// <summary>
    /// The horizontal offset, 0 by default
    /// </summary>
    public AnimationTrack OffsetX { get; } = new AnimationTrack();

    /// <summary>
    /// The vertical offset, 0 by default
    /// </summary>
    public AnimationTrack OffsetY { get; } = new AnimationTrack();

    /// <summary>
    /// The horizontal scale around <see cref="ScaleOrigin"/>, 1 by default
    /// </summary>
    public AnimationTrack ScaleX { get; } = new AnimationTrack();

    /// <summary>
    /// The vertical scale around <see cref="ScaleOrigin"/>, 1 by default
    /// </summary>
    public AnimationTrack ScaleY { get; } = new AnimationTrack();

    /// <summary>
    /// The left edge of the visible area, not clipped by default
    /// </summary>
    /// <remarks>
    /// The clip doesn't move with the offset, so both together reveal the window like a native sliding menu
    /// </remarks>
    public AnimationTrack ClipLeft { get; } = new AnimationTrack();

    /// <summary>
    /// The top edge of the visible area, not clipped by default
    /// </summary>
    /// <remarks>
    /// The clip doesn't move with the offset, so both together reveal the window like a native sliding menu
    /// </remarks>
    public AnimationTrack ClipTop { get; } = new AnimationTrack();

    /// <summary>
    /// The right edge of the visible area, not clipped by default
    /// </summary>
    /// <remarks>
    /// The clip doesn't move with the offset, so both together reveal the window like a native sliding menu
    /// </remarks>
    public AnimationTrack ClipRight { get; } = new AnimationTrack();

    /// <summary>
    /// The bottom edge of the visible area, not clipped by default
    /// </summary>
    /// <remarks>
    /// The clip doesn't move with the offset, so both together reveal the window like a native sliding menu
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

        _tracks = [Opacity, OffsetX, OffsetY, ScaleX, ScaleY, ClipLeft, ClipTop, ClipRight, ClipBottom];
    }
}