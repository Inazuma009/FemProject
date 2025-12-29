using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;
using Model.Api;
using Model.Classes;
using Model.FiniteElements.Triangle.HierarchicalCore;
using Model.Utils;
using Telma;
using ViewModel;
namespace HierarichalQuadraticTriangleTest_Mine_;

    [TestClass]
    public sealed class MasterTriangleTests
    {
    private static string MasterElement => """
        3
        0 0
        1 0
        0 1
        1
        0 1 2 10
        3
        0 1 1 10
        0 2 1 10
        1 2 1 10
    """;
   
    [TestMethod]
        
    public void StandardTriangleWithAllDirichlets()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );
        static double uBound(ReadOnlySpan<double> coords) => coords[0];


        using var reader = new StringReader(MasterElement);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );
        Func<ReadOnlySpan<double>, double> function = (ReadOnlySpan<double> coords) => coords[0];
        problem.SetRightHandSide(function);
        //problem.SetSecondBoundaryData(_ => 1.0);
        // problem.SetThirdBoundaryData(beta: _ => 1.0, uBeta: _ => 1.0);
        problem.AssembleVolumePart(function);
        problem.AssembleBoundaryPart();

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            Console.WriteLine($"(x,y) = ({x},{y})");
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({uBound([x, y])})");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
    }
    private static string MasterElementWith2DirichletsAndNeumann => """
        3
        0 0
        1 0 
        0 1
        1
        0 1 2 10
        3
        0 1 1 10
        0 2 1 10
        1 2 2 10
        """;
    [TestMethod]
    public void MasterTriangleWith2DirichletsAndNeumann()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));

        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 2.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0];
        static double theta(ReadOnlySpan<double> coords) => 1/Math.Sqrt(2);
        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => 1;

        using var reader = new StringReader(MasterElementWith2DirichletsAndNeumann);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary:uBound,
            reader
        );
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => 2*coords[0];
        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
         problem.SetThirdBoundaryData(beta,uBeta);
        problem.AssembleVolumePart();
        problem.AssembleBoundaryPart();

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        
        var mesh = (IMesh2D)problem.mesh;
        Console.WriteLine("Solution: ");
        Console.Write("[");
        for (int i=0;i<6;i++)
        {
            Console.Write($"{problem.Solve[i]}"+"; ");
        }
        Console.WriteLine("]");
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"[{x},{y}];{u}; {uBound([x, y])};{Math.Abs(uBound([x,y])-u):E15}");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
        (var x1, var y1) = (0.5, 0);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);

        Console.WriteLine($"[{x1},{y1}];{u1};{uBound([x1, y1])};{Math.Abs(uBound([x1, y1]) - u1):E15}");
        Assert.AreEqual(u1, uBound([x1, y1]), 1E-10);

        (var x2, var y2) = (0.5, 0.5);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"[{x2},{y2}];{u2};{uBound([x2, y2])};{Math.Abs(uBound([x2, y2]) - u2):E15}");
        Assert.AreEqual(u2, uBound([x2, y2]), 1E-10);

        (var x3, var y3) = (0, 0.5);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"[{x3},{y3}];{u3};{uBound([x3, y3])};{Math.Abs(uBound([x3, y3]) - u3):E15}");
        Assert.AreEqual(u3, uBound([x3, y3]), 1E-10);

    }
    //RESULT: получили снова вектор (~0,0,0,0,1,0), так как функция u=x линейная, 
    //квадратичные функции вклада не дают.

    private static string MasterElementWithRobin => """
        3
        0 0
        1 0 
        0 1
        1
        0 1 2 10
        3
        0 1 1 10
        0 2 1 10
        1 2 3 10
        """;
    [TestMethod]
    public void StandardTriangleWithRobinTrueFuncIsLinear()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0];
        static double theta(ReadOnlySpan<double> coords) => 1;
        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => coords[0]+1/Math.Sqrt(2);

        using var reader = new StringReader(MasterElementWithRobin);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );
        Func<ReadOnlySpan<double>, double> function = (ReadOnlySpan<double> coords) => coords[0];
        problem.SetRightHandSide(function);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(function);
        problem.AssembleBoundaryPart(beta,uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            Console.WriteLine($"(x,y) = ({x},{y})");
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({uBound([x, y])})");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }//RESULT (~0,0,0,0,1,0)
    }
    
    [TestMethod]
    public void MasterTriangleWith2DiricheltsTrueFuncIsQuadratic()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0] * coords[1];
        static double theta(ReadOnlySpan<double> coords) => 1/Math.Sqrt(2);
        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => 1;

        using var reader = new StringReader(MasterElementWith2DirichletsAndNeumann);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );
        Func<ReadOnlySpan<double>, double> function = (ReadOnlySpan<double> coords) => coords[0]*coords[1];
        problem.SetRightHandSide(function);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(function);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            Console.WriteLine($"(x,y) = ({x},{y})");
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({uBound([x, y])})");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
    }//RESULT (1,0,0,0,0,0)
    [TestMethod]
    public void StandardTriangleWithRobinTrueFuncIsQuadratic()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0] * coords[1];
        static double theta(ReadOnlySpan<double> coords) =>  coords[0]/ Math.Sqrt(2) + coords[1]/Math.Sqrt(2);
        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => coords[0]/Math.Sqrt(2)+coords[1]/Math.Sqrt(2)+
            coords[0]* coords[1];

        using var reader = new StringReader(MasterElementWithRobin);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );
        Func<ReadOnlySpan<double>, double> function = (ReadOnlySpan<double> coords) => coords[0] * coords[1];
        problem.SetRightHandSide(function);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(function);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            Console.WriteLine($"(x,y) = ({x},{y})");
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({uBound([x, y])})");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
    }//RESULT (1,0,0,0,0,0)

}

