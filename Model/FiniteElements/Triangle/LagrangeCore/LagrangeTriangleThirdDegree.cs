using Model.Api;
using Telma;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Model.FiniteElements.Triangle.LagrangeCore
{
    public class LagrangeTriangleThirdDegree : NumericTriangleElement, IFiniteElementWithNumericIntegration
    {
        public override ReadOnlySpan<int> DOF => dof;
        public override int NumberOfDofOnEdge => 2;
        public override int NumberOfDofOnVertex => 1;
        public override int NumberOfDofOnElement => 1;

        public override IBasisFunction[] Basis { get; }
        public override IBasisFunction[] BasisLocal { get; }
        public override ILocalMatrix MatrixStiff { get; set; }
        public override ILocalMatrix MatrixMass { get; set; }

        public override IEnumerable<(double[] p, double w)> Quadrature { get; } = OurQuadratures.TriangleOrder18().Select(node => (node.p, node.w)).ToList();

        public override bool SharedJacobian => false;

        public override void SetDof((int i, int j) edge, int n, int dof)
        {
            this.dof[Array.IndexOf(Edges.ToArray(), edge) * 3 + n + 1] = dof;
        }
        public override void SetDof(int vertex, int n, int dof)
        {
            this.dof[vertex] = dof;
        }
        public override void SetDof(int n, int dof)
        {
            this.dof[9] = dof;
        }


        public LagrangeTriangleThirdDegree()
        {
            Basis = [new LagrangeBasis1(), new LagrangeBasis4(), new  LagrangeBasis5(), new LagrangeBasis2(),
        new LagrangeBasis6(),new LagrangeBasis7(),new LagrangeBasis3(),new LagrangeBasis8(),
        new LagrangeBasis9(),new LagrangeBasis10()];
            MatrixStiff = new LocalMatrix(10);
            MatrixMass = new LocalMatrix(10);
            dof = new int[10];
        }

        protected class LagrangeBasis1 : IBasisFunction
        {
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
            {
                double[] l = new double[2];

                l[0] = 27.0 / 2 * coords[0] * coords[0] - 9 * coords[0] + 1;
                l[1] = 0.0;

                return l.AsSpan();

            }

            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
            public double Value(ReadOnlySpan<double> coords) => 1.0 / 2 * coords[0] * (3 * coords[0] - 1) * (3 * coords[0] - 2);
        }
        protected class LagrangeBasis2 : IBasisFunction
        {
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
            {
                double[] l = new double[2];

                l[0] = 0.0;
                l[1] = 27.0 / 2 * coords[1] * coords[1] - 9 * coords[1] + 1;

                return l.AsSpan();
            }

            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
            public double Value(ReadOnlySpan<double> coords) => 1.0 / 2 * coords[1] * (3 * coords[1] - 1) * (3 * coords[1] - 2);
        }
        protected class LagrangeBasis3 : IBasisFunction
        {
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
            {
                double[] l = new double[2];

                l[0] = -11.0 / 2 + 18 * coords[0] + 18 * coords[1] - 27.0 / 2 * coords[0] * coords[0] -
                    27 * coords[0] * coords[1] - 27.0 / 2 * coords[1] * coords[1];

                l[1] = l[0];

                return l.AsSpan();
            }

            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
            public double Value(ReadOnlySpan<double> coords) => 1 / 2.0 * (1 - coords[0] - coords[1]) * (3 * (1 - coords[0] - coords[1]) - 1) * (3 * (1 - coords[0] - coords[1]) - 2);
        }
        protected class LagrangeBasis4 : IBasisFunction
        {
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
            {
                double[] l = new double[2];

                l[0] = 27 * coords[0] * coords[1] - 9.0 / 2 * coords[1];
                l[1] = 27.0 / 2 * coords[0] * coords[0] - 9.0 / 2 * coords[0];

                return l.AsSpan();
            }

            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
            public double Value(ReadOnlySpan<double> coords) => 9.0 / 2 * coords[0] * coords[1] * (3 * coords[0] - 1);
        }
        protected class LagrangeBasis5 : IBasisFunction
        {
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
            {
                double[] l = new double[2];

                l[0] = 27.0 / 2 * coords[1] * coords[1] - 9.0 / 2 * coords[1];
                l[1] = 27 * coords[0] * coords[1] - 9.0 / 2 * coords[0];

                return l.AsSpan();
            }

            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
            public double Value(ReadOnlySpan<double> coords) => 9.0 / 2 * coords[0] * coords[1] * (3 * coords[1] - 1);
        }
        protected class LagrangeBasis6 : IBasisFunction
        {
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
            {
                double[] l = new double[2];

                l[0] = -27.0 / 2 * coords[1] * coords[1] + 9 / 2 * coords[1];
                l[1] = 36 * coords[1] - 9.0 / 2 - 27 * coords[0] * coords[1] + 9.0 / 2 * coords[0] - 81.0 / 2 * coords[1] * coords[1];

                return l.AsSpan();
            }

            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
            public double Value(ReadOnlySpan<double> coords) => 9.0 / 2 * coords[1] * (1 - coords[0] - coords[1]) * (3 * coords[1] - 1);
        }
        protected class LagrangeBasis7 : IBasisFunction
        {
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
            {
                double[] l = new double[2];


                l[0] = -45.0 / 2 * coords[1] + 27 * coords[0] * coords[1] + 27 * coords[1] * coords[1];
                l[1] = 9 - 45.0 / 2 * coords[0] - 45 * coords[1] + 27.0 / 2 * coords[0] * coords[0] + 54 * coords[0] * coords[1] + 81.0 / 2 * coords[1] * coords[1];

                return l.AsSpan();
            }

            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
            public double Value(ReadOnlySpan<double> coords) => 9.0 / 2 * coords[1] * (1 - coords[0] - coords[1]) * (3 * (1 - coords[0] - coords[1]) - 1);
        }
        protected class LagrangeBasis8 : IBasisFunction
        {


            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
            {
                double[] l = new double[2];

                l[0] = 9 - 45 * coords[0] - 45.0 / 2 * coords[1] + 81.0 / 2 * coords[0] * coords[0] + 54 * coords[0] * coords[1] + 27.0 / 2 * coords[1] * coords[1];
                l[1] = -45.0 / 2 * coords[0] + 27 * coords[0] * coords[0] + 27 * coords[0] * coords[1];

                return l.AsSpan();
            }

            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
            public double Value(ReadOnlySpan<double> coords) => 9.0 / 2 * (1 - coords[0] - coords[1]) * coords[0] * (3 * (1 - coords[0] - coords[1]) - 1);
        }
        protected class LagrangeBasis9 : IBasisFunction
        {
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
            {
                double[] l = new double[2];

                l[0] = 36 * coords[0] - 9.0 / 2 - 81.0 / 2 * coords[0] * coords[0] - 27 * coords[0] * coords[1] + 9.0 / 2 * coords[1];
                l[1] = -27.0 / 2 * coords[0] * coords[0] + 9.0 / 2 * coords[0];

                return l.AsSpan();
            }

            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
            public double Value(ReadOnlySpan<double> coords) => 9.0 / 2 * (1 - coords[0] - coords[1]) * coords[0] * (3 * coords[0] - 1);
        }
        protected class LagrangeBasis10 : IBasisFunction
        {
            public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
            {
                double[] l = new double[2];

                l[0] = 27 * coords[1] - 54 * coords[0] * coords[1] - 27 * coords[1] * coords[1];
                l[1] = 27 * coords[0] - 27 * coords[0] * coords[0] - 54 * coords[0] * coords[1];

                return l.AsSpan();
            }

            public ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
            public double Value(ReadOnlySpan<double> coords) => 27 * coords[0] * coords[1] * (1 - coords[0] - coords[1]);
        }


        public override ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda) => CalculateStiffnessNumeric(lambda);
        public override ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma) => CalculateMassNumeric(gamma);
        public override ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta) => LocalRightPart(function, beta);
        public override double Jacobian(ReadOnlySpan<double> coords)
        {
            var mesh2D = (IMesh2D)Mesh;

            return Math.Abs((mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) * (mesh2D[Vertex[2]].Y - mesh2D[Vertex[0]].Y) -
                (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y) * (mesh2D[Vertex[2]].X - mesh2D[Vertex[0]].X));
        }


    }
}
