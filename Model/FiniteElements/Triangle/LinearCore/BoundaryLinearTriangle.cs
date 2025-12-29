using System;
using System.Collections.Generic;
using System.Text;
using Model.Api;
using Model.Classes;
using Model.FiniteElements.Triangle.HierarchicalCore;
using Telma;

namespace Model.FiniteElements.Triangle.LinearCore
{
    public class BoundaryLinearTriangle : NumericEdgeElement, IFiniteElementWithNumericIntegration
    {
        public override IEnumerable<(double[] p, double w)> Quadrature { get; } = Quadratures.SegmentGaussOrder9().Select(node => (new[] { node.Node }, node.Weight)).ToList();

        public override bool SharedJacobian => true;

        public override ILocalMatrix MatrixBoundary { get; set; }

        public override ReadOnlySpan<int> DOF => dof;

        public override int NumberOfDofOnEdge => 0;

        public override int NumberOfDofOnVertex => 1;

        public override IBasisFunction[] Basis { get; }
       


        public BoundaryLinearTriangle()
        {
            Basis = [
                new BoundaryLinearBasis1(), new BoundaryLinearBasis2()
                ];
            MatrixBoundary = new LocalMatrix(2);
            dof = new int[2];
        }

        protected class BoundaryLinearBasis1 : BasisFunction
        {
            public override double Value(ReadOnlySpan<double> coords) => 1 - coords[0];

            public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
            public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => throw new NotSupportedException();
        }
        protected class BoundaryLinearBasis2 : BasisFunction
        {
            public override double Value(ReadOnlySpan<double> coords) => coords[0];

            public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotSupportedException();
            public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => throw new NotSupportedException();
        }

        public override ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma) => CalculateMassBoundary(gamma);
        public override ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda) => throw new NotImplementedException();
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
        public override void SetDof((int i, int j) edge, int n, int dof) => throw new NotSupportedException();
        public override void SetDof(int vertex, int n, int dof)
        {
            this.dof[Array.IndexOf(this.vertex, vertex)] = dof;
        }

    }
}