[TestClass]
public sealed class TwoMasterTrianglesTests
{
    private static string TwoStandTrianglesWithAllDirichlets => """
        4
        0 0
        1 0 
        0 1
        1 1
        2
        0 1 2 10
        1 2 3 10
        5
        0 1 1 10
        0 2 1 10
        1 2 1 10
        2 3 1 10
        1 3 1 10
        """;
    [TestMethod]
    public void TwoMasterTrianglesTrueFuncIsLinear()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0];
        static double theta(ReadOnlySpan<double> coords) =>1;
        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => 1;
          

        using var reader = new StringReader(TwoStandTrianglesWithAllDirichlets);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0];

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
           
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"({x},{y});{u};{uBound([x, y])}");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
    }
    private static string TwoStandTrianglesWithRobinNeumannDirichlet => """
        4
        0 0
        1 0 
        0 1
        1 1
        2
        0 1 2 10
        1 2 3 10
        4
        0 1 3 10
        0 2 1 10
        2 3 3 10
        1 3 2 10
        """;
    [TestMethod]
    public void TwoMasterTrianglesTrueFuncIsLinear2()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));

            
        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0];
        static double theta(ReadOnlySpan<double> coords)
        {
           
            if (coords[0] == 1) return 1;
            return 0;
        }
        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => coords[0];


        using var reader = new StringReader(TwoStandTrianglesWithRobinNeumannDirichlet);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0];

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);
        Console.WriteLine("Solution: ");
        Console.Write("[");
        for (int i = 0; i < 9; i++)
        {
            Console.Write($"{problem.Solve[i]}" + "; ");
        }
        Console.WriteLine("]");
        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
           
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"[{x}, {y}];{u};{uBound([x, y])};{Math.Abs(uBound([x,y])-u)}");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
        (var x1, var y1) = (0.5, 0.5);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);
        Console.WriteLine($"[{x1},{y1}];{u1};{uBound([x1, y1])};{Math.Abs(uBound([x1, y1]) - u1):E15}");
        Assert.AreEqual(u1, uBound([x1, y1]), 1E-10);
        (var x2, var y2) = (0, 0.5);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"[{x2},{y2}];{u2};{uBound([x2, y2])};{Math.Abs(uBound([x2, y2]) - u2):E15}");
        Assert.AreEqual(u2, uBound([x2, y2]), 1E-10);
        (var x3, var y3) = (0.5, 0);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"[{x3},{y3}];{u3};{uBound([x3, y3])};{Math.Abs(uBound([x3, y3]) - u3):E15}");
        Assert.AreEqual(u3, uBound([x3, y3]), 1E-10);
        (var x4, var y4) = (1, 0.5);
        var u4 = problem.EvaluateAtPoint(x4, y4, problem.Solve, 1E-16);
        Console.WriteLine($"[{x4},{y4}];{u4};{uBound([x4, y4])};{Math.Abs(uBound([x4, y4]) - u4):E15}");
        Assert.AreEqual(u4, uBound([x4, y4]), 1E-10);
        (var x5, var y5) = (0.5, 1);
        var u5 = problem.EvaluateAtPoint(x5, y5, problem.Solve, 1E-16);
        Console.WriteLine($"[{x5},{y5}];{u5};{uBound([x5, y5])};{Math.Abs(uBound([x5, y5]) - u5):E15}");
        Assert.AreEqual(u5, uBound([x5, y5]), 1E-10);
    }
    [TestMethod]
    public void TwoStandardTrianglesTrueFuncIsQuadratic()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0]*coords[0];
        static double theta(ReadOnlySpan<double> coords)
        {
           
            if (coords[0] == 1) return 2*coords[0];
            return 0;
        }
        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => coords[0]*coords[0];


        using var reader = new StringReader(TwoStandTrianglesWithRobinNeumannDirichlet);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0]*coords[0]-2;

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
       for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
           
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"( {x} , {y} ); {u} ; {uBound([x, y])}");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
        (var x1, var y1) = (0.5, 0.5);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);
        Console.WriteLine($"({x1},{y1});{u1};{uBound([x1, y1])}");
        Assert.AreEqual(u1, uBound([x1, y1]), 1E-10);
        (var x2, var y2) = (0, 0.5);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"({x2},{y2});{u2};{uBound([x2, y2])}");
        Assert.AreEqual(u2, uBound([x2, y2]), 1E-10);
        (var x3, var y3) = (0.5, 0);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"({x3},{y3});{u3};{uBound([x3, y3])}");
        Assert.AreEqual(u3, uBound([x3, y3]), 1E-10);
        (var x4, var y4) = (1, 0.5);
        var u4 = problem.EvaluateAtPoint(x4, y4, problem.Solve, 1E-16);
        Console.WriteLine($"({x4},{y4});{u4};{uBound([x4, y4])}");
        Assert.AreEqual(u4, uBound([x4, y4]), 1E-10);
        (var x5, var y5) = (0.5, 1);
        var u5 = problem.EvaluateAtPoint(x5, y5, problem.Solve, 1E-16);
        Console.WriteLine($"({x5},{y5});{u5};{uBound([x5, y5])}");
        Assert.AreEqual(u5, uBound([x5, y5]), 1E-10);
    }
    [TestMethod]
    public void TwoMasterTrianglesTrueFuncIsQuadratic2()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0] * coords[1];
        static double theta(ReadOnlySpan<double> coords)
        {
           
            if (coords[0] == 1) return coords[1];
            return 0;
        }
        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords)
        {
            if (coords[1] == 0) return -coords[0];
            if (coords[1] == 1) return 2*coords[0];
            return 0;
        }
            

        using var reader = new StringReader(TwoStandTrianglesWithRobinNeumannDirichlet);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0] * coords[1];

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        Console.WriteLine("Solution: ");
        Console.Write("[");
        for (int i = 0; i < 9; i++)
        {
            Console.Write($"{problem.Solve[i]}" + "; ");
        }
        Console.WriteLine("]");
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];

            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"[{x}, {y}];{u};{uBound([x, y])};{Math.Abs(uBound([x, y]) - u)}");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
        (var x1, var y1) = (0.5, 0.5);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);
        Console.WriteLine($"[{x1},{y1}];{u1};{uBound([x1, y1])};{Math.Abs(uBound([x1, y1]) - u1):E15}");
        Assert.AreEqual(u1, uBound([x1, y1]), 1E-10);
        (var x2, var y2) = (0, 0.5);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"[{x2},{y2}];{u2};{uBound([x2, y2])};{Math.Abs(uBound([x2, y2]) - u2):E15}");
        Assert.AreEqual(u2, uBound([x2, y2]), 1E-10);
        (var x3, var y3) = (0.5, 0);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"[{x3},{y3}];{u3};{uBound([x3, y3])};{Math.Abs(uBound([x3, y3]) - u3):E15}");
        Assert.AreEqual(u3, uBound([x3, y3]), 1E-10);
        (var x4, var y4) = (1, 0.5);
        var u4 = problem.EvaluateAtPoint(x4, y4, problem.Solve, 1E-16);
        Console.WriteLine($"[{x4},{y4}];{u4};{uBound([x4, y4])};{Math.Abs(uBound([x4, y4]) - u4):E15}");
        Assert.AreEqual(u4, uBound([x4, y4]), 1E-10);
        (var x5, var y5) = (0.5, 1);
        var u5 = problem.EvaluateAtPoint(x5, y5, problem.Solve, 1E-16);
        Console.WriteLine($"[{x5},{y5}];{u5};{uBound([x5, y5])};{Math.Abs(uBound([x5, y5]) - u5):E15}");
        Assert.AreEqual(u5, uBound([x5, y5]), 1E-10);
    }
    

}

