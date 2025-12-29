using System;
using System.Composition.Hosting.Core;
using System.Drawing;
using System.Linq.Expressions;
using Model.Api;
using Model.Classes;
using Model.FiniteElements;
using Model.FiniteElements.Triangle;
using Model.FiniteElements.Triangle.HierarchicalCore;
using Model.FiniteElements.Triangle.LagrangeCore;
using Model.FiniteElements.Triangle.LinearCore;
using Model.Solvers;
using Model.Utils;
using Telma;
using ViewModel;

namespace UnitTest
{
    public class UnitTest1
    {
        [Fact]
        //public void LinearTriangleThirdDegree()
        //{
        //    //сетка из эталонного элемента
        //    //3
        //    //0 0
        //    //0 1
        //    //1 0
        //    //1
        //    //0 1 2 10
        //    //0

        //    ICoordinateSystem2D system2D = new DecartCoordinateSystem();

        //    Func<ReadOnlySpan<double>, double> lambda = (ReadOnlySpan<double> coords) => 1;
        //    Func<ReadOnlySpan<double>, double> lambda1 = (ReadOnlySpan<double> coords) => 1;
        //    Func<ReadOnlySpan<double>, double> gamma = (ReadOnlySpan<double> coords) => 1;
        //    Func<ReadOnlySpan<double>, double> gamma2 = (ReadOnlySpan<double> coords) => 1;
        //    Func<ReadOnlySpan<double>, double> function = (ReadOnlySpan<double> coords) => 1;
        //    Func<ReadOnlySpan<double>, double> function1 = (ReadOnlySpan<double> coords) => 1;
        //    Func<ReadOnlySpan<double>, double> beta = (ReadOnlySpan<double> coords) => 1;
        //    Func<ReadOnlySpan<double>, double> beta1 = (ReadOnlySpan<double> coords) => 1;

        //    var problem = new Problem(lambda, gamma, "RowColSparseMatrix", system2D);
        //    var mesh2d = (Mesh2D)problem.mesh;


        //    Func<ReadOnlySpan<double>, double> Beta = (ReadOnlySpan<double> coords) => 1;
        //    Func<ReadOnlySpan<double>, double> UBeta = (ReadOnlySpan<double> coords) => 1;
        //    Func<ReadOnlySpan<double>, double> Theta = (ReadOnlySpan<double> coords) => 1;


        //    problem.InitializeProblem<LinearTriangle, BoundaryLinearTriangle>();
        //    problem.SetRightHandSide(function);
        //    problem.SetSecondBoundaryData(Theta);
        //    problem.SetThirdBoundaryData(Beta, UBeta);
        //    problem.AssembleVolumePart(function);
        //    problem.AssembleBoundaryPart(Beta, UBeta);



        //    var (residual, iterations, solution) = problem.SolverMSG(1E-15, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);

        //    for (int i = 0; i < problem.FreeDOFCount; ++i)
        //    {
        //        problem.Solve[i] = solution[i];
        //    }



        //    for (int i = 0; i < mesh2d.points.Count; ++i)
        //    {

        //        var X = mesh2d.points[i].X;
        //        var Y = mesh2d.points[i].Y;

        //        Console.WriteLine($"(x,y) = ({X},{Y})");
        //        var u = problem.EvaluateAtPoint(X, Y, problem.Solve, 1E-16);
        //        Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({X})");

        //        //if (i == 0 || i == 1 || i == 2)
        //        //{
        //        //    Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({Y * Y})");
        //        //}
        //        //else
        //        //{
        //        //    Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({20 * Y - 19})");
        //        //}
        //    }

        //    for (int i = 0; i < 10; ++i)
        //        Assert.Equal(true, true);
        //}

