using System.Collections;
using Model.Api;
using Telma;


namespace Model.Classes;

public class Mesh2D(ICoordinateSystem2D coordinateSystem) : IMesh2D
{
    public List<Vector2D> points = new();
    public List<IFiniteElement> elements = new();

    public int VertexCount => points.Count;

    public Vector2D this[int i] => points[i];

    public ICoordinateSystem2D CoordinateSystem { get; init; } = coordinateSystem;


    public IEnumerator<IFiniteElement> GetEnumerator() => elements.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public void AddVertex(ReadOnlySpan<double> point) => points.Add(new(point));
    public void AddElement(IFiniteElement element) => elements.Add(element);
    public void AddBoundary(IBoundaryElement boundary) => elements.Add(boundary);

}