[TestClass]
public sealed class NotMasterTriangleTests
{
    private static string NotStandardTriangle => """
        3
        0 0 
        2 0
        0 1
        1
        0 1 2 10
        3
        1 2 1 10
        0 1 2 10
        0 2 3 10
        """;
    [TestMethod]
    public void OneTriangleTrueFuncIsLinear()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0];
        static double theta(ReadOnlySpan<double> coords) => 0;
        
        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => -1;
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0];

        using var reader = new StringReader(NotStandardTriangle);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            Console.WriteLine($"(x,y) = ({x},{y})");
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({uBound([x, y])})");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
        (var x1, var y1) = (1, 0);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);
        Console.WriteLine($"FEM U: = ({u1}), Analytic U: = ({uBound([x1, y1])})");
        Assert.AreEqual(u1, uBound([x1, y1]), 1E-10);
        (var x2, var y2) = (1, 0.5);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"FEM U: = ({u2}), Analytic U: = ({uBound([x2, y2])})");
        Assert.AreEqual(u2, uBound([x2, y2]), 1E-10);
        (var x3, var y3) = (0, 0.5);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"FEM U: = ({u3}), Analytic U: = ({uBound([x3, y3])})");
        Assert.AreEqual(u3, uBound([x3, y3]), 1E-10);
        //(var x4, var y4) = (1, 0.5);
        //var u4 = problem.EvaluateAtPoint(x4, y4, problem.Solve, 1E-16);
        //Console.WriteLine($"FEM U: = ({u4}), Analytic U: = ({uBound([x4, y4])})");
        //Assert.AreEqual(u4, uBound([x4, y4]), 1E-10);
        //(var x5, var y5) = (0.5, 1);
        //var u5 = problem.EvaluateAtPoint(x5, y5, problem.Solve, 1E-16);
        //Console.WriteLine($"FEM U: = ({u5}), Analytic U: = ({uBound([x5, y5])})");
        //Assert.AreEqual(u5, uBound([x5, y5]), 1E-10);
    }
    [TestMethod]
    public void OneTriangleTrueFuncIsQuadratic()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0]*coords[0];
        static double theta(ReadOnlySpan<double> coords) => 0;

        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => -2*coords[0];
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0]*coords[0]-2;

        using var reader = new StringReader(NotStandardTriangle);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            Console.WriteLine($"(x,y) = ({x},{y})");
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({uBound([x, y])})");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
        (var x1, var y1) = (1, 0);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);
        Console.WriteLine($"FEM U: = ({u1}), Analytic U: = ({uBound([x1, y1])})");
        Assert.AreEqual(u1, uBound([x1, y1]), 1E-10);
        (var x2, var y2) = (1, 0.5);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"FEM U: = ({u2}), Analytic U: = ({uBound([x2, y2])})");
        Assert.AreEqual(u2, uBound([x2, y2]), 1E-10);
        (var x3, var y3) = (0, 0.5);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"FEM U: = ({u3}), Analytic U: = ({uBound([x3, y3])})");
        Assert.AreEqual(u3, uBound([x3, y3]), 1E-10);
    }


}
[TestClass]
public sealed class TwoNotMasterTriangleTests
{
    private static string TwoNotMasterTriangles => """
        4
        0 0 
        2 0
        0 1
        2 1
        2
        0 1 2 10
        1 2 3 10
        4
        0 1 1 10
        2 3 3 10
        0 2 1 10
        1 3 2 10
        """;
    
