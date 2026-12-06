namespace DotTray.Direct.Internal;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

internal static class Ensure
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T EnumIsValid<T>(T value, [CallerArgumentExpression(nameof(value))] string? paramName = null) where T : struct, Enum
    {
        if (!Enum.IsDefined(value)) ThrowNotDefined(value, paramName);

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T EnumFlagsAreValid<T>(T value, [CallerArgumentExpression(nameof(value))] string? paramName = null) where T : struct, Enum
    {
        if ((ToUInt64(value) & ~FlagMaskCache<T>.ValidMask) != 0) ThrowNotDefined(value, paramName);

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong ToUInt64<T>(T value) where T : struct, Enum => Unsafe.SizeOf<T>() switch
    {
        1 => Unsafe.As<T, byte>(ref value),
        2 => Unsafe.As<T, ushort>(ref value),
        4 => Unsafe.As<T, uint>(ref value),
        _ => Unsafe.As<T, ulong>(ref value),
    };

    [DoesNotReturn]
    private static void ThrowNotDefined<T>(T value, string? paramName) where T : struct, Enum => throw new ArgumentOutOfRangeException(paramName, value, $"Invalid {typeof(T).Name} value.");

    private static class FlagMaskCache<T> where T : struct, Enum
    {
        public static readonly ulong ValidMask = ComputeValidMask();

        private static ulong ComputeValidMask()
        {
            var mask = 0ul;
            foreach (var member in Enum.GetValues<T>())
            {
                mask |= ToUInt64(member);
            }
            return mask;
        }
    }
}