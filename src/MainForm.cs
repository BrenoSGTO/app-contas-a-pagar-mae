using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ContasAPagar
{
    // =========================================================================
    // MAIN SPREADSHEET FORM
    // =========================================================================
    public partial class MainForm : Form
    {
        private AppDatabase db;
        private int selectedMonth;
        private int selectedYear;
        private string currentFilter = "TODAS"; // TODAS, PENDENTES, PAGAS, ATRASADAS
        private string selectedPersonId = Person.MainPersonId; // null = Todas as pessoas

        private const int TabAnnual = 0;
        private const int TabMonthly = 1;
        private const int TabSummary = 2;

        // Controls
        private Label lblCurrentMonthTitle;
        private Label lblMonthCaption;
        private ComboBox cmbMonthSelect;
        private NumericUpDown numYearSelect;

        private Panel dashboardPanel;
        private Panel monthBox;
        private Panel cardTotal;
        private Panel cardPaid;
        private Panel cardPending;

        private Label lblCardTotalTitle;
        private Label lblCardTotalValue;
        private Label lblCardTotalSub;

        private Label lblCardPaidTitle;
        private Label lblCardPaidValue;
        private Label lblCardPaidSub;

        private Label lblCardPendingTitle;
        private Label lblCardPendingValue;
        private Label lblCardPendingSub;

        private TabControl tabControl;
        private DataGridView gridMonthly;
        private DataGridView gridAnnual;
        private DataGridView gridSummary;

        private Panel personBar;
        private FlowLayoutPanel personChipsFlow;

        private Panel filterBar;
        private Label lblSearchIcon;
        private TextBox txtSearch;
        private Button btnFilterAll;
        private Button btnFilterPending;
        private Button btnFilterPaid;
        private Button btnFilterOverdue;
        private Button btnEditSelected;
        private Button btnDeleteSelected;
        private Label lblStatusFooter;

        private bool isPopulating = false;

        private static readonly string[] FullMonths = new[]
        {
            "Janeiro", "Fevereiro", "Março", "Abril", "Maio", "Junho",
            "Julho", "Agosto", "Setembro", "Outubro", "Novembro", "Dezembro"
        };

        private static readonly string[] ShortMonths = new[]
        {
            "Jan", "Fev", "Mar", "Abr", "Mai", "Jun",
            "Jul", "Ago", "Set", "Out", "Nov", "Dez"
        };

        public MainForm()
        {
            db = StorageService.Load();
            selectedMonth = DateTime.Now.Month;
            selectedYear = DateTime.Now.Year;

            InitializeComponent();
            EnsureSampleWelcomeIfNeeded();
            SyncTabContext();
            RefreshAllViews();
        }

        private void EnsureSampleWelcomeIfNeeded()
        {
            // Keep clean if user has data; if brand new and empty, no forced clutter unless requested
        }

        // ---------------------------------------------------------------------
        // PESSOAS (para quem as contas são pagas)
        // ---------------------------------------------------------------------
        private const string AllPeopleTag = "__TODAS__";

        private void RebuildPersonChips()
        {
            if (selectedPersonId != null && !db.People.Any(p => p.Id == selectedPersonId))
                selectedPersonId = Person.MainPersonId;

            personChipsFlow.SuspendLayout();
            foreach (Control c in personChipsFlow.Controls.Cast<Control>().ToList())
            {
                personChipsFlow.Controls.Remove(c);
                c.Dispose();
            }

            foreach (var person in db.OrderedPeople())
            {
                Button chip = CreatePersonChip(person.Name, person.Id, selectedPersonId == person.Id);
                personChipsFlow.Controls.Add(chip);
            }

            if (db.People.Count > 1)
            {
                Button chipAll = CreatePersonChip("Todas as Pessoas", AllPeopleTag, selectedPersonId == null);
                chipAll.Margin = new Padding(14, 0, 0, 0);
                personChipsFlow.Controls.Add(chipAll);
            }
            personChipsFlow.ResumeLayout();
        }

        private Button CreatePersonChip(string text, string tag, bool active)
        {
            Button btn = new Button
            {
                Text = text,
                Tag = tag,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(90, 33),
                MaximumSize = new Size(220, 33),
                Padding = new Padding(10, 0, 10, 0),
                Margin = new Padding(0, 0, 6, 0),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                AutoEllipsis = true
            };
            StyleFilterChip(btn, active);
            btn.Click += (s, e) => SelectPerson(tag == AllPeopleTag ? null : tag);
            return btn;
        }

        private void SelectPerson(string personId)
        {
            selectedPersonId = personId;
            foreach (Control c in personChipsFlow.Controls)
            {
                Button b = c as Button;
                if (b == null) continue;
                string tag = b.Tag as string;
                bool active = (personId == null) ? tag == AllPeopleTag : tag == personId;
                StyleFilterChip(b, active);
            }
            RefreshAllViews();
        }

        private void BtnManagePeople_Click(object sender, EventArgs e)
        {
            using (var dlg = new PeopleManagerDialog(db))
            {
                dlg.ShowDialog(this);
                if (dlg.Changed)
                {
                    db.EnsureIntegrity();
                    RebuildPersonChips();
                    RefreshAllViews();
                }
            }
        }

        /// <summary>Contas ativas da pessoa selecionada (ou de todas, se "Todas as Pessoas").</summary>
        private IEnumerable<BillDefinition> BillsInScope()
        {
            return db.Bills.Where(b => b.Active && (selectedPersonId == null || b.PersonId == selectedPersonId));
        }

        private string ScopeName()
        {
            return selectedPersonId == null ? "Todas as Pessoas" : db.GetPersonName(selectedPersonId);
        }

        private static decimal GetMonthAmount(BillDefinition bill, MonthlyPaymentRecord rec)
        {
            return (rec != null && rec.CustomAmount > 0) ? rec.CustomAmount : bill.Amount;
        }

        /// <summary>Conta variável cujo valor real do mês ainda não foi informado (está usando a estimativa).</summary>
        private static bool IsAmountPending(BillDefinition bill, MonthlyPaymentRecord rec)
        {
            return bill.IsVariableAmount && (rec == null || rec.CustomAmount <= 0);
        }

        /// <summary>
        /// Pergunta o valor real de uma conta variável para um mês. Retorna false se cancelado.
        /// </summary>
        private bool AskVariableAmount(BillDefinition bill, int year, int month)
        {
            var rec = GetOrCreatePaymentRecord(bill.Id, year, month, false);
            decimal initial = GetMonthAmount(bill, rec);
            decimal? val = PromptDialog.AskAmount(
                this,
                "Valor da Conta",
                string.Format("Qual foi o valor de \"{0}\" em {1}/{2}?", bill.Name, FullMonths[month - 1], year),
                initial);
            if (val == null) return false;

            rec = GetOrCreatePaymentRecord(bill.Id, year, month, true);
            rec.CustomAmount = val.Value;
            if (val.Value > 0) bill.Amount = val.Value; // vira a estimativa para os próximos meses
            return true;
        }

        // ---------------------------------------------------------------------
        // HELPERS
        // ---------------------------------------------------------------------
        private MonthlyPaymentRecord GetOrCreatePaymentRecord(string billId, int year, int month, bool createIfMissing)
        {
            var rec = db.Payments.FirstOrDefault(p => p.BillId == billId && p.Year == year && p.Month == month);
            if (rec == null && createIfMissing)
            {
                rec = new MonthlyPaymentRecord
                {
                    BillId = billId,
                    Year = year,
                    Month = month,
                    IsPaid = false,
                    PaidDateStr = "",
                    CustomAmount = 0m,
                    CustomNotes = ""
                };
                db.Payments.Add(rec);
            }
            return rec;
        }

        private string GetSelectedBillId()
        {
            if (tabControl.SelectedIndex == 0 && gridAnnual.CurrentRow != null)
            {
                string tag = gridAnnual.CurrentRow.Tag as string;
                if (!string.IsNullOrEmpty(tag) && !tag.StartsWith("SUMMARY_"))
                {
                    return tag;
                }
            }
            if (tabControl.SelectedIndex == 1 && gridMonthly.SelectedRows.Count > 0)
            {
                return gridMonthly.SelectedRows[0].Tag as string;
            }
            return null;
        }

        private void ShiftPeriod(int delta)
        {
            if (tabControl != null && (tabControl.SelectedIndex == TabAnnual || tabControl.SelectedIndex == TabSummary))
            {
                selectedYear += delta;
                selectedYear = Math.Min(2100, Math.Max(2020, selectedYear));
            }
            else
            {
                DateTime dt = new DateTime(selectedYear, selectedMonth, 1).AddMonths(delta);
                selectedMonth = dt.Month;
                selectedYear = dt.Year;
            }
            SyncMonthYearControls();
            RefreshAllViews();
        }

        private void SyncMonthYearControls()
        {
            isPopulating = true;
            try
            {
                cmbMonthSelect.SelectedIndex = selectedMonth - 1;
                numYearSelect.Value = Math.Min(numYearSelect.Maximum, Math.Max(numYearSelect.Minimum, selectedYear));
            }
            finally
            {
                isPopulating = false;
            }
        }

        private void SetFilter(string filter)
        {
            currentFilter = filter;
            StyleFilterChip(btnFilterAll, filter == "TODAS");
            StyleFilterChip(btnFilterPending, filter == "PENDENTES");
            StyleFilterChip(btnFilterPaid, filter == "PAGAS");
            StyleFilterChip(btnFilterOverdue, filter == "ATRASADAS");
            RefreshAllViews();
        }
    }
}
