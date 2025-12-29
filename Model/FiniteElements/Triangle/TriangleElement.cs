using System;
using Model.Api;
using Model.Classes;

namespace Model.FiniteElements.Triangle;

public abstract class TriangleElement : IFiniteElement, IMasterElementAccessor
{
    public IMesh Mesh { get; init; }
    public abstract ILocalMatrix MatrixStiff { get; set; }
    public abstract ILocalMatrix MatrixMass { get; set; }
    public abstract IBasisFunction[] Basis { get; }
    public abstract IBasisFunction[] BasisLocal { get; }

    public int[] vertex = new int[3];
    public ReadOnlySpan<int> Vertex { get => vertex; init => vertex = value.ToArray(); }
    public IEnumerable<(int i, int j)> Edges
    {
        get
        {
            yield return (Vertex[0], Vertex[1]);
            yield return (Vertex[1], Vertex[2]);
            yield return (Vertex[2], Vertex[0]);
        }
    }
    public int NumberOfEdges => 3;
    public int Material { get; init; }
    protected int[] dof;
    public virtual ReadOnlySpan<int> DOF => dof;
    public void Renumber(Func<int, int> renumberfunction)
    {
        for (int i = 0; i < dof.Length; ++i)
            dof[i] = renumberfunction(dof[i]);
    }
    public abstract int NumberOfDofOnEdge { get; }
    public abstract int NumberOfDofOnVertex { get; }
    public abstract int NumberOfDofOnElement { get; }
    public abstract void SetDof((int i, int j) edge, int n, int dof);
    public abstract void SetDof(int vertex, int n, int dof);
    public abstract void SetDof(int n, int dof);
    public abstract ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma);
    public abstract ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda);

    public abstract ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta);

    double[] ToGlobalBuf = new double[2];
    public ReadOnlySpan<double> ToLocal(ReadOnlySpan<double> coords)
    {
        var mesh2D = (IMesh2D)Mesh;

        var ToLocalBuf = new double[2];

        double Jac = (mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) * (mesh2D[Vertex[2]].Y - mesh2D[Vertex[0]].Y) -
            (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y) * (mesh2D[Vertex[2]].X - mesh2D[Vertex[0]].X);

        ToLocalBuf[0] = Math.Abs(((coords[0] - mesh2D[Vertex[0]].X) * (mesh2D[Vertex[2]].Y - mesh2D[Vertex[0]].Y) -
            (coords[1] - mesh2D[Vertex[0]].Y) * (mesh2D[Vertex[2]].X - mesh2D[Vertex[0]].X)) / Jac);

        ToLocalBuf[1] = Math.Abs(((mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) * (coords[1] - mesh2D[Vertex[0]].Y) -
            (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y) * (coords[0] - mesh2D[Vertex[0]].X)) / Jac);



        return ToLocalBuf;
    }



    public ReadOnlySpan<double> ToGlobal(ReadOnlySpan<double> coords)
    {
        double ksi = coords[0];
        double etta = coords[1];

        var mesh2D = (IMesh2D)Mesh;
        var A = mesh2D[Vertex[0]];
        var B = mesh2D[Vertex[1]];
        var C = mesh2D[Vertex[2]];

        double[] ToGlobalBuf = new double[2];

        ToGlobalBuf[0] = A.X * (1 - ksi - etta) + B.X * ksi + C.X * etta;
        ToGlobalBuf[1] = A.Y * (1 - ksi - etta) + B.Y * ksi + C.Y * etta;


        return ToGlobalBuf;
    }

    public ICoordinateSystem2D MasterElementCoordinateSystem
    {
        get
        {
            var mesh = (IMesh2D)Mesh;
            return new BarycentricCoordinateSystem(mesh[Vertex[0]], mesh[Vertex[1]], mesh[Vertex[2]]);
        }
    }
}
