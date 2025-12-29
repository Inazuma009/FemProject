using Model.Api;

namespace Model.Solvers;

public class LUBuilder : IFactorizationBuilder
{
    public IFactorization CreateFactorization(IGlobalMatrix matrix)
    {
        if (matrix is not RowColSparseMatrix sparseMatrix)
            throw new ArgumentException("Bad matrix type", nameof(matrix));

        var factorization = new LU(sparseMatrix);

        for (int k = 0; k < sparseMatrix.Size; ++k)
        {
            double sumD = 0.0;

            for (int i = sparseMatrix.IG[k]; i < sparseMatrix.IG[k + 1]; ++i)
            {
                double sumLU1 = 0.0;
                double sumLU2 = 0.0;
                for (int j = sparseMatrix.IG[k]; j < i; j++)
                {
                    int comparison = sparseMatrix.IG[sparseMatrix.JG[i]];
                    while (comparison < sparseMatrix.IG[sparseMatrix.JG[i] + 1])
                    {
                        if (sparseMatrix.JG[j] == sparseMatrix.JG[comparison])
                        {
                            sumLU1 += factorization.GglLu[j] * factorization.GguLu[comparison];
                            sumLU2 += factorization.GglLu[comparison] * factorization.GguLu[j];
                        }
                        comparison++;
                    }
                }
                double d = factorization.DiLu[sparseMatrix.JG[i]];
                if (!double.IsFinite(d) || Math.Abs(d) < 1e-30)
                    throw new ArithmeticException($"Bad diagonal in ILU: DiLu[{sparseMatrix.JG[i]}]={d}");

                factorization.GglLu[i] = (factorization.GglLu[i] - sumLU1) / factorization.DiLu[sparseMatrix.JG[i]];
                factorization.GguLu[i] -= sumLU2;
                sumD += factorization.GglLu[i] * factorization.GguLu[i];
            }
            factorization.DiLu[k] -= sumD;
            if (!double.IsFinite(factorization.DiLu[k]) || Math.Abs(factorization.DiLu[k]) < 1e-30)
                throw new ArithmeticException($"Bad diagonal after ILU: DiLu[{k}]={factorization.DiLu[k]}");
        }
        return factorization;
    }
}

public class LU : IFactorization
{
    public int Size => DiLu.Length;

    internal LU(RowColSparseMatrix matrix)
    {
        ig = matrix.IG;
        jg = matrix.JG;
        GglLu = (double[])matrix.GGL.Clone();
        GguLu = (double[])matrix.GGL.Clone();
        DiLu = (double[])matrix.DI.Clone();
    }

    public int[] ig { get; set; }
    public int[] jg { get; set; }
    public double[] GglLu { get; set; }
    public double[] GguLu { get; set; }
    public double[] DiLu { get; set; }

    public void LMult(ReadOnlySpan<double> to, Span<double> res)
    {

        to.CopyTo(res);
        for (int i = 0; i < res.Length; ++i)
        {
            double sum = 0.0;
            for (int k = ig[i]; k < ig[i + 1]; ++k)
            {
                sum += GglLu[k] * res[jg[k]];
            }
            res[i] -= sum;
        }
    }
    public void UMult(ReadOnlySpan<double> to, Span<double> res)
    {

        to.CopyTo(res);
        for (int i = res.Length - 1; i >= 0; --i)
        {
            double d = DiLu[i];
            if (d == 0) throw new ArithmeticException($"Bad diagonal in U: DiLu[{i}]=0");

            res[i] /= d;
            for (int k = ig[i]; k < ig[i + 1]; ++k)
                res[jg[k]] -= res[i] * GguLu[k]; // важно: GguLu, и правим res, не to
        }
    }
}
