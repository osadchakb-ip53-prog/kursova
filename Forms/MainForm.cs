using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;
using EigenSolver.Algorithms;
using EigenSolver.Models;

namespace EigenSolver.Forms
{
    /// <summary>
    /// Головне вікно застосунку для знаходження власних чисел та власних векторів матриці
    /// методами Левер'є–Фаддєєва та Данилевського.
    /// </summary>
    public class MainForm : Form
    {
        // ── Кольорова схема ──────────────────────────────────────────────
        private static readonly Color ColBg        = Color.FromArgb(245, 247, 250);
        private static readonly Color ColPanel     = Color.FromArgb(255, 255, 255);
        private static readonly Color ColAccent    = Color.FromArgb(52, 100, 201);
        private static readonly Color ColAccent2   = Color.FromArgb(22, 60, 140);
        private static readonly Color ColBorder    = Color.FromArgb(210, 220, 235);
        private static readonly Color ColText      = Color.FromArgb(30, 40, 60);
        private static readonly Color ColGrid      = Color.FromArgb(235, 240, 248);
        private static readonly Color ColSuccess   = Color.FromArgb(39, 174, 96);
        private static readonly Color ColWarn      = Color.FromArgb(231, 76, 60);
        private static readonly Font  FontTitle    = new("Segoe UI", 10, FontStyle.Bold);
        private static readonly Font  FontBody     = new("Segoe UI", 9);
        private static readonly Font  FontMono     = new("Consolas", 9);
        private static readonly Font  FontSmall    = new("Segoe UI", 8);

        // ── Контроли ─────────────────────────────────────────────────────
        private NumericUpDown nudSize = null!;
        private Button btnCreate = null!;
        private DataGridView dgvMatrix = null!;
        private RadioButton rbLeverrier = null!, rbDanilevsky = null!, rbBoth = null!;
        private Button btnCalculate = null!, btnSave = null!, btnClear = null!, btnFillRandom = null!;
        private TabControl tabResults = null!;
        private RichTextBox rtbPolynomial = null!;
        private ListView lvEigenvalues = null!;
        private ListView lvEigenvectors = null!;
        private Panel pnlGraph = null!;
        private RichTextBox rtbComplexity = null!;
        private Label lblStatus = null!;

        private EigenResult? _resultLev, _resultDan;
        private int _matrixSize = 3;

        /// <summary>
        /// Ініціалізує інтерфейс та створює матрицю розміру 3×3 за замовчуванням.
        /// </summary>
        public MainForm()
        {
            InitializeUI();
            CreateMatrix(3);
        }

