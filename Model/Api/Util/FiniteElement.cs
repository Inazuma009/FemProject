using Model.Extra;
using Telma;

namespace Model.Api.Util;

public static class FiniteElementUtils
{
    extension(IFiniteElement element)
    {
        public IEnumerable<Vector2D> Vertices2D { get {
                if (element.Mesh is not IMesh2D mesh)
                    yield break;
                for (int i = 0; i < element.Vertex.Length; i++)
                    yield return mesh[element.Vertex[i]];
        }}

        public IEnumerable<Vector3D> Vertices3D { get {
                if (element.Mesh is not IMesh3D mesh)
                    yield break;
                for (int i = 0; i < element.Vertex.Length; i++)
                    yield return mesh[element.Vertex[i]];
        }}

        public bool ContainsPoint2D(Vector2D point)
            => throw new NotImplementedException(); // TODO: Point inside polygon test;

        public int GetLocalEdgeIndex((int i, int j) edge)
        {
            int i = 0; 
            foreach (var e in element.Edges)
            {
                if (edge == e.Sorted()) return i;
                ++i;
            }
            return -1;
        }
    }
}
