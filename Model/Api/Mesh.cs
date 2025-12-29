using Telma;

namespace Model.Api;

public interface IMesh : IEnumerable<IFiniteElement>
{
    public int VertexCount { get; }

    /// <summary>
    /// Добавляет координаты вершины в перечисление вершин.
    /// </summary>
    /// <param name="point">Координаты вершины</param>
    public void AddVertex(ReadOnlySpan<double> point);
    /// <summary>
    /// Добавляет элемент в перечисление элементов сетки
    /// </summary>
    /// <param name="element">Инициализированный элемент</param>
    public void AddElement(IFiniteElement element);
}

public interface IMesh2D : IMesh
{
    ICoordinateSystem2D CoordinateSystem { get; }
    /// <summary>
    /// Возвращает координаты i-ой вершины сетки
    /// </summary>
    /// <param name="i">Номер необходимой вершины сетки</param>
    /// <returns>Координаты точки в двумерной сетке</returns>
    Vector2D this[int i] { get; }
}

public interface IMesh3D : IMesh
{
    /// <summary>
    /// Возвращает координаты i-ой вершины сетки
    /// </summary>
    /// <param name="i">Номер необходимой вершины сетки</param>
    /// <returns>Координаты точки в двумерной сетке</returns>
    Vector3D this[int i] { get; }
}
