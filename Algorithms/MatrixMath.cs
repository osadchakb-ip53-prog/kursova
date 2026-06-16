using System;
using System.Collections.Generic;

namespace EigenSolver.Algorithms
{
    /// <summary>
    /// Набір базових лінійно-алгебраїчних операцій над квадратними матрицями.
    /// </summary>
    public static class MatrixMath
    {
        /// <summary>
        /// Множить дві квадратні матриці однакового розміру: C = A · B.
        /// </summary>
        /// <param name="A">Ліва матриця-множник.</param>
        /// <param name="B">Права матриця-множник.</param>
        /// <param name="flops">Лічильник операцій; збільшується на 2n³.</param>
        /// <returns>Результат множення C.</returns>
        public static double[,] Multiply(double[,] A, double[,] B, ref long flops)
        {
            int n = A.GetLength(0);
            var C = new double[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    double s = 0;
                    for (int k = 0; k < n; k++)
                    {
                        s += A[i, k] * B[k, j];
                        flops += 2;
                    }
                    C[i, j] = s;
                }
            return C;
        }

        /// <summary>
        /// Обчислює слід матриці — суму діагональних елементів.
        /// </summary>
        /// <param name="A">Вхідна матриця.</param>
        /// <param name="flops">Лічильник операцій; збільшується на n.</param>
        /// <returns>Значення сліду tr(A).</returns>
        public static double Trace(double[,] A, ref long flops)
        {
            int n = A.GetLength(0);
            double t = 0;
            for (int i = 0; i < n; i++) { t += A[i, i]; flops++; }
            return t;
        }

        /// <summary>
        /// Створює одиничну матрицю розміру n×n.
        /// </summary>
        /// <param name="n">Розмір матриці.</param>
        /// <returns>Матриця Iₙ.</returns>
        public static double[,] Identity(int n)
        {
            var I = new double[n, n];
            for (int i = 0; i < n; i++) I[i, i] = 1.0;
            return I;
        }

        /// <summary>
        /// Повертає копію матриці A з доданим scalar·I на діагоналі.
        /// </summary>
        /// <param name="A">Вхідна матриця.</param>
        /// <param name="scalar">Скаляр для додавання на діагональ.</param>
        /// <param name="flops">Лічильник операцій; збільшується на n.</param>
        /// <returns>Матриця A + scalar·I.</returns>
        public static double[,] AddScaledIdentity(double[,] A, double scalar, ref long flops)
        {
            int n = A.GetLength(0);
            var R = (double[,])A.Clone();
            for (int i = 0; i < n; i++) { R[i, i] += scalar; flops++; }
            return R;
        }

        /// <summary>
        /// Створює глибоку копію матриці.
        /// </summary>
        /// <param name="A">Вхідна матриця.</param>
        /// <returns>Незалежна копія A.</returns>
        public static double[,] Copy(double[,] A)
        {
            int n = A.GetLength(0);
            var B = new double[n, n];
            Array.Copy(A, B, A.Length);
            return B;
        }

        /// <summary>
        /// Обчислює детермінант матриці методом Гаусса з частковим вибором головного елемента.
        /// </summary>
        /// <param name="A">Вхідна матриця.</param>
        /// <param name="n">Розмір матриці.</param>
        /// <returns>det(A).</returns>
        public static double Determinant(double[,] A, int n)
        {
            double[,] M = Copy(A);
            double det = 1.0;
            const double eps = 1e-14;

            for (int col = 0; col < n; col++)
            {
                int pivot = col;
                for (int row = col + 1; row < n; row++)
                    if (Math.Abs(M[row, col]) > Math.Abs(M[pivot, col]))
                        pivot = row;

                if (Math.Abs(M[pivot, col]) < eps) return 0;

                if (pivot != col)
                {
                    for (int j = 0; j < n; j++)
                        (M[col, j], M[pivot, j]) = (M[pivot, j], M[col, j]);
                    det = -det;
                }

                det *= M[col, col];
                for (int row = col + 1; row < n; row++)
                {
                    double factor = M[row, col] / M[col, col];
                    for (int j = col; j < n; j++)
                        M[row, j] -= factor * M[col, j];
                }
            }

            return det;
        }

