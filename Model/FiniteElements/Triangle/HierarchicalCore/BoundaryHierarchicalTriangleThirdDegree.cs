using Model.Api;
using Model.Classes;
using Telma;

namespace Model.FiniteElements.Triangle.HierarchicalCore;

public class BoundaryHierarchicalTriangleThirdDegree : NumericEdgeElement, IFiniteElementWithNumericIntegration
{
    public override ReadOnlySpan<int> DOF => dof;
    public override ILocalMatrix MatrixBoundary { get; set; }
    public override int NumberOfDofOnEdge => 2;
    public override int NumberOfDofOnVertex => 1;

    public override IBasisFunction[] Basis { get; }


    public override IEnumerable<(double[] p, double w)> Quadrature { get; } = Quadratures.SegmentGaussOrder9().Select(node => (new[] { node.Node }, node.Weight)).ToList();

    public BoundaryHierarchicalTriangleThirdDegree()
    {
        Basis = [
            new BoundaryHierarchicalBasis1(), new BoundaryHierarchicalBasis2(),
            new BoundaryHierarchicalBasis3(), new BoundaryHierarchicalBasis4()
            ];
        MatrixBoundary = new LocalMatrix(4);
        dof = new int[4];
    }

    protected class BoundaryHierarchicalBasis1 : BasisFunction
    {
        public override double Value(ReadOnlySpan<double> coords) => 1 - coords[0];

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => throw new NotSupportedException();
    }
    protected class BoundaryHierarchicalBasis2 : BasisFunction
    {
        public override double Value(ReadOnlySpan<double> coords) => coords[0];

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => throw new NotSupportedException();
    }
    protected class BoundaryHierarchicalBasis3 : BasisFunction
    {
        public override double Value(ReadOnlySpan<double> coords) => coords[0] * (1 - coords[0]);

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => throw new NotSupportedException();
    }
    protected class BoundaryHierarchicalBasis4 : BasisFunction
    {
        public override double Value(ReadOnlySpan<double> coords) => -coords[0] * (1 - coords[0]) * (2 * coords[0] - 1);

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => throw new NotSupportedException();
    }
    protected class BoundaryHierarchicalBasis4negative : BasisFunction
    {
        public override double Value(ReadOnlySpan<double> coords) => (coords[0] * (1 - coords[0]) * (2 * coords[0] - 1));

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => throw new NotSupportedException();
    }

    public override bool SharedJacobian => true;
    public override void SetDof((int i, int j) edge, int n, int dof)
    {

        if (n == 1)
        {
            if ((edge.i, edge.j) == (Vertex[0], Vertex[1]))
            {
                this.dof[3] = dof;
            }
            else
            {
                Basis[3] = new BoundaryHierarchicalBasis4negative();
                this.dof[3] = dof;
            }
        }
        else
        {
            this.dof[2] = dof;
        }

    }
    public override void SetDof(int vertex, int n, int dof)
    {
        this.dof[vertex] = dof;
    }
    public override ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma) => CalculateMassBoundary(gamma);
    public override ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda) => throw new NotSupportedException();
    public override ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta) => LocalRightPart(function, beta);

    public override double Jacobian(ReadOnlySpan<double> coords)
    {
        var mesh2D = (IMesh2D)Mesh;
        CylindricalCoordinateSystem cylindricalCoordinate = new CylindricalCoordinateSystem(45.0 / 180 * Math.PI);
        double MasterJac = 0.0;


        if (SharedJacobian)
        {
            MasterJac =
               Math.Sqrt
               (
                   (mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) * (mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) +
                   (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y) * (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y)
               );

        }
        else
        {
            var GlobalCoords = ToGlobal(coords);
            MasterJac =
               Math.Sqrt
               (
                   (mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) * (mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) +
                   (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y) * (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y)
               ) *
               cylindricalCoordinate.Jacobian(new Vector2D(GlobalCoords[0], 0));
        }

        return MasterJac;
    }
    public override void SetDof(int n, int dof) => throw new NotSupportedException();


}
