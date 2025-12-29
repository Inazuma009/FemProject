using Model.Api;
using Model.Classes;
using Telma;
// сделать наследование треугольников от прямоугольников
namespace Model.Utils;

/// <summary>
/// Информация о граничном условии для конкретной стороны области.
/// </summary>
public struct BoundaryInfo
{
    public BoundaryConditions Type; // First, Second, Third
    public int MaterialId;          // Номер материала (чтобы найти theta, beta, ug)
}
/// <summary>
/// Генератор прямоугольных и треугольных сеток на прямоугольной области.
/// </summary>
public static class MeshGenerator
{
    private static Mesh2D CreateBaseRectangularMesh<TBoundary>(Span<double> xSteps, Span<double> ySteps,
                                             Vector2D bottomLeft, ICoordinateSystem2D cs, Dictionary<int, BoundaryInfo> boundaries, int basisDegree,
                                              out int nNodesX, out int nNodesY) where TBoundary : IBoundaryElement, new()
    {
        var mesh = new Mesh2D(cs)
        {
            CoordinateSystem = cs
        };
        // 1. Генерация узлов по осям
        var xCoords = GenerateAxisNodes(bottomLeft.X, xSteps, basisDegree);
        var yCoords = GenerateAxisNodes(bottomLeft.Y, ySteps, basisDegree);

        // 2. Заполнение Mesh узлами
        // порядок добавления: идем по строкам (Y), внутри строки по столбцам (X)
        // теоретически глобальный индекс узла = (индекс_в_yCoords * количество_xCoords) + индекс_в_xCoords

        foreach (var y in yCoords)
        {
            foreach (var x in xCoords)
            {
                mesh.AddVertex([x, y]);
            }
        }

        nNodesX = xCoords.Count;
        nNodesY = yCoords.Count;

        // 3. Генерация границ (Boundaries)
        if (boundaries is { Count: > 0 }) // если вообще они передаются
        {
            int nodesPerEdge = basisDegree + 1;
            int strideX = 1;
            int strideY = nNodesX;
            void BuildSide(int stepsCount, int startOffset, int nodeStride, int cellStride, BoundaryInfo info)
            {

                for (int i = 0; i < stepsCount; i++)
                {
                    var boundaryNodes = new int[nodesPerEdge];

                    // Вычисляем индекс первого узла текущего граничного элемента
                    int elementAnchor = startOffset + (i * nodeStride);

                    for (int k = 0; k < nodesPerEdge; k++)
                    {
                        // nodeStride - смещение к следующему элементу
                        // cellStride- смещение к следующему узлу ВНУТРИ элемента
                        boundaryNodes[k] = elementAnchor + (k * cellStride);
                    }

                    AddBoundaryElement<TBoundary>(mesh, boundaryNodes, info);
                }
            }

            var sidesConfig = new[]
            {
            // 0: Низ (Bottom) -> идем вправо (+1)
            (Side: 0, Count: xSteps.Length, Start: 0, ElStride: basisDegree * strideX, NdStride: strideX),
        
            // 1: Право (Right) -> идем вверх (+nNodesX)
            (Side: 1, Count: ySteps.Length, Start: nNodesX - 1, ElStride: basisDegree * strideY, NdStride: strideY),
        
            // 2: Верх (Top) -> идем влево (-1)
            (Side: 2, Count: xSteps.Length, Start: nNodesX * nNodesY - 1, ElStride: -basisDegree * strideX, NdStride: -strideX),
        
            // 3: Лево (Left) -> идем вниз (-nNodesX)
            (Side: 3, Count: ySteps.Length, Start: nNodesX * (nNodesY - 1), ElStride: -basisDegree * strideY, NdStride: -strideY)
            };
            foreach (var side in sidesConfig)
            {
                if (boundaries.TryGetValue(side.Side, out var info))
                {
                    BuildSide(side.Count, side.Start, side.ElStride, side.NdStride, info);
                }
            }

        }
        return mesh;
    }
    /// <summary>
    /// Генерирует прямоугольную сетку.
    /// </summary>
    /// <typeparam name="TMesh">Тип сетки (взял Mesh2D)</typeparam>
    /// <typeparam name="TElement">Тип элемента (лагранжевые, и т.д)</typeparam>
    /// <param name="xSteps">Массив шагов по X (длинна ребер для Х).</param>
    /// <param name="ySteps">Массив шагов по Y (длинна ребер для Y)</param>
    /// <param name="bottomLeft">Координата левого нижнего угла (0,0)</param>
    /// <param name="cs">Тип коодинат (декартовые, полярные и т.д) (длинна ребер для Y)</param>
    /// <param name="boundaries">Массив из 4 чисел: [Bottom, Right, Top, Left] </param>
    /// <param name="basisDegree">тип базиса (1 = линейный ,2 = квадратный, 3 = кубический)  (0,0)</param>
    /// <returns>Готовая сетка</returns>
    public static IMesh CreateRectangularMesh<TElement, TBoundary>(Span<double> xSteps, Span<double> ySteps,
                                             Vector2D bottomLeft, ICoordinateSystem2D cs, Dictionary<int, BoundaryInfo> boundaries, int basisDegree) where TElement : IFiniteElement, new()
                                                              where TBoundary : IBoundaryElement, new()
    {
        if (basisDegree < 1 || basisDegree > 3)
            throw new NotSupportedException($"Прямоугольники реализованы только для степеней 1, 2 и 3. Передано: {basisDegree}.");

        int nNodesX, nNodesY;
        Mesh2D mesh = CreateBaseRectangularMesh<TBoundary>(xSteps, ySteps, bottomLeft, cs, boundaries, basisDegree, out nNodesX, out nNodesY);

        // 3. ну и наконец генерирует элементы

        Span<int> elementNodeIndices = stackalloc int[(basisDegree + 1) * (basisDegree + 1)];

        for (int j = 0; j < ySteps.Length; j++)
        {
            for (int i = 0; i < xSteps.Length; i++)
            {
                int startNodeX = i * basisDegree;
                int startNodeY = j * basisDegree;


                for (int dy = 0; dy <= basisDegree; dy++)
                {
                    for (int dx = 0; dx <= basisDegree; dx++)
                    {
                        int nodeX = startNodeX + dx;
                        int nodeY = startNodeY + dy;

                        int globalNodeIndex = nodeY * nNodesX + nodeX;
                        elementNodeIndices[dy * (basisDegree + 1) + dx] = globalNodeIndex;
                    }
                }

                var element = new TElement
                {
                    Mesh = mesh,
                    Vertex = elementNodeIndices
                };

                mesh.AddElement(element);
            }

        }

        return mesh;
    }

