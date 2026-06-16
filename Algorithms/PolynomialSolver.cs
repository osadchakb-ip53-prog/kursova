using System;
using System.Collections.Generic;
using EigenSolver.Models;

namespace EigenSolver.Algorithms
{
    /// <summary>
    /// Чисельне знаходження дійсних коренів характеристичного полінома
    /// шляхом сканування відрізка з подальшим уточненням бісекцією та методом Ньютона.
    /// </summary>
    public static class PolynomialSolver
    {
        private const double Tol = 1e-9;
        private const int ScanPoints = 4000;

        /// <summary>
        /// Знаходить усі дійсні корені полінома, коефіцієнти якого зберігаються в <paramref name="result"/>.
        /// </summary>
        /// <param name="result">Результат обчислень з масивом коефіцієнтів.</param>
        /// <param name="matrixSize">Розмір вихідної матриці (степінь полінома).</param>
        /// <returns>Відсортований список дійсних коренів (з урахуванням кратності).</returns>
        public static List<double> FindRealRoots(EigenResult result, int matrixSize)
        {
            int n = result.Coefficients.Length;
            if (n == 0) return new List<double>();

            if (n == 1)
                return SolveLinear(result.Coefficients);

            if (n == 2)
                return SolveQuadratic(result.Coefficients);

            if (n == 3)
                return SolveCubic(result.Coefficients);

            return ScanRealRoots(result);
        }

        /// <summary>
        /// Сканує діапазон і знаходить дійсні корені з урахуванням кратності.
        /// </summary>
        private static List<double> ScanRealRoots(EigenResult result)
        {
            var roots = new List<double>();
            double bound = ComputeBound(result.Coefficients);
            double step = 2.0 * bound / ScanPoints;

            double xPrev = -bound;
            double yPrev = Eval(result, xPrev);

            for (int i = 1; i <= ScanPoints; i++)
            {
                double x = -bound + i * step;
                double y = Eval(result, x);

                if (double.IsNaN(y) || double.IsInfinity(y))
                {
                    xPrev = x;
                    yPrev = y;
                    continue;
                }

                if (Math.Abs(y) < Tol)
                    AddRootWithMultiplicity(roots, result, RefineRoot(result, x));

                if (!double.IsNaN(yPrev) && !double.IsInfinity(yPrev))
                {
                    if (Math.Abs(yPrev) < Tol)
                        AddRootWithMultiplicity(roots, result, RefineRoot(result, xPrev));
                    else if (yPrev * y < 0)
                    {
                        double root = Bisect(result, xPrev, x);
                        root = RefineRoot(result, root);
                        AddRootWithMultiplicity(roots, result, root);
                    }
                    else if (Math.Abs(yPrev) < Math.Abs(y) && i > 1)
                    {
                        // Локальний мінімум |p(x)| — можливий кратний корінь
                        double mid = (xPrev + x) / 2.0;
                        if (Math.Abs(Eval(result, mid)) < 1e-6)
                        {
                            double root = RefineRoot(result, mid);
                            AddRootWithMultiplicity(roots, result, root);
                        }
                    }
                }

                xPrev = x;
                yPrev = y;
            }

            if (Math.Abs(yPrev) < Tol)
                AddRootWithMultiplicity(roots, result, RefineRoot(result, xPrev));

            roots.Sort();
            return roots;
        }

        /// <summary>
        /// Розв'язує лінійне рівняння λ + c₁ = 0.
        /// </summary>
        private static List<double> SolveLinear(double[] c)
        {
            var roots = new List<double>();
            if (Math.Abs(c[0]) > Tol)
                roots.Add(-c[0]);
            return roots;
        }

        /// <summary>
        /// Розв'язує квадратне рівняння λ² + c₁λ + c₂ = 0 аналітично.
        /// </summary>
        private static List<double> SolveQuadratic(double[] c)
        {
            var roots = new List<double>();
            double a = 1.0, b = c[0], cc = c[1];
            double disc = b * b - 4 * a * cc;
            if (disc < -Tol) return roots;
            if (Math.Abs(disc) < Tol)
            {
                roots.Add(-b / (2 * a));
                roots.Add(-b / (2 * a));
            }
            else
            {
                double sqrt = Math.Sqrt(Math.Max(0, disc));
                roots.Add((-b - sqrt) / (2 * a));
                roots.Add((-b + sqrt) / (2 * a));
            }
            roots.Sort();
            return roots;
        }

        /// <summary>
        /// Розв'язує кубічне рівняння λ³ + c₁λ² + c₂λ + c₃ = 0 (формула Кардано).
        /// </summary>
        private static List<double> SolveCubic(double[] c)
        {
            var roots = new List<double>();
            double b = c[0], cc = c[1], d = c[2];

            double p = cc - b * b / 3.0;
            double q = 2.0 * b * b * b / 27.0 - b * cc / 3.0 + d;
            double disc = q * q / 4.0 + p * p * p / 27.0;

            if (disc > Tol)
            {
                double sqrt = Math.Sqrt(disc);
                double u = Cbrt(-q / 2.0 + sqrt);
                double v = Cbrt(-q / 2.0 - sqrt);
                roots.Add(u + v - b / 3.0);
            }
            else if (Math.Abs(disc) <= Tol)
            {
                double u = Cbrt(-q / 2.0);
                roots.Add(2 * u - b / 3.0);
                roots.Add(-u - b / 3.0);
                roots.Add(-u - b / 3.0);
            }
            else
            {
                double r = Math.Sqrt(-p * p * p / 27.0);
                double phi = Math.Acos(Math.Clamp(-q / (2 * r), -1, 1));
                double m = 2 * Cbrt(r);
                roots.Add(m * Math.Cos(phi / 3) - b / 3.0);
                roots.Add(m * Math.Cos((phi + 2 * Math.PI) / 3) - b / 3.0);
                roots.Add(m * Math.Cos((phi + 4 * Math.PI) / 3) - b / 3.0);
            }

            roots.Sort();
            return roots;
        }