        public void HierarchicalTriangleThirdDegree()
        {


            ICoordinateSystem2D system2D = new CartesianCoordinateSystem();

            Func<ReadOnlySpan<double>, double> lambda = (ReadOnlySpan<double> coords) => 1;
            Func<ReadOnlySpan<double>, double> gamma = (ReadOnlySpan<double> coords) => 0;
            Func<ReadOnlySpan<double>, double> function = (ReadOnlySpan<double> coords) => -2*  coords[1];
            Func<ReadOnlySpan<double>, double> beta = (ReadOnlySpan<double> coords) => 1;

            var problem = new Problem(lambda, gamma, "RowColSparseMatrix", system2D);
            var mesh2d = (Mesh2D)problem.mesh;


            Func<ReadOnlySpan<double>, double> Beta  = (ReadOnlySpan<double> coords) => 1;
            Func<ReadOnlySpan<double>, double> UBeta = (ReadOnlySpan<double> coords) => 1;
            Func<ReadOnlySpan<double>, double> Theta = (ReadOnlySpan<double> coords) => 1;
            Func<ReadOnlySpan<double>, double> краевое = (ReadOnlySpan<double> coords) => coords[1] * coords[0]* coords[0];


            problem.InitializeProblem<HierarchicalTriangleThirdDegree, BoundaryHierarchicalTriangleThirdDegree>(краевое, @"C:\Users\02112\source\repos\finite-elements-method\UnitTest\test1.txt");
            problem.SetRightHandSide(function);
            problem.SetSecondBoundaryData(Theta);
            problem.SetThirdBoundaryData(Beta, UBeta);
            problem.AssembleVolumePart(function);
            problem.AssembleBoundaryPart(Beta, UBeta);



            var (residual, iterations, solution) = problem.SolverMSG(1E-16, 50000, problem.rightPart, problem.FreeDOFCount, problem.Matrix);

            var a = new double[solution.Length];

            double[] b = [16.000,
            -1.000,
            -0.0,
            -9.0,
            -0.00,
            -9.000,
            -0.000,
            -1.000,
            0.000,
            0.0,
            -0.0,
            0.00,
            -0.0

];

            //            double[] b = [16.000,
            //-1.000,
            //-9.0,
            //-9.000,
            //-1.000,

            //];

            problem.Matrix.MultVec(b, a);

            var res = a.DiffVec(problem.rightPart).Norm();

            Console.WriteLine(res);


            for (int i = 0; i < problem.FreeDOFCount; ++i)
            {
                problem.Solve[i] = solution[i];
            }

            var vec = new double[problem.Solve.Length];

            vec[2] = 1;
            Console.WriteLine(problem.EvaluateAtPoint(1.66, 3.7, vec, 1e-10));
            Console.WriteLine(problem.EvaluateAtPoint(1.66, 3.6, vec, 1e-10));


            double newU = problem.EvaluateAtPoint(1.2, 6.2, problem.Solve, 1E-16);
            Console.WriteLine($"(x,y) = ({1.2},{6.2})");
            Console.WriteLine($"FEM U: = ({newU}), Analytic U: = ({краевое([1.2, 6.2])})");
            for (int i = 0; i < mesh2d.points.Count; ++i)
            {

                var X = mesh2d.points[i].X;
                var Y = mesh2d.points[i].Y;

                Console.WriteLine($"(x,y) = ({X},{Y})");
                var u = problem.EvaluateAtPoint(X, Y, problem.Solve, 1E-16);
                Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({краевое([X, Y])})");

                //if (i == 0 || i == 1 || i == 2)
                //{
                //    Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({Y * Y})");
                //}
                //else
                //{
                //    Console.WriteLine($"FEM U: = ({u}), Analytic U: = ({20 * Y - 19})");
                //}
            }



            //Span<double> res = new double[10];

            //MultMatrixVec(matrix1, vec, res);

            //((IFiniteElementWithNumericIntegration)mesh2d.elements[0]).Basis[0].Value

            for (int i = 0; i < mesh2d.points.Count; ++i)
            {
                var X = mesh2d.points[i].X;
                var Y = mesh2d.points[i].Y;
                var u = problem.EvaluateAtPoint(X, Y, problem.Solve, 1E-16);
                Assert.Equal(u, краевое([X, Y]), 1E-10);
            }
        }

        //public void MultMatrixVec(ILocalMatrix matrix, ReadOnlySpan<double> vec, Span<double> res)
        //{
        //    double sum = 0;
        //    for (int i = 0; i < 10; i++)
        //    {
        //        sum = 0;
        //        for (int j = 0; j < 10; j++)
        //            sum += matrix[i, j] * vec[j];
        //        res[i] = sum;
        //    }
        //}
    }

    //public class UnitTest2
    //{
    //    [Fact]
    //    public void HierarchicalTriangleThirdDegreeBasisFanction()
    //    {
    //        ICoordinateSystem2D system2D = new CartesianCoordinateSystem();

    //        Func<ReadOnlySpan<double>, double> lambda = (ReadOnlySpan<double> coords) => 1;
    //        Func<ReadOnlySpan<double>, double> lambda1 = (ReadOnlySpan<double> coords) => 1;
    //        Func<ReadOnlySpan<double>, double> gamma = (ReadOnlySpan<double> coords) => 1;
    //        Func<ReadOnlySpan<double>, double> gamma2 = (ReadOnlySpan<double> coords) => 1;
    //        Func<ReadOnlySpan<double>, double> function = (ReadOnlySpan<double> coords) => 1;
    //        Func<ReadOnlySpan<double>, double> function1 = (ReadOnlySpan<double> coords) => 1;
    //        Func<ReadOnlySpan<double>, double> beta = (ReadOnlySpan<double> coords) => 1;
    //        Func<ReadOnlySpan<double>, double> beta1 = (ReadOnlySpan<double> coords) => 1;

