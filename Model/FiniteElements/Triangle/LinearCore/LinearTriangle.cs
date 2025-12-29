using Model.Api;
using Model.FiniteElements.Triangle.HierarchicalCore;
using Telma;

namespace Model.FiniteElements.Triangle.LinearCore;

public class LinearTriangle : NumericTriangleElement, IFiniteElementWithNumericIntegration
{

    public override ReadOnlySpan<int> DOF => dof;
    public override IBasisFunction[] BasisLocal { get; }
    public override int NumberOfDofOnEdge => 0;
    public override int NumberOfDofOnVertex => 1;
    public override int NumberOfDofOnElement => 0;
    public override ILocalMatrix MatrixStiff { get; set; }
    public override ILocalMatrix MatrixMass { get; set; }

    public override ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda) => CalculateStiffnessNumeric(lambda);
    public override ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma) => CalculateMassNumeric(gamma);

    public override void SetDof((int i, int j) edge, int n, int dof) => throw new NotSupportedException();
    public override void SetDof(int n, int dof) => throw new NotSupportedException();

    public override void SetDof(int vertex, int n, int dof)
    {
        if (n >= 1) throw new NotSupportedException();
        this.dof[Array.IndexOf(this.vertex, vertex)] = dof;
    }
    public LinearTriangle()
    {
        Basis = [new LinearBasis1(this), new LinearBasis2(this), new LinearBasis3(this)];

        MatrixStiff = new LocalMatrix(3);
        MatrixMass = new LocalMatrix(3);
        dof = new int[3];
    }
    protected class LinearBasis2 : BasisFunction
    {

        public LinearBasis2(IFiniteElementWithNumericIntegration _element)
        {
            Element = _element;
        }
        public override double Value(ReadOnlySpan<double> coors) => coors[0];
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coors) => [1, 0];
        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
    }
    protected class LinearBasis3 : BasisFunction
    {
        public LinearBasis3(IFiniteElementWithNumericIntegration _element)
        {
            Element = _element;
        }
        public override double Value(ReadOnlySpan<double> coors) => coors[1];
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coors) => [0, 1];
        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
    }
    protected class LinearBasis1 : BasisFunction
    {
        public LinearBasis1(IFiniteElementWithNumericIntegration _element)
        {
            Element = _element;
        }

        public override double Value(ReadOnlySpan<double> coors) => 1 - coors[0] - coors[1];
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coors) => [-1, -1];
        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
    }

    public override IBasisFunction[] Basis { get; }

    public override IEnumerable<(double[] p, double w)> Quadrature { get; } = OurQuadratures.TriangleOrder6().Select(node => (node.p, node.w)).ToList();

    public override bool SharedJacobian => true;


    public override double Jacobian(ReadOnlySpan<double> coords)
    {
        var mesh2D = (IMesh2D)Mesh;

        return (mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) * (mesh2D[Vertex[2]].Y - mesh2D[Vertex[0]].Y) -
            (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y) * (mesh2D[Vertex[2]].X - mesh2D[Vertex[0]].X);
    }
    public override ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta) => LocalRightPart(function, beta);
}
