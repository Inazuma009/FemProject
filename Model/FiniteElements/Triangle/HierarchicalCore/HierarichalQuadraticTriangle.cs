using System;
using System.Collections.Generic;
using System.Security;
using System.Text;
using Model.Api;
using Model.Classes;
using Telma;
namespace Model.FiniteElements.Triangle.HierarchicalCore;

    public class HierarichalQuadraticTriangle : NumericTriangleElement, IFiniteElementWithNumericIntegration

    {
        public override ILocalMatrix MatrixStiff { get; set; }
        public override ILocalMatrix MatrixMass { get; set; }
        public override ReadOnlySpan<int> DOF => dof;

        public override int NumberOfDofOnEdge => 1;

        public override int NumberOfDofOnVertex => 1;

        public override int NumberOfDofOnElement => 0;

        public override IBasisFunction[] Basis { get; }
        public override IBasisFunction[] BasisLocal { get; }
        private static (int, int) Sort(int a, int b) => a < b ? (a, b) : (b, a);
        private int EdgeToLocal((int i, int j) edge)
        {
            int v0 = Vertex[0], v1 = Vertex[1], v2 = Vertex[2];

            if (edge == Sort(v0, v1)) return 0;
            if (edge == Sort(v1, v2)) return 1;
            if (edge == Sort(v2, v0)) return 2;

            throw new ArgumentException("Это ребро не принадлежит данному треугольнику.");
        }

        public override void SetDof((int i, int j) edge, int n, int dof)
        {
            this.dof[3 + EdgeToLocal(edge)] = dof;
        }
        public override void SetDof(int vertex, int n, int dof)
        {
            this.dof[vertex] = dof;
        }
        public override void SetDof(int n, int dof) => throw new NotSupportedException();



        protected class HierarchQuadBasis1 : IBasisFunction
        {
            public double Value(ReadOnlySpan<double> coords) => 1 - coords[0] - coords[1];
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => [-1, -1];
            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        }
        protected class HierarchQuadBasis2 : IBasisFunction
        {
            public double Value(ReadOnlySpan<double> coords) => coords[0];
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => [1, 0];
            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        }
        protected class HierarchQuadBasis3 : IBasisFunction
        {
            public double Value(ReadOnlySpan<double> coords) => coords[1];
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => [0, 1];
            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        }
        protected class HierarchQuadBasis5 : IBasisFunction
        {
            public double Value(ReadOnlySpan<double> coords) => coords[0] * coords[1];
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => new double[] { coords[1], coords[0] };
            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        }
        protected class HierarchQuadBasis4 : IBasisFunction
        {
        
            public double Value(ReadOnlySpan<double> coords) => (1 - coords[0] - coords[1]) * coords[0];
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => new double[] { 1 - 2 * coords[0] - coords[1], -coords[0] };
            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        }
        protected class HierarchQuadBasis6 : IBasisFunction
        {
        //public double Value(ReadOnlySpan<double> coords) => coords[1] - coords[1] * coords[1] - coords[0] * coords[1];
            public double Value(ReadOnlySpan<double> coords) => (1 - coords[0] - coords[1]) * coords[1];
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords) => new double[] { -coords[1], 1 - 2 * coords[1] - coords[0] };
            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        }

        public HierarichalQuadraticTriangle()
        {
            Basis = [new HierarchQuadBasis1(),
            new HierarchQuadBasis2(),
            new HierarchQuadBasis3(),
            new HierarchQuadBasis4(),
            new HierarchQuadBasis5(),
            new HierarchQuadBasis6()];
            MatrixStiff = new LocalMatrix(6);
            MatrixMass = new LocalMatrix(6);
            dof = new int[6];
        }

        public override ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda) => CalculateStiffnessNumeric(lambda);
        public override ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma) => CalculateMassNumeric(gamma);
        public override ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta) => LocalRightPart(function, beta);
        public override double Jacobian(ReadOnlySpan<double> coords)
        {
            var mesh2D = (IMesh2D)Mesh;

            var A = mesh2D[Vertex[0]];
            var B = mesh2D[Vertex[1]];
            var C = mesh2D[Vertex[2]];

            double det = (B.X - A.X) * (C.Y - A.Y) - (B.Y - A.Y) * (C.X - A.X);

            return Math.Abs(det);
        }

        public override bool SharedJacobian => true;
        public override IEnumerable<(double[] p, double w)> Quadrature => [.. Quadratures.TriangleOrder9().Select(n => (new double[] { n.Node.X, n.Node.Y }, n.Weight))];

    }


