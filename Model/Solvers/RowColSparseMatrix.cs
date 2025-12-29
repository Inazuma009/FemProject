using System.Composition;
using System.Threading;
using Model.Api;

namespace Model.Solvers;

[Export(typeof(IMatrixCreator))]
[ExportMetadata(nameof(MatrixDescriptorMetadata.Name), nameof(RowColSparseMatrix))]
[ExportMetadata(nameof(MatrixDescriptorMetadata.IsSparse), true)]
public class RowColSparseMatrixCreator : IMatrixCreator
{
    public IGlobalMatrix CreateGlobalMatrix(IList<HashSet<int>> neighbors) => new RowColSparseMatrix((List<HashSet<int>>)neighbors);
}

public class RowColSparseMatrix : IGlobalMatrix
{
    public void AddLocalMatrix(ILocalMatrix matrix, ReadOnlySpan<int> indices)
    {

        int m = indices.Length;
        if (matrix.Size != m)
            throw new ArgumentException("matrix.Size должен быть равен  indices.Length");

        for (int i = 0; i < m; i++)
        {
            int gi = indices[i];
            if ((uint)gi >= (uint)Size) throw new IndexOutOfRangeException($"global index {gi} out of [0..{Size - 1}]");
            DI[gi] += matrix[i, i];
        }

        for (int i = 0; i < m; i++)
        {
            int gi = indices[i];

            for (int lj = 0; lj < m; lj++)
            {
                int gj = indices[lj];
                if (gi == gj) continue;

                // кладём только в (row=max, col=min)
                if (gi > gj)
                {
                    int k = FindPositionInRow(row: gi, col: gj);
                    GGL[k] += matrix[i, lj];
                }
            }
        }
    }
    public void MultVec(ReadOnlySpan<double> vec, Span<double> res)
    {
        if (vec.Length != Size || res.Length != Size)
            throw new ArgumentException("vec/res length must equal matrix Size");

        res.Clear();

        for (int i = 0; i < Size; ++i)
        {
            res[i] += DI[i] * vec[i];
            for (int k = IG[i]; k < IG[i + 1]; ++k)
            {
                int j = JG[k];
                double a = GGL[k];
                res[i] += a * vec[j];
                res[j] += a * vec[i];
            }
        }
    }
    public int Size => DI.Length;

    public RowColSparseMatrix(List<HashSet<int>> neighbors)
    {
        (IG, JG) = MeshAssistant.GenerateIGJG(neighbors);
        DI = new double[IG.Length - 1];
        GGL = new double[IG[^1]];
    }
    private int FindPositionInRow(int row, int col)
    {
        int start = IG[row];
        int end = IG[row + 1];

        int pos = Array.BinarySearch(JG, start, end - start, col);
        if (pos >= 0) return pos;

        for (int k = start; k < end; k++)
            if (JG[k] == col) return k;

        throw new InvalidOperationException($"Portrait miss: A[{row},{col}] not found in JG for row {row}");
    }
    public int[] IG { get; set; }
    public int[] JG { get; set; }
    public double[] DI { get; set; }
    public double[] GGL { get; set; }
}
