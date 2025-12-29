using System;
using System.Collections.Generic;
using System.Text;
using Model.Api;

namespace Model.FiniteElements.Triangle;

public abstract class NumericEdgeElement : BoundaryElement, IFiniteElementWithNumericIntegration
{
    public abstract IEnumerable<(double[] p, double w)> Quadrature { get; }
    public abstract double Jacobian(ReadOnlySpan<double> coords);

    public ILocalMatrix CalculateStiffnessNumeric(Func<ReadOnlySpan<double>, double> lambda) => throw new NotSupportedException();
    public ILocalMatrix CalculateMassNumeric(Func<ReadOnlySpan<double>, double> gamma) => throw new NotSupportedException();

    public override ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma) => CalculateMassBoundary(gamma);
    public override ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta) => LocalRightPart(function, beta);

    public ILocalMatrix CalculateMassBoundary(Func<ReadOnlySpan<double>, double> beta)
    {

        for (int i = 0; i < Basis.Length; i++)
            for (int j = 0; j < Basis.Length; j++)
            {
                MatrixBoundary[i, j] = 0;
                foreach (var q in Quadrature)
                {
                    Span<double> QuadraGlobal = ToGlobal(q.p).ToArray();
                    var f1 = Basis[i].Value(q.p);
                    var f2 = Basis[j].Value(q.p);
                    MatrixBoundary[i, j] += f1 * f2 * q.w * beta(QuadraGlobal) * Math.Abs(Jacobian(q.p));

                }
            }
        return MatrixBoundary;
    }

    public virtual ReadOnlySpan<double> LocalRightPart(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta)
    {
        Span<double> LocalRes = new double[Basis.Length];
        for (int i = 0; i < Basis.Length; ++i)
        {
            LocalRes[i] = 0;
            foreach (var q in Quadrature)
            {
                var Ja = Math.Abs(Jacobian(q.p));

                Span<double> QuadraGlobal = ToGlobal(q.p).ToArray();

                var Func = function(QuadraGlobal);
                var Beta = beta(QuadraGlobal);
                var QBasis = Basis[i].Value(q.p);
                LocalRes[i] += Beta * Func * QBasis * q.w * Ja;
            }
        }
        return LocalRes;
    }
    public abstract bool SharedJacobian { get; }
}
