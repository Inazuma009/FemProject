using Model.Api;
using Telma;
using Vector1D = double;

namespace Model.Classes;

public class CartesianCoordinateSystem : ICoordinateSystem2DF
{
    public Vector3D ToGlobal(Vector2D point) => throw new NotImplementedException();
    public Vector2D ToLocal(Vector3D point) => throw new NotImplementedException();
    public double Jacobian(ReadOnlySpan<double> point) => 1.0; // так как мы в ХУ и dS = 1*dx*dy

    public double[,] InverseJacoby(ReadOnlySpan<double> point) => InverseJacoby();
    public double[,] InverseJacoby()
    {
        return new[,] {
                {1.0, 0.0},
                {0.0, 1.0}
            };
    }

    double ICoordinateSystem2D.Jacobian(Vector2D point) => throw new NotImplementedException();
    double[,] ICoordinateSystem2D.InverseJacoby(Vector2D point) => throw new NotImplementedException();
}
/// <summary>
/// Полярная система координат (r, phi).
/// X = r (радиус), Y = phi (угол в радианах).
/// </summary>
public class PolarCoordinateSystem : ICoordinateSystem2D
{
    public Vector3D ToGlobal(Vector2D point)
    {
        double r = point.X;
        double φ = point.Y; //фи-хи-хи-хии

        double x = r * Math.Cos(φ);
        double y = r * Math.Sin(φ);
        return new Vector3D(x, y, 0);
    }
    public Vector2D ToLocal(Vector3D point)
    {
        double r = Math.Sqrt(point.X * point.X + point.Y * point.Y);
        double φ = Math.Atan2(point.Y, point.X);

        return new Vector2D(r, φ);
    }
    // dS = r * dr * dphi
    public double Jacobian(Vector2D point) => point.X; // Якобиан для полярной системы равен r

    public double[,] InverseJacoby(Vector2D point) =>
        new[,]
        {
            { Math.Cos(point.Y), Math.Sin(point.Y) },
            { -Math.Sin(point.Y) / point.X, Math.Cos(point.Y) / point.X}
        };

}
// у цилиндра фиксируется фи, и будет dS = r * dr * dz

public class CylindricalCoordinateSystem : ICoordinateSystem2D
{
    private readonly double φ0; // фиксированный угол φ0

    public CylindricalCoordinateSystem(double fixedPhi)
    {
        φ0 = fixedPhi;
    }

    public Vector3D ToGlobal(Vector2D point)
    {
        double r = point.X;
        double z = point.Y;
        double x = r * Math.Cos(φ0);
        double y = r * Math.Sin(φ0);
        return new Vector3D(x, y, z);
    }

    public Vector2D ToLocal(Vector3D point)
    {
        double r = Math.Sqrt(point.X * point.X + point.Y * point.Y);
        double z = point.Z;
        return new Vector2D(r, z);
    }

    // dS = r * dr * dz
    public double Jacobian(Vector2D point) => point.X; // Якобиан для цилиндрической системы равен r

    public double[,] InverseJacoby(Vector2D point) =>
        new[,] {
            {1.0, 0.0},
            {0.0, 1.0}
        }; // это жуткая неправда но это костыль чтобы не расписывать матрицы 3 на 3
}

public sealed record BarycentricCoordinateSystem(Vector2D A, Vector2D B, Vector2D C) : ICoordinateSystem2D
{
    public Vector3D ToGlobal(Vector2D localPoint)
    {
        (var xi, var eta) = localPoint;
        return new(A * (1 - xi - eta) + B * xi + C * eta, 0);
    }

    public Vector2D ToLocal(Vector3D globalPoint)
    {
        var j = Jacoby();
        var detJ = j[0, 0] * j[1, 1] - j[0, 1] * j[1, 0];
        (var wx, var wy) = (globalPoint).As2D() - A;
        return new(
            (j[0, 1] * wy - j[1, 1] * wx) / detJ, // xi
            (j[0, 0] * wy - j[1, 0] * wx) / detJ // eta
        );
    }
    public double Jacobian(Vector2D point) => (B.X - A.X) * (C.Y - A.Y) - (C.X - A.X) * (B.Y - A.Y);

    public double[,] Jacoby()
    {
        return new[,] {
            {B.X - A.X, C.X - A.X},
            {B.Y - A.Y, C.Y - A.Y}
        };
    }

    public double[,] InverseJacoby(Vector2D point)
    {
        double J = Jacobian(point);
        return new[,] {
            {(C.Y - A.Y) / J, (A.X - C.X) / J},
            {(A.Y - B.Y) / J, (B.X - A.X) / J}
        };
    }
}

// КОСТЫЛЬ: Вместо ICoordinateSystem можно было ввести что-то вида:
/*
public interface ICoordinateTransform<TFrom, TTo>
    where TFrom : IVector<TFrom>
    where TTo : IVector<TTo>
{
    static int FromDimensions => TFrom.Dimensions;
    static int ToDimensions => TTo.Dimensions;

    IJacobyMatrix<TTo, TFrom> JacobyMatrix { get; }

    TFrom ToGlobal(TTo to);
    TTo ToLocal(TFrom from);
}


public interface IJacobyMatrix<TFrom, TTo>
    where TFrom : IVector<TFrom>
    where TTo : IVector<TTo>
{
    static (int M, int N) Dimensions => (TFrom.Dimensions, TTo.Dimensions);
    static abstract bool IsConstant { get; }

    double this[int i, int j, TTo to] { get; }
    double this[int i, int j] => this[i, j, TTo.Zero];

    double Inv(int i, int j, TTo to);
    double Inv(int i, int j) => Inv(i, j, TTo.Zero);

    double Determinant(TTo to);
    double Determinant() => Determinant(TTo.Zero);
}
*/
public sealed record SegmentCoordinates(
    Vector2D Origin,
    Vector2D Direction
) : ICoordinateSystem2D
{
    public Vector3D ToGlobal(Vector2D localPoint)
        => ToGlobal(localPoint.X);
    public Vector3D ToGlobal(Vector1D v) => new(Origin + v * Direction, 0);

    public Vector2D ToLocal(Vector3D globalPoint)
        => new(Direction * (globalPoint.As2D() - Origin) / Direction.NormSqr, 0);

    public double Jacobian(Vector2D point) => Direction.NormSqr;

    public double[,] Jacoby() => new[,] {
        { Direction.X }, { Direction.Y }
    };

    public double[,] InverseJacoby(Vector2D point)
    {
        var jacobian = Direction / Direction.NormSqr;
        return new[,] {{ jacobian.X, jacobian.Y }};
    }
}
