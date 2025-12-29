using Model.Api;
using Model.Api.Util;
using Model.Basis;
using Model.Classes;
using Model.Extra;
using Telma;

namespace Model.FiniteElements.Triangle.HierarchicalCore;

// Сам по себе треугольник не является полярным, он отвязан от системы координат
public sealed class HierarchicalQuadraticTrianglePolar : NumericTriangleElement
{
    // Это должно быть в базовом элементе (как в MERGEPROJECT)
    public HierarchicalQuadraticTrianglePolar()
    {
        dof = new int[6];
    }

    public override int NumberOfDofOnVertex => 1;
    public override int NumberOfDofOnEdge => 1;
    public override int NumberOfDofOnElement => 0;

    public override IBasisFunction[] Basis { get; } = [
        TriangleBasis.L1,
        TriangleBasis.L2,
        TriangleBasis.L3,
        TriangleBasis.L1L2,
        TriangleBasis.L2L3,
        TriangleBasis.L3L1
    ];

    public override IEnumerable<(double[] p, double w)> Quadrature => OurQuadratures.TriangleOrder6();

    public override void SetDof(int vertex, int n, int dof)
    {
        if (n != 0) throw new IndexOutOfRangeException();
        if (0 > vertex || vertex >= 3) throw new IndexOutOfRangeException();
        this.dof[vertex] = dof;
    }

    public override void SetDof((int i, int j) edge, int n, int dof)
    {
        if (n != 0) throw new IndexOutOfRangeException();
        var index = this.GetLocalEdgeIndex(edge);
        if (index == -1) throw new IndexOutOfRangeException();
        this.dof[3 + index] = dof;
    }

    public override void SetDof(int n, int dof) => throw new NotSupportedException();

    

    // Мусор наследования (я вычищал NumericTriangle в MERGEPROJECT, но эта ветка более старая):
    public override bool SharedJacobian => throw new NotImplementedException();
    public override IBasisFunction[] BasisLocal => throw new NotImplementedException();
    public override ILocalMatrix MatrixStiff { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    public override ILocalMatrix MatrixMass { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    // Это не должно быть частью элемента
    public override ILocalMatrix CalculateMassNumeric(Func<ReadOnlySpan<double>, double> gamma) => NumericIntegrator2D.CalculateLocalMass(this, gamma);
    public override ILocalMatrix CalculateStiffnessNumeric(Func<ReadOnlySpan<double>, double> lambda) => NumericIntegrator2D.CalculateLocalStiffness(this, lambda);
    public override ReadOnlySpan<double> LocalRightPart(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> _)
    {
        double[] load = new double[DOF.Length];
        NumericIntegrator2D.CalculateLocalLoad(this, function, load);
        return load;
    }
}

public sealed class QuadraticEdge : NumericEdgeElement
{
    // Это должно быть в базовом элементе (как в MERGEPROJECT)
    public QuadraticEdge()
    {
        dof = new int[3];
    }

    public override int NumberOfDofOnEdge => 1;
    public override int NumberOfDofOnVertex => 1;

    public override IBasisFunction[] Basis { get; } = [
        SegmentBasis.N1,
        SegmentBasis.N2,
        SegmentBasis.N1N2
    ];

    public override IEnumerable<(double[] p, double w)> Quadrature => OurQuadratures.SegmentGaussOrder7();

    public override void SetDof(int vertex, int n, int dof)
    {
        if (n != 0) throw new IndexOutOfRangeException();
        if (0 > vertex || vertex >= 2) throw new IndexOutOfRangeException();
        this.dof[vertex] = dof;
    } 
    public override void SetDof((int i, int j) edge, int n, int dof)
    {
        if (n != 0) throw new NotSupportedException();
        if (edge != Edges.First().Sorted()) throw new IndexOutOfRangeException();
        this.dof[^1] = dof;
    }
    public override void SetDof(int n, int dof) => throw new NotSupportedException();

    // Мусор наследования:
    public override ILocalMatrix MatrixBoundary { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    public override bool SharedJacobian => throw new NotImplementedException();
    public override ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda) => throw new NotSupportedException();
    public override double Jacobian(ReadOnlySpan<double> coords) => MasterElementCoordinateSystem.Jacobian();

    // Это не должно быть частью элемента 
    public override ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma) => NumericIntegrator2D.CalculateLocalMass(this, gamma);
    public override ReadOnlySpan<double> LocalRightPart(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta)
    {
        double[] load = new double[DOF.Length];
        // FIXME: Может сломаться, в интеграторе обозначено, что beta берется от точки в глобальной системе координат, но при этом в комментариях Problem
        // Описано, что это функция в локальных координатах элемента
        NumericIntegrator2D.CalculateLocalLoad(this, (p) => function(p) * beta(p), load);
        return load;
    }
}
