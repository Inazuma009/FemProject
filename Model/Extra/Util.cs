namespace Model.Extra;

public static class Edge
{
    extension((int i, int j) edge)
    {
        public (int i, int j) Sorted() => (edge.i > edge.j) ? (edge.j, edge.i) : edge; 
    }
}
