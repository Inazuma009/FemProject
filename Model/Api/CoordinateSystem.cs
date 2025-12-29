using Telma;

namespace Model.Api;


public interface ICoordinateSystem2D
{
    Vector3D ToGlobal(Vector2D point);
    Vector2D ToLocal(Vector3D point);
    double Jacobian(Vector2D point);
    double[,] InverseJacoby(Vector2D point);

    public double Jacobian() => Jacobian(Vector2D.Zero);
    public double[,] InverseJacoby() => InverseJacoby(Vector2D.Zero);
}
public interface ICoordinateSystem2DF : ICoordinateSystem2D
{
    double Jacobian(ReadOnlySpan<double> point);
    public double[,] InverseJacoby(ReadOnlySpan<double> point);
}
