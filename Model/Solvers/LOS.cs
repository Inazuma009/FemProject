using Model.Api;

namespace Model.Solvers;

public sealed class LOS : ISolver
{
    // FIXME: Эти поля никогда не инициализируются, должны ли они быть полями в целом?
    private double[] ax;
    double[] r;
    double[] rl;
    double[] rl2;
    double[] z;
    double[] p;
    double[] item;

    double b = 0.0;
    double a = 0.0;
    double q = 0.0;
    public Span<double> Ax => ax;
    public Span<double> R => r; //Вектор невязки
    public Span<double> RL1 => rl;
    public Span<double> RL2 => rl2;

    public Span<double> Z => z; //Вектор спуска
    public Span<double> P => p; //Вектор спуска
    public Span<double> Item => item;

    public required IGlobalMatrix Matrix { get; init; }
    public required IFactorization Factorization { get; init; }
    private void EnsureBuffers()
    {
        int n = Matrix.Size;

        if (ax is null || ax.Length != n) ax = new double[n];
        if (r is null || r.Length != n) r = new double[n];
        if (rl is null || rl.Length != n) rl = new double[n];
        if (rl2 is null || rl2.Length != n) rl2 = new double[n];
        if (z is null || z.Length != n) z = new double[n];
        if (p is null || p.Length != n) p = new double[n];
        if (item is null || item.Length != n) item = new double[n];
    }
    double scalarP = 0.0;

    public (double residual, int iterations) Solve(ReadOnlySpan<double> RightPart, Span<double> solution, double eps = 1E-10, int maxiter = 1000)
    {
        EnsureBuffers();
        if (RightPart.Length != Matrix.Size || solution.Length != Matrix.Size)
            throw new ArgumentException("RightPart/solution length must equal matrix Size");

        int res_k = 0;
        double norm = RightPart.Norm();

        Matrix.MultVec(solution, Ax);
        for (int i = 0; i < Matrix.Size; ++i)
        {
            R[i] = RightPart[i] - Ax[i];
        }

        Factorization.LMult(R, Item);
        Factorization.UMult(Item, Z);
        Matrix.MultVec(Z, P);
        Factorization.LMult(P, Item);

        for (int kk = 0; kk < maxiter; ++kk)
        {
            scalarP = Item.ScalarDot(Item);

            if (scalarP < eps) throw new DivideByZeroException("divide by zero!!");
            a = Item.ScalarDot(R) / scalarP;

            for (int i = 0; i < Matrix.Size; ++i)
            {
                solution[i] = solution[i] + a * Z[i];
                R[i] = R[i] - a * Item[i];
            }

            Factorization.UMult(R, RL1);
            Matrix.MultVec(RL1, Ax);
            Factorization.LMult(Ax, RL2);

            b = Item.ScalarDot(RL2) / scalarP;

            for (int i = 0; i < Matrix.Size; ++i)
            {
                Z[i] = RL1[i] - b * Z[i];
                Item[i] = RL2[i] - b * Item[i];
            }

            q = R.Norm();
            res_k = kk;
            if (q < eps * norm) break;

        }
        return (q, res_k);
    }
    public void Dispose() { }
}
