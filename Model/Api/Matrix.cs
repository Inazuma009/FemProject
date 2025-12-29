using System.Composition;
using System.Composition.Hosting;
using Quasar.Native;
using Telma;

namespace Model.Api;

public interface IMatrix
{
    int Size { get; }
}

public interface ILocalMatrix : IMatrix
{
    double this[int i, int j] { get; set; }
}

public interface IGlobalMatrix : IMatrix
{
    void AddLocalMatrix(ILocalMatrix matrix, ReadOnlySpan<int> indices);
    void MultVec(ReadOnlySpan<double> vec, Span<double> res);
}

public interface IMatrixCreator
{
    IGlobalMatrix CreateGlobalMatrix(IList<HashSet<int>> neighbors);
}

public class MatrixDescriptorMetadata
{
    public string? Name { get; set; }
    public bool IsSparse { get; set; }
}

public static class MatrixCreator
{
    class ImportInfo
    {
        [ImportMany]
        public IEnumerable<Lazy<IMatrixCreator, MatrixDescriptorMetadata>>? matrixCreators { get; set; }
    }
    static ImportInfo info;
    static IEnumerable<Lazy<IMatrixCreator, MatrixDescriptorMetadata>>? MatrixCreators => info.matrixCreators;
    public static IGlobalMatrix? CreateMatrix(string TypeName, IList<HashSet<int>> neighbors) => MatrixCreators?
        .FirstOrDefault(m => m.Metadata.Name == TypeName)?
        .Value.CreateGlobalMatrix(neighbors);
    public static IEnumerable<string> MatrixTypeNames(bool IsSparse)
        => MatrixCreators?
        .Where(m => m.Metadata.IsSparse == IsSparse)
        .Select(m => m.Metadata.Name!) ?? [];
    static MatrixCreator()
    {
        var assemblies = new[] { typeof(Vector3D).Assembly }.Distinct();

        var conf = new ContainerConfiguration();
        try
        {
            conf = conf.WithAssemblies(assemblies);
        }
        catch (Exception)
        {
            // ignored
        }

        var cont = conf.CreateContainer();
        info = new ImportInfo();
        cont.SatisfyImports(info);
    }
}


[Export(typeof(IMatrixCreator))]
[ExportMetadata(nameof(MatrixDescriptorMetadata.Name), nameof(SolidMatrix))]
[ExportMetadata(nameof(MatrixDescriptorMetadata.IsSparse), false)]
public class SolidMatrixCreator : IMatrixCreator
{
    public IGlobalMatrix CreateGlobalMatrix(IList<HashSet<int>> neighbors) => new SolidMatrix(neighbors.Count);
}


public class SolidMatrix : IGlobalMatrix
{
    private double[,] matrix;

    public SolidMatrix(int N)
    {
        matrix = new double[N, N];
    }

    public void AddLocalMatrix(ILocalMatrix matrix, ReadOnlySpan<int> indices) => throw new NotImplementedException();

    public void MultVec(ReadOnlySpan<double> vec, Span<double> res)
    {
        for (int i = 0; i < Size;  i++)
        {
            double sum = 0;
            for (int j = 0; j < Size; j++)
                sum += matrix[i, j] * vec[j];
            res[i] = sum;
        }
    }

    public int Size => matrix.GetLength(0);

}
///симметричная матрица СЛАУ в разрежено-столбцово-строчном формате без выделения диагонали
public class PardisoMatrix : IPardisoMatrix<double>, IGlobalMatrix
{
    public static void Solve(PardisoMatrix matrix, ReadOnlySpan<double> RightPart, Span<double> res)
    {
        using var Pardiso = new Pardiso<double>(matrix);
        Pardiso.Analysis();
        Pardiso.Factorization();
        Pardiso.Solve(RightPart, res);
    }

    public PardisoMatrixType MatrixType => PardisoMatrixType.SymmetricIndefinite;
    public int n { get; }
    double[] A;
    int[] Ia;
    int[] Ja;
    public ReadOnlySpan<double> a => A;
    public ReadOnlySpan<int> ia => Ia;
    public ReadOnlySpan<int> ja => Ja;

    public int Size => n;

    protected int FindElem(int i, int j)// возвращает индекс в массиве jg
    {
        if (i > j) (i, j) = (j, i);
        return ja.Slice(ia[i], ia[i + 1] - ia[i]).BinarySearch(j) + ia[i];
    }

    public static (int[] ia, int[] ja) BuildIAJA(IList<HashSet<int>> portrait)
    {
        var NUnknowns = portrait.Count;
        var ig = new int[NUnknowns + 1];
        ig[0] = 0;
        for (int i = 0; i < NUnknowns; i++)
        {
            ig[i + 1] = ig[i] + 1;
            foreach (var l in portrait[i])
            {
                if (l > i) ig[i + 1]++;
            }
        }
        var jg = new int[ig[NUnknowns]];
        for (int i = 0; i < NUnknowns; i++)
        {
            var jgaddr = ig[i];
            jg[jgaddr++] = i;
            foreach (var j in portrait[i].OrderBy(ll => ll))
            {
                if (j > i) jg[jgaddr++] = j;
            }
        }
        return (ig, jg);
    }

    public void AddLocalMatrix(ILocalMatrix matrix, ReadOnlySpan<int> indices) => throw new NotImplementedException();
    public void MultVec(ReadOnlySpan<double> vec, Span<double> res) => throw new NotImplementedException();
}