        /// <summary>
        /// Обчислює оцінку діапазону пошуку коренів (межа Коші).
        /// </summary>
        private static double ComputeBound(double[] c)
        {
            double bound = 1.0;
            foreach (double ci in c) bound += Math.Abs(ci);
            return Math.Max(bound, 1.0) * 1.3;
        }

        /// <summary>
        /// Уточнює корінь на відрізку [a, b] методом бісекції.
        /// </summary>
        private static double Bisect(EigenResult r, double a, double b)
        {
            for (int iter = 0; iter < 120; iter++)
            {
                double mid = (a + b) / 2.0;
                if ((b - a) < Tol) return mid;
                double fm = Eval(r, mid);
                double fa = Eval(r, a);
                if (fa * fm <= 0) b = mid;
                else a = mid;
            }
            return (a + b) / 2.0;
        }

        /// <summary>
        /// Уточнює наближення кореня комбінацією бісекції та методу Ньютона.
        /// </summary>
        private static double RefineRoot(EigenResult r, double x)
        {
            for (int i = 0; i < 60; i++)
            {
                double fx = Eval(r, x);
                if (Math.Abs(fx) < Tol) return x;
                double dfx = EvalDerivative(r, x);
                if (Math.Abs(dfx) < 1e-14) break;
                double nx = x - fx / dfx;
                if (Math.Abs(nx - x) < Tol) return nx;
                x = nx;
            }
            return x;
        }

        /// <summary>
        /// Обчислює значення полінома в точці x за схемою Горнера.
        /// </summary>
        public static double Eval(EigenResult r, double x)
        {
            double val = 1.0;
            foreach (double c in r.Coefficients)
                val = val * x + c;
            return val;
        }

        /// <summary>
        /// Обчислює значення похідної полінома в точці x за схемою Горнера.
        /// </summary>
        private static double EvalDerivative(EigenResult r, double x)
        {
            int n = r.Coefficients.Length;
            double val = n;
            for (int i = 0; i < n - 1; i++)
                val = val * x + r.Coefficients[i] * (n - 1 - i);
            return val;
        }

        /// <summary>
        /// Додає корінь разом із його кратністю (якщо поліном ділиться на (λ−root)^k).
        /// </summary>
        private static void AddRootWithMultiplicity(List<double> roots, EigenResult r, double root)
        {
            int mult = EstimateMultiplicity(r.Coefficients, root);
            for (int i = 0; i < mult; i++)
                AddUniqueRoot(roots, root);
        }

        /// <summary>
        /// Оцінює кратність кореня через послідовне дефлювання полінома.
        /// </summary>
        private static int EstimateMultiplicity(double[] coeffs, double root)
        {
            int mult = 0;
            double[] current = (double[])coeffs.Clone();
            int degree = current.Length;

            while (degree > 0)
            {
                if (!TryDeflate(ref current, ref degree, root))
                    break;
                mult++;
            }

            return Math.Max(1, mult);
        }

        /// <summary>
        /// Ділить поліном на (λ − root), якщо root є коренем.
        /// </summary>
        private static bool TryDeflate(ref double[] coeffs, ref int degree, double root)
        {
            if (degree == 0) return false;
            if (Math.Abs(HornerEval(coeffs, degree, root)) > 1e-6) return false;

            double[] quotient = new double[degree];
            double val = 1.0;
            for (int i = 0; i < degree; i++)
            {
                val = val * root + coeffs[i];
                if (i < degree - 1) quotient[i] = val;
            }

            coeffs = quotient;
            degree--;
            return true;
        }

        /// <summary>
        /// Обчислює значення полінома за коефіцієнтами та степенем.
        /// </summary>
        private static double HornerEval(double[] c, int degree, double x)
        {
            double val = 1.0;
            for (int i = 0; i < degree; i++)
                val = val * x + c[i];
            return val;
        }

        /// <summary>
        /// Додає корінь до списку, якщо він ще не присутній (з урахуванням числової точності).
        /// </summary>
        private static void AddUniqueRoot(List<double> roots, double root)
        {
            double tol = Math.Max(1e-6, Math.Abs(root) * 1e-8);
            foreach (double existing in roots)
                if (Math.Abs(existing - root) < tol) return;
            roots.Add(root);
        }

        /// <summary>
        /// Обчислює кубічний корінь з урахуванням знаку.
        /// </summary>
        private static double Cbrt(double x)
        {
            if (x >= 0) return Math.Pow(x, 1.0 / 3.0);
            return -Math.Pow(-x, 1.0 / 3.0);
        }
    }
}