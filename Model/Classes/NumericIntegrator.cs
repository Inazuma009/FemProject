using Model.Api;
using Telma;

namespace Model.Classes;

// Изначально задумывался как общий интегратор, но является костылем,
// используемым только для полярных треугольников
// В целом сам элемент может не содержать Calculate*() методов, если реализовать такой подход
// Можно было бы сделать совсем общим, но для этого нужно иметь более гибкий CoordinateSystem
public static class NumericIntegrator2D
{
    // Не должен быть шаблоном, но перелопачивать архитектуру под конец семестра уже глупо
    public static ILocalMatrix CalculateLocalStiffness<T>(
        T element,
        Func<ReadOnlySpan<double>, double> lambda
    )
        where T : IFiniteElementWithNumericIntegration, IMasterElementAccessor
    {
        int n = element.DOF.Length;
        var stiffness = new LocalMatrix(n);

        var masterCs = element.MasterElementCoordinateSystem;
        var meshCs = ((IMesh2D)element.Mesh).CoordinateSystem;

        var masterInvJ = masterCs.InverseJacoby();

        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j <= i; j++)
            {
                var value = 0.0;
                foreach (var q in element.Quadrature)
                {
                    var ep = q.p; // master element-space point
                    var mp = masterCs.ToGlobal(new(ep)); // mesh-space point
                    var invJ = Multiply2D(masterInvJ, meshCs.InverseJacoby(mp.As2D()));
                    var gradPhiI = element.Basis[i].Diff(ep);
                    var gradPhiJ = element.Basis[j].Diff(ep);

                    // product = grad(phi_i)^T * J^(-T) * J(-1) * grad(phi_j)
                    var product = (
                        (invJ[0, 0] * invJ[0, 0] + invJ[1, 0] * invJ[1, 0]) * gradPhiI[0] +
                        (invJ[0, 0] * invJ[0, 1] + invJ[1, 0] * invJ[1, 1]) * gradPhiI[1]
                    ) * gradPhiJ[0] + (
                        (invJ[0, 1] * invJ[0, 1] + invJ[1, 1] * invJ[1, 1]) * gradPhiI[1] +
                        (invJ[0, 0] * invJ[0, 1] + invJ[1, 0] * invJ[1, 1]) * gradPhiI[0]
                    ) * gradPhiJ[1];

                    var jacobian = Math.Abs(1 / Det2D(invJ));

                    value += lambda(mp.AsSpan()) * product * jacobian * q.w;
                }
                stiffness[i, j] = value;
                stiffness[j, i] = value;
            }
        }
        return stiffness;
    }

    // Не должен быть шаблоном, но перелопачивать архитектуру под конец семестра уже глупо
    public static LocalMatrix CalculateLocalMass<T>(
        T element,
        Func<ReadOnlySpan<double>, double> gamma
    )
        where T : IFiniteElementWithNumericIntegration, IMasterElementAccessor
    {
        int n = element.DOF.Length;
        var mass = new LocalMatrix(n);

        var masterCs = element.MasterElementCoordinateSystem;
        var meshCs = ((IMesh2D)element.Mesh).CoordinateSystem;

        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j <= i; j++)
            {
                var value = 0.0;
                foreach (var q in element.Quadrature)
                {
                    var ep = FromSpan(q.p); // master element-space point
                    var mp = masterCs.ToGlobal(ep).As2D(); // mesh-space point
                    var phiI = element.Basis[i].Value(q.p);
                    var phiJ = element.Basis[j].Value(q.p);
                    var jacobian = Math.Abs(masterCs.Jacobian(ep) * meshCs.Jacobian(mp)); // FIXME: may be optimized (by IsConstant)
                    value += gamma(mp.AsSpan()) * phiI * phiJ * jacobian * q.w;
                }
                mass[i, j] = value;
                mass[j, i] = value;
            }
        }
        return mass;
    }

    // Не должен быть шаблоном, но перелопачивать архитектуру под конец семестра уже глупо
    public static void CalculateLocalLoad<T>(
        T element,
        Func<ReadOnlySpan<double>, double> source,
        Span<double> load
    )
        where T : IFiniteElementWithNumericIntegration, IMasterElementAccessor
    {
        int n = element.DOF.Length;
        var masterCs = element.MasterElementCoordinateSystem;
        var meshCs = ((IMesh2D)element.Mesh).CoordinateSystem;

        for (int j = 0; j < n; j++)
        {
            var value = 0.0;
            foreach (var q in element.Quadrature)
            {
                var ep = FromSpan(q.p); // master element-space point
                var mp = masterCs.ToGlobal(ep).As2D(); // mesh-space point
                var psiJ = element.Basis[j].Value(ep.AsSpan());
                var jacobian = Math.Abs(masterCs.Jacobian(ep) * meshCs.Jacobian(mp));
                value += source(mp.AsSpan()) * psiJ * q.w * jacobian;
            }
            load[j] = value;
        }
    }

    // Костыль, JacobyMatrix лучше быть классом (с ленивыми вычисления)
    private static double[,] Multiply2D(double[,] a, double[,] b) => new[,]
    {
        {
            a[0, 0] * b[0, 0] + a[0, 1] * b[1, 0],
            a[0, 0] * b[0, 1] + a[0, 1] * b[1, 1]
        },
        {
            a[1, 0] * b[0, 0] + a[1, 1] * b[1, 0],
            a[1, 0] * b[0, 1] + a[1, 1] * b[1, 1]
        }
    };

    // Костыль, JacobyMatrix лучше быть классом (с ленивыми вычисления)
    private static double Det2D(double[,] a) =>
        a[0, 0] * a[1, 1] - a[0, 1] * a[1, 0];

    // Костыль X)
    private static Vector2D FromSpan(ReadOnlySpan<double> v) => v.Length switch
    {
        0 => Vector2D.Zero,
        1 => new(v[0], 0),
        _ => new(v)
    };
}
