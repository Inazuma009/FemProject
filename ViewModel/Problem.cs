using System.Threading.Tasks.Dataflow;
using Model.Api;
using Model.Classes;
using Model.FiniteElements;
using Model.Utils;
namespace ViewModel;

using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using System.Diagnostics.Tracing;
using System.Xml.Linq;
using DynamicData.Binding;
using Model.FiniteElements.Triangle;
using Model.FiniteElements.Triangle.HierarchicalCore;
using Model.Solvers;
// нужно дорабатывать для призм( если нужно... )
/// <summary>
/// Главный класс задачи МКЭ: хранит сетку, матрицу, правую часть
/// и умеет всё это счастье собрать, навесить краевые условия и решить.
/// Если что-то не работает – скорее всего я тут понаписал фигни
/// </summary>
public class Problem
{
    private IGlobalMatrix matrix;
    private IGlobalMatrix dirichletMatrix;
    private readonly string matrixType;
    public double[] rightPart;
    public double[] DirichletQ;            // знаение весов первого краевого условия
    public IMesh mesh { get; }
    private Func<ReadOnlySpan<double>, double> Lambda { get; set; }
    private Func<ReadOnlySpan<double>, double> Gamma { get; set; }
    private Func<ReadOnlySpan<double>, double>? F { get; set; } // равая часть f (в локальных координатах элемента)
    // тпереь по краевым условиям
    private Func<ReadOnlySpan<double>, double>? Theta { get; set; } // θ для S2 (в локальных координатах граничного элемента)
    private Func<ReadOnlySpan<double>, double>? Beta { get; set; } // β для S3
    private Func<ReadOnlySpan<double>, double>? UBeta { get; set; } // u_β для S3 (по формуле там λ * ∂u/∂n|_(s_3 ) + β( u|_(s_3 )-u_β )=0 (скопировал из ворда хаха) 
    private ReadOnlySpan<double> RightPart => rightPart;
    public int UnknownCount => FreeDOFCount;
    public IGlobalMatrix Matrix => matrix;
    public IGlobalMatrix DirichletMatrix => dirichletMatrix;
    private int VertexCount { get; }
    public int DOFCount { get; set; }
    public int FreeDOFCount { get; set; }
    private double[] dirichletValues;        // значения u_g на всех DOF
    private bool[] isDirichlet;            // пометка: DOF относится к S1

    private int[] globalToReduced;

    public double[] Solve { get; set; }


    /// <summary>
    /// Конструктор задачи МКЭ.
    /// Тут выбираем коэффициенты λ и γ, тип глобальной матрицы и систему координат,
    /// а вот тип конечных элементов выберем уже позже в InitializeProblem.
    /// </summary>
    /// <param name="lambda">Функция λ(·) в локальных координатах.</param>
    /// <param name="gamma">Функция γ(·) в локальных координатах.</param>
    /// <param name="TMatrix">
    /// Строковый идентификатор типа матрицы (например, "RowColSparseMatrix"),
    /// который понимает MatrixCreator.
    /// </param>
    /// <param name="coordinateSystem">
    /// Выбранная система координат (декартова, полярная, цилиндрическая и т.д.).
    /// </param>
    public Problem(Func<ReadOnlySpan<double>, double> lambda, Func<ReadOnlySpan<double>, double> gamma, string TMatrix, ICoordinateSystem2D coordinateSystem)
    {
        mesh = new Mesh2D(coordinateSystem);
        Lambda = lambda;
        Gamma = gamma;
        matrixType = TMatrix;
    }

    public void InitializeProblem<TFiniteElem, TBoundary>(Func<ReadOnlySpan<double>, double> Func, string path) where TFiniteElem : IFiniteElement, new()
                                                        where TBoundary : IBoundaryElement, new()
    {
        using var reader = new StreamReader(path);
        InitializeProblem<TFiniteElem, TBoundary>(Func, reader);
    }

