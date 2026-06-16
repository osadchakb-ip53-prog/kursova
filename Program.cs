using System;
using System.Windows.Forms;
using EigenSolver.Forms;

namespace EigenSolver
{
    /// <summary>
    /// Точка входу Windows Forms застосунку для обчислення власних чисел матриці.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Запускає головне вікно застосунку EigenSolver.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
    }
}