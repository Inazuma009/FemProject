using Model.Api;
using Model.Classes;
using Telma;

namespace Model.FiniteElements.Triangle.HierarchicalCore;

public abstract class BasisFunction : IBasisFunction
{
    public abstract ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords);
    public abstract ReadOnlySpan<IBasisFunction> Diff();
    public abstract double Value(ReadOnlySpan<double> coords);
    public IFiniteElementWithNumericIntegration Element { get; init; }
}


public class HierarchicalTriangleThirdDegree : NumericTriangleElement, IFiniteElementWithNumericIntegration
{
    public override ReadOnlySpan<int> DOF => dof;
    public override int NumberOfDofOnEdge => 2;
    public override int NumberOfDofOnVertex => 1;
    public override int NumberOfDofOnElement => 1;

    public override IBasisFunction[] Basis { get; }
    public override IBasisFunction[] BasisLocal { get; }

    public override IEnumerable<(double[] p, double w)> Quadrature { get; } = OurQuadratures.TriangleOrder6().Select(node => (node.p, node.w)).ToList();

    public override void SetDof((int i, int j) edge, int n, int dof)
    {
        int n1 = 0;
        bool обход = true;
        if (edge == (Vertex[0], Vertex[1]))
            n1 = 0;
        else if (edge == (Vertex[1], Vertex[2]))
            n1 = 1;
        else if (edge == (Vertex[2], Vertex[0]))
            n1 = 2;
        else if (edge == (Vertex[1], Vertex[0]))
        {
            n1 = 0;
            обход = false;
        }
        else if (edge == (Vertex[2], Vertex[1]))
        {
            n1 = 1;
            обход = false;
        }
        else if (edge == (Vertex[0], Vertex[2]))
        {
            n1 = 2;
            обход = false;
        }
        this.dof[3 + 3 * n + n1] = dof;

        if (n == 1 && !обход)
        {
            switch (n1)
            {
                case 0:
                    Basis[6] = new HierarchicalBasis7negative(this);
                    break;
                case 1:
                    Basis[7] = new HierarchicalBasis8negative(this);
                    break;
                case 2:
                    Basis[8] = new HierarchicalBasis9negative(this);
                    break;
                default:
                    break;
            }
        }
    }
    public override void SetDof(int vertex, int n, int dof)
    {
        this.dof[vertex] = dof;
    }
    public override void SetDof(int n, int dof)
    {
        this.dof[9] = dof;
    }

    public override ILocalMatrix MatrixStiff { get; set; }
    public override ILocalMatrix MatrixMass { get; set; }



    public HierarchicalTriangleThirdDegree()
    {
        Basis = [new HierarchicalBasis1(this), new  HierarchicalBasis2(this), new HierarchicalBasis3(this),
                 new HierarchicalBasis4(this), new HierarchicalBasis5(this), new HierarchicalBasis6(this),
                 new HierarchicalBasis7(this), new HierarchicalBasis8(this),new HierarchicalBasis9(this),
                 new HierarchicalBasis10(this)
        ];


        MatrixStiff = new LocalMatrix(10);
        MatrixMass  = new LocalMatrix(10);
        dof         =         new int[10];
    }

