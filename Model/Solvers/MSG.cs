using Model.Api;

namespace Model.Solvers;

public sealed class MSG : ISolver
{
    // FIXME: Эти поля никогда не инициализируются, должны ли они быть полями в целом?
    double[] ax;
    double[] r;
    double[] rl;
    double[] z;
    double[] item;

    double b = 0.0;
    double a = 0.0;
    double q = 0.0;


    public Span<double> Ax => ax;
    public Span<double> R => r; //Вектор невязки
    public Span<double> RL => rl; //Вектор невязки
    public Span<double> Z => z; //Вектор спуска
    public Span<double> Item => item;

    public required IGlobalMatrix Matrix { get; init; }
    public required IFactorization Factorization { get; init; }
    private void EnsureBuffers()
    {
        int n = Matrix.Size;

        if (ax is null || ax.Length != n) ax = new double[n];
        if (r is null || r.Length != n) r = new double[n];
        if (rl is null || rl.Length != n) rl = new double[n];
        if (z is null || z.Length != n) z = new double[n];
        if (item is null || item.Length != n) item = new double[n];
    }
    double scalarAX = 0.0;

    public (double residual, int iterations) Solve(ReadOnlySpan<double> RightPart, Span<double> solution, double eps = 1E-30, int maxiter = 1000)
    {
        EnsureBuffers();
        if (RightPart.Length != Matrix.Size || solution.Length != Matrix.Size)
            throw new ArgumentException("RightPart/solution length must equal matrix Size");



        int res_k = 0;
        double norm = RightPart.Norm();

        if (norm < 1e-20)
        {
            solution.Fill(0);
            return (0.0, 0);
        }

        Matrix.MultVec(solution, Ax);
        for (int i = 0; i < Matrix.Size; ++i)
        {
            R[i] = RightPart[i] - Ax[i];
        }
        Factorization.LMult(R, Item);
        Factorization.UMult(Item, Z);

        for (int kk = 0; kk < maxiter; ++kk)
        {
            Matrix.MultVec(Z, Ax);
            Factorization.LMult(R, Item);
            Factorization.UMult(Item, RL);
            b = RL.ScalarDot(R);

            scalarAX = Ax.ScalarDot(Z);
            //if (scalarAX < eps || b < eps) throw new DivideByZeroException("Divided by zero!");
            a = b / scalarAX;
            for (int i = 0; i < Matrix.Size; ++i)
            {
                solution[i] = solution[i] + a * Z[i];
                R[i] = R[i] - a * Ax[i];
            }
            Factorization.LMult(R, Item);
            Factorization.UMult(Item, RL);

            b = RL.ScalarDot(R) / b;

            for (int i = 0; i < Matrix.Size; ++i)
            {
                Z[i] = RL[i] + b * Z[i];
            }
            q = R.Norm();
            res_k = kk;
            if (q < eps * norm) break;
        }
        return (q, res_k);
    }
    public void Dispose() { }
}
