using Model.Api;
using Model.Api.Util;
using Telma;

namespace Model.Extra;


public interface IAccelerationStructure2D
{
    Aabb2D Bounds { get; }
    IFiniteElement? FindElementAt(Vector2D pos);
}


public sealed class AccelerationStructure2D : IAccelerationStructure2D
{
    public Aabb2D Bounds => _root.Bounds;

    private QuadTreeNode _root;

    private AccelerationStructure2D(QuadTreeNode root) { _root = root; }
    
    public static AccelerationStructure2D BuildFor(IMesh2D mesh)
    {
        QuadTreeNode root = new(mesh.GetBounds());
        foreach (var element in mesh)
            root.TryInsert(element);
        return new(root);
    }

    public IFiniteElement? FindElementAt(Vector2D pos)
        => _root.FindElementAt(pos);


    private sealed class QuadTreeNode(Aabb2D bounds, int depth = 0)
    {
        private const int MaxElements = 4;
        private const int MaxDepth = 8;

        public bool IsLeaf => _children == null;
        public Aabb2D Bounds { get; } = bounds;
        public int Depth { get; } = depth;

        // Order: NW, NE, SW, SE
        // NW | NE
        // ---+---
        // SW | SE
        private QuadTreeNode[]? _children = null;
        private List<IFiniteElement> _elements = [];


        public void TryInsert(IFiniteElement element)
        {
            if (element is IBoundaryElement) return;
            var elementBounds = element.GetBounds2D();
            if (!Bounds.Intersects(elementBounds)) return;
            if (IsLeaf)
            {
                if (_elements.Count == MaxElements || Depth >= MaxDepth)
                {
                    _elements.Add(element);
                    return;
                }
                Split();
            }
            for (int i = 0; i < 4; ++i)
                _children![i].TryInsert(element);
        }

        public IFiniteElement? FindElementAt(Vector2D point) {
            if (!Bounds.Contains(point)) return null;
            if (IsLeaf)
            {
                foreach (var element in _elements)
                    if (element.ContainsPoint2D(point))
                        return element;
                return null;
            }
            var center = Bounds.Center;
            int childIndex = 0;
            if (point.X >= center.X) childIndex |= 1; // East
            if (point.Y < center.Y) childIndex |= 2; // South

            return _children![childIndex].FindElementAt(point);
        }

        private void Split()
        {
            var center = Bounds.Center;
            _children = [
                new(Bounds with { MinY = center.Y, MaxX = center.X }, Depth + 1), // NW
                new(Bounds with { MinX = center.X, MinY = center.Y }, Depth + 1), // NE
                new(Bounds with { MaxX = center.X, MaxY = center.Y}, Depth + 1), // SW
                new(Bounds with { MinX = center.X, MaxY = center.Y}, Depth + 1) // SE
            ];
            foreach (var element in _elements)
            {
                _children[0].TryInsert(element);
                _children[1].TryInsert(element);
                _children[2].TryInsert(element);
                _children[3].TryInsert(element);
            }
            _elements.Clear();
        }
    }
}
