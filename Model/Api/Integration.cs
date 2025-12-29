namespace Model.Api;


public interface IBasisFunction
{
    /// <summary>
    /// Значение функции в точке
    /// </summary>
    /// <param name="coords">Локальные координаты элемента</param>
    double Value(ReadOnlySpan<double> coords);

    /// <summary>
    /// Вычислить значения частных производных функции
    /// </summary>
    /// <param name="coords">Локальные координаты элемента</param>
    /// <returns>Частные производные функции по соответствующим координатам</returns>
    ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords);

    /// <summary>
    /// Частные производные функции в виде полиномов
    /// </summary>
    /// <returns></returns>
    ReadOnlySpan<IBasisFunction> Diff();
}

public interface IFiniteElementWithIntegration : IFiniteElement
{
    ReadOnlySpan<double> ToLocal(ReadOnlySpan<double> coords);
    ReadOnlySpan<double> ToGlobal(ReadOnlySpan<double> coords);
}

public interface IFiniteElementWithNumericIntegration : IFiniteElementWithIntegration
{
    IBasisFunction[] Basis { get; }

    /// <summary>
    /// Вычислить матрицу жесткости численно
    /// </summary
    /// <param name="lambda">Функция λ в локальных координатах элемента</param>
    ILocalMatrix CalculateStiffnessNumeric(Func<ReadOnlySpan<double>, double> lambda);
    ILocalMatrix CalculateMassNumeric(Func<ReadOnlySpan<double>, double> gamma);

    /// <summary>
    /// Вычислить вектор правой части в локальных координатах элемента
    /// </summary>
    /// <param name="function">Функция правой части в локальных координатах элемента</param>
    ReadOnlySpan<double> LocalRightPart(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta);

    /// <summary>
    /// Квадратуры для численного интегрирования
    /// </summary>
    /// <value><list type="bullet">
    /// <item><c>p</c> - Точки в локальных координатах элемента</item>
    /// <item><c>w</c> - Веса в точках интегрирования</item>
    /// </list></value>
    IEnumerable<(double[] p, double w)> Quadrature { get; }

    /// <summary>
    /// Якобиан для численного интегрирования
    /// </summary>
    /// <param name="coords">Локальные координаты элемента</param>
    double Jacobian(ReadOnlySpan<double> coords);
}
public interface IFiniteElementWithAnalyticIntegration : IFiniteElementWithIntegration
{
    /// <summary>
    /// Вычислить матрицу жесткости аналитически
    /// </summary
    /// <param name="lambda">Функция λ в локальных координатах элемента</param>
    ILocalMatrix CalculateStiffnessAnalytic(Func<ReadOnlySpan<double>, double> lambda);
    ILocalMatrix CalculateMassNumericAnalytic(Func<ReadOnlySpan<double>, double> gamma);
    IPolynomial[] Basis { get; }

    /// <summary>
    /// Аналитически заданный якобиан в виде полинома в локальных координатах элемента
    /// </summary>
    IPolynomial Jacobian { get; }
}

public interface IPolynomial : IBasisFunction
{
    int Degree { get; }
    //p - степерь х, q - степень у, coeff - множитель при степенях
    List<(int p, int q, double coeff)> Summands { get; set; }
    /// <summary>
    /// Добавить полином к текущему
    /// </summary>
    /// <param name="poly">добавка</param>
    void Add(IPolynomial poly);
    /// <summary>
    /// Домножить текущий полином
    /// </summary>
    /// <param name="poly">множитель</param>
    void Mult(IPolynomial poly);
}

public interface IAnalyticalIntegraton
{
    double Integrate(IPolynomial poly, IPolynomial Jacobian);
}

public class Polynomial : IPolynomial
{
    public List<(int p, int q, double coeff)> Summands { get; set; } = [];
    public int Degree
    {
        get
        {
            int d = Summands.Max(i => i.p + i.q);
            return d;
        }
    }