    [TestMethod]
    public void TwoTrianglesTrueFuncIsLinear()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0];
        static double theta(ReadOnlySpan<double> coords)
        {
            
            if (coords[0] == 2) return 1;
            return 0;
        }

        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => coords[0];
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0];

        using var reader = new StringReader(TwoNotMasterTriangles);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);
        Console.WriteLine("Solution: ");
        Console.Write("[");
        for (int i = 0; i < 9; i++)
        {
            Console.Write($"{problem.Solve[i]}" + "; ");
        }
        Console.WriteLine("]");
        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"({x},{y});{u};{uBound([x, y])}");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
        (var x1, var y1) = (1, 0);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);

        Console.WriteLine($"({x1},{y1});{u1};{uBound([x1, y1])}");
        Assert.AreEqual(u1, uBound([x1, y1]), 1E-10);

        (var x2, var y2) = (1, 0.5);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"({x2},{y2});{u2};{uBound([x2, y2])}");
        Assert.AreEqual(u2, uBound([x2, y2]), 1E-10);

        (var x3, var y3) = (0, 0.5);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"({x3},{y3});{u3};{uBound([x3, y3])}");
        Assert.AreEqual(u3, uBound([x3, y3]), 1E-10);

        (var x4, var y4) = (1, 1);
        var u4 = problem.EvaluateAtPoint(x4, y4, problem.Solve, 1E-16);
        Console.WriteLine($"({x4},{y4});{u4};{uBound([x4, y4])}");
        Assert.AreEqual(u4, uBound([x4, y4]), 1E-10);

        (var x5, var y5) = (2, 0.5);
        var u5 = problem.EvaluateAtPoint(x5, y5, problem.Solve, 1E-16);
        Console.WriteLine($"({x5},{y5});{u5};{uBound([x5, y5])}");
        Assert.AreEqual(u5, uBound([x5, y5]), 1E-10);
    }
    [TestMethod]
    public void TwoTrianglesTrueFuncIsQuadratic()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0]*coords[0];
        static double theta(ReadOnlySpan<double> coords)
        {
          
            if (coords[0] == 2) return 2*coords[0];
            return 0;
        }

        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => coords[0]*coords[0];
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0]*coords[0] - 2;

        using var reader = new StringReader(TwoNotMasterTriangles);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);
       
        Console.WriteLine("Solution: ");
        Console.Write("[");
        for (int i = 0; i < 9; i++)
        {
            Console.Write($"{problem.Solve[i]}" + "; ");
        }
        Console.WriteLine("]");
        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];

            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"[{x}, {y}];{u};{uBound([x, y])};{Math.Abs(uBound([x, y]) - u)}");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
        (var x1, var y1) = (0, 0.5);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);
        Console.WriteLine($"[{x1},{y1}];{u1};{uBound([x1, y1])};{Math.Abs(uBound([x1, y1]) - u1):E15}");
        Assert.AreEqual(u1, uBound([x1, y1]), 1E-10);
        (var x2, var y2) = (1,0);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"[{x2},{y2}];{u2};{uBound([x2, y2])};{Math.Abs(uBound([x2, y2]) - u2):E15}");
        Assert.AreEqual(u2, uBound([x2, y2]), 1E-10);
        (var x3, var y3) = (1, 0.5);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"[{x3},{y3}];{u3};{uBound([x3, y3])};{Math.Abs(uBound([x3, y3]) - u3):E15}");
        Assert.AreEqual(u3, uBound([x3, y3]), 1E-10);
        (var x4, var y4) = (2, 0.5);
        var u4 = problem.EvaluateAtPoint(x4, y4, problem.Solve, 1E-16);
        Console.WriteLine($"[{x4},{y4}];{u4};{uBound([x4, y4])};{Math.Abs(uBound([x4, y4]) - u4):E15}");
        Assert.AreEqual(u4, uBound([x4, y4]), 1E-10);
        (var x5, var y5) = (1, 1);
        var u5 = problem.EvaluateAtPoint(x5, y5, problem.Solve, 1E-16);
        Console.WriteLine($"[{x5},{y5}];{u5};{uBound([x5, y5])};{Math.Abs(uBound([x5, y5]) - u5):E15}");
        Assert.AreEqual(u5, uBound([x5, y5]), 1E-10);
    }
    [TestMethod]
    public void TwoTrianglesTrueFuncIsCubic()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0]*coords[0]*coords[0];
        static double theta(ReadOnlySpan<double> coords) => 3 * coords[0] * coords[0];
       

        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => coords[0]*coords[0]*coords[0];
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0]*coords[0]*coords[0]-
        6*coords[0];

        using var reader = new StringReader(TwoNotMasterTriangles);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);
        Console.WriteLine("Solution: ");
        Console.Write("[");
        for (int i = 0; i < 9; i++)
        {
            Console.Write($"{problem.Solve[i]}" + "; ");
        }
        Console.WriteLine("]");
        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];

            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"[{x}, {y}];{u};{uBound([x, y])};{Math.Abs(uBound([x, y]) - u)}");
        }
        (var x1, var y1) = (0, 0.5);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);
        Console.WriteLine($"[{x1},{y1}];{u1};{uBound([x1, y1])};{Math.Abs(uBound([x1, y1]) - u1):E15}");

        (var x2, var y2) = (1, 0);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"[{x2},{y2}];{u2};{uBound([x2, y2])};{Math.Abs(uBound([x2, y2]) - u2):E15}");

        (var x3, var y3) = (1, 0.5);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"[{x3},{y3}];{u3};{uBound([x3, y3])};{Math.Abs(uBound([x3, y3]) - u3):E15}");

        (var x4, var y4) = (2, 0.5);
        var u4 = problem.EvaluateAtPoint(x4, y4, problem.Solve, 1E-16);
        Console.WriteLine($"[{x4},{y4}];{u4};{uBound([x4, y4])};{Math.Abs(uBound([x4, y4]) - u4):E15}");
        (var x5, var y5) = (1, 1);
        var u5 = problem.EvaluateAtPoint(x5, y5, problem.Solve, 1E-16);
        Console.WriteLine($"[{x5},{y5}];{u5};{uBound([x5, y5])};{Math.Abs(uBound([x5, y5]) - u5):E15}");

        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreNotEqual(u, uBound([x, y]), 1E-10);
        }
        
        Assert.AreNotEqual(u1, uBound([x1, y1]), 1E-10);
        
        Assert.AreNotEqual(u2, uBound([x2, y2]), 1E-10);
        
        Assert.AreNotEqual(u3, uBound([x3, y3]), 1E-10);
        
        Assert.AreNotEqual(u4, uBound([x4, y4]), 1E-10);
        
        Assert.AreNotEqual(u5, uBound([x5, y5]), 1E-10);
    }
     
    
    [TestMethod]
    public void TwoTrianglesLambdaGammaIsNotConst()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));

        static double lambda(ReadOnlySpan<double> coords) => coords[0] + coords[1];
        static double gamma(ReadOnlySpan<double> coords) => coords[0] + coords[1];
        
        var problem = new Problem(
            lambda,
            gamma,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );

        static double uBound(ReadOnlySpan<double> coords) => coords[0] * coords[0];
        static double theta(ReadOnlySpan<double> coords)
        {
            if (coords[0] == 0) return (-2 * coords[0])*(coords[0]+coords[1]);
            if (coords[0] == 2) return 2 * coords[0]*(coords[0]+coords[1]);
            return 0;
        }

        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => coords[0] * coords[0];
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0]*coords[0]*coords[0]+
            coords[0]*coords[0]*coords[1]-6*coords[0]-2*coords[1];

        using var reader = new StringReader(TwoNotMasterTriangles);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            Console.WriteLine($"(x,y) = ({x},{y})");
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({uBound([x, y])})");
        }
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Assert.AreEqual(u, uBound([x, y]), 1E-10);
        }
        (var x1, var y1) = (1, 0);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);
        Console.WriteLine($"FEM U: = ({u1}), Analytic U: = ({uBound([x1, y1])})");
        Assert.AreEqual(u1, uBound([x1, y1]), 1E-10);
        (var x2, var y2) = (1, 0.5);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"FEM U: = ({u2}), Analytic U: = ({uBound([x2, y2])})");
        Assert.AreEqual(u2, uBound([x2, y2]), 1E-10);
        (var x3, var y3) = (0, 0.5);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"FEM U: = ({u3}), Analytic U: = ({uBound([x3, y3])})");
        Assert.AreEqual(u3, uBound([x3, y3]), 1E-10);
        (var x4, var y4) = (1, 1);
        var u4 = problem.EvaluateAtPoint(x4, y4, problem.Solve, 1E-16);
        Console.WriteLine($"FEM U: = ({u4}), Analytic U: = ({uBound([x4, y4])})");
        Assert.AreEqual(u4, uBound([x4, y4]), 1E-10);
        (var x5, var y5) = (2, 0.5);
        var u5 = problem.EvaluateAtPoint(x5, y5, problem.Solve, 1E-16);
        Console.WriteLine($"FEM U: = ({u5}), Analytic U: = ({uBound([x5, y5])})");
        Assert.AreEqual(u5, uBound([x5, y5]), 1E-10);
    }
}