    /// <summary>
    /// Полная инициализация задачи: читаем сетку из файла, считаем DOF,
    /// перенумеровываем первый край в хвост, строим портрет и выделяем память под всё.
    /// Коротко: после этого метода задача официально "готова к сборке".
    /// </summary>
    /// <typeparam name="TFiniteElem">
    /// Тип объёмного конечного элемента.
    /// </typeparam>
    /// <typeparam name="TBoundary">
    /// Тип граничного конечного элемента (соответствующий базису для границы).
    /// </typeparam>
    public void InitializeProblem<TFiniteElem, TBoundary>(Func<ReadOnlySpan<double>, double> firstBoundary, TextReader reader) where TFiniteElem : IFiniteElement, new()
                                                            where TBoundary : IBoundaryElement, new()
    {
        mesh.Input<TFiniteElem, TBoundary>(reader);
        (_, DOFCount) = mesh.NumerateDof(); // пока возьмем полное число степеней свободы

        FreeDOFCount = mesh.RenumberFirstCondition(DOFCount); // перенумеруем с учетом первого граничного условия

        DirichletQ = new double[DOFCount - FreeDOFCount];
        dirichletValues = new double[DOFCount];
        Solve = new double[DOFCount];
        //Посмтроение списка смежности для глобаной матрицы массы
        var Boundaryadjacency = mesh.CreateAdjacencyListDirichlet(DOFCount - FreeDOFCount, FreeDOFCount);
        dirichletMatrix = MatrixCreator.CreateMatrix(matrixType, Boundaryadjacency);

        
        //Учёт первого краевого условия
        SetFirstBoundaryData(firstBoundary);

        var adjacency = mesh.CreateAdjacencyList(FreeDOFCount);
        matrix = MatrixCreator.CreateMatrix(matrixType, adjacency); // разбил на две строки для читаемости 

        rightPart = new double[FreeDOFCount]; // глобальный вектор правой части тоже на все DOF

        // Массивы для S1
        isDirichlet = new bool[DOFCount];

        // Всё, что "уехало в хвост" — считаем Dirichlet
        for (int i = FreeDOFCount; i < DOFCount; ++i)
            isDirichlet[i] = true;
    }
    /// <summary>
    /// Задать объёмную правую часть f(x) (точнее, f в локальных координатах).
    /// Если не вызвать – будем жить в режиме однородной правой части.
    /// </summary>
    /// <param name="f">Функция правой части f от локальных координат элемента.</param>
    public void SetRightHandSide(Func<ReadOnlySpan<double>, double> f)
    {
        F = f;
    }
    /// <summary>
    /// Задать значения первого краевого условия (Dirichlet( Дирихлет:) )) по номеру DOF.
    /// </summary>
    /// <param name="valueByDof">
    /// Функция, выдающая значение u_g для каждого DOF с индексом i.
    /// Вызывается только для DOF с i &gt;= FreeDOFCount.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// вылетает, если InitializeProblem ещё не успели вызвать.
    /// </exception>
    public void SetFirstBoundaryData(Func<ReadOnlySpan<double>, double>? f)
    {
        foreach (var edge in mesh.OfType<BoundaryElement>()) //Проход по всем рёбрам с первым краевым
        {
            if (edge.BoundaryCondition != BoundaryConditions.First) continue;
            var dof = edge.DOF.ToArray();
            //dof.Sort();
            
            var Mass = edge.CalculateMass(_=>1);

            AddLocalMatrixMassWeight(Mass, dof); //Сборка глобальной матрицы массы

            for (int i = 0; i < dof.Length; ++i)
            {
                var Fpsi = edge.CalculateVector(f, beta => 1); //Правая часть СЛАУ
                int globalDof = dof[i];
                if (globalDof >= FreeDOFCount)
                {
                    DirichletQ[globalDof - FreeDOFCount] += Fpsi[i];
                }
            }

        }
        var (residual, iterations, q) = SolverMSG(1E-15, 10000, DirichletQ, DirichletQ.Length, dirichletMatrix);

        for (int i = 0; i < q.Length; ++i)
        {
            dirichletValues[FreeDOFCount + i] = q[i];
            Solve[FreeDOFCount + i] = q[i];
        }

    }
    /// <summary>
    /// Задать данные для краевого условия второго рода (Неймана):
    /// λ ∂u/∂n = θ на соответствующей части границы.
    /// </summary>
    /// <param name="theta">Функция θ в локальных координатах граничного элемента.</param>
    public void SetSecondBoundaryData(Func<ReadOnlySpan<double>, double> theta)
    {
        Theta = theta;
    }
    /// <summary>
    /// Задать данные для краевого условия третьего рода:
    /// λ∂u/∂n + β(u - u_β) = 0.
    /// </summary>
    /// <param name="beta">Функция β в локальных координатах граничного элемента.</param>
    /// <param name="uBeta">Функция u_β (заданное значение решения на границе).</param>
    public void SetThirdBoundaryData(Func<ReadOnlySpan<double>, double> beta, Func<ReadOnlySpan<double>, double> uBeta)
    {
        Beta = beta;
        UBeta = uBeta;
    }
    /// <summary>
    /// Сборка граничной части системы: добавляем вклад от S2 и S3 к правой части и матрице.
    /// Если какие-то функции не заданы – соответствующие куски просто пропускаются.
    /// </summary>
    /// <param name="betaOverride">
    /// Опциональная замена β.
    /// </param>
    /// <param name="uBetaOverride">
    /// Опциональная замена u_β.
    /// </param>
    public void AssembleBoundaryPart(Func<ReadOnlySpan<double>, double>? betaOverride = null,
                                     Func<ReadOnlySpan<double>, double>? uBetaOverride = null)
    {
        if (betaOverride is not null) Beta = betaOverride;
        if (uBetaOverride is not null) UBeta = uBetaOverride;

        foreach (var BFE in mesh.OfType<BoundaryElement>()) // BFE - boundatyFiniteElement или как там.. 
        {
            var boundaryElem = (IBoundaryElement)BFE;  // граничный элемент
            var cond = boundaryElem.BoundaryCondition; // граничное условие этого элемента

            //const int edgeIndex = 0; // пока что работаем только с первой гранью граничного элемента
            var dof = BFE.DOF;       // глобальные номера DOF этого элемента

            switch (cond)
            {
                case BoundaryConditions.Second:
                    if (Theta is null || Beta is null) continue; // пропускаем, если не задали функцию θ
                    //var fLoc2 = LocalRectangleElementAssembler.CalculateBoundaryVector(BFE, edgeIndex, Theta);
                    var fLoc2 = BFE.CalculateVector(Theta, (ReadOnlySpan<double> beta) => 1);
                    for (int i = 0; i < dof.Length; i++)
                    {
                        int globalDof = dof[i];
                        if (globalDof < FreeDOFCount)
                            rightPart[globalDof] += fLoc2[i];
                    }
                    break;
                case BoundaryConditions.Third:
                    if (Beta is null || UBeta is null) continue; // пропускаем, если не задали β или u_β
                    //var BLoc = LocalRectangleElementAssembler.CalculateBoundaryMatrixS3(BFE, edgeIndex, Beta);
                    var BLoc = BFE.CalculateMass(Beta);
                    AddLocalMatrixWithDirichlet(BLoc, dof);

                    //var fLoc3 = LocalRectangleElementAssembler.CalculateBoundaryVector(BFE, edgeIndex, ξ => Beta(ξ) * UBeta(ξ));
                    var fLoc3 = BFE.CalculateVector(UBeta, Beta);
                    for (int i = 0; i < dof.Length; i++)
                    {
                        int globalDof = dof[i];
                        if (globalDof < FreeDOFCount)
                            rightPart[globalDof] += fLoc3[i];
                    }
                    break;
                case BoundaryConditions.First: // я могу ошибаться, но вроде тут не берем первые краевые
                default:
                    break;
            }
        }
    }
    /// <summary>
    /// Сборка объёмной части: матрицы жёсткости, массы и объёмной правой части.
    /// После вызова этого метода у вас появляется нормальная СЛАУ, а не просто грустная пустая матрица.
    /// </summary>
    /// <param name="f">
    /// Опциональная правая часть. Если передать null, используется то, что было задано через SetRightHandSide.
    /// </param>
    public void AssembleVolumePart(Func<ReadOnlySpan<double>, double>? f = null)
    {
        if (f is not null) F = f;
        Array.Clear(rightPart, 0, rightPart.Length); // обнуляем вектор правой части перед сборкой
        foreach (var elem in mesh)
        {
            if (elem is IBoundaryElement) continue;  // пока пропускаем чисто граничные элементы

            var dof = elem.DOF;                      // глобальные номера DOF этого элемента

            //if (index == 0)
            //{
            //    Lambda = (ReadOnlySpan<double> coords) => 10;
            //    F = (ReadOnlySpan<double> coords) => -20;
            //}
            //else if (index == 1 || index == 2)
            //{
            //    Lambda = (ReadOnlySpan<double> coords) => 1;
            //    F = (ReadOnlySpan<double> coords) => 0;
            //}
            

            //  и спидран по локальным матрицам, закидываем их в глоб матрицу
            var Ge = elem.CalculateStiffness(Lambda);
            var Me = elem.CalculateMass(Gamma);
            AddLocalMatrixWithDirichlet(Ge, dof);
            AddLocalMatrixWithDirichlet(Me, dof);

            //ILocalMatrix G_M = new LocalMatrix(dof.Length);

            //for (int i = 0; i < dof.Length; ++i)
            //{
            //    for (int j = 0; j < dof.Length; ++j)
            //    {
            //        G_M[i, j] = Ge[i, j] + Me[i, j];
            //    }
            //}




            // собираем локальную правую часть

            if (F is not null && elem is IFiniteElementWithNumericIntegration numElem) // если численно интегрируем. вроде кто-то делал аналитическое, поправьте, ежели стоит. авось я опростоволосился 
            {
                var Fe = numElem.LocalRightPart(F, _ => 1);
                for (int i = 0; i < dof.Length; i++)
                {
                    int globalDof = dof[i];
                    if (globalDof < FreeDOFCount)
                        rightPart[globalDof] += Fe[i];
                }
            }
        }
    }

