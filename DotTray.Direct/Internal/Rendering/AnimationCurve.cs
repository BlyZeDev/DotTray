namespace DotTray.Direct.Internal.Rendering;

using DotTray.Direct.Animation;

internal static class AnimationCurve
{
    private const float Tolerance = 0.001f;
    private const int MaxDepth = 6;

    public static IReadOnlyList<CubicSegment> Build(Keyframe keyframe, float factor, float bias)
    {
        var delay = keyframe.Delay.TotalSeconds;
        var duration = keyframe.Duration.TotalSeconds;

        var from = bias + factor * keyframe.From;
        var to = bias + factor * keyframe.To;

        var segments = new List<CubicSegment>();

        if (delay > 0d) segments.Add(new CubicSegment(0d, from, 0f, 0f, 0f));

        if (duration <= 0d)
        {
            segments.Add(new CubicSegment(delay, to, 0f, 0f, 0f));
            return segments;
        }

        var count = keyframe.Easing.Segments;

        for (var i = 0; i < count; i++)
        {
            Fit(keyframe.Easing, (float)i / count, (float)(i + 1) / count, 0, segments, delay, duration, from, to - from);
        }

        return segments;
    }

    private static void Fit(Easing easing, float start, float end, int depth, List<CubicSegment> segments, double delay, double duration, float from, float span)
    {
        var length = end - start;

        var y0 = easing.Evaluate(start);
        var y1 = easing.Evaluate(start + length / 3f);
        var y2 = easing.Evaluate(start + length * 2f / 3f);
        var y3 = easing.Evaluate(end);

        var a = y0;
        var b = (-11f * y0 + 18f * y1 - 9f * y2 + 2f * y3) / 2f;
        var c = (18f * y0 - 45f * y1 + 36f * y2 - 9f * y3) / 2f;
        var d = (-9f * y0 + 27f * y1 - 27f * y2 + 9f * y3) / 2f;

        if (depth < MaxDepth)
        {
            var error = 0f;

            foreach (var s in (ReadOnlySpan<float>)[1f / 6f, 1f / 2f, 5f / 6f])
            {
                var fitted = a + s * (b + s * (c + s * d));
                error = MathF.Max(error, MathF.Abs(fitted - easing.Evaluate(start + length * s)));
            }

            if (error > Tolerance)
            {
                var middle = start + length / 2f;

                Fit(easing, start, middle, depth + 1, segments, delay, duration, from, span);
                Fit(easing, middle, end, depth + 1, segments, delay, duration, from, span);
                return;
            }
        }

        var seconds = (float)(duration * length);

        segments.Add(new CubicSegment(
            delay + duration * start,
            from + span * a,
            span * b / seconds,
            span * c / (seconds * seconds),
            span * d / (seconds * seconds * seconds)));
    }
}