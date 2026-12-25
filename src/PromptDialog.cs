using System;
using System.Drawing;
using System.Windows.Forms;

namespace ContasAPagar
{
    // =========================================================================
    // DIALOGOS SIMPLES: PERGUNTAR TEXTO / VALOR
    // =========================================================================
    public static class PromptDialog
    {
        private static Form CreateBaseForm(string title, string message, out int contentY)
        {
            Form f = new Form
            {
                Text = title,
                Size = new Size(440, 230),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 10F),
                Icon = AppIconBuilder.CreateAppIcon()
            };

            Label lbl = new Label
            {
                Text = message,
                Location = new Point(20, 18),
                Size = new Size(390, 48),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59)
            };
            f.Controls.Add(lbl);
            contentY = 72;

            Button btnOk = new Button
            {
                Text = "✔  Confirmar",
                Location = new Point(158, 130),
                Size = new Size(130, 38),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                DialogResult = DialogResult.OK,
                Cursor = Cursors.Hand
            };
            btnOk.FlatAppearance.BorderSize = 0;
            f.Controls.Add(btnOk);

            Button btnCancel = new Button
            {
                Text = "Cancelar",
                Location = new Point(296, 130),
                Size = new Size(110, 38),
                BackColor = Color.FromArgb(226, 232, 240),
                ForeColor = Color.FromArgb(51, 65, 85),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel,
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            f.Controls.Add(btnCancel);

            f.AcceptButton = btnOk;
            f.CancelButton = btnCancel;
            return f;
        }

        /// <summary>Pergunta um texto. Retorna null se cancelado ou vazio.</summary>
        public static string AskText(IWin32Window owner, string title, string message, string initialValue)
        {
            int y;
            using (Form f = CreateBaseForm(title, message, out y))
            {
                TextBox txt = new TextBox
                {
                    Location = new Point(20, y),
                    Size = new Size(386, 30),
                    Font = new Font("Segoe UI", 11F),
                    Text = initialValue ?? "",
                    MaxLength = 40
                };
                f.Controls.Add(txt);
                f.Shown += (s, e) => { txt.Focus(); txt.SelectAll(); };

                if (f.ShowDialog(owner) != DialogResult.OK) return null;
                string val = (txt.Text ?? "").Trim();
                return val.Length == 0 ? null : val;
            }
        }

        /// <summary>Pergunta um valor em R$. Retorna null se cancelado.</summary>
        public static decimal? AskAmount(IWin32Window owner, string title, string message, decimal initialValue)
        {
            int y;
            using (Form f = CreateBaseForm(title, message, out y))
            {
                Label lblRs = new Label
                {
                    Text = "R$",
                    Location = new Point(20, y + 4),
                    AutoSize = true,
                    Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(51, 65, 85)
                };
                f.Controls.Add(lblRs);

                NumericUpDown num = new NumericUpDown
                {
                    Location = new Point(54, y),
                    Size = new Size(180, 30),
                    Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
                    DecimalPlaces = 2,
                    Maximum = 9999999,
                    Minimum = 0,
                    ThousandsSeparator = true,
                    Value = Math.Min(9999999m, Math.Max(0m, initialValue))
                };
                f.Controls.Add(num);
                f.Shown += (s, e) => { num.Focus(); num.Select(0, num.Text.Length); };

                if (f.ShowDialog(owner) != DialogResult.OK) return null;
                return num.Value;
            }
        }
    }
}
