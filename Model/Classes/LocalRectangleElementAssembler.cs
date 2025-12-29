using Telma;

namespace Model.Api
{
    public class LocalMatrix : ILocalMatrix
    {
        private readonly double[,] _data;
        public int Size { get; }

        public LocalMatrix(int size)
        {
            Size = size;
            _data = new double[size, size];
        }

        public double this[int i, int j]
        {
            get => _data[i, j];
            set => _data[i, j] = value;
        }
    }
    public interface IBoundaryFiniteElement : IFiniteElementWithNumericIntegration
    {
        IEnumerable<(double[] p, double w)> GetBoundaryQuadrature(int edgeIndex);
        double BoundaryJacobian(int edgeIndex, ReadOnlySpan<double> localCoordsOnEdge);
        IEnumerable<int> GetBoundaryDofIndices(int edgeIndex);
    }
    public static class LocalRectangleElementAssembler
    {
        /// <summary>
        /// Вычисляет локальную матрицу жесткости G.
        /// </summary>
        /// <param name="elem">Конечный элемент, реализующий числовое интегрирование и имеющий размеры.</param>
        /// <param name="lambda">Функция коэффициента диффузии λ в локальных координатах.</param>
        public static ILocalMatrix Stiffness(IFiniteElementWithNumericIntegration elem, Func<ReadOnlySpan<double>, double> lambda)
        {
            int n = elem.Basis.Length;
            var G = new LocalMatrix(n);
            var gradPsiCache = new Vector2D[n];

            foreach (var (p, w) in elem.Quadrature)
            {
                ReadOnlySpan<double> ξη = p;
                double J = elem.Jacobian(ξη);
                var xy = elem.ToGlobal(ξη);
                double λ = lambda(xy);
                double wJλ = w * J * λ;

                for (int i = 0; i < n; i++)
                {
                    var diff = elem.Basis[i].Diff(ξη);
                    double dψ_dξ = diff[0]; // d/dx ( потом перемножается на якобиан где идет перевод координат ) 
                    double dψ_dη = diff[1]; // d/dx
                    gradPsiCache[i] = new Vector2D(dψ_dξ, dψ_dη);
                }

                for (int i = 0; i < n; i++)
                {
                    double gradSolve;
                    double gradPsiTempX = gradPsiCache[i].X;
                    double gradPsiTempY = gradPsiCache[i].Y;
                    double value = 0;

                    for (int j = 0; j < i; j++)
                    {
                        gradSolve = gradPsiTempX * gradPsiCache[j].X + gradPsiTempY * gradPsiCache[j].Y;
                        value = wJλ * gradSolve; // тут появляются d(..)/dx и d(..)/dy

                        G[i, j] += value;
                        G[j, i] += value;
                    }

                    gradSolve = gradPsiTempX * gradPsiTempX + gradPsiTempY * gradPsiTempY;
                    value = wJλ * gradSolve;

                    G[i, i] += value;
                }
            }
            return G;
        }
        /// <summary>
        /// Вычисляет локальную матрицу масс M.
        /// </summary>
        /// <param name="elem">Конечный элемент.</param>
        /// <param name="gamma">Функция коэффициента реакции gamma в локальных координатах.</param>
        public static ILocalMatrix Mass(IFiniteElementWithNumericIntegration elem, Func<ReadOnlySpan<double>, double> gamma)
        {
            int n = elem.Basis.Length;
            var M = new LocalMatrix(n);
            Span<double> ψ = stackalloc double[n];
            foreach (var (p, w) in elem.Quadrature)
            {
                ReadOnlySpan<double> ξη = p;
                double J = elem.Jacobian(ξη);
                var xy = elem.ToGlobal(ξη);
                double gammaValue = gamma(xy);

                double wJGamma = w * J * gammaValue;

                for (int i = 0; i < n; i++)
                {
                    ψ[i] = elem.Basis[i].Value(ξη);
                }
                for (int i = 0; i < n; i++)
                {
                    double value = 0;
                    double psiTemp = ψ[i];
                    for (int j = 0; j < i; j++)
                    {
                        value = wJGamma * psiTemp * ψ[j];
                        M[i, j] += value;
                        M[j, i] += value;
                    }
                    value = wJGamma * psiTemp * psiTemp;
                    M[i, i] += value;
                }
            }

            return M;
        }
        /// <summary>
        /// Вычисляет вектор правой части от объемного источника f.
        /// </summary>
        /// <param name="elem">Конечный элемент.</param>
        /// <param name="f">Функция источника f в локальных координатах.</param>
        public static Span<double> LocalRightPart(IFiniteElementWithNumericIntegration elem, Func<ReadOnlySpan<double>, double> f)
        {
            int n = elem.Basis.Length;
            Span<double> F = new double[n];

            foreach (var (p, w) in elem.Quadrature)
            {
                double J = elem.Jacobian(p);

                var xy = elem.ToGlobal(p);
                double fValue = f(xy);

                double wJf = w * J * fValue;
                for (int i = 0; i < n; i++)
                {
                    double ψ = elem.Basis[i].Value(p);
                    F[i] += wJf * ψ;
                }
            }

            return F;
        }
        /// <summary>
        /// Вычисляет добавку к матрице от граничного условия 3-го рода (S3).
        /// </summary>
        /// <param name="elem">Граничный конечный элемент.</param>
        /// <param name="edgeIndex">Индекс грани, лежащей на границе S3.</param>
        /// <param name="beta">Функция коэффициента теплоотдачи β.</param>
        public static ILocalMatrix CalculateBoundaryMatrixS3(IBoundaryFiniteElement elem, int edgeIndex, Func<ReadOnlySpan<double>, double> beta)
        {
            int n = elem.Basis.Length;
            var B = new LocalMatrix(n);

            foreach (var (p, w) in elem.GetBoundaryQuadrature(edgeIndex))
            {
                ReadOnlySpan<double> ξη = p;
                double bJ = elem.BoundaryJacobian(edgeIndex, ξη);
                var xy = elem.ToGlobal(ξη);
                double betaValue = beta(xy);

                double wbJBeta = w * bJ * betaValue;
                // Интегрируем только по тем базисным функциям, которые не равны нулю на данной грани
                foreach (int i in elem.GetBoundaryDofIndices(edgeIndex))
                {
                    foreach (int j in elem.GetBoundaryDofIndices(edgeIndex))
                    {
                        double ψ_i = elem.Basis[i].Value(ξη);
                        double ψ_j = elem.Basis[j].Value(ξη);
                        B[i, j] += wbJBeta * ψ_i * ψ_j;
                    }
                }
            }
            return B;
        }
        /// <summary>
        /// Вычисляет добавку к вектору правой части от граничных условий 2-го и 3-го рода.
        /// </summary>
        /// <param name="elem">Граничный конечный элемент.</param>
        /// <param name="edgeIndex">Индекс грани.</param>
        /// <param name="boundaryFunction">Функция θ для условия 2-го рода или (β * u_β) для 3-го рода.</param>
        public static Span<double> CalculateBoundaryVector(IBoundaryFiniteElement elem, int edgeIndex, Func<ReadOnlySpan<double>, double> boundaryFunction)
        {
            int n = elem.Basis.Length;
            Span<double> F_boundary = new double[n];

            foreach (var (p, w) in elem.GetBoundaryQuadrature(edgeIndex))
            {
                ReadOnlySpan<double> ξη = p;
                double bJ = elem.BoundaryJacobian(edgeIndex, ξη);
                var xy = elem.ToGlobal(ξη);
                double funcValue = boundaryFunction(xy);

                double wBJFunc = w * bJ * funcValue;
                foreach (int i in elem.GetBoundaryDofIndices(edgeIndex))
                {
                    double ψ = elem.Basis[i].Value(ξη);
                    F_boundary[i] += wBJFunc * ψ;
                }
            }
            return F_boundary;
        }
    }
}