        /// <summary>
        /// Побудова головного макету вікна: заголовок, панелі вводу/результатів та статусбар.
        /// </summary>
        private void InitializeUI()
        {
            Text = "Власні числа та власні вектори матриці";
            Size = new Size(1200, 760);
            MinimumSize = new Size(1000, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = ColBg;
            Font = FontBody;

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                Padding = new Padding(12),
                BackColor = ColBg
            };
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));  // заголовок
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // вміст
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));  // статусбар

            Controls.Add(mainLayout);

            // ── Заголовок ─────────────────────────────────────────────
            var pnlHeader = BuildHeader();
            mainLayout.Controls.Add(pnlHeader, 0, 0);

            // ── Основний вміст (матриця зліва + результати справа) ─────
            var splitMain = new SplitContainer
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = ColBg
            };
            splitMain.SplitterWidth = 8;
            mainLayout.Controls.Add(splitMain, 0, 1);

            // Установить минимальные размеры и SplitterDistance в событии Load, когда ширина формы определена
            this.Load += (s, e) =>
            {
                // Переносим установку минимальных размеров сюда, чтобы избежать исключения
                splitMain.Panel1MinSize = 300;
                splitMain.Panel2MinSize = 400;

                try
                {
                    // Устанавливаем желаемое расстояние, но защищаемся на случай, если текущая ширина меньше суммы min размеров
                    int desired = 440;
                    int totalMin = splitMain.Panel1MinSize + splitMain.Panel2MinSize;
                    if (splitMain.Width >= totalMin && desired <= splitMain.Width - splitMain.Panel2MinSize)
                        splitMain.SplitterDistance = desired;
                    else
                        splitMain.SplitterDistance = Math.Max(splitMain.Panel1MinSize, splitMain.Width / 2);
                }
                catch { /* Игнорируем возможные ошибки установки */ }
            };

            BuildLeftPanel(splitMain.Panel1);
            BuildRightPanel(splitMain.Panel2);

            // ── Статусбар ─────────────────────────────────────────────
            lblStatus = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Готово. Введіть матрицю та натисніть «Обчислити».",
                ForeColor = Color.FromArgb(100, 110, 130),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = FontSmall
            };
            mainLayout.Controls.Add(lblStatus, 0, 2);
        }

        /// <summary>
        /// Формує верхній заголовок вікна з назвою застосунку.
        /// </summary>
        /// <returns>Панель заголовка.</returns>
        private Panel BuildHeader()
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = ColBg };
            var lbl = new Label
            {
                Text = "  Знаходження власних чисел та власних векторів матриці",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = ColAccent2,
                Dock = DockStyle.Left,
                AutoSize = false,
                Width = 700,
                TextAlign = ContentAlignment.MiddleLeft
            };
            var sub = new Label
            {
                Text = "Метод Левер'є–Фаддєєва  |  Метод Данилевського",
                Font = FontSmall,
                ForeColor = Color.FromArgb(130, 140, 160),
                Dock = DockStyle.Bottom,
                Height = 16,
                TextAlign = ContentAlignment.MiddleLeft,
                Left = 10
            };
            p.Controls.Add(lbl);
            return p;
        }

        /// <summary>
        /// Будує ліву панель: налаштування розміру, вибір методу, таблиця матриці та кнопки дій.
        /// </summary>
        /// <param name="panel">Контейнер лівої частини роздільника.</param>
        private void BuildLeftPanel(Panel panel)
        {
            panel.Padding = new Padding(0, 0, 6, 0);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                BackColor = ColBg
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 140)); // налаштування
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // матриця
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));  // кнопки дій
            panel.Controls.Add(layout);

            // ── Блок налаштувань ────────────────────────────────────
            var pnlSettings = CreateCard("Розмір та метод", out Panel settingsContent);
            layout.Controls.Add(pnlSettings, 0, 0);

            var settingsFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Padding = new Padding(6, 4, 4, 4),
                BackColor = ColPanel
            };
            settingsContent.Controls.Add(settingsFlow);

            // Розмір
            settingsFlow.Controls.Add(new Label { Text = "Розмір n:", AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 10, 4, 0) });
            nudSize = new NumericUpDown
            {
                Minimum = 2, Maximum = 10, Value = 3, Width = 55,
                Font = FontBody, Margin = new Padding(0, 7, 12, 0)
            };
            settingsFlow.Controls.Add(nudSize);
            btnCreate = CreateButton("Створити", ColAccent);
            btnCreate.Width = 90; btnCreate.Margin = new Padding(0, 7, 12, 0);
            settingsFlow.Controls.Add(btnCreate);
            btnCreate.Click += (_, _) => CreateMatrix((int)nudSize.Value);

            // Методи
            var pnlMethods = new GroupBox
            {
                Text = "Метод:", Font = FontSmall, ForeColor = ColText,
                Width = 420, Height = 72, Margin = new Padding(4, 4, 0, 0)
            };
            var mFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Padding = new Padding(4, 2, 0, 0)
            };
            rbLeverrier  = new RadioButton { Text = "Левер'є–Фаддєєва", AutoSize = true, Font = FontSmall, Checked = false };
            rbDanilevsky = new RadioButton { Text = "Данилевського",    AutoSize = true, Font = FontSmall, Checked = false };
            rbBoth       = new RadioButton { Text = "Обидва",           AutoSize = true, Font = FontSmall, Checked = true  };
            mFlow.Controls.AddRange(new Control[] { rbLeverrier, rbDanilevsky, rbBoth });
            pnlMethods.Controls.Add(mFlow);
            settingsFlow.Controls.Add(pnlMethods);

            // ── Матриця ─────────────────────────────────────────────
            var pnlMatrix = CreateCard("Матриця A", out Panel matrixContent);
            layout.Controls.Add(pnlMatrix, 0, 1);

            dgvMatrix = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AllowUserToResizeColumns = false,
                ColumnHeadersVisible = true,
                RowHeadersVisible = true,
                RowHeadersWidth = 42,
                BackgroundColor = ColPanel,
                BorderStyle = BorderStyle.None,
                GridColor = ColBorder,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Font = FontMono,
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    BackColor = ColPanel,
                    ForeColor = ColText,
                    SelectionBackColor = Color.FromArgb(220, 230, 248),
                    SelectionForeColor = ColText,
                    Padding = new Padding(2, 0, 2, 0)
                },
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = ColGrid,
                    ForeColor = ColAccent2,
                    Font = FontSmall,
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                },
                RowHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = ColGrid,
                    ForeColor = ColAccent2,
                    Font = FontSmall,
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                },
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
                CellBorderStyle = DataGridViewCellBorderStyle.Single,
                ScrollBars = ScrollBars.None
            };
            dgvMatrix.SizeChanged += (_, _) => BalanceMatrixColumnWidths();
            matrixContent.Controls.Add(dgvMatrix);

            // ── Кнопки дій ──────────────────────────────────────────
            var pnlActions = new Panel { Dock = DockStyle.Fill, BackColor = ColBg };
            layout.Controls.Add(pnlActions, 0, 2);
            var actFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };

            btnFillRandom = CreateButton("Заповнити випадково", Color.FromArgb(100, 130, 170));
            btnClear      = CreateButton("Очистити", Color.FromArgb(140, 150, 165));
            btnCalculate  = CreateButton("▶  Обчислити", ColAccent);
            btnCalculate.Font = new Font("Segoe UI", 9, FontStyle.Bold);

            btnFillRandom.Click += (_, _) => FillRandom();
            btnClear.Click      += (_, _) => ClearMatrix();
            btnCalculate.Click  += (_, _) => Calculate();

            actFlow.Controls.AddRange(new Control[] { btnFillRandom, btnClear, btnCalculate });
            pnlActions.Controls.Add(actFlow);
        }

        /// <summary>
        /// Будує праву панель з вкладками результатів та кнопкою збереження у файл.
        /// </summary>
        /// <param name="panel">Контейнер правої частини роздільника.</param>
        private void BuildRightPanel(Panel panel)
        {
            panel.Padding = new Padding(6, 0, 0, 0);

            tabResults = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = FontBody,
                Padding = new Point(12, 4)
            };
            panel.Controls.Add(tabResults);

            // Вкладка 1: Поліном
            var tabPoly = new TabPage("Характеристичний поліном") { BackColor = ColPanel };
            rtbPolynomial = new RichTextBox
            {
                Dock = DockStyle.Fill, ReadOnly = true,
                Font = new Font("Consolas", 10),
                BackColor = ColPanel, ForeColor = ColText,
                BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.Vertical
            };
            tabPoly.Controls.Add(rtbPolynomial);
            tabResults.TabPages.Add(tabPoly);

            // Вкладка 2: Власні числа
            var tabEig = new TabPage("Власні числа") { BackColor = ColPanel };
            lvEigenvalues = BuildListView(new[] { "№", "Власне число", "Перевірка p(λ)", "Метод" });
            tabEig.Controls.Add(lvEigenvalues);
            tabResults.TabPages.Add(tabEig);

            // Вкладка 3: Власні вектори
            var tabVec = new TabPage("Власні вектори") { BackColor = ColPanel };
            lvEigenvectors = BuildListView(new[] { "Власне число", "Власний вектор (нормований)", "Метод" });
            tabVec.Controls.Add(lvEigenvectors);
            tabResults.TabPages.Add(tabVec);

            // Вкладка 4: Графік
            var tabGraph = new TabPage("Графік полінома") { BackColor = ColPanel };
            pnlGraph = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            pnlGraph.Paint += DrawPolynomialGraph;
            tabGraph.Controls.Add(pnlGraph);
            tabResults.TabPages.Add(tabGraph);

            // Вкладка 5: Складність
            var tabComp = new TabPage("Складність алгоритмів") { BackColor = ColPanel };
            rtbComplexity = new RichTextBox
            {
                Dock = DockStyle.Fill, ReadOnly = true,
                Font = FontMono, BackColor = ColPanel,
                ForeColor = ColText, BorderStyle = BorderStyle.None
            };
            tabComp.Controls.Add(rtbComplexity);
            tabResults.TabPages.Add(tabComp);

            // Кнопка збереження
            btnSave = CreateButton("💾  Зберегти результати у файл", ColSuccess);
            btnSave.Dock = DockStyle.Bottom;
            btnSave.Height = 36;
            btnSave.Click += SaveResults;
            btnSave.Enabled = false;
            panel.Controls.Add(btnSave);
        }

        // ═══════════════════════════════════════════════════════════════
        //  ЛОГІКА
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Створює квадратну матрицю заданого розміру та ініціалізує всі елементи нулями.
        /// </summary>
        /// <param name="n">Розмір матриці n×n (від 2 до 10).</param>
        private void CreateMatrix(int n)
        {
            _matrixSize = n;
            dgvMatrix.Rows.Clear();
            dgvMatrix.Columns.Clear();

            for (int j = 0; j < n; j++)
            {
                var col = new DataGridViewTextBoxColumn
                {
                    Name = $"col{j}",
                    HeaderText = (j + 1).ToString(),
                    FillWeight = 1f,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                };
                dgvMatrix.Columns.Add(col);
            }

            for (int i = 0; i < n; i++)
            {
                int rowIndex = dgvMatrix.Rows.Add();
                dgvMatrix.Rows[rowIndex].HeaderCell.Value = (i + 1).ToString();
                for (int j = 0; j < n; j++)
                    dgvMatrix.Rows[rowIndex].Cells[j].Value = "0";
            }

            BalanceMatrixColumnWidths();
            SetStatus($"Матрицю {n}×{n} створено. Введіть значення елементів.");
            ClearResults();
        }

        /// <summary>
        /// Вирівнює ширину стовпців матриці для рівномірного квадратного відображення.
        /// </summary>
        private void BalanceMatrixColumnWidths()
        {
            if (dgvMatrix.Columns.Count == 0) return;

            int available = dgvMatrix.ClientSize.Width - dgvMatrix.RowHeadersWidth - 2;
            if (available <= 0) return;

            int colWidth = Math.Max(48, available / dgvMatrix.Columns.Count);
            foreach (DataGridViewColumn col in dgvMatrix.Columns)
                col.Width = colWidth;
        }

        /// <summary>
        /// Заповнює матрицю випадковими цілими значеннями з діапазону [-9; 9].
        /// </summary>
        private void FillRandom()
        {
            var rng = new Random();
            int n = dgvMatrix.RowCount;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    dgvMatrix.Rows[i].Cells[j].Value = FormatMatrixCell(rng.Next(-9, 10));
        }

        /// <summary>
        /// Форматує числове значення елемента матриці для відображення у таблиці.
        /// </summary>
        /// <param name="value">Числове значення елемента.</param>
        /// <returns>Рядкове представлення з фіксованою точністю.</returns>
        private static string FormatMatrixCell(double value)
        {
            if (Math.Abs(value - Math.Round(value)) < 1e-9)
                return ((int)Math.Round(value)).ToString();
            return value.ToString("G6", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Скидає всі елементи матриці до нуля та очищає результати обчислень.
        /// </summary>
        private void ClearMatrix()
        {
            for (int i = 0; i < dgvMatrix.RowCount; i++)
                for (int j = 0; j < dgvMatrix.ColumnCount; j++)
                    dgvMatrix.Rows[i].Cells[j].Value = "0";
            ClearResults();
        }

        /// <summary>
        /// Зчитує значення матриці з таблиці та перевіряє коректність введення.
        /// </summary>
        /// <param name="A">Двовимірний масив зчитаних значень.</param>
        /// <returns><c>true</c>, якщо всі клітинки містять дійсні числа; інакше <c>false</c>.</returns>
        private bool TryReadMatrix(out double[,] A)
        {
            int n = dgvMatrix.RowCount;
            A = new double[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    string? s = dgvMatrix.Rows[i].Cells[j].Value?.ToString()?.Replace(',', '.');
                    if (!double.TryParse(s, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out A[i, j]))
                    {
                        MessageBox.Show($"Некоректне значення у клітинці [{i + 1},{j + 1}].\nВведіть дійсне число.",
                            "Помилка вводу", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                }
            return true;
        }

        /// <summary>
        /// Запускає обраний(і) метод(и) обчислення власних чисел та векторів.
        /// </summary>
        private void Calculate()
        {
            if (!TryReadMatrix(out double[,] A)) return;

            _resultLev = null; _resultDan = null;

            try
            {
                Cursor = Cursors.WaitCursor;

                if (rbLeverrier.Checked || rbBoth.Checked)
                    _resultLev = new LeverrierFaddeev(A).Solve();

                if (rbDanilevsky.Checked || rbBoth.Checked)
                    _resultDan = new DanilevskySolver(A).Solve();

                DisplayResults();
                btnSave.Enabled = true;

                int totalEigs = (_resultLev?.Eigenvalues.Count ?? 0) + (_resultDan?.Eigenvalues.Count ?? 0);
                if (totalEigs == 0)
                    SetStatus("⚠  Обчислення завершено: дійсні власні числа не знайдено (можливі комплексні значення).");
                else
                    SetStatus($"✔  Обчислення завершено. Знайдено {totalEigs} дійсних власних чисел.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка обчислень:\n" + ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetStatus("✘  Помилка обчислень.");
            }
            finally { Cursor = Cursors.Default; }
        }

        /// <summary>
        /// Відображає результати обчислень у вкладках полінома, власних чисел, векторів, графіка та складності.
        /// </summary>
        private void DisplayResults()
        {
            // ── Поліном ──────────────────────────────────────────────
            rtbPolynomial.Clear();
            if (_resultLev != null) AppendPolyResult(_resultLev, ColAccent);
            if (_resultDan != null) AppendPolyResult(_resultDan, Color.FromArgb(180, 90, 20));

            // ── Власні числа ─────────────────────────────────────────
            lvEigenvalues.Items.Clear();
            int idx = 1;
            void AddEigvals(EigenResult r)
            {
                foreach (double ev in r.Eigenvalues)
                {
                    double check = r.EvalPolynomial(ev);
                    var item = new ListViewItem(idx++.ToString());
                    item.SubItems.Add($"{ev:G10}");
                    item.SubItems.Add($"{check:G4}");
                    item.SubItems.Add(r.MethodName);
                    item.ForeColor = Math.Abs(check) < 1e-5 ? ColSuccess : ColWarn;
                    lvEigenvalues.Items.Add(item);
                }
            }
            if (_resultLev != null) AddEigvals(_resultLev);
            if (_resultDan != null) AddEigvals(_resultDan);

            if (lvEigenvalues.Items.Count == 0)
            {
                var emptyItem = new ListViewItem("—");
                emptyItem.SubItems.Add("Дійсні власні числа не знайдено");
                emptyItem.SubItems.Add("—");
                emptyItem.SubItems.Add("Можливі комплексні λ");
                emptyItem.ForeColor = ColWarn;
                lvEigenvalues.Items.Add(emptyItem);
            }

            // ── Власні вектори ────────────────────────────────────────
            lvEigenvectors.Items.Clear();
            void AddVectors(EigenResult r)
            {
                for (int i = 0; i < r.Eigenvalues.Count; i++)
                {
                    double ev = r.Eigenvalues[i];
                    string vecStr = i < r.Eigenvectors.Count
                        ? "[" + string.Join(";  ", Array.ConvertAll(r.Eigenvectors[i], v => $"{v,9:G5}")) + "]"
                        : "—";
                    var item = new ListViewItem($"{ev:G8}");
                    item.SubItems.Add(vecStr);
                    item.SubItems.Add(r.MethodName);
                    lvEigenvectors.Items.Add(item);
                }
            }
            if (_resultLev != null) AddVectors(_resultLev);
            if (_resultDan != null) AddVectors(_resultDan);

            if (lvEigenvectors.Items.Count == 0)
            {
                var emptyVec = new ListViewItem("—");
                emptyVec.SubItems.Add("Немає дійсних власних векторів (комплексні λ або нульовий результат)");
                emptyVec.SubItems.Add("—");
                emptyVec.ForeColor = ColWarn;
                lvEigenvectors.Items.Add(emptyVec);
            }

            // ── Складність ───────────────────────────────────────────
            rtbComplexity.Clear();
            AppendComplexity();

            // ── Графік ───────────────────────────────────────────────
            pnlGraph.Invalidate();
            tabResults.SelectedIndex = 0;
        }

        /// <summary>
        /// Додає до текстового поля представлення характеристичного полінома для одного методу.
        /// </summary>
        /// <param name="r">Результат обчислень.</param>
        /// <param name="titleColor">Колір заголовка методу.</param>
        private void AppendPolyResult(EigenResult r, Color titleColor)
        {
            rtbPolynomial.SelectionFont = new Font("Segoe UI", 10, FontStyle.Bold);
            rtbPolynomial.SelectionColor = titleColor;
            rtbPolynomial.AppendText($"【 {r.MethodName} 】\n");

            rtbPolynomial.SelectionFont = FontMono;
            rtbPolynomial.SelectionColor = ColText;
            rtbPolynomial.AppendText(r.PolynomialToString() + "\n\n");

            rtbPolynomial.SelectionFont = FontSmall;
            rtbPolynomial.SelectionColor = Color.FromArgb(90, 100, 120);
            rtbPolynomial.AppendText("Коефіцієнти (c₁..cₙ):\n");
            for (int i = 0; i < r.Coefficients.Length; i++)
                rtbPolynomial.AppendText($"  c{i + 1} = {r.Coefficients[i]:G10}\n");
            rtbPolynomial.AppendText("\n");
        }

        /// <summary>
        /// Формує та виводить аналіз теоретичної та практичної складності алгоритмів.
        /// </summary>
        private void AppendComplexity()
        {
            void Section(EigenResult r, Color c)
            {
                rtbComplexity.SelectionFont = new Font("Consolas", 10, FontStyle.Bold);
                rtbComplexity.SelectionColor = c;
                rtbComplexity.AppendText($"\n▌ {r.MethodName}\n");

                rtbComplexity.SelectionFont = FontMono;
                rtbComplexity.SelectionColor = ColText;

                int n = _matrixSize;
                rtbComplexity.AppendText($"  Теоретична складність  : {r.TheoreticalComplexity}\n");
                rtbComplexity.AppendText($"  n (розмір матриці)     : {n}\n");
                rtbComplexity.AppendText($"  Кількість операцій: {r.OperationsCount:N0}\n");
                rtbComplexity.AppendText($"  Знайдено власних чисел : {r.Eigenvalues.Count} / {n}\n");

                if (r.Eigenvalues.Count < n)
                {
                    rtbComplexity.SelectionColor = ColWarn;
                    rtbComplexity.AppendText($"  ⚠ Не всі власні числа дійсні (можливі комплексні)\n");
                }
                rtbComplexity.SelectionColor = ColText;
                rtbComplexity.AppendText("\n");
            }

            rtbComplexity.SelectionFont = new Font("Consolas", 11, FontStyle.Bold);
            rtbComplexity.SelectionColor = ColAccent2;
            rtbComplexity.AppendText("АНАЛІЗ СКЛАДНОСТІ АЛГОРИТМІВ\n");
            rtbComplexity.AppendText(new string('─', 50) + "\n");

            if (_resultLev != null) Section(_resultLev, ColAccent);
            if (_resultDan != null) Section(_resultDan, Color.FromArgb(180, 90, 20));

            if (_resultLev != null && _resultDan != null)
            {
                rtbComplexity.SelectionFont = new Font("Consolas", 9, FontStyle.Bold);
                rtbComplexity.SelectionColor = ColAccent2;
                rtbComplexity.AppendText(new string('─', 50) + "\n");
                rtbComplexity.AppendText("ПОРІВНЯННЯ\n");
                rtbComplexity.SelectionFont = FontMono;
                rtbComplexity.SelectionColor = ColText;
                rtbComplexity.AppendText(
                    $"  Левер'є–Фаддєєва O(n⁴) = {_resultLev.OperationsCount:N0} операцій\n" +
                    $"  Данилевського    O(n³) = {_resultDan.OperationsCount:N0} операцій\n\n");

                double ratio = _resultLev.OperationsCount == 0 ? 1 : (double)_resultLev.OperationsCount / _resultDan.OperationsCount;
                rtbComplexity.AppendText($"  Метод Данилевського швидший приблизно у {ratio:F1}x\n");
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  МАЛЮВАННЯ ГРАФІКУ
        // ═══════════════════════════════════════════════════════════════
        /// <summary>
        /// Малює графік характеристичного полінома p(λ) та позначає знайдені власні числа.
        /// </summary>
        /// <param name="sender">Панель графіка.</param>
        /// <param name="e">Аргументи події малювання.</param>
        private void DrawPolynomialGraph(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var bounds = pnlGraph.ClientRectangle;
            g.Clear(Color.White);

            var result = _resultLev ?? _resultDan;
            if (result == null)
            {
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("Виконайте обчислення для відображення графіку",
                    new Font("Segoe UI", 11), new SolidBrush(Color.FromArgb(170, 180, 200)),
                    bounds, sf);
                return;
            }

            const int pad = 60;
            int W = bounds.Width - pad * 2;
            int H = bounds.Height - pad * 2;
            if (W < 10 || H < 10) return;

            // Визначаємо діапазон x
            double bound2 = 1.0;
            foreach (double c in result.Coefficients) bound2 += Math.Abs(c);
            bound2 = Math.Max(bound2, 2.0) * 1.1;

            // Сканування значень полінома для автомасштабування y
            int samples = W * 2;
            double[] xs = new double[samples + 1];
            double[] ys = new double[samples + 1];
            double yMin = double.MaxValue, yMax = double.MinValue;

            for (int i = 0; i <= samples; i++)
            {
                xs[i] = -bound2 + 2 * bound2 * i / samples;
                ys[i] = result.EvalPolynomial(xs[i]);
                if (!double.IsInfinity(ys[i]) && !double.IsNaN(ys[i]))
                {
                    if (ys[i] < yMin) yMin = ys[i];
                    if (ys[i] > yMax) yMax = ys[i];
                }
            }

            double yRange = yMax - yMin;
            if (yRange < 1e-9) { yMin -= 1; yMax += 1; yRange = 2; }
            yMin -= yRange * 0.1; yMax += yRange * 0.1; yRange = yMax - yMin;

            // Функції перетворення координат
            float ToScreenX(double x) => (float)(pad + (x + bound2) / (2 * bound2) * W);
            float ToScreenY(double y) => (float)(pad + H - (y - yMin) / yRange * H);

            // ── Сітка ─────────────────────────────────────────────────
            using var penGrid = new Pen(Color.FromArgb(235, 240, 248), 1);
            using var penAxis = new Pen(Color.FromArgb(170, 180, 200), 1.5f);
            using var penCurve = new Pen(ColAccent, 2.5f) { LineJoin = LineJoin.Round };
            using var penCurve2 = new Pen(Color.FromArgb(200, 100, 30), 2f) { LineJoin = LineJoin.Round };
            using var brushRoot = new SolidBrush(ColWarn);
            using var brushAxis = new SolidBrush(Color.FromArgb(120, 130, 150));
            using var fontTick = new Font("Segoe UI", 7.5f);

            // Горизонтальна сітка
            int gridLinesY = 6;
            for (int i = 0; i <= gridLinesY; i++)
            {
                double yVal = yMin + yRange * i / gridLinesY;
                float sy = ToScreenY(yVal);
                g.DrawLine(penGrid, pad, sy, pad + W, sy);
                g.DrawString($"{yVal:G4}", fontTick, brushAxis, 2, sy - 7);
            }
            // Вертикальна сітка
            int gridLinesX = 8;
            for (int i = 0; i <= gridLinesX; i++)
            {
                double xVal = -bound2 + 2 * bound2 * i / gridLinesX;
                float sx = ToScreenX(xVal);
                g.DrawLine(penGrid, sx, pad, sx, pad + H);
                g.DrawString($"{xVal:G3}", fontTick, brushAxis, sx - 14, pad + H + 3);
            }

            // Осі
            float y0 = ToScreenY(0); float x0 = ToScreenX(0);
            if (y0 >= pad && y0 <= pad + H) g.DrawLine(penAxis, pad, y0, pad + W, y0);
            if (x0 >= pad && x0 <= pad + W) g.DrawLine(penAxis, x0, pad, x0, pad + H);

            // Підписи осей
            g.DrawString("λ", new Font("Segoe UI", 10, FontStyle.Italic), brushAxis, pad + W + 4, y0 - 8);
            g.DrawString("p(λ)", new Font("Segoe UI", 10, FontStyle.Italic), brushAxis, x0 + 4, pad - 18);

            // ── Криві полінома ─────────────────────────────────────────
            DrawCurve(g, result, xs, ys, penCurve, ToScreenX, ToScreenY, samples);

            if (_resultDan != null && _resultLev != null)
            {
                // Другий метод іншим кольором (повинен збігатись)
                double[] ys2 = new double[samples + 1];
                for (int i = 0; i <= samples; i++) ys2[i] = _resultDan.EvalPolynomial(xs[i]);
                DrawCurve(g, _resultDan, xs, ys2, penCurve2, ToScreenX, ToScreenY, samples);
            }

            // ── Маркери коренів ───────────────────────────────────────
            using var brushLbl = new SolidBrush(ColText);
            using var fontLbl = new Font("Consolas", 8);
            var drawn = new HashSet<string>();
            void DrawRoots(EigenResult r, Color col)
            {
                foreach (double ev in r.Eigenvalues)
                {
                    string key = $"{ev:G4}";
                    if (!drawn.Add(key)) continue;
                    if (ev < -bound2 || ev > bound2) continue;
                    float rx = ToScreenX(ev), ry = ToScreenY(0);
                    using var bR = new SolidBrush(col);
                    g.FillEllipse(bR, rx - 5, ry - 5, 10, 10);
                    g.DrawEllipse(new Pen(Color.White, 1.5f), rx - 5, ry - 5, 10, 10);
                    g.DrawString($"λ={ev:G5}", fontLbl, brushLbl, rx + 6, ry - 16);
                }
            }
            if (_resultLev != null) DrawRoots(_resultLev, ColAccent);
            if (_resultDan != null) DrawRoots(_resultDan, Color.FromArgb(200, 80, 20));

            // ── Легенда ───────────────────────────────────────────────
            DrawLegend(g, bounds, pad);
        }

        /// <summary>
        /// Малює криву полінома на графіку з урахуванням розривів (NaN/Infinity).
        /// </summary>
        private static void DrawCurve(Graphics g, EigenResult r, double[] xs, double[] ys,
            Pen pen, Func<double, float> toX, Func<double, float> toY, int samples)
        {
            var pts = new List<PointF>();
            for (int i = 0; i <= samples; i++)
            {
                if (double.IsNaN(ys[i]) || double.IsInfinity(ys[i]))
                {
                    if (pts.Count > 1) { try { g.DrawLines(pen, pts.ToArray()); } catch { } }
                    pts.Clear(); continue;
                }
                pts.Add(new PointF(toX(xs[i]), toY(ys[i])));
            }
            if (pts.Count > 1) { try { g.DrawLines(pen, pts.ToArray()); } catch { } }
        }

        /// <summary>
        /// Малює легенду графіка з позначенням використаних методів.
        /// </summary>
        /// <param name="g">Контекст малювання.</param>
        /// <param name="bounds">Межі панелі графіка.</param>
        /// <param name="pad">Внутрішній відступ графіка.</param>
        private void DrawLegend(Graphics g, Rectangle bounds, int pad)
        {
            int ly = bounds.Height - pad + 18;
            int lx = pad;
            if (_resultLev != null)
            {
                using var pen = new Pen(ColAccent, 2.5f);
                g.DrawLine(pen, lx, ly, lx + 20, ly);
                g.DrawString("Левер'є–Фаддєєва", new Font("Segoe UI", 8), new SolidBrush(ColText), lx + 24, ly - 7);
                lx += 160;
            }
            if (_resultDan != null)
            {
                using var pen = new Pen(Color.FromArgb(200, 100, 30), 2f);
                g.DrawLine(pen, lx, ly, lx + 20, ly);
                g.DrawString("Данилевського", new Font("Segoe UI", 8), new SolidBrush(ColText), lx + 24, ly - 7);
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  ЗБЕРЕЖЕННЯ
        // ═══════════════════════════════════════════════════════════════
        /// <summary>
        /// Зберігає матрицю та результати обчислень у текстовий файл UTF-8.
        /// </summary>
        /// <param name="sender">Кнопка збереження.</param>
        /// <param name="e">Аргументи події натискання.</param>
        private void SaveResults(object? sender, EventArgs e)
        {
            using var dlg = new SaveFileDialog
            {
                Filter = "Текстовий файл (*.txt)|*.txt",
                FileName = $"EigenSolver_результати_{DateTime.Now:yyyyMMdd_HHmm}.txt",
                Title = "Зберегти результати"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("═══════════════════════════════════════════════════════");
                sb.AppendLine("   ЗНАХОДЖЕННЯ ВЛАСНИХ ЧИСЕЛ ТА ВЛАСНИХ ВЕКТОРІВ");
                sb.AppendLine($"   Дата: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
                sb.AppendLine("═══════════════════════════════════════════════════════\n");

                // Матриця
                sb.AppendLine($"Розмір матриці: {_matrixSize} × {_matrixSize}");
                sb.AppendLine("Матриця A:");
                for (int i = 0; i < _matrixSize; i++)
                {
                    sb.Append("  │ ");
                    for (int j = 0; j < _matrixSize; j++)
                    {
                        string? v = dgvMatrix.Rows[i].Cells[j].Value?.ToString() ?? "0";
                        sb.Append($"{v,10}");
                    }
                    sb.AppendLine(" │");
                }
                sb.AppendLine();

                void WriteResult(EigenResult r)
                {
                    sb.AppendLine($"┌── {r.MethodName.ToUpper()} ──");
                    sb.AppendLine($"│  Характеристичний поліном:");
                    sb.AppendLine($"│  {r.PolynomialToString()}");
                    sb.AppendLine($"│");
                    sb.AppendLine($"│  Коефіцієнти:");
                    for (int i = 0; i < r.Coefficients.Length; i++)
                        sb.AppendLine($"│    c{i + 1} = {r.Coefficients[i]:G12}");
                    sb.AppendLine($"│");
                    sb.AppendLine($"│  Власні числа ({r.Eigenvalues.Count} дійсних):");
                    for (int i = 0; i < r.Eigenvalues.Count; i++)
                    {
                        double ev = r.Eigenvalues[i];
                        sb.AppendLine($"│    λ{i + 1} = {ev:G12}  (p(λ) = {r.EvalPolynomial(ev):G4})");
                    }
                    sb.AppendLine($"│");
                    sb.AppendLine($"│  Власні вектори:");
                    for (int i = 0; i < Math.Min(r.Eigenvalues.Count, r.Eigenvectors.Count); i++)
                    {
                        sb.Append($"│    λ = {r.Eigenvalues[i]:G8}:  v = [");
                        sb.Append(string.Join("; ", Array.ConvertAll(r.Eigenvectors[i], v => $"{v:G6}")));
                        sb.AppendLine("]");
                    }
                    sb.AppendLine($"│");
                    sb.AppendLine($"│  Складність: {r.TheoreticalComplexity},  операцій: {r.OperationsCount:N0}");
                    sb.AppendLine("└" + new string('─', 55));
                    sb.AppendLine();
                }

                if (_resultLev != null) WriteResult(_resultLev);
                if (_resultDan != null) WriteResult(_resultDan);

                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                SetStatus($"✔  Результати збережено: {dlg.FileName}");
                MessageBox.Show("Файл успішно збережено.", "Збереження", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка збереження:\n" + ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  ДОПОМІЖНІ МЕТОДИ
        // ═══════════════════════════════════════════════════════════════
        /// <summary>
        /// Очищає всі поля результатів та скидає збережені дані обчислень.
        /// </summary>
        private void ClearResults()
        {
            rtbPolynomial.Clear(); rtbComplexity.Clear();
            lvEigenvalues.Items.Clear(); lvEigenvectors.Items.Clear();
            pnlGraph.Invalidate();
            btnSave.Enabled = false;
            _resultLev = null; _resultDan = null;
        }

        /// <summary>
        /// Оновлює текст у рядку стану внизу вікна.
        /// </summary>
        /// <param name="msg">Повідомлення для користувача.</param>
        private void SetStatus(string msg) => lblStatus.Text = "  " + msg;

        /// <summary>
        /// Створює картку з заголовком та окремою областю для розміщення вмісту.
        /// </summary>
        /// <param name="title">Текст заголовка картки.</param>
        /// <param name="contentPanel">Панель для дочірніх елементів (матриця, налаштування тощо).</param>
        /// <returns>Зовнішня панель-картка для додавання до макету.</returns>
        private static Panel CreateCard(string title, out Panel contentPanel)
        {
            var outer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 0, 6) };
            var inner = new Panel { Dock = DockStyle.Fill, BackColor = ColPanel };
            var lbl = new Label
            {
                Text = "  " + title,
                Dock = DockStyle.Top,
                Height = 24,
                Font = FontTitle,
                BackColor = ColGrid,
                ForeColor = ColAccent2,
                TextAlign = ContentAlignment.MiddleLeft
            };
            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ColPanel,
                Padding = new Padding(4)
            };
            inner.Controls.Add(contentPanel);
            inner.Controls.Add(lbl);
            outer.Controls.Add(inner);
            return outer;
        }

        /// <summary>
        /// Створює стилізовану кнопку з заданим текстом та кольором фону.
        /// </summary>
        /// <param name="text">Текст кнопки.</param>
        /// <param name="backColor">Колір фону.</param>
        /// <returns>Налаштована кнопка.</returns>
        private static Button CreateButton(string text, Color backColor) => new()
        {
            Text = text,
            AutoSize = false,
            Height = 32,
            AutoSizeMode = AutoSizeMode.GrowOnly,
            Width = text.Length * 8 + 24,
            BackColor = backColor,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = FontBody,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 2, 6, 2),
            FlatAppearance = { BorderSize = 0 }
        };

        /// <summary>
        /// Створює табличний список (ListView) з заданими заголовками стовпців.
        /// </summary>
        /// <param name="headers">Масив назв стовпців.</param>
        /// <returns>Налаштований елемент ListView.</returns>
        private static ListView BuildListView(string[] headers)
        {
            var lv = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                Font = FontMono,
                BackColor = ColPanel,
                ForeColor = ColText,
                BorderStyle = BorderStyle.None
            };
            foreach (string h in headers)
                lv.Columns.Add(h, h == headers[1] ? 360 : 120);
            return lv;
        }
    }
}
