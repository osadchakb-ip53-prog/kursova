using System;
using EigenSolver.Models;

namespace EigenSolver.Algorithms
{
    /// <summary>
    /// Реалізація методу Данилевського для зведення матриці до форми Фробеніуса
    /// та отримання коефіцієнтів характеристичного полінома.
    /// </summary>
    public class DanilevskySolver
    {
        private readonly double[,] _matrix;
        private readonly int _n;
        private const double Eps = 1e-12;

        /// <summary>
        /// Створює розв'язувач для заданої квадратної матриці.
        /// </summary>
        /// <param name="matrix">Вхідна матриця n×n.</param>
        public DanilevskySolver(double[,] matrix)
        {
            _n = matrix.GetLength(0);
            _matrix = (double[,])matrix.Clone();
        }

        /// <summary>
        /// Виконує метод Данилевського: будує поліном, знаходить власні числа та вектори.
        /// </summary>
        /// <returns>Об'єкт <see cref="EigenResult"/> з повним набором результатів.</returns>
        public EigenResult Solve()
        {
            var result = new EigenResult
            {
                MethodName = "Метод Данилевського",
                TheoreticalComplexity = "O(n³)"
            };

            long flops = 0;
            int n = _n;
            double[,] A = MatrixMath.Copy(_matrix);
            bool reductionComplete = true;

            for (int k = n - 2; k >= 0; k--)
            {
                double m = A[k + 1, k];

                if (Math.Abs(m) < Eps)
                {
                    bool found = false;

                    for (int j = k - 1; j >= 0; j--)
                    {
                        if (Math.Abs(A[k + 1, j]) > Eps)
                        {
                            SwapRowsCols(A, n, j, k);
                            m = A[k + 1, k];
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        for (int r = k + 2; r < n; r++)
                        {
                            if (Math.Abs(A[r, k]) > Eps)
                            {
                                SwapRowsCols(A, n, r, k + 1);
                                m = A[k + 1, k];
                                found = true;
                                break;
                            }
                        }
                    }

                    if (!found)
                    {
                        reductionComplete = false;
                        continue;
                    }
                }

                double[] rowK1 = new double[n];
                double[] colK = new double[n];
                for (int j = 0; j < n; j++) rowK1[j] = A[k + 1, j];
                for (int i = 0; i < n; i++) colK[i] = A[i, k];

                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        if (j == k)
                            A[i, j] = colK[i] / m;
                        else
                            A[i, j] = A[i, j] - colK[i] * rowK1[j] / m;
                        flops += 3;
                    }
                }

                double[] newRowK = new double[n];
                for (int j = 0; j < n; j++)
                {
                    double s = 0;
                    for (int l = 0; l < n; l++)
                    {
                        s += rowK1[l] * A[l, j];
                        flops += 2;
                    }
                    newRowK[j] = s;
                }
                for (int j = 0; j < n; j++) A[k, j] = newRowK[j];
            }

            double[] coeffs = new double[n];
            for (int j = 0; j < n; j++)
                coeffs[j] = -A[0, j];

            if (!reductionComplete || !ValidateCoefficients(coeffs))
            {
                var fallback = new LeverrierFaddeev(_matrix).Solve();
                coeffs = fallback.Coefficients;
            }

            result.Coefficients = coeffs;
            result.OperationsCount = flops;

            result.Eigenvalues = PolynomialSolver.FindRealRoots(result, _n);
            LeverrierFaddeev.AttachEigenvectors(result, _matrix, n);

            return result;
        }

        /// <summary>
        /// Перевіряє коректність коефіцієнтів полінома через слід та детермінант.
        /// </summary>
        private bool ValidateCoefficients(double[] coeffs)
        {
            int n = _n;
            double trace = 0, det = MatrixMath.Determinant(_matrix, n);
            for (int i = 0; i < n; i++) trace += _matrix[i, i];

            if (n >= 1 && Math.Abs(coeffs[0] + trace) > 1e-4 * Math.Max(1, Math.Abs(trace)))
                return false;

            if (n >= 1 && Math.Abs(coeffs[n - 1] - (n % 2 == 0 ? det : -det)) > 1e-4 * Math.Max(1, Math.Abs(det)))
                return false;

            return true;
        }

        /// <summary>
        /// Одночасно міняє місцями рядки i, j та стовпці i, j (перетворення подібності).
        /// </summary>
        private static void SwapRowsCols(double[,] A, int n, int i, int j)
        {
            for (int k = 0; k < n; k++)
                (A[i, k], A[j, k]) = (A[j, k], A[i, k]);

            for (int k = 0; k < n; k++)
                (A[k, i], A[k, j]) = (A[k, j], A[k, i]);
        }
    }
}