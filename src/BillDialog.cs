using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ContasAPagar
{
    // =========================================================================
    // DIALOG: NOVA / EDITAR CONTA RECORRENTE
    // =========================================================================
    public class BillDialog : Form
    {
        public BillDefinition ResultBill { get; private set; }

        private TextBox txtName;
        private ComboBox cmbPerson;
        private ComboBox cmbCategory;
        private RadioButton rbSameAmount;
        private RadioButton rbVariableAmount;
        private Label lblAmount;
        private Label lblAmountHint;
        private NumericUpDown numAmount;
        private NumericUpDown numDueDay;
        private ComboBox cmbStartMonth;
        private NumericUpDown numStartYear;
        private RadioButton rbFixedCount;
        private RadioButton rbContinuous;
        private NumericUpDown numRecurrenceCount;
        private TextBox txtNotes;
        private Label lblPreviewSchedule;
        private List<Person> people;

        private static readonly string[] MonthNames = new[]
        {
            "01 - Janeiro", "02 - Fevereiro", "03 - Março", "04 - Abril",
            "05 - Maio", "06 - Junho", "07 - Julho", "08 - Agosto",
            "09 - Setembro", "10 - Outubro", "11 - Novembro", "12 - Dezembro"
        };

        public BillDialog(BillDefinition existing, int defaultMonth, int defaultYear, List<Person> availablePeople, string defaultPersonId)
        {
            bool isEdit = existing != null;
            people = (availablePeople != null && availablePeople.Count > 0)
                ? availablePeople
                : new List<Person> { new Person { Id = Person.MainPersonId, Name = Person.MainPersonDefaultName } };

            ResultBill = existing != null ? CloneBill(existing) : new BillDefinition
            {
                StartMonth = defaultMonth,
                StartYear = defaultYear,
                RecurrenceCount = 12,
                DueDay = 10,
                PersonId = string.IsNullOrEmpty(defaultPersonId) ? Person.MainPersonId : defaultPersonId
            };

            Text = isEdit ? "Editar Conta Recorrente" : "Nova Conta Recorrente / Parcelada";
            Size = new Size(560, 712);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);
            Icon = AppIconBuilder.CreateAppIcon();

            // Header Banner
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = Color.FromArgb(15, 23, 42)
            };
            header.Paint += (s, e) =>
            {
                using (LinearGradientBrush br = new LinearGradientBrush(
                    header.ClientRectangle,
                    Color.FromArgb(15, 23, 42),
                    Color.FromArgb(30, 41, 59),
                    0f))
                {
                    e.Graphics.FillRectangle(br, header.ClientRectangle);
                }
                using (SolidBrush lineBrush = new SolidBrush(Color.FromArgb(16, 185, 129)))
                {
                    e.Graphics.FillRectangle(lineBrush, 0, header.Height - 3, header.Width, 3);
                }
            };
            Label lblHeader = new Label
            {
                Text = isEdit ? "Editar Conta" : "Cadastrar Nova Conta Recorrente",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(22, 19),
                BackColor = Color.Transparent
            };
            header.Controls.Add(lblHeader);
            Controls.Add(header);

            int y = 84;
            int leftCol = 24;
            int rightCol = 290;

            // Nome da Conta
            Controls.Add(MakeLabel("Nome / Descrição da Conta *", leftCol, y));
            y += 24;
            txtName = new TextBox
            {
                Location = new Point(leftCol, y),
                Size = new Size(495, 30),
                Font = new Font("Segoe UI", 11F),
                Text = ResultBill.Name ?? ""
            };
            Controls.Add(txtName);
            y += 42;

            // Pessoa e Categoria
            Controls.Add(MakeLabel("Conta de quem? (Pessoa) *", leftCol, y));
            Controls.Add(MakeLabel("Categoria", rightCol, y));
            y += 24;

            cmbPerson = new ComboBox
            {
                Location = new Point(leftCol, y),
                Size = new Size(240, 30),
                Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
                DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = "Name"
            };
            foreach (var p in people) cmbPerson.Items.Add(p);
            int personIdx = people.FindIndex(p => p.Id == ResultBill.PersonId);
            cmbPerson.SelectedIndex = personIdx >= 0 ? personIdx : 0;
            Controls.Add(cmbPerson);

            cmbCategory = new ComboBox
            {
                Location = new Point(rightCol, y),
                Size = new Size(228, 30),
                Font = new Font("Segoe UI", 10.5F),
                DropDownStyle = ComboBoxStyle.DropDown
            };
            cmbCategory.Items.AddRange(new object[] {
                "Casa / Moradia", "Luz / Água / Gás", "Internet / Telefone",
                "Cartão de Crédito", "Saúde / Farmácia", "Mercado",
                "Impostos / Taxas", "Empréstimo / Parcelamento", "Outros"
            });
            cmbCategory.Text = string.IsNullOrWhiteSpace(ResultBill.Category) ? "Casa / Moradia" : ResultBill.Category;
            Controls.Add(cmbCategory);
            y += 44;

            // Valor: igual todo mês ou variável
            GroupBox grpAmount = new GroupBox
            {
                Text = "Valor da Conta",
                Location = new Point(leftCol, y),
                Size = new Size(495, 100),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59)
            };

            rbSameAmount = new RadioButton
            {
                Text = "Mesmo valor todo mês",
                Location = new Point(16, 28),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F),
                Checked = !ResultBill.IsVariableAmount
            };
            rbSameAmount.CheckedChanged += (s, e) => UpdateAmountMode();
            grpAmount.Controls.Add(rbSameAmount);

            rbVariableAmount = new RadioButton
            {
                Text = "Valor muda todo mês (luz, água...)",
                Location = new Point(16, 58),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F),
                Checked = ResultBill.IsVariableAmount
            };
            rbVariableAmount.CheckedChanged += (s, e) => UpdateAmountMode();
            grpAmount.Controls.Add(rbVariableAmount);

            lblAmount = new Label
            {
                Text = "Valor Mensal (R$) *",
                Location = new Point(266, 22),
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            grpAmount.Controls.Add(lblAmount);

            numAmount = new NumericUpDown
            {
                Location = new Point(266, 44),
                Size = new Size(212, 30),
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                DecimalPlaces = 2,
                Maximum = 9999999,
                Minimum = 0,
                Value = Math.Min(9999999m, Math.Max(0m, ResultBill.Amount)),
                ThousandsSeparator = true
            };
            grpAmount.Controls.Add(numAmount);

            lblAmountHint = new Label
            {
                Location = new Point(266, 76),
                Size = new Size(222, 20),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(100, 116, 139)
            };
            grpAmount.Controls.Add(lblAmountHint);

            Controls.Add(grpAmount);
            y += 112;

            // Dia do Vencimento & Mês/Ano do Primeiro Pagamento
            Controls.Add(MakeLabel("Dia do Vencimento (1 a 31) *", leftCol, y));
            Controls.Add(MakeLabel("Mês e Ano do 1º Pagamento *", rightCol, y));
            y += 24;

            numDueDay = new NumericUpDown
            {
                Location = new Point(leftCol, y),
                Size = new Size(120, 30),
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                Minimum = 1,
                Maximum = 31,
                Value = Math.Min(31, Math.Max(1, ResultBill.DueDay))
            };
            numDueDay.ValueChanged += (s, e) => UpdatePreview();
            Controls.Add(numDueDay);

            Label lblDiaHint = new Label
            {
                Text = "todo mês",
                Location = new Point(leftCol + 128, y + 5),
                AutoSize = true,
                ForeColor = Color.FromArgb(100, 116, 139)
            };
            Controls.Add(lblDiaHint);

            cmbStartMonth = new ComboBox
            {
                Location = new Point(rightCol, y),
                Size = new Size(140, 30),
                Font = new Font("Segoe UI", 10.5F),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbStartMonth.Items.AddRange(MonthNames);
            cmbStartMonth.SelectedIndex = Math.Min(11, Math.Max(0, ResultBill.StartMonth - 1));
            cmbStartMonth.SelectedIndexChanged += (s, e) => UpdatePreview();
            Controls.Add(cmbStartMonth);

            numStartYear = new NumericUpDown
            {
                Location = new Point(rightCol + 148, y),
                Size = new Size(80, 30),
                Font = new Font("Segoe UI", 10.5F),
                Minimum = 2020,
                Maximum = 2100,
                Value = Math.Min(2100, Math.Max(2020, ResultBill.StartYear))
            };
            numStartYear.ValueChanged += (s, e) => UpdatePreview();
            Controls.Add(numStartYear);
            y += 46;

            // Quantidade de Recorrências Group
            GroupBox grpRecurrence = new GroupBox
            {
                Text = "Quantidade de Recorrências (Meses / Parcelas)",
                Location = new Point(leftCol, y),
                Size = new Size(495, 118),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59)
            };

            rbFixedCount = new RadioButton
            {
                Text = "Definir quantidade de meses (recorrências):",
                Location = new Point(16, 28),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F),
                Checked = ResultBill.RecurrenceCount > 0
            };
            rbFixedCount.CheckedChanged += (s, e) =>
            {
                numRecurrenceCount.Enabled = rbFixedCount.Checked;
                UpdatePreview();
            };
            grpRecurrence.Controls.Add(rbFixedCount);

            numRecurrenceCount = new NumericUpDown
            {
                Location = new Point(310, 25),
                Size = new Size(85, 28),
                Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
                Minimum = 1,
                Maximum = 240,
                Value = ResultBill.RecurrenceCount > 0 ? Math.Min(240, ResultBill.RecurrenceCount) : 12,
                Enabled = ResultBill.RecurrenceCount > 0
            };
            numRecurrenceCount.ValueChanged += (s, e) => UpdatePreview();
            grpRecurrence.Controls.Add(numRecurrenceCount);

            Label lblMeses = new Label
            {
                Text = "meses",
                Location = new Point(402, 29),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(100, 116, 139)
            };
            grpRecurrence.Controls.Add(lblMeses);

            rbContinuous = new RadioButton
            {
                Text = "Conta fixa contínua (repete todos os meses sem data final)",
                Location = new Point(16, 62),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F),
                Checked = ResultBill.RecurrenceCount == 0
            };
            rbContinuous.CheckedChanged += (s, e) => UpdatePreview();
            grpRecurrence.Controls.Add(rbContinuous);

            lblPreviewSchedule = new Label
            {
                Location = new Point(16, 90),
                Size = new Size(465, 22),
                Font = new Font("Segoe UI", 9F, FontStyle.Italic),
                ForeColor = Color.FromArgb(5, 150, 105)
            };
            grpRecurrence.Controls.Add(lblPreviewSchedule);

            Controls.Add(grpRecurrence);
            y += 130;

            // Observações
            Controls.Add(MakeLabel("Observações (opcional - ex: código PIX, débito automático, etc.)", leftCol, y));
            y += 24;
            txtNotes = new TextBox
            {
                Location = new Point(leftCol, y),
                Size = new Size(495, 28),
                Font = new Font("Segoe UI", 10F),
                Text = ResultBill.Notes ?? ""
            };
            Controls.Add(txtNotes);
            y += 45;

            // Buttons
            Button btnSave = new Button
            {
                Text = "✔  Salvar Conta",
                Location = new Point(205, y),
                Size = new Size(185, 42),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;
            Controls.Add(btnSave);

            Button btnCancel = new Button
            {
                Text = "Cancelar",
                Location = new Point(400, y),
                Size = new Size(118, 42),
                BackColor = Color.FromArgb(226, 232, 240),
                ForeColor = Color.FromArgb(51, 65, 85),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F),
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);

            CancelButton = btnCancel;

            UpdateAmountMode();
            UpdatePreview();
        }

        private void UpdateAmountMode()
        {
            if (rbVariableAmount.Checked)
            {
                lblAmount.Text = "Valor Estimado (R$)";
                lblAmountHint.Text = "Opcional. Você informa a cada mês.";
            }
            else
            {
                lblAmount.Text = "Valor Mensal (R$) *";
                lblAmountHint.Text = "Repete este valor em todos os meses.";
            }
        }

        private void UpdatePreview()
        {
            int startM = cmbStartMonth.SelectedIndex + 1;
            int startY = (int)numStartYear.Value;
            int day = (int)numDueDay.Value;
            int firstMax = DateTime.DaysInMonth(startY, startM);
            DateTime firstDate = new DateTime(startY, startM, Math.Min(day, firstMax));

            if (rbContinuous.Checked)
            {
                lblPreviewSchedule.Text = string.Format(
                    "• 1º pagamento em {0:dd/MM/yyyy} • Repetirá todo dia {1:00} de cada mês.",
                    firstDate, day);
            }
            else
            {
                int count = (int)numRecurrenceCount.Value;
                DateTime lastMonth = new DateTime(startY, startM, 1).AddMonths(count - 1);
                int lastMax = DateTime.DaysInMonth(lastMonth.Year, lastMonth.Month);
                DateTime lastDate = new DateTime(lastMonth.Year, lastMonth.Month, Math.Min(day, lastMax));
                lblPreviewSchedule.Text = string.Format(
                    "• 1º pagamento: {0:dd/MM/yyyy}  até  Último ({1}º): {2:dd/MM/yyyy}",
                    firstDate, count, lastDate);
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show(this, "Por favor, digite o nome da conta (ex: Conta de Luz, Internet, Parcela Geladeira).", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtName.Focus();
                return;
            }

            if (rbSameAmount.Checked && numAmount.Value <= 0)
            {
                var res = MessageBox.Show(this,
                    "O valor da conta está R$ 0,00.\n\nSe o valor muda todo mês (ex: luz, água), escolha a opção \"Valor muda todo mês\".\n\nDeseja salvar mesmo assim?",
                    "Atenção", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (res != DialogResult.Yes)
                {
                    numAmount.Focus();
                    return;
                }
            }

            Person selectedPerson = cmbPerson.SelectedItem as Person;

            ResultBill.Name = txtName.Text.Trim();
            ResultBill.PersonId = selectedPerson != null ? selectedPerson.Id : Person.MainPersonId;
            ResultBill.Category = string.IsNullOrWhiteSpace(cmbCategory.Text) ? "Geral" : cmbCategory.Text.Trim();
            ResultBill.IsVariableAmount = rbVariableAmount.Checked;
            ResultBill.Amount = numAmount.Value;
            ResultBill.DueDay = (int)numDueDay.Value;
            ResultBill.StartMonth = cmbStartMonth.SelectedIndex + 1;
            ResultBill.StartYear = (int)numStartYear.Value;
            ResultBill.RecurrenceCount = rbContinuous.Checked ? 0 : (int)numRecurrenceCount.Value;
            ResultBill.Notes = txtNotes.Text.Trim();
            ResultBill.Active = true;

            DialogResult = DialogResult.OK;
            Close();
        }

        private static Label MakeLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
        }

        private static BillDefinition CloneBill(BillDefinition b)
        {
            return new BillDefinition
            {
                Id = b.Id,
                Name = b.Name,
                Category = b.Category,
                Amount = b.Amount,
                DueDay = b.DueDay,
                StartMonth = b.StartMonth,
                StartYear = b.StartYear,
                RecurrenceCount = b.RecurrenceCount,
                Notes = b.Notes,
                Active = b.Active,
                IsVariableAmount = b.IsVariableAmount,
                PersonId = b.PersonId
            };
        }
    }
}
