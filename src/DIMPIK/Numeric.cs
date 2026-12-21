namespace DIMPIK;

internal static class Numeric
{
    public static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    // Match Math.Clamp, including invalid bounds and propagation of NaN.
    public static T Clamp<T>(T value, T min, T max) where T : struct, IComparable<T>
    {
        if (min.CompareTo(max) > 0) throw new ArgumentException("Minimum exceeds maximum.", nameof(min));
        if (value is float.NaN or double.NaN) return value;
        return value.CompareTo(min) < 0 ? min : value.CompareTo(max) > 0 ? max : value;
    }
}