    //        var problem = new Problem(lambda, gamma, "RowColSparseMatrix", system2D);
    //        var mesh2d = (Mesh2D)problem.mesh;


    //        Func<ReadOnlySpan<double>, double> Beta = (ReadOnlySpan<double> coords) => 1;
    //        Func<ReadOnlySpan<double>, double> UBeta = (ReadOnlySpan<double> coords) => 1;
    //        Func<ReadOnlySpan<double>, double> Theta = (ReadOnlySpan<double> coords) => 1;


    //        problem.InitializeProblem<HierarchicalTriangleThirdDegree, BoundaryHierarchicalTriangleThirdDegree>();
    //        problem.SetRightHandSide(function);
    //        problem.SetSecondBoundaryData(Theta);
    //        problem.SetThirdBoundaryData(Beta, UBeta);
    //        problem.AssembleVolumePart(function);
    //        problem.AssembleBoundaryPart(Beta, UBeta);

    //        var res = new double[10, 16];

    //        var trueRes = new double[10, 16] { {1, 2 / 3.0, 0.5    , 1 / 3.0, 0, 0      , 0      , 0    , 0      , 0, 0, 1 / 3.0, 0.5  , 2 / 3.0, 1, 1 / 3.0 },
    //                                           {0, 1 / 3.0, 0.5    , 2 / 3.0, 1, 1      , 2/3.0  , 0.5  , 1/3.0  , 0, 0, 0      , 0    , 0      , 0, 1 / 3.0 },
    //                                           {0, 0      , 0      , 0      , 0, 0      , 1 / 3.0, 0.5  , 2 / 3.0, 1, 1, 2 / 3.0, 0.5  , 1/3.0  , 0, 1 / 3.0 },
    //                                           {0, 2 / 9.0, 1 / 4.0, 2 / 9.0, 0, 0      , 0      , 0    , 0      , 0, 0, 0      , 0    , 0      , 0, 1 / 9.0 },
    //                                           {0, 0      , 0      , 0      , 0, 0      , 2/9.0  , 1/4.0, 2/9.0  , 0, 0, 0      , 0    , 0      , 0, 1 / 9.0 },
    //                                           {0, 0      , 0      , 0      , 0, 0      , 0      , 0    , 0      , 0, 0, 2/9.0  , 1/4.0, 2/9.0  , 0, 1 / 9.0 },
    //                                           {0,-2/27.0 , 0      ,  2/27.0, 0, 0      , 0      , 0    , 0      , 0, 0, 0      , 0    , 0      , 0, 0       },
    //                                           {0, 0      , 0      , 0      , 0, 0      , 2/27.0 , 0    , -2/27.0, 0, 0, 0      , 0    , 0      , 0, 0       },
    //                                           {0, 0      , 0      , 0      , 0, 0      , 0      , 0    , 0      , 0, 0, -2/27.0, 0    , 2/27.0 , 0, 0       },
    //                                           {0, 0      , 0      , 0      , 0, 0      , 0      , 0    , 0      , 0, 0, 0      , 0    , 0      , 0, 1 / 27.0}};

    //        //foreach (var elem in mesh2d.elements)
    //        //{
    //        var elem = mesh2d.elements[0];
    //        for (int i = 0; i < ((IFiniteElementWithNumericIntegration)elem).Basis.Length; ++i)
    //        {
    //            res[i, 0] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([0, 0]);
    //            res[i, 1] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([0, 1 / 3.0]);
    //            res[i, 2] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([0, 0.5]);
    //            res[i, 3] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([0, 2 / 3.0]);
    //            res[i, 4] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([0, 1]);

    //            res[i, 5] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([0, 1]);
    //            res[i, 6] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([1 / 3.0, 2 / 3.0]);
    //            res[i, 7] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([0.5, 0.5]);
    //            res[i, 8] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([2 / 3.0, 1 / 3.0]);
    //            res[i, 9] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([1, 0]);

    //            res[i, 10] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([1, 0]);
    //            res[i, 11] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([2 / 3.0, 0]);
    //            res[i, 12] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([0.5, 0]);
    //            res[i, 13] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([1 / 3.0, 0]);
    //            res[i, 14] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([0, 0]);

    //            res[i, 15] = ((IFiniteElementWithNumericIntegration)elem).Basis[i].Value([1 / 3.0, 1 / 3.0]);
    //        }

    //        for (int i = 0; i < 10; ++i)
    //            for (int j = 0; j < 16; ++j)
    //            {
    //                Assert.Equal(res[i, j], trueRes[i, j], 1e-14);
    //            }

    //    }
    //}
}
