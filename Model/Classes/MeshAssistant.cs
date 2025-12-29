using Model.FiniteElements.Triangle;

namespace Model.Api;

public static class MeshAssistant
{
    ///// <summary>
    ///// ИЩЕТ ИНЩДЕКСЧС
    ///// </summary>
    ///// <param name="edge">РЕБРО</param>
    ///// <param name="edges">РЕБРА АТСАРТИРОВАННЫЕ</param>
    ///// <returns></returns>
    //public static int FindIndex((int i, int j) edge, Span<(int i, int j)> edges)
    //{
    //    if (edge == edges[0])
    //        return 0;
    //    else if (edge == edges[1])
    //        return 1;
    //    else
    //        return 2;
    //}
    //public static bool FindBypass((int i, int j) edgeTarget, (int i, int j) edgeTrue)
    //{
    //    if(edgeTarget == edgeTrue)
    //        return true;
    //    else
    //        return false;
    //}

    public static void Input<TFiniteElem, TBoundary>(this IMesh mesh, TextReader input)
        where TFiniteElem : IFiniteElement, new()
        where TBoundary : IBoundaryElement, new()
    {
        TFiniteElem finiteElem = new();
        TBoundary boundary = new();

        //Ввод узлов.
        if (!int.TryParse(input.ReadLine(), out int n))
            throw new Exception("Некорректные входные данные (первая строка должна содержать кол-во узлов (n))!");
        string? str;
        for (int i = 0; i < n; i++)
        {
            str = input.ReadLine() ?? throw new Exception("Неправильная структура входных данных!");
            mesh.AddVertex(str.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(double.Parse).ToArray());
        }


        //Ввод элементов.
        if (!int.TryParse(input.ReadLine(), out n))
            throw new Exception("Некорректные входные данные (n+1 строка должна содержать кол-во элементов)!");
        for (int i = 0; i < n; i++)
        {
            str = input.ReadLine() ?? throw new Exception("Неправильная структура входных данных!");
            var buf = str.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
            mesh.AddElement(new TFiniteElem
            {
                Vertex = buf.AsSpan(0, buf.Length - 1),
                Material = buf[^1],
                Mesh = mesh
            });
        }

        //Ввод краевых условий. Возможно, сделано лишнее действие(предполагается, что элементы могут содержать разное кол-во вершин)
        if (!int.TryParse(input.ReadLine(), out n))
            throw new Exception("Некорректные входные данные (первая строка должна содержать кол-во узлов (n))!");
        for (int i = 0; i < n; i++)
        {
            str = input.ReadLine() ?? throw new Exception("Неправильная структура входных данных!");
            var buf = str.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
            mesh.AddElement(new TBoundary
            {
                Vertex = buf.AsSpan(0, buf.Length - 2),
                BoundaryCondition = (BoundaryConditions)buf[^2],
                Material = buf[^1],
                Mesh = mesh
            });
        }


        input.Close();

    }

    //public static void BuildMatrix(this IMesh mesh, IGlobalMatrix matrix)
    //{
    //    foreach (var element in mesh)
    //    {
    //        var local = element.CalculateStiffness();
    //        matrix.AddLocalMatrix(local, element.DOF);
    //        local = element.CalculateMass();
    //        matrix.AddLocalMatrix(local, element.DOF);
    //    }
    //}

