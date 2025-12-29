using Telma;

namespace Model.Api.Util;

/// <summary>
/// Axis aligned bounding box: https://en.wikipedia.org/wiki/Minimum_bounding_box
/// </summary>
public struct Aabb2D(
    double minX = 0,
    double minY = 0,
    double maxX = 0,
    double maxY = 0
)
{
    public double MinX { get; set; } = minX;
    public double MaxX { get; set; } = maxX;
    public double MinY { get; set; } = minY;
    public double MaxY { get; set; } = maxY;

    public readonly Vector2D Center => new(0.5 * (MaxX + MinX), 0.5 * (MaxY + MinY));

    public static Aabb2D FromPoints(IEnumerable<Vector2D> points)
    {
        var result = new Aabb2D();
        foreach (var point in points) result.IncludePoint(point);
        return result;
    }

    public readonly bool Contains(Vector2D point)
        => MinX <= point.X && MinY <= point.Y && MaxX >= point.X && MaxY >= point.Y;

    public readonly bool Intersects(Aabb2D other)
        => MinX <= other.MaxX && MaxX >= other.MinX && MinY <= other.MaxY && MaxY >= other.MinY;

    public void IncludePoint(Vector2D point)
    {
        if (point.X > MaxX) MaxX = point.X;
        else if (point.X < MinX) MinX = point.X;
        if (point.Y > MaxY) MaxY = point.Y;
        else if (point.Y < MinY) MinY = point.Y;
    }
}

public static class AabbExtensions
{
    extension(IMesh2D mesh)
    {
        public Aabb2D GetBounds()
        {
            var aabb = new Aabb2D();
            for (int i = 0; i < mesh.VertexCount; i++)
                aabb.IncludePoint(point: mesh[i]);
            return aabb;
        }
    }

    extension(IFiniteElement element)
    {
        public Aabb2D GetBounds2D()
            => Aabb2D.FromPoints(element.Vertices2D);
    }
}
