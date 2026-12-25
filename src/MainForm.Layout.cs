using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace ContasAPagar
{
    public partial class MainForm
    {
        private void InitializeComponent()
        {
            Text = "Contas a Pagar da Mãe - Planilha Inteligente (v" + StorageService.AppVersion + ")";
            Size = new Size(1260, 800);
            MinimumSize = new Size(1024, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(248, 250, 252);
            Font = new Font("Segoe UI", 10F);
            Icon = AppIconBuilder.CreateAppIcon();

            // -----------------------------------------------------------------
            // 1. TOP HEADER BAR (Deep Slate with Emerald Accent)
            // -----------------------------------------------------------------
            Panel topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(18, 10, 18, 10)
            };
            topBar.Paint += (s, e) =>
            {
                using (LinearGradientBrush br = new LinearGradientBrush(
                    topBar.ClientRectangle,
                    Color.FromArgb(15, 23, 42),
                    Color.FromArgb(30, 41, 59),
                    0f))
                {
                    e.Graphics.FillRectangle(br, topBar.ClientRectangle);
                }
                using (SolidBrush lineBrush = new SolidBrush(Color.FromArgb(16, 185, 129)))
                {
                    e.Graphics.FillRectangle(lineBrush, 0, topBar.Height - 3, topBar.Width, 3);
                }
            };

            PictureBox logoBox = new PictureBox
            {
                Image = AppIconBuilder.CreateIconBitmap(46),
                Size = new Size(46, 46),
                Location = new Point(18, 13),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Transparent
            };
            topBar.Controls.Add(logoBox);

            Label lblAppTitle = new Label
            {
                Text = "Planilha de Contas a Pagar",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 16F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(74, 11),
                BackColor = Color.Transparent
            };
            topBar.Controls.Add(lblAppTitle);

            Label lblAppSubtitle = new Label
            {
                Text = "Visão Anual completa e controle mensal com checkmarks rápidos de pagamento",
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9.5F),
                AutoSize = true,
                Location = new Point(76, 41),
                BackColor = Color.Transparent
            };
            topBar.Controls.Add(lblAppSubtitle);

            // Right-aligned action buttons in topBar
            FlowLayoutPanel rightTopActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 8, 0, 0)
            };

            Button btnUpdate = CreateHeaderButton("Atualizações", Color.FromArgb(30, 41, 59), Color.FromArgb(241, 245, 249), 140, Color.FromArgb(71, 85, 105));
            btnUpdate.Click += async (s, e) => await AutoUpdater.CheckAndPromptUpdate(this, false);
            rightTopActions.Controls.Add(btnUpdate);

            Button btnExportCsv = CreateHeaderButton("Exportar Excel", Color.FromArgb(30, 41, 59), Color.FromArgb(241, 245, 249), 140, Color.FromArgb(71, 85, 105));
            btnExportCsv.Click += BtnExportCsv_Click;
            rightTopActions.Controls.Add(btnExportCsv);

            Button btnNewBillTop = CreateHeaderButton("+ Nova Conta", Color.FromArgb(16, 185, 129), Color.White, 150, Color.FromArgb(5, 150, 105));
            btnNewBillTop.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
            btnNewBillTop.Click += BtnNewBill_Click;
            rightTopActions.Controls.Add(btnNewBillTop);

            topBar.Controls.Add(rightTopActions);

            // -----------------------------------------------------------------
            // 1.5 PERSON BAR (Planilha de: Minha Casa | Vó | ... | Todas)
            // -----------------------------------------------------------------
            personBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 54,
                BackColor = Color.White,
                Padding = new Padding(18, 0, 18, 0)
            };
            personBar.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(Color.FromArgb(226, 232, 240), 1))
                {
                    e.Graphics.DrawLine(pen, 0, personBar.Height - 1, personBar.Width, personBar.Height - 1);
                }
            };

            Label lblPersonCaption = new Label
            {
                Text = "PLANILHA DE:",
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = false,
                Size = new Size(104, 54),
                Dock = DockStyle.Left,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Button btnManagePeople = new Button
            {
                Text = "+ Pessoa / Editar",
                Size = new Size(150, 33),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(236, 253, 245),
                ForeColor = Color.FromArgb(6, 95, 70),
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnManagePeople.FlatAppearance.BorderColor = Color.FromArgb(167, 243, 208);
            btnManagePeople.Click += BtnManagePeople_Click;

            Panel managePeopleHolder = new Panel
            {
                Dock = DockStyle.Right,
                Width = 160,
                BackColor = Color.White
            };
            btnManagePeople.Location = new Point(10, 10);
            managePeopleHolder.Controls.Add(btnManagePeople);

            personChipsFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = false,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 0)
            };

            personBar.Controls.Add(personChipsFlow);
            personBar.Controls.Add(managePeopleHolder);
            personBar.Controls.Add(lblPersonCaption);

            // -----------------------------------------------------------------
            // 2. PERIOD NAVIGATION + SUMMARY CARDS BAR
            // -----------------------------------------------------------------
            dashboardPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 112,
                BackColor = Color.FromArgb(248, 250, 252),
                Padding = new Padding(18, 12, 18, 12)
            };

            // Period Selector Box on Left
            monthBox = new Panel
            {
                Location = new Point(18, 12),
                Size = new Size(365, 88),
                BackColor = Color.White
            };
            monthBox.Paint += (s, e) =>
            {
                Control c = (Control)s;
                using (Pen pen = new Pen(Color.FromArgb(226, 232, 240), 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
                }
                using (SolidBrush acc = new SolidBrush(Color.FromArgb(16, 185, 129)))
                {
                    e.Graphics.FillRectangle(acc, 0, 0, 4, c.Height);
                }
            };

            lblMonthCaption = new Label
            {
                Text = "ANO DE REFERÊNCIA (VISÃO ANUAL)",
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(14, 10),
                AutoSize = true
            };
            monthBox.Controls.Add(lblMonthCaption);

            Button btnPrevMonth = new Button
            {
                Text = "◀",
                Location = new Point(14, 34),
                Size = new Size(38, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(51, 65, 85),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnPrevMonth.FlatAppearance.BorderSize = 0;
            btnPrevMonth.Click += (s, e) => ShiftPeriod(-1);
            monthBox.Controls.Add(btnPrevMonth);

            cmbMonthSelect = new ComboBox
            {
                Location = new Point(56, 38),
                Size = new Size(130, 34),
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbMonthSelect.Items.AddRange(FullMonths);
            cmbMonthSelect.SelectedIndex = selectedMonth - 1;
            cmbMonthSelect.SelectedIndexChanged += (s, e) =>
            {
                if (isPopulating) return;
                selectedMonth = cmbMonthSelect.SelectedIndex + 1;
                RefreshAllViews();
            };
            monthBox.Controls.Add(cmbMonthSelect);

            numYearSelect = new NumericUpDown
            {
                Location = new Point(192, 38),
                Size = new Size(76, 34),
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                Minimum = 2020,
                Maximum = 2100,
                Value = selectedYear
            };
            numYearSelect.ValueChanged += (s, e) =>
            {
                if (isPopulating) return;
                selectedYear = (int)numYearSelect.Value;
                RefreshAllViews();
            };
            monthBox.Controls.Add(numYearSelect);

            Button btnNextMonth = new Button
            {
                Text = "▶",
                Location = new Point(274, 34),
                Size = new Size(38, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(51, 65, 85),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnNextMonth.FlatAppearance.BorderSize = 0;
            btnNextMonth.Click += (s, e) => ShiftPeriod(1);
            monthBox.Controls.Add(btnNextMonth);

            Button btnTodayMonth = new Button
            {
                Text = "Hoje",
                Location = new Point(316, 34),
                Size = new Size(42, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(209, 250, 229),
                ForeColor = Color.FromArgb(6, 95, 70),
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnTodayMonth.FlatAppearance.BorderSize = 0;
            btnTodayMonth.Click += (s, e) =>
            {
                selectedMonth = DateTime.Now.Month;
                selectedYear = DateTime.Now.Year;
                SyncMonthYearControls();
                RefreshAllViews();
            };
            monthBox.Controls.Add(btnTodayMonth);

            dashboardPanel.Controls.Add(monthBox);

            // Summary Cards: Total, Já Pago, Falta Pagar
            cardTotal = CreateSummaryCard(
                "TOTAL PREVISTO (ANO)",
                new Point(395, 12),
                Color.FromArgb(37, 99, 235), // Blue accent
                Color.FromArgb(15, 23, 42),
                out lblCardTotalTitle,
                out lblCardTotalValue,
                out lblCardTotalSub);
            dashboardPanel.Controls.Add(cardTotal);

            cardPaid = CreateSummaryCard(
                "JÁ PAGO NO ANO ✔",
                new Point(665, 12),
                Color.FromArgb(16, 185, 129), // Emerald accent
                Color.FromArgb(5, 150, 105),
                out lblCardPaidTitle,
                out lblCardPaidValue,
                out lblCardPaidSub);
            dashboardPanel.Controls.Add(cardPaid);

            cardPending = CreateSummaryCard(
                "RESTANTE NO ANO",
                new Point(935, 12),
                Color.FromArgb(225, 29, 72), // Rose accent
                Color.FromArgb(190, 18, 60),
                out lblCardPendingTitle,
                out lblCardPendingValue,
                out lblCardPendingSub);
            dashboardPanel.Controls.Add(cardPending);

            dashboardPanel.Resize += DashboardPanel_Resize;

            // -----------------------------------------------------------------
            // 3. FILTER & TOOLBAR ROW
            // -----------------------------------------------------------------
            filterBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.FromArgb(248, 250, 252),
                Padding = new Padding(18, 6, 18, 6)
            };

            lblCurrentMonthTitle = new Label
            {
                Text = "Visão Anual Consolidada — Ano 2026",
                Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(18, 12),
                AutoSize = true
            };
            filterBar.Controls.Add(lblCurrentMonthTitle);

            btnFilterAll = CreateFilterChip("Todas", new Point(310, 9), true);
            btnFilterAll.Click += (s, e) => SetFilter("TODAS");
            filterBar.Controls.Add(btnFilterAll);

            btnFilterPending = CreateFilterChip("Pendentes", new Point(386, 9), false);
            btnFilterPending.Click += (s, e) => SetFilter("PENDENTES");
            filterBar.Controls.Add(btnFilterPending);

            btnFilterPaid = CreateFilterChip("Pagas (✔)", new Point(486, 9), false);
            btnFilterPaid.Click += (s, e) => SetFilter("PAGAS");
            filterBar.Controls.Add(btnFilterPaid);

            btnFilterOverdue = CreateFilterChip("Atrasadas (!)", new Point(586, 9), false);
            btnFilterOverdue.Click += (s, e) => SetFilter("ATRASADAS");
            filterBar.Controls.Add(btnFilterOverdue);

            lblSearchIcon = new Label
            {
                Text = "Buscar:",
                Location = new Point(700, 14),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            filterBar.Controls.Add(lblSearchIcon);

            txtSearch = new TextBox
            {
                Location = new Point(758, 11),
                Size = new Size(180, 28),
                Font = new Font("Segoe UI", 10F)
            };
            txtSearch.TextChanged += (s, e) => RefreshAllViews();
            filterBar.Controls.Add(txtSearch);

            btnEditSelected = new Button
            {
                Text = "Editar Conta",
                Location = new Point(950, 9),
                Size = new Size(115, 33),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(30, 41, 59),
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnEditSelected.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnEditSelected.Click += BtnEditSelected_Click;
            filterBar.Controls.Add(btnEditSelected);

            btnDeleteSelected = new Button
            {
                Text = "Excluir",
                Location = new Point(1075, 9),
                Size = new Size(90, 33),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(254, 242, 242),
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnDeleteSelected.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202);
            btnDeleteSelected.Click += BtnDeleteSelected_Click;
            filterBar.Controls.Add(btnDeleteSelected);

            filterBar.Resize += FilterBar_Resize;

            // -----------------------------------------------------------------
            // 4. STATUS FOOTER BAR
            // -----------------------------------------------------------------
            Panel footerBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = Color.FromArgb(241, 245, 249),
                Padding = new Padding(18, 8, 18, 8)
            };

            lblStatusFooter = new Label
            {
                Text = "Dica: Na Visão Anual, clique em qualquer mês (Jan a Dez) para marcar ou desmarcar o pagamento (✔). Duplo clique na conta para editar.",
                AutoSize = true,
                Location = new Point(18, 9),
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            footerBar.Controls.Add(lblStatusFooter);

            // -----------------------------------------------------------------
            // 5. MAIN TAB CONTROL (Visão Anual como Principal + Detalhes do Mês)
            // -----------------------------------------------------------------
            Panel mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18, 4, 18, 10),
                BackColor = Color.FromArgb(248, 250, 252)
            };

            tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ItemSize = new Size(270, 42),
                SizeMode = TabSizeMode.Fixed,
                DrawMode = TabDrawMode.OwnerDrawFixed
            };
            tabControl.DrawItem += TabControl_DrawItem;
            tabControl.SelectedIndexChanged += (s, e) =>
            {
                SyncTabContext();
                RefreshAllViews();
            };

            TabPage tabAnnual = new TabPage("Visão Anual (Principal)");
            tabAnnual.BackColor = Color.White;
            gridAnnual = CreateAnnualMatrixGrid();
            tabAnnual.Controls.Add(gridAnnual);

            TabPage tabMonthly = new TabPage("Detalhes do Mês (Planilha)");
            tabMonthly.BackColor = Color.White;
            gridMonthly = CreateMonthlySpreadsheetGrid();
            tabMonthly.Controls.Add(gridMonthly);

            TabPage tabSummary = new TabPage("Resumo Geral (Por Pessoa)");
            tabSummary.BackColor = Color.White;
            gridSummary = CreateSummaryGrid();
            tabSummary.Controls.Add(gridSummary);

            // Aba Anual como Principal (Tab 0), Detalhes do Mês (Tab 1) e Resumo Geral (Tab 2)
            tabControl.TabPages.Add(tabAnnual);
            tabControl.TabPages.Add(tabMonthly);
            tabControl.TabPages.Add(tabSummary);
            tabControl.SelectedIndex = TabAnnual;
            mainContainer.Controls.Add(tabControl);

            // Add in proper WinForms Dock order
            Controls.Add(mainContainer);
            Controls.Add(filterBar);
            Controls.Add(dashboardPanel);
            Controls.Add(personBar);
            Controls.Add(topBar);
            Controls.Add(footerBar);

            RebuildPersonChips();
        }

        private DataGridView CreateMonthlySpreadsheetGrid()
        {
            DataGridView dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Color.FromArgb(226, 232, 240),
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                RowTemplate = { Height = 44 }
            };

            // Enable double buffering via reflection for ultra-smooth scrolling
            typeof(DataGridView).InvokeMember(
                "DoubleBuffered",
                BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty,
                null,
                dgv,
                new object[] { true });

            dgv.ColumnHeadersHeight = 44;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(51, 65, 85),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 8, 0),
                SelectionBackColor = Color.FromArgb(248, 250, 252),
                SelectionForeColor = Color.FromArgb(51, 65, 85)
            };

            dgv.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = Color.FromArgb(30, 41, 59),
                Font = new Font("Segoe UI", 10.5F),
                SelectionBackColor = Color.FromArgb(241, 245, 249),
                SelectionForeColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(8, 0, 8, 0)
            };

            // Columns:
            // 0: Checkbox PAGA?
            var colPaid = new DataGridViewCheckBoxColumn
            {
                Name = "ColPaid",
                HeaderText = "✔ PAGA?",
                FillWeight = 48,
                MinimumWidth = 85,
                ReadOnly = false
            };
            colPaid.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colPaid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgv.Columns.Add(colPaid);

            // 1: Data de Vencimento
            var colDueDate = new DataGridViewTextBoxColumn
            {
                Name = "ColDueDate",
                HeaderText = "DATA DO PAGAMENTO",
                FillWeight = 78,
                MinimumWidth = 140,
                ReadOnly = true
            };
            colDueDate.DefaultCellStyle.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
            dgv.Columns.Add(colDueDate);

            // 2: Nome da Conta
            var colName = new DataGridViewTextBoxColumn
            {
                Name = "ColName",
                HeaderText = "CONTA / DESCRIÇÃO",
                FillWeight = 135,
                MinimumWidth = 200,
                ReadOnly = true
            };
            colName.DefaultCellStyle.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
            dgv.Columns.Add(colName);

            // 2b: Pessoa (visível só em "Todas as Pessoas")
            var colPerson = new DataGridViewTextBoxColumn
            {
                Name = "ColPerson",
                HeaderText = "PESSOA",
                FillWeight = 70,
                MinimumWidth = 100,
                ReadOnly = true,
                Visible = false
            };
            colPerson.DefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            dgv.Columns.Add(colPerson);

            // 3: Categoria
            var colCategory = new DataGridViewTextBoxColumn
            {
                Name = "ColCategory",
                HeaderText = "CATEGORIA",
                FillWeight = 80,
                MinimumWidth = 120,
                ReadOnly = true
            };
            dgv.Columns.Add(colCategory);

            // 4: Parcela / Recorrência
            var colInstallment = new DataGridViewTextBoxColumn
            {
                Name = "ColInstallment",
                HeaderText = "RECORRÊNCIA",
                FillWeight = 75,
                MinimumWidth = 120,
                ReadOnly = true
            };
            colInstallment.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colInstallment.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgv.Columns.Add(colInstallment);

            // 5: 1º Pagamento
            var colStart = new DataGridViewTextBoxColumn
            {
                Name = "ColStart",
                HeaderText = "1º PAGAMENTO",
                FillWeight = 68,
                MinimumWidth = 110,
                ReadOnly = true
            };
            colStart.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colStart.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgv.Columns.Add(colStart);

            // 6: Valor (Editável diretamente na planilha se quiser ajustar no mês)
            var colAmount = new DataGridViewTextBoxColumn
            {
                Name = "ColAmount",
                HeaderText = "VALOR (R$)",
                FillWeight = 75,
                MinimumWidth = 120,
                ReadOnly = false
            };
            colAmount.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            colAmount.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colAmount.DefaultCellStyle.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
            dgv.Columns.Add(colAmount);

            // 7: Situação (Paga / Em dia / Vence Hoje / Atrasada)
            var colStatus = new DataGridViewTextBoxColumn
            {
                Name = "ColStatus",
                HeaderText = "SITUAÇÃO NO MÊS",
                FillWeight = 95,
                MinimumWidth = 150,
                ReadOnly = true
            };
            dgv.Columns.Add(colStatus);

            // 8: Pago em / Observações
            var colNotes = new DataGridViewTextBoxColumn
            {
                Name = "ColNotes",
                HeaderText = "OBSERVAÇÕES / DATA PAGO",
                FillWeight = 110,
                MinimumWidth = 150,
                ReadOnly = false
            };
            dgv.Columns.Add(colNotes);

            // Immediate checkbox toggle on single click
            dgv.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (dgv.IsCurrentCellDirty && dgv.CurrentCell is DataGridViewCheckBoxCell)
                {
                    dgv.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };

            dgv.CellValueChanged += DgvMonthly_CellValueChanged;
            dgv.CellDoubleClick += DgvMonthly_CellDoubleClick;

            return dgv;
        }

        private DataGridView CreateAnnualMatrixGrid()
        {
            DataGridView dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.Single,
                GridColor = Color.FromArgb(226, 232, 240),
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                RowTemplate = { Height = 44 }
            };

            typeof(DataGridView).InvokeMember(
                "DoubleBuffered",
                BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty,
                null,
                dgv,
                new object[] { true });

            dgv.ColumnHeadersHeight = 44;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(51, 65, 85),
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                SelectionBackColor = Color.FromArgb(248, 250, 252),
                SelectionForeColor = Color.FromArgb(51, 65, 85)
            };

            dgv.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = Color.FromArgb(30, 41, 59),
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                SelectionBackColor = Color.FromArgb(241, 245, 249),
                SelectionForeColor = Color.FromArgb(15, 23, 42),
                Alignment = DataGridViewContentAlignment.MiddleCenter
            };

            var colBill = new DataGridViewTextBoxColumn
            {
                Name = "AnnualBillName",
                HeaderText = "CONTA / DESCRIÇÃO (CLIQUE NO MÊS PARA ✔)",
                FillWeight = 165,
                MinimumWidth = 190,
                ReadOnly = true
            };
            colBill.DefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            colBill.DefaultCellStyle.Padding = new Padding(10, 0, 4, 0);
            colBill.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgv.Columns.Add(colBill);

            var colDue = new DataGridViewTextBoxColumn
            {
                Name = "AnnualDueDay",
                HeaderText = "VENC.",
                FillWeight = 48,
                MinimumWidth = 65,
                ReadOnly = true
            };
            colDue.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgv.Columns.Add(colDue);

            for (int m = 1; m <= 12; m++)
            {
                var colM = new DataGridViewTextBoxColumn
                {
                    Name = "Month_" + m,
                    HeaderText = ShortMonths[m - 1].ToUpper(),
                    FillWeight = 50,
                    MinimumWidth = 64,
                    ReadOnly = true
                };
                colM.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                colM.DefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
                dgv.Columns.Add(colM);
            }

            var colTotal = new DataGridViewTextBoxColumn
            {
                Name = "AnnualTotal",
                HeaderText = "TOTAL NO ANO",
                FillWeight = 78,
                MinimumWidth = 110,
                ReadOnly = true
            };
            colTotal.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colTotal.DefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            colTotal.DefaultCellStyle.Padding = new Padding(0, 0, 10, 0);
            colTotal.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgv.Columns.Add(colTotal);

            dgv.CellPainting += DgvAnnual_CellPainting;
            dgv.CellClick += DgvAnnual_CellClick;
            dgv.CellMouseClick += DgvAnnual_CellMouseClick;
            dgv.CellDoubleClick += DgvAnnual_CellDoubleClick;
            dgv.ColumnHeaderMouseClick += DgvAnnual_ColumnHeaderMouseClick;
            return dgv;
        }

        private DataGridView CreateSummaryGrid()
        {
            DataGridView dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Color.FromArgb(226, 232, 240),
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                RowTemplate = { Height = 38 }
            };

            typeof(DataGridView).InvokeMember(
                "DoubleBuffered",
                BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty,
                null,
                dgv,
                new object[] { true });

            dgv.ColumnHeadersHeight = 44;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(51, 65, 85),
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleRight,
                Padding = new Padding(8, 0, 8, 0),
                SelectionBackColor = Color.FromArgb(248, 250, 252),
                SelectionForeColor = Color.FromArgb(51, 65, 85)
            };
            dgv.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = Color.FromArgb(30, 41, 59),
                Font = new Font("Segoe UI", 10F),
                SelectionBackColor = Color.FromArgb(241, 245, 249),
                SelectionForeColor = Color.FromArgb(15, 23, 42),
                Alignment = DataGridViewContentAlignment.MiddleRight,
                Padding = new Padding(8, 0, 8, 0)
            };

            Action<string, string, float, int> addCol = (name, header, weight, minW) =>
            {
                var col = new DataGridViewTextBoxColumn
                {
                    Name = name,
                    HeaderText = header,
                    FillWeight = weight,
                    MinimumWidth = minW,
                    ReadOnly = true,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                };
                dgv.Columns.Add(col);
            };

            addCol("SumName", "PESSOA / CATEGORIA", 170, 200);
            addCol("SumCount", "CONTAS", 50, 70);
            addCol("SumMonth", "NO MÊS", 85, 110);
            addCol("SumYear", "TOTAL NO ANO", 90, 120);
            addCol("SumAvg", "MÉDIA / MÊS", 80, 105);
            addCol("SumPaid", "JÁ PAGO NO ANO", 90, 120);
            addCol("SumPending", "FALTA PAGAR", 90, 120);
            addCol("SumShare", "% DO TOTAL", 90, 120);

            dgv.Columns["SumName"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgv.Columns["SumName"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgv.Columns["SumCount"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgv.Columns["SumCount"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgv.Columns["SumPaid"].DefaultCellStyle.ForeColor = Color.FromArgb(21, 128, 61);
            dgv.Columns["SumPending"].DefaultCellStyle.ForeColor = Color.FromArgb(190, 18, 60);

            dgv.CellPainting += DgvSummary_CellPainting;
            dgv.CellDoubleClick += DgvSummary_CellDoubleClick;
            return dgv;
        }

        private void DashboardPanel_Resize(object sender, EventArgs e)
        {
            if (dashboardPanel == null || monthBox == null || cardTotal == null || cardPaid == null || cardPending == null) return;

            int pad = 16;
            int availableWidth = dashboardPanel.ClientSize.Width - (pad * 2);
            int boxWidth = Math.Max(350, Math.Min(380, (int)(availableWidth * 0.28f)));
            monthBox.Location = new Point(pad, 12);
            monthBox.Size = new Size(boxWidth, 88);

            int remainingWidth = availableWidth - boxWidth - (pad * 3);
            int cardWidth = Math.Max(180, remainingWidth / 3);

            cardTotal.Location = new Point(pad + boxWidth + pad, 12);
            cardTotal.Size = new Size(cardWidth, 88);

            cardPaid.Location = new Point(cardTotal.Right + pad, 12);
            cardPaid.Size = new Size(cardWidth, 88);

            cardPending.Location = new Point(cardPaid.Right + pad, 12);
            cardPending.Size = new Size(cardWidth, 88);
        }

        private void FilterBar_Resize(object sender, EventArgs e)
        {
            if (filterBar == null || btnDeleteSelected == null || btnEditSelected == null || txtSearch == null) return;

            int pad = 18;
            int rightEdge = filterBar.ClientSize.Width - pad;

            btnDeleteSelected.Location = new Point(rightEdge - btnDeleteSelected.Width, 9);
            btnEditSelected.Location = new Point(btnDeleteSelected.Left - 8 - btnEditSelected.Width, 9);

            int searchRight = btnEditSelected.Left - 16;
            int searchWidth = Math.Max(150, Math.Min(220, searchRight - 760));
            txtSearch.Size = new Size(searchWidth, 28);
            txtSearch.Location = new Point(searchRight - searchWidth, 11);

            if (lblSearchIcon != null)
            {
                lblSearchIcon.Location = new Point(txtSearch.Left - lblSearchIcon.Width - 6, 14);
            }
        }

        private static Button CreateHeaderButton(string text, Color backColor, Color foreColor, int width, Color borderColor)
        {
            Button btn = new Button
            {
                Text = text,
                Size = new Size(width, 42),
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = foreColor,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(8, 0, 0, 0)
            };
            btn.FlatAppearance.BorderColor = borderColor;
            btn.FlatAppearance.BorderSize = 1;
            btn.MouseEnter += (s, e) =>
            {
                btn.BackColor = Color.FromArgb(
                    Math.Min(255, backColor.R + 15),
                    Math.Min(255, backColor.G + 15),
                    Math.Min(255, backColor.B + 15));
            };
            btn.MouseLeave += (s, e) =>
            {
                btn.BackColor = backColor;
            };
            return btn;
        }

        private static Button CreateFilterChip(string text, Point location, bool active)
        {
            Button btn = new Button
            {
                Text = text,
                Location = location,
                Size = new Size(text.Length > 9 ? 116 : 82, 33),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            StyleFilterChip(btn, active);
            return btn;
        }

        private static void StyleFilterChip(Button btn, bool active)
        {
            if (active)
            {
                btn.BackColor = Color.FromArgb(15, 23, 42); // Deep Slate
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderColor = Color.FromArgb(15, 23, 42);
            }
            else
            {
                btn.BackColor = Color.White;
                btn.ForeColor = Color.FromArgb(71, 85, 105);
                btn.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
            }
        }

        private static Panel CreateSummaryCard(string title, Point location, Color accentColor, Color textColor, out Label lblTitle, out Label lblVal, out Label lblSub)
        {
            Panel p = new Panel
            {
                Location = location,
                Size = new Size(256, 88),
                BackColor = Color.White,
                Tag = accentColor
            };
            p.Paint += (s, e) =>
            {
                Control c = (Control)s;
                using (Pen pen = new Pen(Color.FromArgb(226, 232, 240), 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
                }
                using (SolidBrush acc = new SolidBrush(accentColor))
                {
                    e.Graphics.FillRectangle(acc, 0, 0, 4, c.Height);
                }
            };

            lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(14, 10),
                AutoSize = true
            };
            p.Controls.Add(lblTitle);

            lblVal = new Label
            {
                Text = "R$ 0,00",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = textColor,
                Location = new Point(12, 29),
                AutoSize = true
            };
            p.Controls.Add(lblVal);

            lblSub = new Label
            {
                Text = "0 contas",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(14, 62),
                AutoSize = true
            };
            p.Controls.Add(lblSub);

            return p;
        }
    }
}