[TestClass]
public sealed class TestForApprox
{
    private static string ExpandedMasterTriangle => """
        3
        0 0 
        3 0
        0 3
        1
        0 1 2 10
        3
        1 2 1 10
        0 1 1 10
        0 2 1 10
        """;
   
    [TestMethod]
    public void TestSine()
    {
       
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
        ICoordinateSystem2DF System = new CartesianCoordinateSystem();
        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1,
            "RowColSparseMatrix",
            coordinateSystem: System
        );

        static double uBound(ReadOnlySpan<double> coords) => Math.Sin(coords[0]);
        static double theta(ReadOnlySpan<double> coords) => 1;
        

        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => 1;
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => 2*Math.Sin(coords[0]);

        using var reader = new StringReader(ExpandedMasterTriangle);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
         
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"({x},{y}),{u},{uBound([x,y])}");
        }
        double err = problem.DistanceL2Triangle(mesh, uBound, System);
        Console.WriteLine(err);
       
     
    }
    
    private static string DividedTriangle2 => """
        6
        0 0 
        3 0
        0 3
        1,5 0
        1,5 1,5
        0 1,5
        4
        0 3 5 10
        3 5 4 10
        3 4 1 10
        5 4 2 10
        6
        0 3 1 10
        3 1 1 10
        1 4 1 10
        4 2 1 10
        2 5 1 10
        5 0 1 10
        """;
    [TestMethod]
    public void TestSineDividedOnce()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
        ICoordinateSystem2DF System = new CartesianCoordinateSystem();
        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1,
            "RowColSparseMatrix",
            coordinateSystem: System
        );
       
       
        static double uBound(ReadOnlySpan<double> coords) => Math.Sin(coords[0]);
        static double theta(ReadOnlySpan<double> coords) => 1;
        
        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => 1;
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => 2*Math.Sin(coords[0]);

        using var reader = new StringReader(DividedTriangle2);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            Console.WriteLine($"(x,y) = ({x},{y})");
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({uBound([x, y])})");
        }
        double err = problem.DistanceL2Triangle(mesh, uBound, System);
        Console.WriteLine(err);

    }
    private static string DividedTriangle3 => """
        15
        0 0 
        3 0
        0 3
        1,5 0
        1,5 1,5
        0 1,5
        0,75 0
        0,75 0,75
        0 0,75
        1,5 0,75
        2,25 0
        2,25 0,75
        0,75 1,5
        0,75 2,25
        0 2,25
        16
        0 6 8 10
        6 7 8 10
        6 3 7 10
        3 11 7 10
        3 9 11 10
        9 10 11 10
        9 1 10 10
        8 7 5 10
        7 12 5 10
        7 11 12 10
        11 4 12 10
        11 10 4 10
        5 12 14 10
        12 13 14 10
        12 4 13 10
        14 13 2 10
        12
        0 6 1 10
        6 3 1 10
        3 9 1 10
        9 1 1 10
        1 10 1 10
        10 4 1 10
        4 13 1 10
        13 2 1 10
        2 14 1 10
        14 5 1 10
        5 8 1 10
        8 0 1 10
        """;
    [TestMethod]
    public void TestSineDividedTwice()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
        ICoordinateSystem2DF System = new CartesianCoordinateSystem();
        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: System
        );


        static double uBound(ReadOnlySpan<double> coords) => Math.Sin(coords[0]);
        static double theta(ReadOnlySpan<double> coords) => 1;

        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => 1;
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => 2*Math.Sin(coords[0]);

        using var reader = new StringReader(DividedTriangle3);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            Console.WriteLine($"(x,y) = ({x},{y})");
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({uBound([x, y])})");
        }
        double err = problem.DistanceL2Triangle(mesh, uBound, System);
        Console.WriteLine(err);

    }
    [TestMethod]
    public void TestCubicPolynomial()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
        ICoordinateSystem2DF System = new CartesianCoordinateSystem();
        var problem = new Problem(
            lambda: _ => 2.0,
            gamma: _ => 1,
            "RowColSparseMatrix",
            coordinateSystem: System
        );


        static double uBound(ReadOnlySpan<double> coords) => coords[0]*coords[0]*coords[0]
            +coords[1]*coords[1]*coords[1];
        static double theta(ReadOnlySpan<double> coords) => 1;

        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => 1;
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0] * coords[0] * coords[0]
            + coords[1] * coords[1] * coords[1]-12*coords[0]-12*coords[1];

        using var reader = new StringReader(ExpandedMasterTriangle);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);
        Console.Write("[");
        for (int i = 0;i<problem.DOFCount;i++)
        {
            Console.Write($"{problem.Solve[i]}"+"; ");
        }
        Console.WriteLine("]");
        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"[{x},{y}]; {u}; {uBound([x, y])};{Math.Abs(uBound([x, y]) - u):E15}");
        }
        (var x1, var y1) = (0, 0.5);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);
        Console.WriteLine($"[{x1},{y1}];{u1};{uBound([x1, y1])};{Math.Abs(uBound([x1, y1]) - u1):E15}");
        (var x2, var y2) = (0.5, 0);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"[{x2},{y2}];{u2};{uBound([x2, y2])};{Math.Abs(uBound([x2, y2]) - u2):E15}");
        (var x3, var y3) = (0.5, 0.5);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"[{x3},{y3}];{u3};{uBound([x3, y3])};{Math.Abs(uBound([x3, y3]) - u3):E15}");
        
        double err = problem.DistanceL2Triangle(mesh, uBound, System);
        Console.WriteLine(err);
       

    }
    
    [TestMethod]
    public void TestCubicPolynomialDividedOnce()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
        ICoordinateSystem2DF System = new CartesianCoordinateSystem();
        var problem = new Problem(
            lambda: _ => 2.0,
            gamma: _ => 1,
            "RowColSparseMatrix",
            coordinateSystem: System
        );


        static double uBound(ReadOnlySpan<double> coords) => coords[0] * coords[0] * coords[0]
            + coords[1] * coords[1] * coords[1];
        static double theta(ReadOnlySpan<double> coords) => 1;

        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => 1;
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0] * coords[0] * coords[0]
            + coords[1] * coords[1] * coords[1] - 12 * coords[0] - 12 * coords[1];

        using var reader = new StringReader(DividedTriangle2);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);
        Console.Write("[");
        for (int i = 0; i < problem.DOFCount; i++)
        {
            Console.Write($"{problem.Solve[i]}" + "; ");
        }
        Console.WriteLine("]");
        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"[{x},{y}]; {u}; {uBound([x, y])};{Math.Abs(uBound([x, y]) - u):E15}");
        }
        (var x1, var y1) = (0.75, 0);
        var u1 = problem.EvaluateAtPoint(x1, y1, problem.Solve, 1E-16);
        Console.WriteLine($"[{x1},{y1}];{u1};{uBound([x1, y1])};{Math.Abs(uBound([x1, y1]) - u1):E15}");
        (var x2, var y2) = (0.75, 0.75);
        var u2 = problem.EvaluateAtPoint(x2, y2, problem.Solve, 1E-16);
        Console.WriteLine($"[{x2},{y2}];{u2};{uBound([x2, y2])};{Math.Abs(uBound([x2, y2]) - u2):E15}");
        (var x3, var y3) = (0, 0.75);
        var u3 = problem.EvaluateAtPoint(x3, y3, problem.Solve, 1E-16);
        Console.WriteLine($"[{x3},{y3}];{u3};{uBound([x3, y3])};{Math.Abs(uBound([x3, y3]) - u3):E15}");
        (var x4, var y4) = (1.5, 0.75);
        var u4 = problem.EvaluateAtPoint(x4, y4, problem.Solve, 1E-16);
        Console.WriteLine($"[{x4},{y4}];{u4};{uBound([x4, y4])};{Math.Abs(uBound([x4, y4]) - u4):E15}");
        (var x5, var y5) = (0.75, 1.5);
        var u5 = problem.EvaluateAtPoint(x5, y5, problem.Solve, 1E-16);
        Console.WriteLine($"[{x5},{y5}];{u5};{uBound([x5, y5])};{Math.Abs(uBound([x5, y5]) - u5):E15}");
        (var x6, var y6) = (2.25, 0);
        var u6 = problem.EvaluateAtPoint(x6, y6, problem.Solve, 1E-16);
        Console.WriteLine($"[{x6},{y6}];{u6};{uBound([x6, y6])};{Math.Abs(uBound([x6, y6]) - u6):E15}");
        (var x7, var y7) = (2.25, 0.75);
        var u7 = problem.EvaluateAtPoint(x7, y7, problem.Solve, 1E-16);
        Console.WriteLine($"[{x7},{y7}];{u7};{uBound([x7, y7])};{Math.Abs(uBound([x7, y7]) - u7):E15}");
        (var x8, var y8) = (0, 2.25);
        var u8 = problem.EvaluateAtPoint(x8, y8, problem.Solve, 1E-16);
        Console.WriteLine($"[{x8},{y8}];{u8};{uBound([x8, y8])};{Math.Abs(uBound([x8, y8]) - u8):E15}");
        (var x9, var y9) = (0.75, 2.25);
        var u9 = problem.EvaluateAtPoint(x9, y9, problem.Solve, 1E-16);
        Console.WriteLine($"[{x9},{y9}];{u9};{uBound([x9, y9])};{Math.Abs(uBound([x9, y9]) - u9):E15}");
        double err = problem.DistanceL2Triangle(mesh, uBound, System);
        Console.WriteLine(err);

    }
    [TestMethod]
    public void TestCubicPolynomialDividedTwice()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
        ICoordinateSystem2DF System = new CartesianCoordinateSystem();
        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1,
            "RowColSparseMatrix",
            coordinateSystem: System
        );


        static double uBound(ReadOnlySpan<double> coords) => coords[0] * coords[0] * coords[0]
            + coords[1] * coords[1] * coords[1];
        static double theta(ReadOnlySpan<double> coords) => 1;

        static double beta(ReadOnlySpan<double> coords) => 1;
        static double uBeta(ReadOnlySpan<double> coords) => 1;
        Func<ReadOnlySpan<double>, double> f = (ReadOnlySpan<double> coords) => coords[0] * coords[0] * coords[0]
            + coords[1] * coords[1] * coords[1] - 6 * coords[0] - 6 * coords[1];

        using var reader = new StringReader(DividedTriangle3);
        problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
            firstBoundary: uBound,
            reader
        );

        problem.SetRightHandSide(f);
        problem.SetSecondBoundaryData(theta);
        problem.SetThirdBoundaryData(beta, uBeta);
        problem.AssembleVolumePart(f);
        problem.AssembleBoundaryPart(beta, uBeta);

        var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
        Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

        var mesh = (IMesh2D)problem.mesh;
        for (int i = 0; i < mesh.VertexCount; ++i)
        {
            (var x, var y) = mesh[i];
           
            var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
            Console.WriteLine($"({x},{y}); {u}; {uBound([x, y])})");
        }
        double err = problem.DistanceL2Triangle(mesh, uBound, System);
        Console.WriteLine(err);
    }
}


