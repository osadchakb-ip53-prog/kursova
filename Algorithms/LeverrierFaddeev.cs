using System;
using EigenSolver.Models;

namespace EigenSolver.Algorithms
{
    /// <summary>
    /// Реалізація методу Левер'є–Фаддєєва для побудови характеристичного полінома матриці.
    /// </summary>
    public class LeverrierFaddeev
    {
        private readonly double[,] _matrix;
        private readonly int _n;

        /// <summary>
        /// Створює розв'язувач для заданої квадратної матриці.
        /// </summary>
        /// <param name="matrix">Вхідна матриця n×n.</param>
        public LeverrierFaddeev(double[,] matrix)
        {
            _n = matrix.GetLength(0);
            _matrix = (double[,])matrix.Clone();
        }

        /// <summary>
        /// Виконує метод Левер'є–Фаддєєва: будує поліном, знаходить власні числа та вектори.
        /// </summary>
        /// <returns>Об'єкт <see cref="EigenResult"/> з повним набором результатів.</returns>
        public EigenResult Solve()
        {
            var result = new EigenResult
            {
                MethodName = "Метод Левер'є–Фаддєєва",
                TheoreticalComplexity = "O(n⁴)"
            };

            long flops = 0;
            int n = _n;
            double[] c = new double[n];

            double[,] M = MatrixMath.Copy(_matrix);

            for (int k = 1; k <= n; k++)
            {
                double traceM = MatrixMath.Trace(M, ref flops);
                c[k - 1] = -traceM / k;
                flops++;

                if (k < n)
                {
                    double[,] MplusCI = MatrixMath.AddScaledIdentity(M, c[k - 1], ref flops);
                    M = MatrixMath.Multiply(_matrix, MplusCI, ref flops);
                }
            }

            result.Coefficients = c;
            result.OperationsCount = flops;

            result.Eigenvalues = PolynomialSolver.FindRealRoots(result, _n);
            AttachEigenvectors(result, _matrix, n);

            return result;
        }

        /// <summary>
        /// Прив'язує власні вектори до кожного власного числа з урахуванням кратності.
        /// </summary>
        internal static void AttachEigenvectors(EigenResult result, double[,] matrix, int n)
        {
            var cache = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<double[]>>();
            var usage = new System.Collections.Generic.Dictionary<string, int>();

            foreach (double ev in result.Eigenvalues)
            {
                string key = $"{ev:G12}";
                if (!cache.ContainsKey(key))
                    cache[key] = MatrixMath.FindEigenvectors(matrix, ev, n);

                int idx = usage.GetValueOrDefault(key, 0);
                var vecs = cache[key];
                if (idx < vecs.Count)
                    result.Eigenvectors.Add(vecs[idx]);
                else if (vecs.Count > 0)
                    result.Eigenvectors.Add(vecs[vecs.Count - 1]);
                else
                    result.Eigenvectors.Add(new double[n]);

                usage[key] = idx + 1;
            }
        }
    }
}