    public void AddLocalMatrixMassWeight(ILocalMatrix local, ReadOnlySpan<int> dof)
    {
        int n = dof.Length;
        // Отображение "локальный индекс -> индекс в сжатой матрице только по свободным DOF"
        var localToReduced = new int[n];
        int m = 0;
        for (int i = 0; i < n; i++)
        {
            int index = dof[i] - FreeDOFCount;
            localToReduced[i] = (index >= 0) ? index : -1;
            if (localToReduced[i] >= 0) m++;
        }
        if (m == 0) return;

        var reduced = new LocalMatrix(m);
        var reducedDof = new int[m];

        int r = 0;
        for (int i = 0; i < n; i++)
        {
            if (localToReduced[i] < 0) continue;
            reducedDof[r] = localToReduced[i];

            int c = 0;
            for (int j = 0; j < n; j++)
            {
                if (localToReduced[j] < 0) continue;
                reduced[r, c++] += local[i, j];
            }
            r++;
        }
        dirichletMatrix.AddLocalMatrix(reduced, reducedDof);
    }

    /// <summary>
    /// Добавляет локальную матрицу одного элемента в глобальную,
    /// учитывая первый край (Dirichlet): фиксированные DOF в матрицу не попадают,
    /// их вклад уезжает в правую часть.
    /// </summary>
    /// <param name="local">Локальная матрица элемента (G, M, S3 и т.д.).</param>
    /// <param name="dof">Глобальные номера степеней свободы этого элемента.</param>
    private void AddLocalMatrixWithDirichlet(ILocalMatrix local, ReadOnlySpan<int> dof)
    {
        int n = dof.Length;
        // Отображение "локальный индекс -> индекс в сжатой матрице только по свободным DOF"
        var localToReduced = new int[n];
        int m = 0;
        for (int i = 0; i < n; i++)
        {
            if (dof[i] < FreeDOFCount) localToReduced[i] = m++;
            else localToReduced[i] = -1;
        }
        // Если в элементе вообще нет свободных DOF — он не даёт вклад в систему
        if (m == 0) return;

        var reduced = new LocalMatrix(m);

        for (int i = 0; i < n; i++)
        {
            int freeRowIndex = localToReduced[i];
            if (freeRowIndex < 0) continue;

            int globalRowDof = dof[i];

            for (int j = 0; j < n; j++)
            {
                double val = local[i, j];
                int globalColDof = dof[j];

                int freeColIndex = (globalColDof < FreeDOFCount) ? localToReduced[j] : -1;

                if (freeColIndex >= 0)
                {
                    // оба DOF свободные -> идёт в матрицу
                    reduced[freeRowIndex, freeColIndex] += val;
                }
                else if (globalColDof >= FreeDOFCount && isDirichlet[globalColDof])
                {
                    // столбец — Dirichlet-DOF: переносим A_ij * u_g в правую часть
                    var Au = val * dirichletValues[globalColDof];
                    rightPart[globalRowDof] -= Au;
                }
            }
        }
        var reducedDof = new int[m];
        for (int localIndex = 0; localIndex < n; localIndex++)
        {
            int freeIndex = localToReduced[localIndex];
            if (freeIndex >= 0)
            {
                reducedDof[freeIndex] = dof[localIndex];
            }
        }
        matrix.AddLocalMatrix(reduced, reducedDof);
    }
    /// <summary>
    /// Решает систему методом ЛОС (LOS) с неполной факторизацией
    /// и возвращает невязку, число итераций и найденный вектор по свободным DOF.
    /// </summary>
    /// <param name="eps">Допуск по невязке.</param>
    /// <param name="maxIter">Максимальное число итераций, если метод не хочет сотрдничать.</param>
    /// <returns>
    /// Кортеж:
    /// residual – норма невязки,
    /// iterations – сколько итераций реально сделали,
    /// solution – вектор решения по свободным степеням свободы.
    /// </returns>
    public (double residual, int iterations, double[] solution) SolverLOS(double eps, int maxIter)
    {
        var factorizationBuilder = new LUBuilder();
        var factorization = factorizationBuilder.CreateFactorization(matrix);

        using var solver = new LOS
        {
            Matrix = matrix,
            Factorization = factorization
        };
        var solutionFree = new double[FreeDOFCount];
        var (residual, iterations) = solver.Solve(rightPart, solutionFree, eps, maxIter);

        return (residual, iterations, solutionFree);
    }
    /// Решает систему методом МСГ (MSG) с неполной факторизацией.
    /// </summary>
    /// <param name="eps">Допустимая невязка.</param>
    /// <param name="maxiter">Максимальное количество итераций.</param>
    /// <returns>
    /// Кортеж:
    /// residual – финальная невязка,
    /// iterations – количество выполненных итераций,
    /// solution – вектор решения по свободным DOF.
    /// </returns>
    public (double residual, int iterations, double[] solution) SolverMSG(double eps, int maxiter, double[] RightPart, int SolutionSize, IGlobalMatrix MATRIX)
    {
        var factorizationBuilder = new LUBuilder();
        var factorization = factorizationBuilder.CreateFactorization(MATRIX);

        using var solver = new MSG
        {
            Matrix = MATRIX,
            Factorization = factorization
        };

        var solution = new double[SolutionSize];

        var (residual, iterations) = solver.Solve(RightPart, solution, eps, maxiter);

        return (residual, iterations, solution);
    }
    /// <summary>
    /// Вычисляет приближённое значение численного решения u_h(x, y) в заданной точке.
    /// берём точку, ищем, в какой элемент она попала, и считаем сумму q_i φ_i.
    /// </summary>
    /// <param name="x">Координата x в глобальной системе.</param>
    /// <param name="y">Координата y в глобальной системе.</param>
    /// <param name="solution">
    /// Вектор решения по свободным DOF (например, тот, что вернули SolverLOS/SolverMSG).
    /// </param>
    /// <param name="accuracy">
    /// Допуск для проверки "точка внутри элемента". Чем больше, тем добрее, но и тем больше риск попасть не туда.
    /// </param>
    /// <returns>Численное значение решения u_h(x, y) в данной точке.</returns>
    /// <exception cref="ArgumentException">
    /// Если точка не попала ни в один элемент сетки.
    /// </exception>
    public double EvaluateAtPoint(double x, double y, ReadOnlySpan<double> solution, double accuracy) // ну и тот, ради кого мы все тут собрались 
    {// записать алгоритм из теории прост.. думал я..
     // точка в виде массива для ToLocal
        double[] point = { x, y };
        double u_h = 0;
        foreach (var elem in mesh)
        {
            // пропускаем чисто граничные элементы
            if (elem is IBoundaryElement) continue;
            if (elem is not IFiniteElementWithNumericIntegration numElem) continue; // данный тип элемента не умеет считать базис / ToLocal

            var mesh2D = (IMesh2D)mesh;


            var ToLocalBuf = new double[3];
            double Jac = (mesh2D[elem.Vertex[1]].X - mesh2D[elem.Vertex[0]].X) * (mesh2D[elem.Vertex[2]].Y - mesh2D[elem.Vertex[0]].Y) -
            (mesh2D[elem.Vertex[1]].Y - mesh2D[elem.Vertex[0]].Y) * (mesh2D[elem.Vertex[2]].X - mesh2D[elem.Vertex[0]].X);

            ToLocalBuf[0] = Math.Abs(((x - mesh2D[elem.Vertex[0]].X) * (mesh2D[elem.Vertex[2]].Y - mesh2D[elem.Vertex[0]].Y) -
                (y - mesh2D[elem.Vertex[0]].Y) * (mesh2D[elem.Vertex[2]].X - mesh2D[elem.Vertex[0]].X)) / Jac);

            ToLocalBuf[1] = Math.Abs(((mesh2D[elem.Vertex[1]].X - mesh2D[elem.Vertex[0]].X) * (y - mesh2D[elem.Vertex[0]].Y) -
                (mesh2D[elem.Vertex[1]].Y - mesh2D[elem.Vertex[0]].Y) * (x - mesh2D[elem.Vertex[0]].X)) / Jac);

            ToLocalBuf[2] = Math.Abs(((mesh2D[elem.Vertex[1]].X - x) * (mesh2D[elem.Vertex[2]].Y - y) - 
                (mesh2D[elem.Vertex[1]].Y - y) * (mesh2D[elem.Vertex[2]].X - x)) / Jac);



            if (Math.Abs((ToLocalBuf[0] + ToLocalBuf[1] + ToLocalBuf[2]) - 1) > accuracy  ) continue;

            double[] local = [ToLocalBuf[0], ToLocalBuf[1]];
            // наш элемент найден — считаем u_h(x,y)

            var basis = numElem.Basis;
            var dof = elem.DOF;

            // и в цикле считаем сумму φ_i * q_i
            for (int i = 0; i < dof.Length; i++)
            {
                int globalDof = dof[i];
                //double q = globalDof < FreeDOFCount ? solution[globalDof] : dirichletValues[globalDof]; // либо из решателя значение, либо dof с первым краевым
                double q = solution[globalDof];
                double φ = basis[i].Value(local);
                u_h += q * φ;
            }

            return u_h;
        }

        throw new ArgumentException($"Точка ({x}, {y}) вне области сетки или не найден элемент.");
    }
    public (double u, double ux, double uy) EvaluateAtPointWithDerivatives(double x, double y, ReadOnlySpan<double> solution, double accuracy)
    {
        double[] point = { x, y };

        foreach (var elem in mesh)
        {
            if (elem is IBoundaryElement) continue;
            if (elem is not IFiniteElementWithNumericIntegration numElem) continue;

            var local = numElem.ToLocal(point).ToArray();
            double xi = local[1], eta = local[2];
            bool isInside = false;
            if (xi < -accuracy || eta < -accuracy) continue;
            if (elem.Vertex.Length == 3 || elem.Vertex.Length == 6 || elem.Vertex.Length == 10)
            {
                if ((xi + eta) <= 1 + accuracy)
                    isInside = true;
            }
            else
            {
                if (xi <= 1 + accuracy && eta <= 1 + accuracy)
                    isInside = true;
            }
            if (!isInside) continue;

            var p00 = numElem.ToGlobal([0.0, 0.0]).ToArray();
            var p10 = numElem.ToGlobal([1.0, 0.0]).ToArray();
            var p01 = numElem.ToGlobal([0.0, 1.0]).ToArray();

            double hx = p10[0] - p00[0];
            double hy = p01[1] - p00[1];

            // d/dx = (1/hx) d/dxi, d/dy = (1/hy) d/deta
            double invHx = 1.0 / hx;
            double invHy = 1.0 / hy;

            double u = 0.0, ux = 0.0, uy = 0.0;

            var basis = numElem.Basis;
            var dof = elem.DOF;

            for (int i = 0; i < dof.Length; i++)
            {
                int gd = dof[i];
                double q = gd < FreeDOFCount ? solution[gd] : dirichletValues[gd];

                double phi = basis[i].Value(local);
                var dphi = basis[i].Diff(local); // (d/dxi, d/deta)

                u += q * phi;
                ux += q * (dphi[0] * invHx);
                uy += q * (dphi[1] * invHy);
            }

            return (u, ux, uy);
        }

        throw new ArgumentException($"Точка ({x}, {y}) вне области сетки или не найден элемент.");
    }
    public double DistanceL2Triangle(IMesh2D mesh2d, Func<ReadOnlySpan<double>, double> UAnalitic,
        ICoordinateSystem2DF system2D)
        
    {
        double normL2 = 0;
        foreach (var elem in mesh2d)
        {
            if (elem is IBoundaryElement) continue;

            var A = mesh2d[elem.Vertex[0]];
            var B = mesh2d[elem.Vertex[1]];
            var C = mesh2d[elem.Vertex[2]];

            double[,] MasterJac =  {
                { B.X - A.X, C.X - A.X },
                { B.Y - A.Y, C.Y - A.Y }
            };

            double DetMJ =
                  (MasterJac[0, 0] * MasterJac[1, 1])
                - (MasterJac[1, 0] * MasterJac[0, 1]);

            var kastelem = ((IFiniteElementWithNumericIntegration)elem);
            foreach (var q in ((IFiniteElementWithNumericIntegration)elem).Quadrature)
            {
                Span<double> QuadraGlobal = kastelem.ToGlobal(q.p).ToArray();
                double DetCS = system2D.Jacobian(QuadraGlobal);
                var value = UAnalitic(QuadraGlobal) - EvaluateAtPoint(QuadraGlobal[0], QuadraGlobal[1],Solve,1e-10);
                normL2 += value * value * q.w * Math.Abs(DetCS) * Math.Abs(DetMJ);
            }
        }
        return Math.Sqrt(normL2);
    }
}

