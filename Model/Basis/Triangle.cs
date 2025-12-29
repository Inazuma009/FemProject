using Model.Api;

namespace Model.Basis;


public static class TriangleBasis
{
    // Linear:

    /// <summary>
    /// L3(xi, eta) = 1 - xi - eta. Соответствует вершине (0, 0) в эталонном треугольнике
    /// </summary>
    public static readonly IBasisFunction L1 = new TriangleL1();
    /// <summary>
    /// L2(xi, eta) = eta. Соответствует вершине (0, 1) в эталонном треугольнике
    /// </summary>
    public static readonly IBasisFunction L2 = new TriangleL2();
    /// <summary>
    /// L1(xi, eta) = xi. Соответствует вершине (1, 0) в эталонном треугольнике
    /// </summary>
    public static readonly IBasisFunction L3 = new TriangleL3();

    // Quadratic:

    /// <summary>
    /// L2L2(xi, eta) = eta * (1 - xi - eta). Соответствует ребру eta = 0 в эталонном треугольнике
    /// </summary>
    public static readonly IBasisFunction L1L2 = new TriangleL1L2();
    /// <summary>
    /// L1L2(xi, eta) = xi * eta. Соответствует ребру xi + eta = 1 в эталонном треугольнике
    /// </summary>
    public static readonly IBasisFunction L2L3 = new TriangleL2L3();
    /// <summary>
    /// L3L1(xi, eta) = eta * (1 - xi - eta). Соответствует ребру xi = 0 в эталонном треугольнике
    /// </summary>
    public static readonly IBasisFunction L3L1 = new TriangleL3L1();

    // Cubic:

    /// <summary>
    /// L1L2L3(xi, eta) = xi * eta * (1 - xi - eta). Пузырьковая функция на элементе
    /// </summary>
    public static readonly IBasisFunction L1L2L3 = new TriangleL1L2L3();

    private readonly struct TriangleL1 : IBasisFunction
    {
        public double Value(ReadOnlySpan<double> localCoords) => 1 - localCoords[0] - localCoords[1]; // eta
        public ReadOnlySpan<double> Diff(ReadOnlySpan<double> localCoords) => [-1.0, -1.0]; // [d/dxi, d/deta]
        public ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
    }

    private readonly struct TriangleL2 : IBasisFunction
    {
        public double Value(ReadOnlySpan<double> localCoords) => localCoords[1]; // eta
        public ReadOnlySpan<double> Diff(ReadOnlySpan<double> localCoords) => [0.0, 1.0]; // [d/dxi, d/deta]
        public ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
    }

    private readonly struct TriangleL3 : IBasisFunction
    {
        public double Value(ReadOnlySpan<double> localCoords) => localCoords[0]; // xi
        public ReadOnlySpan<double> Diff(ReadOnlySpan<double> localCoords) => [1.0, 0.0]; // [d/dxi, d/deta]
        public ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
    }


    private readonly struct TriangleL1L2 : IBasisFunction
    {
        public double Value(ReadOnlySpan<double> localCoords)
        {
            (var xi, var eta) = (localCoords[0], localCoords[1]);
            return eta * (1 - xi - eta);
        }
        public ReadOnlySpan<double> Diff(ReadOnlySpan<double> localCoords)
        {
            (var xi, var eta) = (localCoords[0], localCoords[1]);
            return new[] { -eta, 1 - xi - 2 * eta }; // [d/dxi, d/deta]
        }
        public ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
    }

    private readonly struct TriangleL2L3 : IBasisFunction
    {
        public double Value(ReadOnlySpan<double> localCoords) => localCoords[0] * localCoords[1]; // xi * eta
        public ReadOnlySpan<double> Diff(ReadOnlySpan<double> localCoords)
        {
            (var xi, var eta) = (localCoords[0], localCoords[1]);
            return new[] { eta, xi }; // [d/dxi, d/deta]
        }
        public ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
    }

    private readonly struct TriangleL3L1 : IBasisFunction
    {
        public double Value(ReadOnlySpan<double> localCoords)
        {
            (var xi, var eta) = (localCoords[0], localCoords[1]);
            return xi * (1 - xi - eta);
        }
        public ReadOnlySpan<double> Diff(ReadOnlySpan<double> localCoords)
        {
            (var xi, var eta) = (localCoords[0], localCoords[1]);
            return new[] { 1 - 2 * xi - eta, -xi }; // [d/dxi, d/deta]
        }
        public ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
    }

    private readonly struct TriangleL1L2L3 : IBasisFunction
    {
        public double Value(ReadOnlySpan<double> localCoords)
        {
            (var xi, var eta) = (localCoords[0], localCoords[1]);
            return xi * eta * (1 - xi - eta);
        }
        public ReadOnlySpan<double> Diff(ReadOnlySpan<double> localCoords)
        {
            (var xi, var eta) = (localCoords[0], localCoords[1]);
            return new[] { eta * (1 - 2 * xi - eta), xi * (1 - xi - 2 * eta) }; // [d/dxi, d/deta]
        }
        public ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
    }
}
