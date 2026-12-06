namespace DotTray.Direct.Animation;

/// <summary>
/// Describes how the progress of an animation changes over its duration
/// </summary>
/// <remarks>
/// The animations run on the system compositor, which only knows cubic curves. Every easing except <see cref="Linear"/> is sampled into cubic segments when the animation starts,
/// so a custom function is called a few dozen times per animated value and never per frame
/// </remarks>
public sealed class Easing
{
    private const int PresetSegments = 4;
    private const int SampledSegments = 16;

    /// <summary>
    /// Constant speed
    /// </summary>
    public static readonly Easing Linear = new Easing(static x => x, 1);

    /// <summary>
    /// Starts slow and speeds up (cubic)
    /// </summary>
    public static readonly Easing EaseIn = new Easing(static x => x * x * x, PresetSegments);

    /// <summary>
    /// Starts fast and slows down (cubic), which is what menus use when they open
    /// </summary>
    public static readonly Easing EaseOut = new Easing(static x =>
    {
        var inverse = 1f - x;
        return 1f - inverse * inverse * inverse;
    }, PresetSegments);

    /// <summary>
    /// Starts slow, speeds up and slows down again (cubic)
    /// </summary>
    public static readonly Easing EaseInOut = new Easing(static t =>
    {
        if (t < 0.5f) return 4f * t * t * t;

        var inverse = -2f * t + 2f;
        return 1f - inverse * inverse * inverse / 2f;
    }, PresetSegments * 2);

    private readonly Func<float, float> _function;

    internal int Segments { get; }

    private Easing(Func<float, float> function, int segments)
    {
        _function = function;
        Segments = segments;
    }

    /// <summary>
    /// Creates a cubic Bézier easing like the CSS <c>cubic-bezier()</c> function, with the curve going from (0, 0) to (1, 1)
    /// </summary>
    /// <param name="x1">The x of the first control point, between 0 and 1</param>
    /// <param name="y1">The y of the first control point</param>
    /// <param name="x2">The x of the second control point, between 0 and 1</param>
    /// <param name="y2">The y of the second control point</param>
    /// <returns>The created easing</returns>
    public static Easing CubicBezier(float x1, float y1, float x2, float y2)
    {
        if (!float.IsFinite(x1) || x1 < 0f || x1 > 1f) throw new ArgumentOutOfRangeException(nameof(x1), x1, "The value has to be between 0 and 1");
        if (!float.IsFinite(x2) || x2 < 0f || x2 > 1f) throw new ArgumentOutOfRangeException(nameof(x2), x2, "The value has to be between 0 and 1");
        if (!float.IsFinite(y1)) throw new ArgumentOutOfRangeException(nameof(y1), y1, "The value has to be finite");
        if (!float.IsFinite(y2)) throw new ArgumentOutOfRangeException(nameof(y2), y2, "The value has to be finite");
        
        return new Easing(t => SolveBezier(t, x1, y1, x2, y2), SampledSegments);
    }

    /// <summary>
    /// Creates an easing from a function
    /// </summary>
    /// <remarks>
    /// The function gets the time progress from 0 to 1 and returns the value progress, which should be 0 at 0 and 1 at 1. It may overshoot in between.<br/>
    /// It is called on the popup thread when an animation starts
    /// </remarks>
    /// <param name="function">The easing function</param>
    /// <returns>The created easing</returns>
    public static Easing Custom(Func<float, float> function)
    {
        ArgumentNullException.ThrowIfNull(function);
        return new Easing(function, SampledSegments);
    }

    /// <summary>
    /// Evaluates this easing
    /// </summary>
    /// <param name="progress">The time progress, clamped to 0 to 1</param>
    /// <returns>The value progress</returns>
    public float Evaluate(float progress)
    {
        var value = _function(Math.Clamp(progress, 0f, 1f));
        return float.IsFinite(value) ? value : throw new InvalidOperationException($"The easing returned {value} for {progress}");
    }

    private static float SolveBezier(float x, float x1, float y1, float x2, float y2)
    {
        if (x <= 0f) return 0f;
        if (x >= 1f) return 1f;

        var t = x;
        for (var i = 0; i < 8; i++)
        {
            var error = Bezier(t, x1, x2) - x;
            if (MathF.Abs(error) < 1e-6f) return Bezier(t, y1, y2);

            var slope = BezierSlope(t, x1, x2);
            if (MathF.Abs(slope) < 1e-6f) break;

            t -= error / slope;
        }

        float low = 0f, high = 1f;
        t = x;

        for (var i = 0; i < 32; i++)
        {
            var value = Bezier(t, x1, x2);
            if (MathF.Abs(value - x) < 1e-6f) break;

            if (value < x) low = t;
            else high = t;

            t = (low + high) / 2f;
        }

        return Bezier(t, y1, y2);
    }

    private static float Bezier(float t, float p1, float p2)
    {
        var inverse = 1f - t;
        return 3f * inverse * inverse * t * p1 + 3f * inverse * t * t * p2 + t * t * t;
    }

    private static float BezierSlope(float t, float p1, float p2)
    {
        var inverse = 1f - t;
        return 3f * inverse * inverse * p1 + 6f * inverse * t * (p2 - p1) + 3f * t * t * (1f - p2);
    }
}