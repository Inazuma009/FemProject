using Model.Api;

namespace Model.Basis;

public static class SegmentBasis
{
    /// <summary>
    /// N1(xi) = 1 - xi. Соответствует вершине 0 в эталонном отрезке
    /// </summary>
    public static readonly IBasisFunction N1 = new SegmentN1();
    /// <summary>
    /// N1(xi) = xi. Соответствует вершине 1 в эталонном отрезке
    /// </summary>
    public static readonly IBasisFunction N2 = new SegmentN2();
    /// <summary>
    /// N1(xi) = xi * (1 - xi). Cоответствует узлу xi = 1/2 в эталонном отрезке
    /// </summary>
    public static readonly IBasisFunction N1N2 = new SegmentN1N2();

    private sealed class SegmentN1 : IBasisFunction
    {
        public double Value(ReadOnlySpan<double> localCoords) => 1 - localCoords[0];
        public ReadOnlySpan<double> Diff(ReadOnlySpan<double> localCoords) => [-1];
        public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
    }

    private sealed class SegmentN2 : IBasisFunction
    {
        public double Value(ReadOnlySpan<double> localCoords) => localCoords[0];
        public ReadOnlySpan<double> Diff(ReadOnlySpan<double> localCoords) => [1];
        public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
    }

    private sealed class SegmentN1N2 : IBasisFunction
    {
        public double Value(ReadOnlySpan<double> localCoords) => localCoords[0] * (1 - localCoords[0]);
        public ReadOnlySpan<double> Diff(ReadOnlySpan<double> localCoords) => new[] { 1 - 2 * localCoords[0] };
        public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
    }
}