    protected class HierarchicalBasis1 : BasisFunction
    {
        public HierarchicalBasis1(IFiniteElementWithNumericIntegration _element) { Element = _element; }
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];
            var mesh2d = (IMesh2D)Element.Mesh;
            l[0] = -1;
            l[1] = -1;
            return l.AsSpan();
        }
        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) => 1 - coords[0] - coords[1];
    }
    protected class HierarchicalBasis2 : BasisFunction
    {
        public HierarchicalBasis2(IFiniteElementWithNumericIntegration _element) { Element = _element; }
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];
            l[0] = 1;
            l[1] = 0;

            return l.AsSpan();
        }
        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) => coords[0];
    }
    protected class HierarchicalBasis3 : BasisFunction
    {
        public HierarchicalBasis3(IFiniteElementWithNumericIntegration _element) { Element = _element; }
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];
            l[0] = 0;
            l[1] = 1;
            return l.AsSpan();
        }
        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) => coords[1];
    }

    protected class HierarchicalBasis4 : BasisFunction
    {
        public HierarchicalBasis4(IFiniteElementWithNumericIntegration _element) { Element = _element; }
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];
            l[0] = 1 - 2 * coords[0] - coords[1];
            l[1] = -coords[0];

            return l.AsSpan();
        }

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) => (1 - coords[0] - coords[1]) * coords[0];
    }
    protected class HierarchicalBasis5 : BasisFunction
    {
        public HierarchicalBasis5(IFiniteElementWithNumericIntegration _element) { Element = _element; }

        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];
            l[0] = coords[1];
            l[1] = coords[0];

            return l.AsSpan();
        }

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) => coords[0] * coords[1];
    }
    protected class HierarchicalBasis6 : BasisFunction
    {
        public HierarchicalBasis6(IFiniteElementWithNumericIntegration _element) { Element = _element; }

        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];

            var mesh2d = (IMesh2D)Element.Mesh;
            l[0] = -coords[1];
            l[1] = 1 - coords[0] - 2 * coords[1];

            return l.AsSpan();
        }

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) => coords[1] * (1 - coords[0] - coords[1]);
    }

    protected class HierarchicalBasis7 : BasisFunction
    {
        public HierarchicalBasis7(IFiniteElementWithNumericIntegration _element){ Element = _element; }

        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];
            l[0] =
                1 
                -6 * coords[0] 
                -2 * coords[1] 
                +6 * coords[0] * coords[0] 
                +6 * coords[0] * coords[1] 
                +coords[1] * coords[1];
            l[1] =
                -2 * coords[0] 
                +3 * coords[0] * coords[0] 
                +2 * coords[0] * coords[1];
            return l.AsSpan();
        }
        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) =>
            (1 - coords[0] - coords[1]) * coords[0] *
            (1 - coords[0] - coords[1] - coords[0]);
    }
    protected class HierarchicalBasis8 : BasisFunction
    {
        public HierarchicalBasis8(IFiniteElementWithNumericIntegration _element) { Element = _element; }

        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];
            l[0] =
                2 * coords[0] * coords[1] 
                -coords[1] * coords[1];
            l[1] =
                coords[0] * coords[0] 
                -2 * coords[0] * coords[1];


            return l.AsSpan();
        }

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) =>
            coords[0] *
            coords[1] *
            (coords[0] - coords[1]);
    }
    protected class HierarchicalBasis9negative : BasisFunction
    {
        public HierarchicalBasis9negative(IFiniteElementWithNumericIntegration _element) { Element = _element; }

        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];
            l[0] =
                -2 * coords[1] 
                +2 * coords[0] * coords[1] 
                +3 * coords[1] * coords[1];
            l[1] =
                1 
                -2 * coords[0] 
                -6 * coords[1] 
                +coords[0] * coords[0] 
                +6 * coords[0] * coords[1] 
                +6 * coords[1] * coords[1];

            

            return l.AsSpan();
        }

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) =>
            (1 - coords[0] - coords[1]) *
            coords[1] *
            (1 - coords[0] - coords[1] - coords[1]);
    }

    protected class HierarchicalBasis7negative : BasisFunction
    {
        public HierarchicalBasis7negative(IFiniteElementWithNumericIntegration _element) { Element = _element; }

        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];
            l[0] =
                1
                - 6 * coords[0]
                - 2 * coords[1]
                + 6 * coords[0] * coords[0]
                + 6 * coords[0] * coords[1]
                + coords[1] * coords[1];
            l[1] =
                -2 * coords[0]
                + 3 * coords[0] * coords[0]
                + 2 * coords[0] * coords[1];

            l[0] = -l[0];
            l[1] = -l[1];

            return l.AsSpan();
        }

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) =>
            -((1 - coords[0] - coords[1]) * coords[0] *
            (1 - coords[0] - coords[1] - coords[0]));
    }
    protected class HierarchicalBasis8negative : BasisFunction
    {
        public HierarchicalBasis8negative(IFiniteElementWithNumericIntegration _element) { Element = _element; }

        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];
            l[0] =
                2 * coords[0] * coords[1]
                - coords[1] * coords[1];
            l[1] =
                coords[0] * coords[0]
                - 2 * coords[0] * coords[1];

            l[0] = -l[0];
            l[1] = -l[1];

            return l.AsSpan();
        }

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) =>
            -(coords[0] *
            coords[1] *
            (coords[0] - coords[1]));
    }
    protected class HierarchicalBasis9 : BasisFunction
    {
        public HierarchicalBasis9(IFiniteElementWithNumericIntegration _element) { Element = _element; }

        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];
            l[0] =
                -2 * coords[1]
                + 2 * coords[0] * coords[1]
                + 3 * coords[1] * coords[1];
            l[1] =
                1
                - 2 * coords[0]
                - 6 * coords[1]
                + coords[0] * coords[0]
                + 6 * coords[0] * coords[1]
                + 6 * coords[1] * coords[1];

            l[0] = -l[0];
            l[1] = -l[1];

            return l.AsSpan();
        }

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) =>
            -((1 - coords[0] - coords[1]) *
            coords[1] *
            (1 - coords[0] - coords[1] - coords[1]));
    }

    protected class HierarchicalBasis10 : BasisFunction
    {
        public HierarchicalBasis10(IFiniteElementWithNumericIntegration _element) { Element = _element; }
        public override ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
        {
            double[] l = new double[2];

            l[0] =
                coords[1] 
                -2 * coords[0] * coords[1] 
                -coords[1] * coords[1];
            l[1] =
                coords[0] 
                -coords[0] * coords[0] 
                -2 * coords[0] * coords[1];

            return l.AsSpan();
        }

        public override ReadOnlySpan<IBasisFunction> Diff() => throw new NotImplementedException();
        public override double Value(ReadOnlySpan<double> coords) =>
            coords[0] *
            coords[1] *
            (1 - coords[0] - coords[1]);
    }


    public override ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda) => CalculateStiffnessNumeric(lambda);
    public override ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma) => CalculateMassNumeric(gamma);
    public override ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta) => LocalRightPart(function, beta);

    public override bool SharedJacobian => true;
    public override double Jacobian(ReadOnlySpan<double> coords)
    {
        var mesh2D = (IMesh2D)Mesh;
        CylindricalCoordinateSystem cylindricalCoordinate = new CylindricalCoordinateSystem(45.0 / 180 * Math.PI);
        double MasterJac = 0.0;



        if (SharedJacobian)
        {
            MasterJac =
               ((mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) * (mesh2D[Vertex[2]].Y - mesh2D[Vertex[0]].Y) -
               (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y) * (mesh2D[Vertex[2]].X - mesh2D[Vertex[0]].X));

        }
        else
        {
            var GlobalCoords = ToGlobal(coords);
            MasterJac =
               ((mesh2D[Vertex[1]].X - mesh2D[Vertex[0]].X) * (mesh2D[Vertex[2]].Y - mesh2D[Vertex[0]].Y) -
               (mesh2D[Vertex[1]].Y - mesh2D[Vertex[0]].Y) * (mesh2D[Vertex[2]].X - mesh2D[Vertex[0]].X)) *
               cylindricalCoordinate.Jacobian(new Vector2D(GlobalCoords[0], GlobalCoords[1]));
        }

        return MasterJac;

    }
}
