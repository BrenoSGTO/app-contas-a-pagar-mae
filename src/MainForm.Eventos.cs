using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ContasAPagar
{
    public partial class MainForm
    {
        private void DgvSummary_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            string tag = gridSummary.Rows[e.RowIndex].Tag as string ?? "";
            if (!tag.StartsWith("P:") && !tag.StartsWith("C:")) return;
            string personId = tag.Substring(2);
            if (!db.People.Any(p => p.Id == personId)) return;

            // Adiado: trocar de aba recria as linhas desta mesma grade
            BeginInvoke((Action)(() =>
            {
                tabControl.SelectedIndex = TabAnnual;
                SelectPerson(personId);
            }));
        }

        // ---------------------------------------------------------------------
        // GRID INTERACTION EVENTS
        // ---------------------------------------------------------------------
        private void DgvMonthly_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (isPopulating || e.RowIndex < 0) return;

            DataGridViewRow row = gridMonthly.Rows[e.RowIndex];
            string billId = row.Tag as string;
            if (string.IsNullOrEmpty(billId)) return;

            var bill = db.Bills.FirstOrDefault(b => b.Id == billId);
            if (bill == null) return;

            if (e.ColumnIndex == gridMonthly.Columns["ColPaid"].Index)
            {
                bool isChecked = Convert.ToBoolean(row.Cells["ColPaid"].Value);
                int year = selectedYear, month = selectedMonth;

                if (isChecked && BillCalculator.IsAmountPending(bill, db.FindPayment(billId, year, month)))
                {
                    // Conta de valor variável: pergunta o valor real antes de marcar como paga.
                    // Adiado para fora do evento da grade, para não abrir janela no meio da edição.
                    BeginInvoke((Action)(() =>
                    {
                        if (AskVariableAmount(bill, year, month))
                        {
                            var r = db.GetOrCreatePayment(billId, year, month);
                            BillCalculator.SetPaid(r, true, DateTime.Now);
                            StorageService.Save(db);
                        }
                        RefreshAllViews();
                    }));
                    return;
                }

                var record = db.GetOrCreatePayment(billId, year, month);
                BillCalculator.SetPaid(record, isChecked, DateTime.Now);
                StorageService.Save(db);
                RefreshAllViews();
            }
            else if (e.ColumnIndex == gridMonthly.Columns["ColAmount"].Index)
            {
                decimal? val = CellText.ParseAmount(Convert.ToString(row.Cells["ColAmount"].Value));
                if (val != null)
                {
                    // Conta de valor fixo: o novo valor passa a valer como padrão.
                    // Conta variável: o valor digitado vira a estimativa dos meses ainda não informados.
                    BillCalculator.SetMonthAmount(db, bill, selectedYear, selectedMonth, val.Value);
                    StorageService.Save(db);
                }
                BeginInvoke((Action)RefreshAllViews);
            }
            else if (e.ColumnIndex == gridMonthly.Columns["ColNotes"].Index)
            {
                var record = db.GetOrCreatePayment(billId, selectedYear, selectedMonth);
                record.CustomNotes = CellText.ParseNote(bill, Convert.ToString(row.Cells["ColNotes"].Value));
                StorageService.Save(db);
                BeginInvoke((Action)RefreshAllViews);
            }
        }

        private void DgvMonthly_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex == 0) return;

            // Duplo clique no valor ou na observação: edita direto na célula
            if (e.ColumnIndex == gridMonthly.Columns["ColAmount"].Index || e.ColumnIndex == gridMonthly.Columns["ColNotes"].Index)
            {
                gridMonthly.CurrentCell = gridMonthly.Rows[e.RowIndex].Cells[e.ColumnIndex];
                if (e.ColumnIndex == gridMonthly.Columns["ColAmount"].Index)
                {
                    string cur = Convert.ToString(gridMonthly.CurrentCell.Value) ?? "";
                    if (cur == "informar")
                    {
                        isPopulating = true;
                        try { gridMonthly.CurrentCell.Value = ""; }
                        finally { isPopulating = false; }
                    }
                }
                gridMonthly.BeginEdit(true);
                return;
            }
            BtnEditSelected_Click(sender, EventArgs.Empty);
        }

        private void DgvAnnual_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (isPopulating || e.RowIndex < 0 || e.ColumnIndex < 2 || e.ColumnIndex > 13) return;

            string billId = gridAnnual.Rows[e.RowIndex].Tag as string;
            if (string.IsNullOrEmpty(billId) || billId.StartsWith("SUMMARY_")) return;

            int monthClicked = e.ColumnIndex - 1; // 1..12
            var bill = db.Bills.FirstOrDefault(b => b.Id == billId);
            if (bill == null) return;

            int inst;
            if (!bill.AppliesToMonth(selectedYear, monthClicked, out inst)) return;

            var existing = db.FindPayment(billId, selectedYear, monthClicked);
            bool willBePaid = existing == null || !existing.IsPaid;
            if (willBePaid && BillCalculator.IsAmountPending(bill, existing))
            {
                // Conta de valor variável: pergunta o valor do mês antes de marcar como paga
                if (!AskVariableAmount(bill, selectedYear, monthClicked))
                {
                    RefreshAllViews();
                    return;
                }
            }

            var rec = db.GetOrCreatePayment(billId, selectedYear, monthClicked);
            BillCalculator.SetPaid(rec, !rec.IsPaid, DateTime.Now);

            StorageService.Save(db);
            RefreshAllViews();

            lblStatusFooter.Text = string.Format("✔ Conta '{0}' marcada como {1} em {2}/{3}!",
                bill.Name,
                rec.IsPaid ? "PAGA" : "PENDENTE",
                ShortMonths[monthClicked - 1],
                selectedYear);
        }

        /// <summary>Botão direito numa célula de mês: informar/alterar o valor daquele mês.</summary>
        private void DgvAnnual_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right || isPopulating) return;
            if (e.RowIndex < 0 || e.ColumnIndex < 2 || e.ColumnIndex > 13) return;

            string billId = gridAnnual.Rows[e.RowIndex].Tag as string;
            if (string.IsNullOrEmpty(billId) || billId.StartsWith("SUMMARY_")) return;

            int monthClicked = e.ColumnIndex - 1;
            var bill = db.Bills.FirstOrDefault(b => b.Id == billId);
            if (bill == null) return;

            int inst;
            if (!bill.AppliesToMonth(selectedYear, monthClicked, out inst)) return;

            gridAnnual.CurrentCell = gridAnnual.Rows[e.RowIndex].Cells[e.ColumnIndex];
            if (AskVariableAmount(bill, selectedYear, monthClicked))
            {
                StorageService.Save(db);
                RefreshAllViews();
                var rec = db.FindPayment(billId, selectedYear, monthClicked);
                lblStatusFooter.Text = string.Format("✔ Valor de '{0}' em {1}/{2} definido para {3}.",
                    bill.Name, ShortMonths[monthClicked - 1], selectedYear,
                    BillCalculator.GetMonthAmount(bill, rec).ToString("C2", new CultureInfo("pt-BR")));
            }
        }

        private void DgvAnnual_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            string billId = gridAnnual.Rows[e.RowIndex].Tag as string;
            if (string.IsNullOrEmpty(billId) || billId.StartsWith("SUMMARY_")) return;

            BtnEditSelected_Click(sender, EventArgs.Empty);
        }

        private void DgvAnnual_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.ColumnIndex >= 2 && e.ColumnIndex <= 13)
            {
                int monthClicked = e.ColumnIndex - 1;
                selectedMonth = monthClicked;
                SyncMonthYearControls();
                RefreshAllViews();
                lblStatusFooter.Text = string.Format("• Dica: Mês alterado para {0}/{1}. Para ver a planilha detalhada deste mês, abra a aba 'Detalhes do Mês'.", FullMonths[selectedMonth - 1], selectedYear);
            }
        }

        // ---------------------------------------------------------------------
        // BUTTON ACTIONS (ADD, EDIT, DELETE, EXPORT)
        // ---------------------------------------------------------------------
        private void BtnNewBill_Click(object sender, EventArgs e)
        {
            using (var dlg = new BillDialog(null, selectedMonth, selectedYear, db.OrderedPeople(), selectedPersonId ?? Person.MainPersonId))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.ResultBill != null)
                {
                    db.Bills.Add(dlg.ResultBill);
                    StorageService.Save(db);

                    // Jump to the start year/month if user created a bill starting elsewhere
                    selectedMonth = dlg.ResultBill.StartMonth;
                    selectedYear = dlg.ResultBill.StartYear;
                    SyncMonthYearControls();

                    // Se a conta é de outra pessoa, mostra a planilha dessa pessoa
                    if (selectedPersonId != null && selectedPersonId != dlg.ResultBill.PersonId)
                        SelectPerson(dlg.ResultBill.PersonId);
                    else
                        RefreshAllViews();
                }
            }
        }

        private void BtnEditSelected_Click(object sender, EventArgs e)
        {
            string billId = GetSelectedBillId();
            if (string.IsNullOrEmpty(billId))
            {
                MessageBox.Show(this, "Selecione uma conta na planilha para editar.", "Editar Conta", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var bill = db.Bills.FirstOrDefault(b => b.Id == billId);
            if (bill == null) return;

            using (var dlg = new BillDialog(bill, selectedMonth, selectedYear, db.OrderedPeople(), bill.PersonId))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.ResultBill != null)
                {
                    bill.PersonId = dlg.ResultBill.PersonId;
                    bill.IsVariableAmount = dlg.ResultBill.IsVariableAmount;
                    bill.Name = dlg.ResultBill.Name;
                    bill.Category = dlg.ResultBill.Category;
                    bill.Amount = dlg.ResultBill.Amount;
                    bill.DueDay = dlg.ResultBill.DueDay;
                    bill.StartMonth = dlg.ResultBill.StartMonth;
                    bill.StartYear = dlg.ResultBill.StartYear;
                    bill.RecurrenceCount = dlg.ResultBill.RecurrenceCount;
                    bill.Notes = dlg.ResultBill.Notes;

                    StorageService.Save(db);
                    if (selectedPersonId != null && selectedPersonId != bill.PersonId)
                        SelectPerson(bill.PersonId);
                    else
                        RefreshAllViews();
                }
            }
        }

        private void BtnDeleteSelected_Click(object sender, EventArgs e)
        {
            string billId = GetSelectedBillId();
            if (string.IsNullOrEmpty(billId))
            {
                MessageBox.Show(this, "Selecione uma conta na planilha para excluir.", "Excluir Conta", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var bill = db.Bills.FirstOrDefault(b => b.Id == billId);
            if (bill == null) return;

            var res = MessageBox.Show(
                this,
                string.Format("Tem certeza que deseja excluir a conta '{0}' de todas as planilhas?", bill.Name),
                "Confirmar Exclusão",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (res == DialogResult.Yes)
            {
                db.Bills.Remove(bill);
                db.Payments.RemoveAll(p => p.BillId == bill.Id);
                StorageService.Save(db);
                RefreshAllViews();
            }
        }

        private void BtnExportCsv_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                bool isAnnual = (tabControl.SelectedIndex == TabAnnual);
                bool isSummary = (tabControl.SelectedIndex == TabSummary);
                string scopeFile = SafeFileName(ScopeName());
                sfd.Title = isSummary
                    ? "Exportar Resumo Geral para Excel (CSV)"
                    : isAnnual
                        ? "Exportar Visão Anual para Excel (CSV)"
                        : "Exportar Planilha do Mês para Excel (CSV)";
                sfd.Filter = "Planilha CSV (*.csv)|*.csv";
                sfd.FileName = isSummary
                    ? string.Format("Resumo_Geral_{0}_{1}.csv", scopeFile, selectedYear)
                    : isAnnual
                        ? string.Format("Contas_{0}_Visao_Anual_{1}.csv", scopeFile, selectedYear)
                        : string.Format("Contas_{0}_{1}_{2}.csv", scopeFile, FullMonths[selectedMonth - 1], selectedYear);

                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    if (isSummary)
                    {
                        sb.AppendLine(string.Format("Pessoa / Categoria;Contas;No Mes ({0}/{1});Total no Ano;Media por Mes;Ja Pago no Ano;Falta Pagar;% do Total",
                            ShortMonths[selectedMonth - 1], selectedYear));
                        foreach (DataGridViewRow row in gridSummary.Rows)
                        {
                            if ((row.Tag as string) == "EMPTY") continue;
                            List<string> cols = new List<string>();
                            for (int c = 0; c < row.Cells.Count; c++)
                            {
                                object v = row.Cells[c].Value;
                                string txt = v is decimal
                                    ? ((decimal)v).ToString("P1", new CultureInfo("pt-BR"))
                                    : Convert.ToString(v);
                                cols.Add(EscapeCsv((txt ?? "").Trim()));
                            }
                            sb.AppendLine(string.Join(";", cols.ToArray()));
                        }
                    }
                    else if (isAnnual)
                    {
                        sb.AppendLine("Conta;Vencimento;Jan;Fev;Mar;Abr;Mai;Jun;Jul;Ago;Set;Out;Nov;Dez;Total no Ano (R$)");
                        foreach (DataGridViewRow row in gridAnnual.Rows)
                        {
                            List<string> cols = new List<string>();
                            for (int c = 0; c < row.Cells.Count; c++)
                            {
                                cols.Add(EscapeCsv(Convert.ToString(row.Cells[c].Value)));
                            }
                            sb.AppendLine(string.Join(";", cols.ToArray()));
                        }
                    }
                    else
                    {
                        sb.AppendLine("Paga;Data do Pagamento;Conta;Pessoa;Categoria;Recorrencia;Primeiro Pagamento;Valor (R$);Situacao;Observacoes");
                        foreach (DataGridViewRow row in gridMonthly.Rows)
                        {
                            bool paid = Convert.ToBoolean(row.Cells["ColPaid"].Value);
                            sb.AppendFormat("{0};{1};{2};{3};{4};{5};{6};{7};{8};{9}\r\n",
                                paid ? "SIM" : "NAO",
                                row.Cells["ColDueDate"].Value,
                                EscapeCsv(Convert.ToString(row.Cells["ColName"].Value)),
                                EscapeCsv(Convert.ToString(row.Cells["ColPerson"].Value)),
                                EscapeCsv(Convert.ToString(row.Cells["ColCategory"].Value)),
                                EscapeCsv(Convert.ToString(row.Cells["ColInstallment"].Value)),
                                EscapeCsv(Convert.ToString(row.Cells["ColStart"].Value)),
                                row.Cells["ColAmount"].Value,
                                EscapeCsv(Convert.ToString(row.Cells["ColStatus"].Value)),
                                EscapeCsv(Convert.ToString(row.Cells["ColNotes"].Value)));
                        }
                    }

                    try
                    {
                        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Não foi possível gravar a planilha. Se ela estiver aberta no Excel, feche e tente de novo.\n\nDetalhe: " + ex.Message,
                            "Exportar Excel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    MessageBox.Show(this, "Planilha exportada com sucesso para:\n" + sfd.FileName, "Exportação Concluída", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private static string SafeFileName(string s)
        {
            string name = (s ?? "").Trim().Replace(' ', '_');
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c.ToString(), "");
            return name.Length == 0 ? "Contas" : name;
        }

        private static string EscapeCsv(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace(";", ",").Replace("\r", " ").Replace("\n", " ");
        }
    }
}
