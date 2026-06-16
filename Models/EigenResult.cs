using System;
using System.Collections.Generic;
using System.Text;

namespace EigenSolver.Models
{
    /// <summary>
    /// Зберігає результати обчислення власних чисел, власних векторів
    /// та характеристичного полінома матриці.
    /// </summary>
    public class EigenResult
    {
        /// <summary>
        /// Назва методу, яким отримано результат (наприклад, «Метод Данилевського»).
        /// </summary>
        public string MethodName { get; set; } = "";

        /// <summary>
        /// Коефіцієнти характеристичного полінома:
        /// p(λ) = λ^n + Coefficients[0]·λ^(n−1) + … + Coefficients[n−1].
        /// </summary>
        public double[] Coefficients { get; set; } = Array.Empty<double>();

        /// <summary>
        /// Список знайдених дійсних власних чисел матриці.
        /// </summary>
        public List<double> Eigenvalues { get; set; } = new();

        /// <summary>
        /// Нормовані власні вектори; індекс відповідає елементу з <see cref="Eigenvalues"/>.
        /// </summary>
        public List<double[]> Eigenvectors { get; set; } = new();

        /// <summary>
        /// Практична кількість операцій з рухомою комою під час обчислення.
        /// </summary>
        public long OperationsCount { get; set; }

        /// <summary>
        /// Теоретична асимптотична складність алгоритму у вигляді рядка O(…).
        /// </summary>
        public string TheoreticalComplexity { get; set; } = "";

        /// <summary>
        /// Обчислює значення характеристичного полінома в точці <paramref name="x"/>
        /// за схемою Горнера.
        /// </summary>
        /// <param name="x">Аргумент λ.</param>
        /// <returns>Значення p(x).</returns>
        public double EvalPolynomial(double x)
        {
            int n = Coefficients.Length;
            double result = 1.0;
            for (int i = 0; i < n; i++)
                result = result * x + Coefficients[i];
            return result;
        }

        /// <summary>
        /// Формує рядкове представлення характеристичного полінома для відображення у UI.
        /// </summary>
        /// <returns>Рядок виду «p(λ) = λ^n + c₁·λ^(n−1) + …».</returns>
        public string PolynomialToString()
        {
            int n = Coefficients.Length;
            var sb = new StringBuilder();
            sb.Append($"p(λ) = λ^{n}");

            for (int i = 0; i < n; i++)
            {
                double c = Coefficients[i];
                int power = n - 1 - i;
                if (Math.Abs(c) < 1e-10) continue;

                string sign = c >= 0 ? " + " : " - ";
                double absC = Math.Abs(c);
                string term = power == 0
                    ? $"{absC:G6}"
                    : power == 1
                        ? $"{absC:G6}·λ"
                        : $"{absC:G6}·λ^{power}";

                sb.Append($"{sign}{term}");
            }

            return sb.ToString();
        }
    }

    /// <summary>
    /// Представляє комплексне число a + bi для можливого розширення на комплексні власні значення.
    /// </summary>
    public struct ComplexNumber
    {
        /// <summary>Дійсна частина числа.</summary>
        public double Real { get; }

        /// <summary>Уявна частина числа.</summary>
        public double Imaginary { get; }

        /// <summary>
        /// Створює комплексне число з заданими дійсною та уявною частинами.
        /// </summary>
        /// <param name="real">Дійсна частина.</param>
        /// <param name="imaginary">Уявна частина (за замовчуванням 0).</param>
        public ComplexNumber(double real, double imaginary = 0)
        {
            Real = real;
            Imaginary = imaginary;
        }

        /// <summary>
        /// Перевіряє, чи є число дійсним з урахуванням заданої точності.
        /// </summary>
        /// <param name="tol">Допустима похибка для уявної частини.</param>
        /// <returns><c>true</c>, якщо уявна частина менша за <paramref name="tol"/>.</returns>
        public bool IsReal(double tol = 1e-9) => Math.Abs(Imaginary) < tol;

        /// <summary>
        /// Повертає рядкове представлення числа у форматі «a + bi» або «a» для дійсних значень.
        /// </summary>
        /// <returns>Форматований рядок.</returns>
        public override string ToString()
        {
            if (Math.Abs(Imaginary) < 1e-9)
                return $"{Real:G6}";
            string sign = Imaginary >= 0 ? "+" : "-";
            return $"{Real:G6} {sign} {Math.Abs(Imaginary):G6}i";
        }
    }
}