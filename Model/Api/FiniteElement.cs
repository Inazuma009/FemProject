namespace Model.Api;


public interface IFiniteElement
{
    IMesh Mesh { get; init; }

    /// <summary>
    /// Индексы вершин, принадлежащих элементу, в глобальной нумерации
    /// </summary>
    ReadOnlySpan<int> Vertex { get; init; }

    /// <summary>
    /// Ребра в глобальной нумерации узлов
    /// </summary>
    IEnumerable<(int i, int j)> Edges { get; }
    int NumberOfEdges { get; }

    int Material { get; init; }

    ReadOnlySpan<int> DOF { get; } // DegreesOfFreedom 
    void Renumber(Func<int, int> renumberFunction);
    int NumberOfDofOnEdge { get; }
    int NumberOfDofOnVertex { get; }
    int NumberOfDofOnElement { get; }

    /// <summary>
    /// Установить номер неизвестной, ассоциированной с ребром элемента
    /// </summary>
    /// <param name="edge">Ребро в глобальной нумерации, индексы сортированные по возрастанию</param>
    /// <param name="n">Порядковый номер неизвестной на этом ребре (должен быть меньше чем <see cref="NumberOfDofOnEdge"/>)</param>
    /// <param name="dof">Задаваемый номер неизвестной</param>
    void SetDof((int i, int j) edge, int n, int dof);

    /// <summary>
    /// Установить номер неизвестной, ассоциированной с вершиной элемента
    /// </summary>
    /// <param name="vertex">Номер вершины в локальной нумерации</param>
    /// <param name="n">Порядковый номер неизвестной на этом ребре (должен быть меньше чем <see cref="NumberOfDofOnVertex"/>)</param>
    /// <param name="dof">Задаваемый номер неизвестной</param>
    void SetDof(int vertex, int n, int dof);

    /// <summary>
    /// Установить номер неизвестной, ассоциированной с внутренностью элемента
    /// </summary>
    /// <param name="n">Порядковый номер неизвестной в элементе  (должен быть меньше чем <see cref="NumberOfDofOnElement"/>)</param>
    /// <param name="dof">Задаваемый номер неизвестной</param>
    void SetDof(int n, int dof);

    /// <summary>
    /// Вычислить матрицу жесткости
    /// </summary
    /// <param name="lambda">Функция λ в локальных координатах элемента</param>
    ILocalMatrix CalculateStiffness(Func<ReadOnlySpan<double>, double> lambda);
    ILocalMatrix CalculateMass(Func<ReadOnlySpan<double>, double> gamma);
    ReadOnlySpan<double> CalculateVector(Func<ReadOnlySpan<double>, double> function, Func<ReadOnlySpan<double>, double> beta);
}

public enum BoundaryConditions { First = 1, Second, Third }

public interface IBoundaryElement : IFiniteElement
{
    BoundaryConditions BoundaryCondition { get; init; }
}


/* Костыль, по хорошему можно было сделать так:
сам конечный элемент не имеет ToGlobal(), ToLocal(), Jacobian(double)
и Calculate*() функциий. Вместо этого он возвращает MasterElementCoordinateSystem,
и существует NumericIntegrator, который принимает на вход элемент
Для поддержки граничных элементов, можно было вместо CoordinateSystem ввести что-то в виде (Взято из личной версии проекта):

public interface ICoordinateTransform<TFrom, TTo>
    where TFrom : IVector<TFrom>
    where TTo : IVector<TTo>
{
    static int FromDimensions => TFrom.Dimensions;
    static int ToDimensions => TTo.Dimensions;

    IJacobyMatrix<TTo, TFrom> JacobyMatrix { get; }

    TFrom ToGlobal(TTo to);
    TTo ToLocal(TFrom from);
}


public interface IJacobyMatrix<TFrom, TTo>
    where TFrom : IVector<TFrom>
    where TTo : IVector<TTo>
{
    static (int M, int N) Dimensions => (TFrom.Dimensions, TTo.Dimensions);
    static abstract bool IsConstant { get; }

    double this[int i, int j, TTo to] { get; }
    double this[int i, int j] => this[i, j, TTo.Zero];

    double Inv(int i, int j, TTo to);
    double Inv(int i, int j) => Inv(i, j, TTo.Zero);

    double Determinant(TTo to);
    double Determinant() => Determinant(TTo.Zero);
}
*/
public interface IMasterElementAccessor : IFiniteElement
{
    ICoordinateSystem2D MasterElementCoordinateSystem { get; }
}
