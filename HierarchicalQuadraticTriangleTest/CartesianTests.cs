using System.Reflection;
using Model.Api;
using Model.Classes;
using Model.FiniteElements.Triangle.HierarchicalCore;
using ViewModel;

namespace HierarchicalQuadraticTriangleTest;


public class CartesianTests
{
    private static string MeshData => """
    5
    1 3
    1 7
    4 7
    4 3
    2 4
    4
    0 4 1 10
    1 4 2 10
    2 4 3 10
    0 3 4 10
    4
    0 1 1 10
    1 2 1 10
    2 3 1 10
    3 0 1 10
    
    """;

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
    private static string MasterElementWith2Dirichlets => """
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
    [Fact]
    public void StandardTriangleWithAllDirichlets()
    {
        Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


        var problem = new Problem(
            lambda: _ => 1.0,
            gamma: _ => 1.0,
            "RowColSparseMatrix",
            coordinateSystem: new CartesianCoordinateSystem()
        );



        //Func<ReadOnlySpan<double>, double> uBoundary = p => p[0];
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
            Assert.Equal(u, uBound([x, y]), 1E-10);
        }
    }
    //[Fact]
    //public void StandardTriangleWith2Dirichlets()
    //{
    //    Console.WriteLine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));


    //    var problem = new Problem(
    //        lambda: _ => 1.0,
    //        gamma: _ => 1.0,
    //        "RowColSparseMatrix",
    //        coordinateSystem: new CartesianCoordinateSystem()
    //    );

    //    static double uBound(ReadOnlySpan<double> coords) => coords[0];
    //    static double theta(ReadOnlySpan<double> coords) => 1/Math.Sqrt(2);
    //    //static double beta(ReadOnlySpan<double> coords) => 1;
    //    //static double uBeta(ReadOnlySpan<double> coords) => 1;

    //    using var reader = new StringReader(MasterElementWith2Dirichlets);
    //    problem.InitializeProblem<HierarichalQuadraticTriangle, BoundaryHierarichalQuadraticTriangle>(
    //        firstBoundary: uBound,
    //        reader
    //    );
    //    Func<ReadOnlySpan<double>, double> function = (ReadOnlySpan<double> coords) => coords[0];
    //    problem.SetRightHandSide(function);
    //    problem.SetSecondBoundaryData(theta);
    //    // problem.SetThirdBoundaryData(beta: _ => 1.0, uBeta: _ => 1.0);
    //    problem.AssembleVolumePart(function);
    //    problem.AssembleBoundaryPart();

    //    var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);
    //    Array.Copy(solution, problem.Solve, problem.FreeDOFCount);

    //    var mesh = (IMesh2D)problem.mesh;
    //    for (int i = 0; i < mesh.VertexCount; ++i)
    //    {
    //        (var x, var y) = mesh[i];
    //        Console.WriteLine($"(x,y) = ({x},{y})");
    //        var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
    //        Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({uBound([x, y])})");
    //    }
    //    for (int i = 0; i < mesh.VertexCount; ++i)
    //    {
    //        (var x, var y) = mesh[i];
    //        var u = problem.EvaluateAtPoint(x, y, problem.Solve, 1E-16);
    //        Assert.Equal(u, uBound([x, y]), 1E-10);
    //    }
    //}
}