    public static IPolynomial Sum(IPolynomial poly1, IPolynomial poly2)
    {
        var res = new Dictionary<(int p, int q), double>();
        foreach (var i in poly1.Summands)
        {
            if (!res.TryAdd((i.p, i.q), i.coeff)) res[(i.p, i.q)] += i.coeff;
        }
        foreach (var i in poly2.Summands)
        {
            if (!res.TryAdd((i.p, i.q), i.coeff)) res[(i.p, i.q)] += i.coeff;
        }


        var res_poly = new Polynomial();
        foreach (var i in res)
        {
            res_poly.Summands.Add((i.Key.p, i.Key.q, i.Value));
        }

        return res_poly;
    }
    public void Add(IPolynomial poly)
    {
        var res = new Dictionary<(int p, int q), double>();
        foreach (var i in Summands)
        {
            if (!res.TryAdd((i.p, i.q), i.coeff)) res[(i.p, i.q)] += i.coeff;
        }
        foreach (var i in poly.Summands)
        {
            if (!res.TryAdd((i.p, i.q), i.coeff)) res[(i.p, i.q)] += i.coeff;
        }

        Summands.Clear();

        foreach (var i in res)
        {
            Summands.Add((i.Key.p, i.Key.q, i.Value));
        }
    }

    public static IPolynomial Mult(IPolynomial poly1, IPolynomial poly2)
    {
        var res = new Dictionary<(int p, int q), double>();
        foreach (var i in poly1.Summands)
        {
            foreach (var j in poly2.Summands)
            {
                if (!res.TryAdd((i.p + j.p, i.q + j.q), i.coeff * j.coeff)) res[(i.p + j.p, i.q + j.q)] += i.coeff * j.coeff;
            }
        }

        var res_poly = new Polynomial();
        foreach (var i in res)
        {
            res_poly.Summands.Add((i.Key.p, i.Key.q, i.Value));
        }

        return res_poly;
    }
    public void Mult(IPolynomial poly)
    {
        var res = new Dictionary<(int p, int q), double>();
        foreach (var i in Summands)
        {
            foreach (var j in poly.Summands)
            {
                if (!res.TryAdd((i.p + j.p, i.q + j.q), i.coeff * j.coeff)) res[(i.p + j.p, i.q + j.q)] += i.coeff * j.coeff;
            }
        }

        Summands.Clear();

        foreach (var i in res)
        {
            Summands.Add((i.Key.p, i.Key.q, i.Value));
        }
    }

    public double Value(ReadOnlySpan<double> coords)
    {
        double res = 0;
        foreach (var i in Summands)
        {
            res += i.coeff * Math.Pow(coords[0], i.p) * Math.Pow(coords[1], i.q);
        }
        return res;
    }

    public ReadOnlySpan<double> Diff(ReadOnlySpan<double> coords)
    {
        var res = new double[2];
        var diff = Diff();
        res[0] = diff[0].Value(coords);
        res[1] = diff[1].Value(coords);

        return res;
    }

    public ReadOnlySpan<IBasisFunction> Diff()
    {
        var grad = new IPolynomial[2];
        foreach (var i in Summands)
        {
            grad[0].Summands.Add((i.p - 1, i.q, i.coeff * i.p));
            grad[1].Summands.Add((i.p, i.q - 1, i.coeff * i.q));
        }

        return grad;
    }
}

public class AnalyticalIntegration : IAnalyticalIntegraton
{
    public double Integrate(IPolynomial poly, IPolynomial jacobian) //декартовы координаты
    {
        double res = 0;
        var d = poly.Summands.Max(i => i.q);
        var C = new int[d + 2, d + 2]; //биномиальные коэффициенты

        var polyJ = Polynomial.Mult(jacobian, poly);

        for (int i = 0; i < d + 2; i++)
        {
            C[i, 0] = 1;
            C[i, i] = 1;
            for (int j = 1; j < i; j++)
            {
                C[i, j] = C[i - 1, j - 1] + C[i - 1, j];
            }
        }

        foreach (var i in polyJ.Summands)
        {
            for (int k = 0; k <= i.q + 1; k++)
            {
                res += i.coeff / ((i.q + 1) * (k + i.p + 1)) * C[i.q + 1, k];
            }
        }

        return res;
    }
}
