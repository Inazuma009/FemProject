namespace Model.Api;

public interface IFactorization : IMatrix
{
    void LMult(ReadOnlySpan<double> to, Span<double> res);
    void UMult(ReadOnlySpan<double> to, Span<double> res);

    public int[] ig { get; set; }
    public int[] jg { get; set; }
    public double[] GglLu { get; set; }
    public double[] GguLu { get; set; }
    public double[] DiLu { get; set; }

}
public interface IFactorizationBuilder
{
    IFactorization CreateFactorization(IGlobalMatrix matrix);
}

public interface ISolver : IDisposable
{
    IGlobalMatrix Matrix { get; init; }
    IFactorization Factorization { get; init; }

    (double residual, int iterations) Solve(ReadOnlySpan<double> RightPart, Span<double> solution, double eps = 1e-10, int maxiter = 1000);
}
