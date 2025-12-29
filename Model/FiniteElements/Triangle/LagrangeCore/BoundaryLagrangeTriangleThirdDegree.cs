using Model.Api;

namespace Model.FiniteElements.Triangle.LagrangeCore
{
    public class BoundaryLagrangeTriangleThirdDegree : BoundaryElement
    {




        public BoundaryLagrangeTriangleThirdDegree()
        {
            dof = new int[4];
        }

        public override ReadOnlySpan<int> DOF => dof;
        public override int NumberOfDofOnEdge => 2;
        public override int NumberOfDofOnVertex => 1;

        public override ILocalMatrix MatrixBoundary { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

        public override IBasisFunction[] Basis => throw new NotImplementedException();
       

        public override void SetDof((int i, int j) edge, int n, int dof)
        {
            this.dof[n + 1] = dof;
        }
        public override void SetDof(int vertex, int n, int dof)
        {
            this.dof[Array.IndexOf(this.vertex, vertex) * 3] = dof;
        }
        public override void SetDof(int n, int dof) => throw new NotSupportedException();

        public override ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda) => throw new NotImplementedException();
        public override ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma) => throw new NotImplementedException();
        public override ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta) => throw new NotImplementedException();
    }
}