        /// <summary>
        /// Знаходить базис власних векторів для власного числа λ (усі лінійно незалежні напрями ядра A−λI).
        /// </summary>
        /// <param name="A">Початкова матриця.</param>
        /// <param name="eigenvalue">Власне число λ.</param>
        /// <param name="n">Розмір матриці.</param>
        /// <returns>Список нормованих власних векторів.</returns>
        public static List<double[]> FindEigenvectors(double[,] A, double eigenvalue, int n)
        {
            const double eps = 1e-9;
            var vectors = new List<double[]>();

            var M = new double[n, n + 1];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    M[i, j] = A[i, j] - (i == j ? eigenvalue : 0);

            int[] pivotRow = new int[n];
            bool[] usedRow = new bool[n];
            int[] pivotCol = new int[n];
            int rank = 0;

            for (int col = 0; col < n && rank < n; col++)
            {
                int maxRow = -1;
                double maxVal = eps;
                for (int row = 0; row < n; row++)
                {
                    if (!usedRow[row] && Math.Abs(M[row, col]) > maxVal)
                    {
                        maxVal = Math.Abs(M[row, col]);
                        maxRow = row;
                    }
                }
                if (maxRow == -1) continue;

                usedRow[maxRow] = true;
                pivotRow[rank] = maxRow;
                pivotCol[rank] = col;
                rank++;

                double pivot = M[maxRow, col];
                for (int j = col; j <= n; j++) M[maxRow, j] /= pivot;

                for (int row = 0; row < n; row++)
                {
                    if (row == maxRow) continue;
                    double factor = M[row, col];
                    for (int j = col; j <= n; j++)
                        M[row, j] -= factor * M[maxRow, j];
                }
            }

            var pivotCols = new HashSet<int>();
            for (int i = 0; i < rank; i++) pivotCols.Add(pivotCol[i]);

            var freeVars = new List<int>();
            for (int j = 0; j < n; j++)
                if (!pivotCols.Contains(j)) freeVars.Add(j);

            if (freeVars.Count == 0)
            {
                double[]? fallback = NormalizeVector(EnumerableBasisVector(n, 0), n, eps);
                if (fallback != null) vectors.Add(fallback);
                return vectors;
            }

            foreach (int free in freeVars)
            {
                double[] x = new double[n];
                x[free] = 1.0;

                for (int i = rank - 1; i >= 0; i--)
                {
                    int pc = pivotCol[i];
                    int pr = pivotRow[i];
                    double s = M[pr, n];
                    for (int j = 0; j < n; j++)
                        if (j != pc) s -= M[pr, j] * x[j];
                    x[pc] = s;
                }

                double[]? normalized = NormalizeVector(x, n, eps);
                if (normalized != null && IsIndependent(vectors, normalized, eps))
                    vectors.Add(normalized);
            }

            if (vectors.Count == 0)
            {
                double[]? fallback = NormalizeVector(EnumerableBasisVector(n, 0), n, eps);
                vectors.Add(fallback ?? new double[n]);
            }

            return vectors;
        }

        /// <summary>
        /// Знаходить один нормований власний вектор для λ (зворотна сумісність).
        /// </summary>
        public static double[] FindNullVector(double[,] A, double eigenvalue, int n)
        {
            var list = FindEigenvectors(A, eigenvalue, n);
            return list.Count > 0 ? list[0] : new double[n];
        }

        /// <summary>
        /// Нормує вектор до одиничної довжини.
        /// </summary>
        private static double[]? NormalizeVector(double[] x, int n, double eps)
        {
            double norm = 0;
            for (int i = 0; i < n; i++) norm += x[i] * x[i];
            norm = Math.Sqrt(norm);
            if (norm < eps) return null;
            var result = new double[n];
            for (int i = 0; i < n; i++) result[i] = x[i] / norm;
            return result;
        }

        /// <summary>
        /// Перевіряє лінійну незалежність нового вектора від уже знайдених.
        /// </summary>
        private static bool IsIndependent(List<double[]> existing, double[] candidate, double eps)
        {
            foreach (var v in existing)
            {
                double dot = 0;
                for (int i = 0; i < candidate.Length; i++) dot += v[i] * candidate[i];
                if (Math.Abs(Math.Abs(dot) - 1.0) < 1e-6) return false;
            }
            return true;
        }

        /// <summary>
        /// Повертає одиничний базисний вектор e<sub>k</sub>.
        /// </summary>
        private static double[] EnumerableBasisVector(int n, int k)
        {
            var e = new double[n];
            if (k < n) e[k] = 1.0;
            return e;
        }
    }
}