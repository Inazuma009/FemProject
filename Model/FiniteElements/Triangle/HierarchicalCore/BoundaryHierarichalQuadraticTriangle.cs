using System;
using System.Collections.Generic;
using System.Text;
using Model.Api;
using Telma;

namespace Model.FiniteElements.Triangle.HierarchicalCore
{
    public class BoundaryHierarichalQuadraticTriangle:NumericEdgeElement,IFiniteElementWithNumericIntegration
    {
        public override ReadOnlySpan<int> DOF => dof;
        public override ILocalMatrix MatrixBoundary { get; set; }
        public override int NumberOfDofOnEdge => 1;
        public override int NumberOfDofOnVertex => 1;
        public override IEnumerable<(double[] p, double w)> Quadrature => Quadratures.SegmentGaussOrder9().Select(node => (new[] { node.Node }, node.Weight)).ToList();
          
        public override IBasisFunction[] Basis { get; }
        public BoundaryHierarichalQuadraticTriangle()
        {
            Basis = [
                new BoundaryHierarchicalBasis1(), new BoundaryHierarchicalBasis2(),
             new BoundaryHierarchicalBasis3()
                ];
            MatrixBoundary = new LocalMatrix(3);
            dof = new int[3];
        }
        protected class BoundaryHierarchicalBasis1 : IBasisFunction
        {
            public  double Value(ReadOnlySpan<double> coords) => 1 - coords[0];

            public  ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => throw new NotSupportedException();
        }
        protected class BoundaryHierarchicalBasis2 : IBasisFunction
        {
            public  double Value(ReadOnlySpan<double> coords) => coords[0];

            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
            public  ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => throw new NotSupportedException();
        }
        protected class BoundaryHierarchicalBasis3 : IBasisFunction
        {
            public  double Value(ReadOnlySpan<double> coords) => coords[0] * (1 - coords[0]);

            public  ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => throw new NotSupportedException();
        }
        public override bool SharedJacobian => true;

        public override ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma) => CalculateMassBoundary(gamma);
        public override ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda) => throw new NotSupportedException();
        public override ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta) => LocalRightPart(function,beta);
        public override double Jacobian(ReadOnlySpan<double> coords)
        {
            var mesh2D = (IMesh2D)Mesh;
            double det =
  Math.Sqrt
  (
      (mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) * (mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) +
      (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y) * (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y)
  );
            return det;
        }
        public override void SetDof((int i, int j) edge, int n, int dof)

        {
            this.dof[^1] = dof; 
        }
        public override void SetDof(int vertex, int n, int dof)
        {
            this.dof[vertex] = dof;
        }
        public override void SetDof(int n, int dof) => throw new NotSupportedException();
    }
}