    public static (int, int) NumerateDof(this IMesh mesh)
    {

        int buf = 0, first = 0, counter = 0;

        #region Нумерация вершинных узлов

        //Подсчет кол-ва необходимых узлов на вершине.
        int[] numberDOFByVertex = new int[mesh.VertexCount]; //Хранит кол-во узлов на вершине. Берет максимальное из двух элементов для вершины.
        foreach (var element in mesh)
            foreach (var i in element.Vertex)
                numberDOFByVertex[i] = Math.Max(numberDOFByVertex[i], element.NumberOfDofOnVertex);

        for (int i = 0, sum = 0; i < mesh.VertexCount; ++i)
        {
            sum += numberDOFByVertex[i];
            numberDOFByVertex[i] = buf;
            buf = sum;
        }

        //Нумерация вершинных узлов
        foreach (var element in mesh)
        {
            for (int i = 0; i < element.Vertex.Length; i++)
            {
                int globalVertex = element.Vertex[i];
                for (int j = 0; j < element.NumberOfDofOnVertex; ++j)
                    element.SetDof(i, j, numberDOFByVertex[globalVertex] + j);
            }
        }

        counter = buf;
        #endregion

        #region Нумерация рёберных узлов
        //Подсчет кол-ва необходимых узлов на ребре.
        Dictionary<(int i, int j), int> NumberDOFByEdge = new(); //Хранит кол-во узлов на ребре. Берет максимальное из двух элементов для ребра.
        foreach (var element in mesh)
            foreach (var iter in element.Edges)
            {
                var edge = iter;
                if (edge.i > edge.j) edge = (edge.j, edge.i);
                if (!NumberDOFByEdge.TryGetValue(edge, out var NumDOF))
                    NumberDOFByEdge.Add(edge, element.NumberOfDofOnEdge);
                else
                    NumberDOFByEdge[edge] = Math.Max(NumDOF, element.NumberOfDofOnEdge);
            }

        //Нумерация реберных узлов.
        Dictionary<(int i, int j), int> NumberByEdge = new(); //Номера ребер.
        foreach (var element in mesh)
            foreach (var iter in element.Edges)
            {
                var edge = iter;
                if (edge.i > edge.j) edge = (edge.j, edge.i);

                if (!NumberByEdge.TryGetValue(edge, out first))
                {
                    first = counter;
                    NumberByEdge.Add(edge, first);
                    counter += NumberDOFByEdge[edge];
                }
                for (int i = 0; i < element.NumberOfDofOnEdge; i++)
                    element.SetDof(edge, i, first++);
            }

        #endregion

        #region Нумерация элементных узлов

        //Нумерация элементных узлов.
        foreach (var element in mesh)
        {
            for (int i = 0; i < element.NumberOfDofOnElement; i++)
                element.SetDof(i, counter++);
        }

        #endregion

        return (counter, counter);
    }
    public static List<HashSet<int>> CreateAdjacencyListDirichlet(this IMesh mesh, int DimensionMatrix, int FreeDOFCount)
    {
        int n = DimensionMatrix;                     //Размерность матрицы.
        var adjacencyList = new List<HashSet<int>>(n); //Матрица смежности.
        for (int i = 0; i < n; i++)                    //Выделяется память для матрицы.
            adjacencyList.Add(new());

        foreach (var element in mesh.OfType<BoundaryElement>())
        {
            if (element.BoundaryCondition != BoundaryConditions.First) continue;
            var dof = element.DOF;
            int elementDOFCount = dof.Length;
            for (int i = 0; i < elementDOFCount; i++)
            {
                int row = dof[i] - FreeDOFCount;
                if (row < 0 || row >= n) continue;  //Отбрасываем зафиксированные элементы       ?

                var rowList = adjacencyList[row];
                for (int j = 0; j < elementDOFCount; j++)
                {
                    int col = dof[j] - FreeDOFCount;
                    if (col < 0 || col >= n) continue;
                    if (row <= col) continue;       //Отбрасываем симметричные элементы для построения портрета по нижнему треугольнику
                    rowList.Add(col);
                }
            }
        }

        for (int i = 0; i < n; i++)
            adjacencyList[i].OrderBy(j => j);

        return adjacencyList;
    }
    public static List<HashSet<int>> CreateAdjacencyList(this IMesh mesh, int FreeDOFCount)
    {
        int n = FreeDOFCount;                     //Размерность матрицы.
        var adjacencyList = new List<HashSet<int>>(n); //Матрица смежности.
        for (int i = 0; i < n; i++)                    //Выделяется память для матрицы.
            adjacencyList.Add(new());

        foreach (var element in mesh)
        {
            var dof = element.DOF;
            int elementDOFCount = dof.Length;
            for (int i = 0; i < elementDOFCount; i++)
            {
                int row = dof[i];

                if (row >= n) continue;  //Отбрасываем зафиксированные элементы       ?

                var rowList = adjacencyList[row];
                for (int j = 0; j < elementDOFCount; j++)
                {
                    int col = dof[j];
                    if (row <= col) continue;       //Отбрасываем симметричные элементы для построения портрета по нижнему треугольнику
                    rowList.Add(col);
                }
            }
        }

        for (int i = 0; i < n; i++)
            adjacencyList[i].OrderBy(j => j);

        return adjacencyList;
    }

    /// <summary>
    /// Возвращает профиль матрицы в строчно-столбцовом формате
    /// </summary>
    /// <param name="adjacencyList">Список смежности</param>
    /// <returns></returns>
    public static (int[] ig, int[] jg) GenerateIGJG(List<HashSet<int>> adjacencyList)
    {
        int n = adjacencyList.Count;

        int sum = 0;
        int[] ig = new int[n + 1];
        for (int i = 0; i < n; i++) //Задаем массив IG.
        {
            ig[i] = sum;
            sum += adjacencyList[i].Count;
        }
        ig[n] = sum; //инициализируем последний элемент.

        int[] jg = new int[sum]; //Создаем список jg, чтобы можно было использовать метод AddRange.
        int addr = 0;
        for (int i = 0; i < n; i++)
        {
            //Сортируем матрицу смежности, чтобы можно было добавлять в конец массива JG строки этой матрицы.
            foreach (var k in adjacencyList[i].OrderBy(j => j))
                jg[addr++] = k; //Добавляем в конец JG отсортированные строки матрицы смежности.
        }
        return (ig, jg);
    }

    public static int RenumberFirstCondition(this IMesh mesh, int DOFCount)
    {
        var DOFToRenumber = new HashSet<int>();
        foreach (IBoundaryElement elem in mesh.OfType<IBoundaryElement>())
        {
            if (elem.BoundaryCondition == BoundaryConditions.First)
            {
                foreach (int dof in elem.DOF)
                    DOFToRenumber.Add(dof);
            }
        }


        int start = 0;
        int finish = DOFCount - 1;

        int[] renumber = new int[DOFCount];

        for (int i = 0; i < DOFCount; i++)
            if (DOFToRenumber.Contains(i))
                renumber[i] = finish--;
            else
                renumber[i] = start++;

        foreach (IFiniteElement elem in mesh)
            elem.Renumber(i => renumber[i]);

        return start;
    }


}
