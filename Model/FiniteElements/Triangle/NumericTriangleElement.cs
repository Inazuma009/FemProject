using Model.Api;
using Model.FiniteElements.Triangle;

public abstract class NumericTriangleElement : TriangleElement, IFiniteElementWithNumericIntegration
{
    public abstract IEnumerable<(double[] p, double w)> Quadrature { get; }

    public override ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda) => CalculateStiffnessNumeric(lambda);
    public override ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma) => CalculateMassNumeric(gamma);
    public override ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta) => LocalRightPart(function, beta);

    public virtual ILocalMatrix CalculateStiffnessNumeric(Func<ReadOnlySpan<double>, double> lambda)
    {
        var Mesh2D = (IMesh2D)this.Mesh;
        var A = Mesh2D[this.Vertex[0]];
        var B = Mesh2D[this.Vertex[1]];
        var C = Mesh2D[this.Vertex[2]];

        double dx_dksi = B.X - A.X;
        double dx_dnu = C.X - A.X;
        double dy_dksi = B.Y - A.Y;
        double dy_dnu = C.Y - A.Y;

        double det_J = dx_dksi * dy_dnu - dx_dnu * dy_dksi;

        double dksi_dx = dy_dnu / det_J;
        double dksi_dy = -dx_dnu / det_J;
        double dnu_dx = -dy_dksi / det_J;
        double dnu_dy = dx_dksi / det_J;

        double J1 = dksi_dx * dksi_dx + dksi_dy * dksi_dy;
        double J2 = dksi_dx * dnu_dx + dksi_dy * dnu_dy;
        double J3 = dnu_dx * dksi_dx + dksi_dy * dnu_dy;
        double J4 = dnu_dx * dnu_dx + dnu_dy * dnu_dy;

        double G11 = J1;
        double G12 = J2;
        double G21 = J3;
        double G22 = J4;

        if (SharedJacobian)
        {
            for (int i = 0; i < Basis.Length; i++)
                for (int j = 0; j < Basis.Length; j++)
                {
                    MatrixStiff[i, j] = 0;
                    foreach (var q in Quadrature)
                    {
                        Span<double> QuadraGlobal = ToGlobal(q.p).ToArray();
                        var f1 = Basis[i].Diff(q.p);
                        var f2 = Basis[j].Diff(q.p);
                        double PSIJ12 = G11 * f2[0] + G12 * f2[1];
                        double PSIJ34 = G21 * f2[0] + G22 * f2[1];

                        MatrixStiff[i, j] += (f1[0] * PSIJ12 + f1[1] * PSIJ34) * q.w * lambda(QuadraGlobal);
                    }
                    MatrixStiff[i, j] *= Math.Abs(Jacobian([]));
                }
        }
        else
        {
            for (int i = 0; i < Basis.Length; i++)
                for (int j = 0; j < Basis.Length; j++)
                {
                    MatrixStiff[i, j] = 0;
                    foreach (var q in Quadrature)
                    {
                        Span<double> QuadraGlobal = ToGlobal(q.p).ToArray();
                        var f1 = Basis[i].Diff(q.p);
                        var f2 = Basis[j].Diff(q.p);
                        double PSIJ12 = G11 * f2[0] + G12 * f2[1];
                        double PSIJ34 = G21 * f2[0] + G22 * f2[1];
                        MatrixStiff[i, j] += (f1[0] * PSIJ12 + f1[1] * PSIJ34) * q.w * lambda(QuadraGlobal) * Math.Abs(Jacobian(q.p));
                    }
                }
        }
        return MatrixStiff;
    }

    public virtual ILocalMatrix CalculateMassNumeric(Func<ReadOnlySpan<double>, double> gamma)
    {
        if (SharedJacobian)
        {
            for (int i = 0; i < Basis.Length; i++)
                for (int j = 0; j < Basis.Length; j++)
                {
                    MatrixMass[i, j] = 0;
                    foreach (var q in Quadrature)
                    {
                        Span<double> QuadraGlobal = ToGlobal(q.p).ToArray();
                        var f1 = Basis[i].Value(q.p);
                        var f2 = Basis[j].Value(q.p);
                        MatrixMass[i, j] += f1 * f2 * q.w * gamma(QuadraGlobal);
                    }
                    MatrixMass[i, j] *= Math.Abs(Jacobian([]));
                }
        }
        else
        {
            for (int i = 0; i < Basis.Length; i++)
                for (int j = 0; j < Basis.Length; j++)
                {
                    MatrixMass[i, j] = 0;
                    foreach (var q in Quadrature)
                    {
                        Span<double> QuadraGlobal = ToGlobal(q.p).ToArray();
                        var f1 = Basis[i].Value(q.p);
                        var f2 = Basis[j].Value(q.p);
                        MatrixMass[i, j] += f1 * f2 * q.w * gamma(QuadraGlobal) * Math.Abs(Jacobian(q.p));
                    }
                }
        }
        return MatrixMass;
    }

    public virtual ReadOnlySpan<double> LocalRightPart(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta)
    {
        double[] funkValue = new double[Basis.Length];

        for (int i = 0; i < Basis.Length; i++)
        {
            funkValue[i] = 0;

            if (SharedJacobian)
            {
                foreach (var q in Quadrature)
                {
                    Span<double> QuadraGlobal = ToGlobal(q.p).ToArray();
                    funkValue[i] += function(QuadraGlobal) * Basis[i].Value(q.p) * q.w;
                }
                funkValue[i] *= Math.Abs(Jacobian([]));
            }
            else
            {
                foreach (var q in Quadrature)
                {
                    Span<double> QuadraGlobal = ToGlobal(q.p).ToArray();
                    funkValue[i] += function(q.p) * Basis[i].Value(q.p) * q.w * Math.Abs(Jacobian(q.p));
                }
            }
        }
        return funkValue.AsSpan();
    }

    public virtual double Jacobian(ReadOnlySpan<double> coords) => MasterElementCoordinateSystem.Jacobian(new(coords));
    public abstract bool SharedJacobian { get; }
}
