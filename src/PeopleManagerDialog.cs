using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ContasAPagar
{
    // =========================================================================
    // DIALOG: GERENCIAR PESSOAS (para quem as contas são pagas)
    // =========================================================================
    public class PeopleManagerDialog : Form
    {
        private readonly AppDatabase db;
        private ListBox lstPeople;
        public bool Changed { get; private set; }

        public PeopleManagerDialog(AppDatabase database)
        {
            db = database;

            Text = "Pessoas - Para quem você paga contas";
            Size = new Size(500, 470);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);
            Icon = AppIconBuilder.CreateAppIcon();

            Label lblInfo = new Label
            {
                Text = "Cada pessoa tem a sua própria planilha e o seu resumo.\nA pessoa principal não pode ser excluída (mas pode ser renomeada).",
                Location = new Point(20, 16),
                Size = new Size(450, 46),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            Controls.Add(lblInfo);

            lstPeople = new ListBox
            {
                Location = new Point(20, 70),
                Size = new Size(290, 330),
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                IntegralHeight = false,
                ItemHeight = 30,
                DrawMode = DrawMode.OwnerDrawFixed
            };
            lstPeople.DrawItem += LstPeople_DrawItem;
            lstPeople.DoubleClick += (s, e) => RenameSelected();
            Controls.Add(lstPeople);

            Button btnAdd = MakeButton("+ Adicionar", new Point(324, 70), Color.FromArgb(16, 185, 129), Color.White);
            btnAdd.Click += (s, e) => AddPerson();
            Controls.Add(btnAdd);

            Button btnRename = MakeButton("Renomear", new Point(324, 118), Color.White, Color.FromArgb(30, 41, 59));
            btnRename.FlatAppearance.BorderSize = 1;
            btnRename.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnRename.Click += (s, e) => RenameSelected();
            Controls.Add(btnRename);

            Button btnDelete = MakeButton("Excluir", new Point(324, 166), Color.FromArgb(254, 242, 242), Color.FromArgb(185, 28, 28));
            btnDelete.FlatAppearance.BorderSize = 1;
            btnDelete.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202);
            btnDelete.Click += (s, e) => DeleteSelected();
            Controls.Add(btnDelete);

            Button btnClose = MakeButton("Fechar", new Point(324, 362), Color.FromArgb(226, 232, 240), Color.FromArgb(51, 65, 85));
            btnClose.Click += (s, e) => Close();
            Controls.Add(btnClose);
            CancelButton = btnClose;

            ReloadList(null);
        }

        private static Button MakeButton(string text, Point loc, Color back, Color fore)
        {
            Button b = new Button
            {
                Text = text,
                Location = loc,
                Size = new Size(146, 38),
                BackColor = back,
                ForeColor = fore,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void LstPeople_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            Person p = (Person)lstPeople.Items[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color back = selected ? Color.FromArgb(15, 23, 42) : Color.White;
            Color fore = selected ? Color.White : Color.FromArgb(30, 41, 59);
            using (SolidBrush b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);

            int count = db.Bills.Count(bl => bl.PersonId == p.Id);
            string text = p.Name + (p.IsMain ? "  (principal)" : "");
            Rectangle r = new Rectangle(e.Bounds.Left + 8, e.Bounds.Top, e.Bounds.Width - 16, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, text, e.Font, new Rectangle(r.Left, r.Top, r.Width - 80, r.Height), fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, count + " conta(s)", new Font("Segoe UI", 8.5F), r,
                selected ? Color.FromArgb(203, 213, 225) : Color.FromArgb(100, 116, 139),
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        private void ReloadList(string selectId)
        {
            lstPeople.Items.Clear();
            foreach (var p in db.OrderedPeople()) lstPeople.Items.Add(p);
            for (int i = 0; i < lstPeople.Items.Count; i++)
            {
                if (((Person)lstPeople.Items[i]).Id == selectId) { lstPeople.SelectedIndex = i; break; }
            }
            if (lstPeople.SelectedIndex < 0 && lstPeople.Items.Count > 0) lstPeople.SelectedIndex = 0;
        }

        private bool NameExists(string name, string exceptId)
        {
            return db.People.Any(p => p.Id != exceptId && string.Equals((p.Name ?? "").Trim(), name.Trim(), StringComparison.CurrentCultureIgnoreCase));
        }

        private void AddPerson()
        {
            string name = PromptDialog.AskText(this, "Adicionar Pessoa", "Nome da pessoa (ex: Vó Maria, Sogra, Filho João):", "");
            if (name == null) return;
            if (NameExists(name, null))
            {
                MessageBox.Show(this, "Já existe uma pessoa com esse nome.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var person = new Person { Name = name };
            db.People.Add(person);
            Changed = true;
            StorageService.Save(db);
            ReloadList(person.Id);
        }

        private void RenameSelected()
        {
            Person p = lstPeople.SelectedItem as Person;
            if (p == null) return;
            string name = PromptDialog.AskText(this, "Renomear Pessoa", "Novo nome para \"" + p.Name + "\":", p.Name);
            if (name == null || name == p.Name) return;
            if (NameExists(name, p.Id))
            {
                MessageBox.Show(this, "Já existe uma pessoa com esse nome.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            p.Name = name;
            Changed = true;
            StorageService.Save(db);
            ReloadList(p.Id);
        }

        private void DeleteSelected()
        {
            Person p = lstPeople.SelectedItem as Person;
            if (p == null) return;
            if (p.IsMain)
            {
                MessageBox.Show(this, "A pessoa principal não pode ser excluída. Você pode apenas renomeá-la.", "Excluir Pessoa", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var bills = db.Bills.Where(b => b.PersonId == p.Id).ToList();
            string mainName = db.GetPersonName(Person.MainPersonId);

            if (bills.Count == 0)
            {
                if (MessageBox.Show(this, "Excluir \"" + p.Name + "\"?", "Excluir Pessoa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
            }
            else
            {
                var res = MessageBox.Show(this,
                    string.Format("\"{0}\" tem {1} conta(s) cadastrada(s).\n\n" +
                                  "• SIM = Excluir a pessoa e MOVER as contas para \"{2}\"\n" +
                                  "• NÃO = Excluir a pessoa e APAGAR as contas dela\n" +
                                  "• CANCELAR = Não fazer nada", p.Name, bills.Count, mainName),
                    "Excluir Pessoa", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);

                if (res == DialogResult.Cancel) return;
                if (res == DialogResult.Yes)
                {
                    foreach (var b in bills) b.PersonId = Person.MainPersonId;
                }
                else
                {
                    if (MessageBox.Show(this,
                            string.Format("Tem certeza? As {0} conta(s) de \"{1}\" e todo o histórico de pagamentos serão apagados.", bills.Count, p.Name),
                            "Confirmar Exclusão", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                        return;
                    var ids = new HashSet<string>(bills.Select(b => b.Id));
                    db.Bills.RemoveAll(b => ids.Contains(b.Id));
                    db.Payments.RemoveAll(pay => ids.Contains(pay.BillId));
                }
            }

            db.People.Remove(p);
            Changed = true;
            StorageService.Save(db);
            ReloadList(null);
        }
    }
}