    /// <summary>
    /// Генерирует сетку из треугольных элементов (путем разбиения прямоугольников на 2 треугольника).
    /// </summary>
    /// <typeparam name="TElement">Тип треугольного элемента.</typeparam>
    /// <typeparam name="TBoundary">Тип граничного элемента.</typeparam>
    /// <param name="xSteps">Массив шагов по X.</param>
    /// <param name="ySteps">Массив шагов по Y.</param>
    /// <param name="bottomLeft">Координата левого нижнего угла.</param>
    /// <param name="cs">Система координат.</param>
    /// <param name="boundaries">Словарь настроек границ.</param>
    /// <returns>Готовая треугольная сетка.</returns>
    public static IMesh CreateTriangularMesh<TElement, TBoundary>(Span<double> xSteps, Span<double> ySteps,
                                             Vector2D bottomLeft, ICoordinateSystem2D cs, Dictionary<int, BoundaryInfo> boundaries, int basisDegree)
                                                                  where TElement : IFiniteElement, new()
                                                                  where TBoundary : IBoundaryElement, new()
    {
        // ох, зря я туда полез... 
        if (basisDegree < 1 || basisDegree > 3)
            throw new NotSupportedException($"Треугольники реализованы только для степеней 1, 2 и 3. Передано: {basisDegree}.");

        int nNodesX, nNodesY;
        Mesh2D mesh = CreateBaseRectangularMesh<TBoundary>(xSteps, ySteps, bottomLeft, cs, boundaries, basisDegree, out nNodesX, out nNodesY);

        // 2. Генерация треугольных элементов поверх уже существующих узлов.
        //    Каждый прямоугольник разбиваем по диагонали n0–n2 на два треугольника.
        int nCellsX = xSteps.Length;
        int nCellsY = ySteps.Length;

        // сделал функцию для получения глобального индекса узла по номеру ячейки и смещениям внутри ячейки
        int Renumber(int cellI, int cellJ, int dx, int dy)
        {
            int startNodeX = cellI * basisDegree;
            int startNodeY = cellJ * basisDegree;
            int nodeX = startNodeX + dx;
            int nodeY = startNodeY + dy;
            return nodeY * nNodesX + nodeX;
        }

        for (int j = 0; j < nCellsY; j++)
        {
            for (int i = 0; i < nCellsX; i++)
            {

                // n3 -- n2
                // |  /  |
                // n0 -- n1
                // (0,0) = n0, (p,0) = n1, (p,p) = n2, (0,p) = n3
                int p = basisDegree;
                if (basisDegree == 1)
                {
                    // Линейные треугольники
                    int n0 = Renumber(i, j, 0, 0);     // нижний левый
                    int n1 = Renumber(i, j, p, 0);     // нижний правый
                    int n2 = Renumber(i, j, p, p);     // верхний правый
                    int n3 = Renumber(i, j, 0, p);     // верхний левый

                    // Треугольник 1 (Нижний): n0 -> n1 -> n2
                    var tri1 = new TElement
                    {
                        Mesh = mesh,
                        Vertex = new int[] { n0, n1, n2 },
                    };
                    mesh.AddElement(tri1);

                    // Треугольник 2 (Верхний): n0 -> n2 -> n3
                    // Диагональ идет из n0 в n2
                    var tri2 = new TElement
                    {
                        Mesh = mesh,
                        Vertex = new int[] { n0, n2, n3 },
                    };
                    mesh.AddElement(tri2);
                }
                else if (basisDegree == 2)
                {
                    // биквадратные труегольники (6 узлов)
                    //
                    // Локальная сетка по dx,dy: 0..2
                    // Узлы для треугольника 1 (n0, n1, n2):
                    //  - вершины: (0,0), (2,0), (2,2)
                    //  - середины рёбер: (1,0), (2,1), (1,1)

                    Span<int> tri1Nodes = new int[6];

                    tri1Nodes[0] = Renumber(i, j, 0, 0); // вершина n0
                    tri1Nodes[1] = Renumber(i, j, 2, 0); // вершина n1
                    tri1Nodes[2] = Renumber(i, j, 2, 2); // вершина n2
                    tri1Nodes[3] = Renumber(i, j, 1, 0); // середина ребра n0-n1
                    tri1Nodes[4] = Renumber(i, j, 2, 1); // середина ребра n1-n2
                    tri1Nodes[5] = Renumber(i, j, 1, 1); // середина ребра n2-n0
                    var tri1 = new TElement
                    {
                        Mesh = mesh,
                        Vertex = tri1Nodes,
                    };
                    mesh.AddElement(tri1);

                    Span<int> tri2Nodes = new int[6];
                    tri2Nodes[0] = Renumber(i, j, 0, 0); // вершина n0
                    tri2Nodes[1] = Renumber(i, j, 2, 2); // вершина n2
                    tri2Nodes[2] = Renumber(i, j, 0, 2); // вершина n3
                    tri2Nodes[3] = Renumber(i, j, 1, 1); // середина ребра n0-n2
                    tri2Nodes[4] = Renumber(i, j, 1, 2); // середина ребра n2-n3
                    tri2Nodes[5] = Renumber(i, j, 0, 1); // середина ребра n3-n0

                    var tri2 = new TElement
                    {
                        Mesh = mesh,
                        Vertex = tri2Nodes,
                    };
                    mesh.AddElement(tri2);
                }
                else if (basisDegree == 3)
                {
                    // кубические треугольники (10 узлов)
                    //  оххх как же я сейчас тут понапишу фигни
                    // Локальная сетка по dx,dy: 0..3
                    // Узлы для треугольника 1 (n0, n1, n2):
                    //  - вершины: (0,0), (3,0), (3,3)
                    //  - внутренние узлы рёбер: (1,0), (2,0), (3,1), (3,2), (2,2), (1,1)
                    Span<int> tri1Nodes = new int[10];
                    tri1Nodes[0] = Renumber(i, j, 0, 0); // n0
                    tri1Nodes[1] = Renumber(i, j, 3, 0); // n1
                    tri1Nodes[2] = Renumber(i, j, 3, 3); // n2
                    tri1Nodes[3] = Renumber(i, j, 1, 0); // edge 0-1 (1/3)
                    tri1Nodes[4] = Renumber(i, j, 3, 1); // edge 1-2 (1/3)
                    tri1Nodes[5] = Renumber(i, j, 2, 2); // edge 2-0 (1/3)
                    tri1Nodes[6] = Renumber(i, j, 2, 0); // edge 0-1 (2/3)
                    tri1Nodes[7] = Renumber(i, j, 3, 2); // edge 1-2 (2/3)
                    tri1Nodes[8] = Renumber(i, j, 1, 1); // edge 2-0 (2/3)
                    tri1Nodes[9] = Renumber(i, j, 2, 1); // внутренний узел
                    var tri1 = new TElement
                    {
                        Mesh = mesh,
                        Vertex = tri1Nodes,
                    };
                    mesh.AddElement(tri1);
                    // термоядерный копипаст для второго треугольника(надо что-то с этим делать)
                    Span<int> tri2Nodes = new int[10];
                    tri2Nodes[0] = Renumber(i, j, 0, 0); // n0
                    tri2Nodes[1] = Renumber(i, j, 3, 3); // n2
                    tri2Nodes[2] = Renumber(i, j, 0, 3); // n3
                    tri2Nodes[3] = Renumber(i, j, 1, 1); // edge 0-1 (1/3)
                    tri2Nodes[4] = Renumber(i, j, 2, 3); // edge 1-2 (1/3)
                    tri2Nodes[5] = Renumber(i, j, 0, 2); // edge 2-0 (1/3)
                    tri2Nodes[6] = Renumber(i, j, 2, 2); // edge 0-1 (2/3)
                    tri2Nodes[7] = Renumber(i, j, 1, 3); // edge 1-2 (2/3)
                    tri2Nodes[8] = Renumber(i, j, 0, 1); // edge 2-0 (2/3)
                    tri2Nodes[9] = Renumber(i, j, 1, 2); // внутренний узел
                    var tri2 = new TElement
                    {
                        Mesh = mesh,
                        Vertex = tri2Nodes,
                        Material = 1
                    };
                    mesh.AddElement(tri2);
                }
            }
        }
        return mesh;
    }
    /// <summary>
    /// Генерирует список координат узлов вдоль одной оси.
    /// </summary>
    /// <param name="startValue">Начальная координата.</param>
    /// <param name="steps">Длины отрезков (элементов).</param>
    /// <param name="degree">Количество разбиений внутри одного элемента (степень базиса).</param>
    /// <returns>Список координат.</returns>
    static List<double> GenerateAxisNodes(double startValue, ReadOnlySpan<double> steps, int degree)
    {
        var coords = new List<double>();
        double current = startValue;
        coords.Add(current);

        foreach (var step in steps)
        {
            double dt = step / degree;      // идея в том, чтобы разбить каждый шаг на basisDegree частей, тогда будет универсалньно для любого базиса
            for (int i = 0; i < degree; i++)
            {
                current += dt;
                coords.Add(current);
            }
        }
        return coords;
    }
    /// <summary>
    /// Добавляет граничный элемент в сетку.
    /// </summary>
    private static void AddBoundaryElement<TBoundary>(Mesh2D mesh, int[] nodes, BoundaryInfo info)
        where TBoundary : IBoundaryElement, new()
    {
        var boundElem = new TBoundary
        {
            Mesh = mesh,
            Vertex = nodes,
            BoundaryCondition = info.Type, // записываем в элемент, какого он типа (1, 2 или 3)
            Material = info.MaterialId     // я пока не совсем понимаю что такое Material для граничного элемента, но вроде он нужен для сетки.. или нет... 
        };
        mesh.AddBoundary(boundElem);
    }

}
