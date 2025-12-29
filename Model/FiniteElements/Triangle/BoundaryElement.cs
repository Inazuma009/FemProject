using Model.Api;
using Model.Classes;

namespace Model.FiniteElements.Triangle;

public abstract class BoundaryElement : IBoundaryElement, IMasterElementAccessor
{
    protected int[] vertex = new int[2];
    public abstract ILocalMatrix MatrixBoundary { get; set; }
    public ReadOnlySpan<int> Vertex { get => vertex; init => vertex = value.ToArray(); }
    public BoundaryConditions BoundaryCondition { get; init; }
    public IMesh Mesh { get; init; }
    public IEnumerable<(int i, int j)> Edges
    {
        get
        {
            yield return (Vertex[0], Vertex[1]);
        }
    }
    public int NumberOfEdges => 1;
    public int NumberOfDofOnElement => 0;
    public int Material { get; init; }
    protected int[] dof;
    public virtual ReadOnlySpan<int> DOF => dof;
    public abstract int NumberOfDofOnEdge { get; }
    public abstract int NumberOfDofOnVertex { get; }
    public abstract void SetDof((int i, int j) edge, int n, int dof);
    public abstract void SetDof(int vertex, int n, int dof);
    public abstract void SetDof(int n, int dof);
    public abstract IBasisFunction[] Basis { get; }

    public void Renumber(Func<int, int> renumberFunction)
    {
        for (int i = 0; i < dof.Length; ++i)
            dof[i] = renumberFunction(dof[i]);
    }
    public abstract ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma);
    public abstract ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda);
    public abstract ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta);

    public ReadOnlySpan<double> ToLocal(ReadOnlySpan<double> coords) => throw new NotSupportedException();
    public ReadOnlySpan<double> ToGlobal(ReadOnlySpan<double> coords)
    {
        var mesh2D = (IMesh2D)Mesh;
        var A = mesh2D[Vertex[0]];
        var B = mesh2D[Vertex[1]];
        var GlobalXY = new double[] { ((B.X - A.X) * (coords[0])) + A.X, ((B.Y - A.Y) * (coords[0])) + A.Y };
        return GlobalXY.AsSpan();
    }

    public ICoordinateSystem2D MasterElementCoordinateSystem {
        get
        {
            var mesh = (IMesh2D)Mesh;
            (var a, var b) = (mesh[Vertex[0]], mesh[Vertex[1]]);
            return new SegmentCoordinates(a, b - a);
        }
    }
}
