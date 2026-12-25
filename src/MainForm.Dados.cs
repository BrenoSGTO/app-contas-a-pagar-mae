using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ContasAPagar
{
    public partial class MainForm
    {
        // ---------------------------------------------------------------------
        // POPULATE & REFRESH LOGIC
        // ---------------------------------------------------------------------
        public void RefreshAllViews()
        {
            isPopulating = true;
            try
            {
                SyncTabContext();
                PopulateMonthlyGrid();
                PopulateAnnualGrid();
                PopulateSummaryGrid();
            }
            finally
            {
                isPopulating = false;
            }
        }

        private void SyncTabContext()
        {
            bool isSummary = tabControl.SelectedIndex == TabSummary;
            foreach (Control c in new Control[] { btnFilterAll, btnFilterPending, btnFilterPaid, btnFilterOverdue, lblSearchIcon, txtSearch, btnEditSelected, btnDeleteSelected })
            {
                if (c != null) c.Visible = !isSummary;
            }

            if (tabControl.SelectedIndex == TabAnnual)
            {
                lblMonthCaption.Text = "ANO DE REFERÊNCIA (VISÃO ANUAL)";
                lblCurrentMonthTitle.Text = string.Format("Visão Anual — Ano {0}", selectedYear);
                lblStatusFooter.Text = "• Dica: Clique em um mês (Jan a Dez) para marcar/desmarcar o pagamento (✔). Botão direito no mês informa o valor (contas de valor variável). Duplo clique na conta para editar.";
            }
            else if (tabControl.SelectedIndex == TabMonthly)
            {
                lblMonthCaption.Text = "MÊS DE REFERÊNCIA DA PLANILHA";
                lblCurrentMonthTitle.Text = string.Format("Planilha de {0} de {1}", FullMonths[selectedMonth - 1], selectedYear);
                lblStatusFooter.Text = "• Dica: Marque a caixinha '✔ PAGA?' para marcar como paga. Duplo clique no VALOR para digitar o valor do mês (ex: conta de luz, água).";
            }
            else
            {
                lblMonthCaption.Text = "ANO DE REFERÊNCIA (RESUMO GERAL)";
                lblCurrentMonthTitle.Text = string.Format("Resumo Geral por Pessoa e Categoria — {0}", selectedYear);
                lblStatusFooter.Text = string.Format("• Dica: Veja quanto você gasta com cada pessoa e em cada tipo de conta. A coluna \"No Mês\" mostra {0}/{1}. Duplo clique numa pessoa para abrir a planilha dela.", FullMonths[selectedMonth - 1], selectedYear);
            }
        }

        private void PopulateMonthlyGrid()
        {
            string selectedBillId = GetSelectedBillId();
            gridMonthly.Rows.Clear();

            decimal totalMonth = 0m;
            decimal totalPaid = 0m;
            decimal totalPending = 0m;
            int countTotal = 0;
            int countPaid = 0;
            int countPending = 0;

            string search = (txtSearch.Text ?? "").Trim().ToLowerInvariant();
            bool showPerson = selectedPersonId == null;
            gridMonthly.Columns["ColPerson"].Visible = showPerson;
            CultureInfo ptBrCulture = new CultureInfo("pt-BR");

            var orderedBills = BillsInScope()
                .OrderBy(b => b.DueDay)
                .ThenBy(b => b.Name)
                .ToList();

            foreach (var bill in orderedBills)
            {
                int installmentNum;
                if (!bill.AppliesToMonth(selectedYear, selectedMonth, out installmentNum))
                    continue;

                var payment = GetOrCreatePaymentRecord(bill.Id, selectedYear, selectedMonth, false);
                bool isPaid = payment != null && payment.IsPaid;
                decimal amount = GetMonthAmount(bill, payment);
                bool amountPending = IsAmountPending(bill, payment);

                // Totals always reflect all active bills in the month
                totalMonth += amount;
                countTotal++;
                if (isPaid)
                {
                    totalPaid += amount;
                    countPaid++;
                }
                else
                {
                    totalPending += amount;
                    countPending++;
                }

                DateTime dueDate = bill.GetDueDateForMonth(selectedYear, selectedMonth);
                DateTime today = DateTime.Today;
                bool isOverdue = !isPaid && dueDate < today;

                // Filter check
                if (currentFilter == "PENDENTES" && isPaid) continue;
                if (currentFilter == "PAGAS" && !isPaid) continue;
                if (currentFilter == "ATRASADAS" && !isOverdue) continue;

                if (!string.IsNullOrEmpty(search))
                {
                    bool match = (bill.Name ?? "").ToLowerInvariant().Contains(search) ||
                                 (bill.Category ?? "").ToLowerInvariant().Contains(search) ||
                                 (bill.Notes ?? "").ToLowerInvariant().Contains(search) ||
                                 db.GetPersonName(bill.PersonId).ToLowerInvariant().Contains(search);
                    if (!match) continue;
                }

                string dueDateFormatted = dueDate.ToString("dd/MM/yyyy");

                string recurrenceText = bill.RecurrenceCount > 0
                    ? string.Format("Parcela {0} de {1}", installmentNum, bill.RecurrenceCount)
                    : (bill.IsVariableAmount ? "Variável" : "Fixa Mensal");
                if (bill.IsVariableAmount && bill.RecurrenceCount > 0) recurrenceText += " (var.)";

                string amountText;
                if (amountPending)
                    amountText = amount > 0 ? "~ " + amount.ToString("N2", ptBrCulture) : "informar";
                else
                    amountText = amount.ToString("N2", ptBrCulture);

                string startText = string.Format("{0}/{1}", ShortMonths[Math.Min(11, Math.Max(0, bill.StartMonth - 1))], bill.StartYear);

                string statusText;
                Color statusBack;
                Color statusFore;
                Color rowBack;

                if (isPaid)
                {
                    statusText = "✔ PAGA";
                    statusBack = Color.FromArgb(220, 252, 231);
                    statusFore = Color.FromArgb(21, 128, 61);
                    rowBack = Color.FromArgb(247, 254, 250);
                }
                else if (dueDate < today)
                {
                    int daysLate = (today - dueDate).Days;
                    statusText = string.Format("! ATRASADA ({0}d)", daysLate);
                    statusBack = Color.FromArgb(254, 226, 226);
                    statusFore = Color.FromArgb(185, 28, 28);
                    rowBack = Color.FromArgb(255, 250, 250);
                }
                else if (dueDate == today)
                {
                    statusText = "VENCE HOJE!";
                    statusBack = Color.FromArgb(254, 243, 199);
                    statusFore = Color.FromArgb(180, 83, 9);
                    rowBack = Color.FromArgb(255, 253, 245);
                }
                else
                {
                    int daysLeft = (dueDate - today).Days;
                    statusText = daysLeft <= 5
                        ? string.Format("Vence em {0} dia(s)", daysLeft)
                        : "Em aberto";
                    statusBack = Color.FromArgb(241, 245, 249);
                    statusFore = Color.FromArgb(71, 85, 105);
                    rowBack = Color.White;
                }

                string noteCellText = "";
                if (isPaid && payment != null && !string.IsNullOrEmpty(payment.PaidDateStr))
                {
                    noteCellText = "Pago em " + payment.PaidDateStr;
                    if (!string.IsNullOrWhiteSpace(bill.Notes))
                        noteCellText += " • " + bill.Notes;
                }
                else
                {
                    noteCellText = (payment != null && !string.IsNullOrWhiteSpace(payment.CustomNotes))
                        ? payment.CustomNotes
                        : (bill.Notes ?? "");
                }

                int rowIndex = gridMonthly.Rows.Add(
                    isPaid,
                    dueDateFormatted,
                    bill.Name,
                    db.GetPersonName(bill.PersonId),
                    bill.Category,
                    recurrenceText,
                    startText,
                    amountText,
                    statusText,
                    noteCellText
                );

                DataGridViewRow row = gridMonthly.Rows[rowIndex];
                row.Tag = bill.Id;
                row.DefaultCellStyle.BackColor = rowBack;

                if (amountPending)
                {
                    row.Cells["ColAmount"].Style.ForeColor = Color.FromArgb(180, 83, 9);
                    row.Cells["ColAmount"].Style.Font = new Font("Segoe UI", 10F, FontStyle.Italic);
                    row.Cells["ColAmount"].ToolTipText = "Valor variável: clique duas vezes para digitar o valor deste mês.";
                }

                if (isPaid)
                {
                    row.Cells["ColName"].Style.ForeColor = Color.FromArgb(21, 128, 61);
                }

                row.Cells["ColStatus"].Style.BackColor = statusBack;
                row.Cells["ColStatus"].Style.ForeColor = statusFore;
                row.Cells["ColStatus"].Style.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
                row.Cells["ColStatus"].Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

                if (selectedBillId != null && bill.Id == selectedBillId)
                {
                    row.Selected = true;
                }
            }

            // Update Summary Cards if Detalhes do Mês is the active tab
            if (tabControl.SelectedIndex == 1)
            {
                CultureInfo ptBr = new CultureInfo("pt-BR");
                lblCardTotalTitle.Text = string.Format("TOTAL NO MÊS ({0})", ShortMonths[selectedMonth - 1].ToUpper());
                lblCardTotalValue.Text = totalMonth.ToString("C2", ptBr);
                lblCardTotalSub.Text = string.Format("{0} conta(s) neste mês", countTotal);

                lblCardPaidTitle.Text = string.Format("JÁ PAGO NO MÊS ({0}) ✔", ShortMonths[selectedMonth - 1].ToUpper());
                lblCardPaidValue.Text = totalPaid.ToString("C2", ptBr);
                lblCardPaidSub.Text = string.Format("{0} de {1} conta(s) pagas", countPaid, countTotal);

                lblCardPendingTitle.Text = string.Format("FALTA PAGAR ({0})", ShortMonths[selectedMonth - 1].ToUpper());
                lblCardPendingValue.Text = totalPending.ToString("C2", ptBr);
                lblCardPendingSub.Text = countPending == 0 && countTotal > 0
                    ? "✔ Tudo pago neste mês!"
                    : string.Format("{0} conta(s) pendente(s)", countPending);
            }
        }

        private void PopulateAnnualGrid()
        {
            gridAnnual.Rows.Clear();
            CultureInfo ptBr = new CultureInfo("pt-BR");

            var orderedBills = BillsInScope()
                .OrderBy(b => b.DueDay)
                .ThenBy(b => b.Name)
                .ToList();

            string search = (txtSearch.Text ?? "").Trim().ToLowerInvariant();
            bool showPerson = selectedPersonId == null;
            gridAnnual.Columns["AnnualBillName"].FillWeight = showPerson ? 240 : 165;

            decimal[] monthTotals = new decimal[12];
            decimal[] monthPaidTotals = new decimal[12];
            decimal grandYearTotal = 0m;
            decimal grandYearPaid = 0m;
            int totalActiveBillsInYear = 0;
            int totalYearInstallments = 0;
            int totalYearPaidInstallments = 0;

            foreach (var bill in orderedBills)
            {
                // Check if applies to any month in selectedYear
                bool appliesInYear = false;
                decimal billYearTotal = 0m;
                int billPaidCount = 0;
                int billTotalCount = 0;
                bool billHasOverdue = false;
                bool billHasPending = false;

                for (int m = 1; m <= 12; m++)
                {
                    int inst;
                    if (bill.AppliesToMonth(selectedYear, m, out inst))
                    {
                        appliesInYear = true;
                        billTotalCount++;
                        var rec = GetOrCreatePaymentRecord(bill.Id, selectedYear, m, false);
                        bool isPaid = rec != null && rec.IsPaid;
                        decimal amount = GetMonthAmount(bill, rec);
                        billYearTotal += amount;
                        monthTotals[m - 1] += amount;

                        DateTime dueDate = bill.GetDueDateForMonth(selectedYear, m);
                        if (isPaid)
                        {
                            billPaidCount++;
                            monthPaidTotals[m - 1] += amount;
                        }
                        else
                        {
                            billHasPending = true;
                            if (dueDate < DateTime.Today)
                            {
                                billHasOverdue = true;
                            }
                        }
                    }
                }

                if (!appliesInYear) continue;

                totalActiveBillsInYear++;
                grandYearTotal += billYearTotal;
                totalYearInstallments += billTotalCount;
                totalYearPaidInstallments += billPaidCount;

                // Search check
                if (!string.IsNullOrEmpty(search))
                {
                    bool match = (bill.Name ?? "").ToLowerInvariant().Contains(search) ||
                                 (bill.Category ?? "").ToLowerInvariant().Contains(search) ||
                                 (bill.Notes ?? "").ToLowerInvariant().Contains(search) ||
                                 db.GetPersonName(bill.PersonId).ToLowerInvariant().Contains(search);
                    if (!match) continue;
                }

                // Filter check for Annual View
                if (currentFilter == "PENDENTES" && !billHasPending) continue;
                if (currentFilter == "PAGAS" && (billHasPending || billTotalCount == 0)) continue;
                if (currentFilter == "ATRASADAS" && !billHasOverdue) continue;

                object[] rowVals = new object[15];
                string recInfo = bill.RecurrenceCount > 0
                    ? string.Format(bill.IsVariableAmount ? "{0}x, variável" : "{0}x", bill.RecurrenceCount)
                    : (bill.IsVariableAmount ? "Variável" : "Fixa");
                rowVals[0] = (showPerson ? db.GetPersonName(bill.PersonId) + " · " : "") + bill.Name + " (" + recInfo + ")";
                rowVals[1] = "Dia " + bill.DueDay.ToString("00");

                for (int m = 1; m <= 12; m++)
                {
                    int inst;
                    if (!bill.AppliesToMonth(selectedYear, m, out inst))
                    {
                        rowVals[m + 1] = "—";
                    }
                    else
                    {
                        var rec = GetOrCreatePaymentRecord(bill.Id, selectedYear, m, false);
                        bool paid = rec != null && rec.IsPaid;
                        DateTime dueDate = bill.GetDueDateForMonth(selectedYear, m);
                        rowVals[m + 1] = paid
                            ? string.Format("✔ {0:00}/{1:00}", dueDate.Day, m)
                            : string.Format("{0:00}/{1:00}", dueDate.Day, m);
                    }
                }
                rowVals[14] = billYearTotal.ToString("C2", ptBr);

                int idx = gridAnnual.Rows.Add(rowVals);
                DataGridViewRow row = gridAnnual.Rows[idx];
                row.Tag = bill.Id;
            }

            // Summary rows at the bottom
            grandYearPaid = monthPaidTotals.Sum();
            decimal grandYearPending = grandYearTotal - grandYearPaid;

            if (gridAnnual.Rows.Count > 0)
            {
                // Summary Row 1: Total Previsto por Mês
                object[] sumTotalVals = new object[15];
                sumTotalVals[0] = "∑ TOTAL ESTIMADO DO MÊS";
                sumTotalVals[1] = "—";
                for (int m = 1; m <= 12; m++)
                {
                    sumTotalVals[m + 1] = monthTotals[m - 1] > 0 ? monthTotals[m - 1].ToString("C0", ptBr) : "R$ 0";
                }
                sumTotalVals[14] = grandYearTotal.ToString("C2", ptBr);

                int sIdx1 = gridAnnual.Rows.Add(sumTotalVals);
                DataGridViewRow sRow1 = gridAnnual.Rows[sIdx1];
                sRow1.Tag = "SUMMARY_TOTAL";
                sRow1.DefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
                sRow1.DefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
                sRow1.DefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);

                // Summary Row 2: Total Pago por Mês
                object[] sumPaidVals = new object[15];
                sumPaidVals[0] = "✔ JÁ PAGO NO MÊS";
                sumPaidVals[1] = "—";
                for (int m = 1; m <= 12; m++)
                {
                    sumPaidVals[m + 1] = monthPaidTotals[m - 1] > 0 ? monthPaidTotals[m - 1].ToString("C0", ptBr) : "R$ 0";
                }
                sumPaidVals[14] = grandYearPaid.ToString("C2", ptBr);

                int sIdx2 = gridAnnual.Rows.Add(sumPaidVals);
                DataGridViewRow sRow2 = gridAnnual.Rows[sIdx2];
                sRow2.Tag = "SUMMARY_PAID";
                sRow2.DefaultCellStyle.BackColor = Color.FromArgb(240, 253, 244);
                sRow2.DefaultCellStyle.ForeColor = Color.FromArgb(21, 128, 61);
                sRow2.DefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            }

            // If Visão Anual or Resumo Geral is the active tab, update the Dashboard Summary Cards with Year stats
            if (tabControl.SelectedIndex == TabAnnual || tabControl.SelectedIndex == TabSummary)
            {
                lblCardTotalTitle.Text = string.Format("TOTAL PREVISTO ({0})", selectedYear);
                lblCardTotalValue.Text = grandYearTotal.ToString("C2", ptBr);
                lblCardTotalSub.Text = string.Format("{0} conta(s) ativas no ano", totalActiveBillsInYear);

                lblCardPaidTitle.Text = string.Format("JÁ PAGO NO ANO ({0}) ✔", selectedYear);
                lblCardPaidValue.Text = grandYearPaid.ToString("C2", ptBr);
                lblCardPaidSub.Text = string.Format("{0} de {1} parcelas pagas", totalYearPaidInstallments, totalYearInstallments);

                lblCardPendingTitle.Text = string.Format("RESTANTE NO ANO ({0})", selectedYear);
                lblCardPendingValue.Text = grandYearPending.ToString("C2", ptBr);
                lblCardPendingSub.Text = grandYearPending <= 0 && grandYearTotal > 0
                    ? "✔ Todas as contas quitadas!"
                    : string.Format("{0} parcelas pendentes", totalYearInstallments - totalYearPaidInstallments);
            }
        }

        // ---------------------------------------------------------------------
        // RESUMO GERAL (POR PESSOA E CATEGORIA)
        // ---------------------------------------------------------------------
        private class SummaryAgg
        {
            public string Label;
            public int Count;
            public decimal Month;
            public decimal Year;
            public decimal Paid;
            public decimal Pending { get { return Year - Paid; } }
        }

        private SummaryAgg AggregateBills(string label, IEnumerable<BillDefinition> bills)
        {
            var agg = new SummaryAgg { Label = label };
            foreach (var bill in bills)
            {
                bool applies = false;
                for (int m = 1; m <= 12; m++)
                {
                    int inst;
                    if (!bill.AppliesToMonth(selectedYear, m, out inst)) continue;
                    applies = true;
                    var rec = GetOrCreatePaymentRecord(bill.Id, selectedYear, m, false);
                    decimal amount = GetMonthAmount(bill, rec);
                    agg.Year += amount;
                    if (rec != null && rec.IsPaid) agg.Paid += amount;
                    if (m == selectedMonth) agg.Month += amount;
                }
                if (applies) agg.Count++;
            }
            return agg;
        }

        private void PopulateSummaryGrid()
        {
            gridSummary.Rows.Clear();
            CultureInfo ptBr = new CultureInfo("pt-BR");
            gridSummary.Columns["SumMonth"].HeaderText = string.Format("NO MÊS ({0}/{1})", ShortMonths[selectedMonth - 1].ToUpper(), selectedYear);
            gridSummary.Columns["SumYear"].HeaderText = string.Format("TOTAL EM {0}", selectedYear);

            var people = selectedPersonId == null
                ? db.OrderedPeople()
                : db.People.Where(p => p.Id == selectedPersonId).ToList();

            var activeBills = db.Bills.Where(b => b.Active).ToList();
            var grand = AggregateBills("∑ TOTAL GERAL (TODAS AS PESSOAS)", activeBills.Where(b => people.Any(p => p.Id == b.PersonId)));
            decimal shareBase = grand.Year;

            Action<SummaryAgg, string, decimal> addRow = (agg, tag, baseForShare) =>
            {
                decimal share = baseForShare > 0 ? agg.Year / baseForShare : 0m;
                int idx = gridSummary.Rows.Add(
                    agg.Label,
                    agg.Count,
                    agg.Month.ToString("C2", ptBr),
                    agg.Year.ToString("C2", ptBr),
                    (agg.Year / 12m).ToString("C2", ptBr),
                    agg.Paid.ToString("C2", ptBr),
                    agg.Pending.ToString("C2", ptBr),
                    share);
                gridSummary.Rows[idx].Tag = tag;
            };

            foreach (var person in people)
            {
                var personBills = activeBills.Where(b => b.PersonId == person.Id).ToList();
                var personAgg = AggregateBills(person.Name.ToUpper(), personBills);
                // Pessoa sem contas no ano continua aparecendo (com R$ 0), para não "sumir" do resumo
                addRow(personAgg, "P:" + person.Id, shareBase);

                var byCategory = personBills
                    .GroupBy(b => string.IsNullOrWhiteSpace(b.Category) ? "Geral" : b.Category.Trim(), StringComparer.CurrentCultureIgnoreCase)
                    .Select(g => AggregateBills("      " + g.Key, g))
                    .Where(a => a.Count > 0)
                    .OrderByDescending(a => a.Year)
                    .ToList();

                foreach (var cat in byCategory)
                {
                    // % da categoria em relação ao total daquela pessoa
                    addRow(cat, "C:" + person.Id, personAgg.Year);
                }
            }

            if (people.Count > 1)
            {
                addRow(grand, "GRAND", shareBase);
            }

            if (people.Count == 1 && gridSummary.Rows.Count <= 1)
            {
                int idx = gridSummary.Rows.Add("      Nenhuma conta cadastrada neste ano.", "", "", "", "", "", "", 0m);
                gridSummary.Rows[idx].Tag = "EMPTY";
            }
        }
    }
}
