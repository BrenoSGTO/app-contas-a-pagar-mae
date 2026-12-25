using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ContasAPagar
{
    public partial class MainForm
    {
        // Compartilhadas: a pintura roda para cada célula visível e criava uma fonte nova por vez
        private static readonly Font SemiboldFont9 = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        private static readonly Font SemiboldFont9_5 = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
        private static readonly Font SemiboldFont10 = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
        private static readonly Font SemiboldFont10_5 = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
        private static readonly Font RegularFont10 = new Font("Segoe UI", 10F, FontStyle.Regular);
        private static readonly Font RegularFont11 = new Font("Segoe UI", 11F);

        private void DgvSummary_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataGridViewRow row = gridSummary.Rows[e.RowIndex];
            string tag = row.Tag as string ?? "";
            bool isPersonRow = tag.StartsWith("P:");
            bool isGrandRow = tag == "GRAND";
            bool isCategoryRow = tag.StartsWith("C:");

            Color bg = isGrandRow ? Color.FromArgb(15, 23, 42)
                : isPersonRow ? Color.FromArgb(241, 245, 249)
                : Color.White;
            if (row.Selected && !isGrandRow) bg = Color.FromArgb(226, 232, 240);
            Color fg = isGrandRow ? Color.White : Color.FromArgb(30, 41, 59);

            string colName = gridSummary.Columns[e.ColumnIndex].Name;
            if (!isGrandRow && colName == "SumPaid") fg = Color.FromArgb(21, 128, 61);
            if (!isGrandRow && colName == "SumPending") fg = Color.FromArgb(190, 18, 60);
            if (isCategoryRow && colName == "SumName") fg = Color.FromArgb(71, 85, 105);

            using (SolidBrush b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.CellBounds);
            using (Pen p = new Pen(Color.FromArgb(226, 232, 240)))
                e.Graphics.DrawLine(p, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);

            Font f = (isPersonRow || isGrandRow)
                ? SemiboldFont10
                : RegularFont10;

            Rectangle r = new Rectangle(e.CellBounds.Left + 8, e.CellBounds.Top, e.CellBounds.Width - 16, e.CellBounds.Height);

            if (colName == "SumShare")
            {
                decimal share = 0m;
                if (e.Value is decimal) share = (decimal)e.Value;
                if (tag != "EMPTY")
                {
                    int barMaxW = Math.Max(10, r.Width - 52);
                    int barW = (int)(barMaxW * Math.Min(1m, Math.Max(0m, share)));
                    Rectangle track = new Rectangle(r.Left, r.Top + r.Height / 2 - 4, barMaxW, 8);
                    using (SolidBrush tb = new SolidBrush(isGrandRow ? Color.FromArgb(51, 65, 85) : Color.FromArgb(226, 232, 240)))
                        e.Graphics.FillRectangle(tb, track);
                    Color barColor = isCategoryRow ? Color.FromArgb(96, 165, 250) : Color.FromArgb(16, 185, 129);
                    if (barW > 0)
                        using (SolidBrush bb = new SolidBrush(barColor))
                            e.Graphics.FillRectangle(bb, new Rectangle(track.Left, track.Top, barW, track.Height));
                    TextRenderer.DrawText(e.Graphics, share.ToString("P0", new CultureInfo("pt-BR")), f, r, fg,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                }
            }
            else
            {
                string text = Convert.ToString(e.Value) ?? "";
                TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
                if (colName == "SumName") flags |= TextFormatFlags.Left;
                else if (colName == "SumCount") flags |= TextFormatFlags.HorizontalCenter;
                else flags |= TextFormatFlags.Right;
                TextRenderer.DrawText(e.Graphics, text, f, r, fg, flags);
            }

            e.Handled = true;
        }

        private void DgvAnnual_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                // Column Headers
                if (e.ColumnIndex >= 2 && e.ColumnIndex <= 13)
                {
                    int m = e.ColumnIndex - 1;
                    bool isCurrentMonth = (m == DateTime.Now.Month && selectedYear == DateTime.Now.Year);
                    bool isSelectedMonth = (m == selectedMonth);

                    // Paint background
                    Color headerBg = isCurrentMonth
                        ? Color.FromArgb(236, 253, 245)
                        : (isSelectedMonth ? Color.FromArgb(241, 245, 249) : Color.FromArgb(248, 250, 252));

                    using (SolidBrush b = new SolidBrush(headerBg))
                    {
                        e.Graphics.FillRectangle(b, e.CellBounds);
                    }

                    // Grid borders
                    using (Pen borderPen = new Pen(Color.FromArgb(226, 232, 240)))
                    {
                        e.Graphics.DrawLine(borderPen, e.CellBounds.Right - 1, e.CellBounds.Top, e.CellBounds.Right - 1, e.CellBounds.Bottom - 1);
                        e.Graphics.DrawLine(borderPen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
                    }

                    // If current month, draw green indicator bar at top
                    if (isCurrentMonth)
                    {
                        using (SolidBrush topBar = new SolidBrush(Color.FromArgb(16, 185, 129)))
                        {
                            e.Graphics.FillRectangle(topBar, e.CellBounds.Left, e.CellBounds.Top, e.CellBounds.Width, 3);
                        }
                    }

                    // Text
                    string headerText = ShortMonths[m - 1].ToUpper();
                    if (isCurrentMonth) headerText = "● " + headerText;

                    Color textCol = isCurrentMonth ? Color.FromArgb(4, 120, 87) : Color.FromArgb(51, 65, 85);
                    TextRenderer.DrawText(
                        e.Graphics,
                        headerText,
                        SemiboldFont9_5,
                        e.CellBounds,
                        textCol,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

                    e.Handled = true;
                    return;
                }
                return;
            }

            DataGridViewRow row = gridAnnual.Rows[e.RowIndex];
            string tag = row.Tag as string;

            // Check if this is a summary row
            if (tag != null && tag.StartsWith("SUMMARY_"))
            {
                bool isPaidRow = tag == "SUMMARY_PAID";
                Color sumBg = isPaidRow ? Color.FromArgb(240, 253, 244) : Color.FromArgb(241, 245, 249);
                Color sumTextCol = isPaidRow ? Color.FromArgb(21, 128, 61) : Color.FromArgb(15, 23, 42);

                using (SolidBrush b = new SolidBrush(sumBg))
                {
                    e.Graphics.FillRectangle(b, e.CellBounds);
                }

                using (Pen p = new Pen(Color.FromArgb(226, 232, 240)))
                {
                    e.Graphics.DrawLine(p, e.CellBounds.Left, e.CellBounds.Top, e.CellBounds.Right, e.CellBounds.Top);
                    e.Graphics.DrawLine(p, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
                    e.Graphics.DrawLine(p, e.CellBounds.Right - 1, e.CellBounds.Top, e.CellBounds.Right - 1, e.CellBounds.Bottom - 1);
                }

                string val = Convert.ToString(e.Value) ?? "";
                TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
                if (e.ColumnIndex == 0)
                {
                    flags |= TextFormatFlags.Left;
                    Rectangle padRect = new Rectangle(e.CellBounds.Left + 10, e.CellBounds.Top, e.CellBounds.Width - 14, e.CellBounds.Height);
                    TextRenderer.DrawText(e.Graphics, val, SemiboldFont10, padRect, sumTextCol, flags);
                }
                else if (e.ColumnIndex == 14)
                {
                    flags |= TextFormatFlags.Right;
                    Rectangle padRect = new Rectangle(e.CellBounds.Left, e.CellBounds.Top, e.CellBounds.Width - 10, e.CellBounds.Height);
                    TextRenderer.DrawText(e.Graphics, val, SemiboldFont10_5, padRect, sumTextCol, flags);
                }
                else
                {
                    flags |= TextFormatFlags.HorizontalCenter;
                    TextRenderer.DrawText(e.Graphics, val, SemiboldFont9_5, e.CellBounds, sumTextCol, flags);
                }

                e.Handled = true;
                return;
            }

            // Bill row: Handle Month columns (2..13)
            if (e.ColumnIndex >= 2 && e.ColumnIndex <= 13)
            {
                int m = e.ColumnIndex - 1;
                Color rowBg = (e.RowIndex % 2 == 0) ? Color.White : Color.FromArgb(250, 252, 255);
                using (SolidBrush b = new SolidBrush(rowBg))
                {
                    e.Graphics.FillRectangle(b, e.CellBounds);
                }

                using (Pen p = new Pen(Color.FromArgb(241, 245, 249)))
                {
                    e.Graphics.DrawLine(p, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
                    e.Graphics.DrawLine(p, e.CellBounds.Right - 1, e.CellBounds.Top, e.CellBounds.Right - 1, e.CellBounds.Bottom - 1);
                }

                string val = Convert.ToString(e.Value) ?? "";
                if (val == "—" || string.IsNullOrEmpty(val))
                {
                    TextRenderer.DrawText(
                        e.Graphics,
                        "—",
                        RegularFont11,
                        e.CellBounds,
                        Color.FromArgb(203, 213, 225),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    e.Handled = true;
                    return;
                }

                // Determine state from bill and payment
                string billId = tag;
                var bill = db.Bills.FirstOrDefault(b => b.Id == billId);
                if (bill != null)
                {
                    var rec = db.FindPayment(billId, selectedYear, m);
                    bool isPaid = rec != null && rec.IsPaid;
                    DateTime dueDate = bill.GetDueDateForMonth(selectedYear, m);
                    DateTime today = DateTime.Today;

                    Color pillBg;
                    Color pillBorder;
                    Color pillText;
                    string pillLabel;

                    if (isPaid)
                    {
                        pillBg = Color.FromArgb(220, 252, 231);
                        pillBorder = Color.FromArgb(134, 239, 172);
                        pillText = Color.FromArgb(21, 128, 61);
                        pillLabel = string.Format("✔ {0:00}/{1:00}", dueDate.Day, m);
                    }
                    else if (dueDate < today)
                    {
                        pillBg = Color.FromArgb(254, 226, 226);
                        pillBorder = Color.FromArgb(252, 165, 165);
                        pillText = Color.FromArgb(185, 28, 28);
                        pillLabel = string.Format("! {0:00}/{1:00}", dueDate.Day, m);
                    }
                    else if (dueDate == today)
                    {
                        pillBg = Color.FromArgb(254, 243, 199);
                        pillBorder = Color.FromArgb(252, 211, 77);
                        pillText = Color.FromArgb(180, 83, 9);
                        pillLabel = "HOJE";
                    }
                    else
                    {
                        pillBg = Color.FromArgb(241, 245, 249);
                        pillBorder = Color.FromArgb(226, 232, 240);
                        pillText = Color.FromArgb(71, 85, 105);
                        pillLabel = string.Format("{0:00}/{1:00}", dueDate.Day, m);
                    }

                    Rectangle pillRect = new Rectangle(e.CellBounds.Left + 4, e.CellBounds.Top + 6, e.CellBounds.Width - 8, e.CellBounds.Height - 12);
                    using (GraphicsPath path = AppIconBuilder.RoundedRect(pillRect, 6))
                    {
                        using (SolidBrush pb = new SolidBrush(pillBg))
                        {
                            e.Graphics.FillPath(pb, path);
                        }
                        using (Pen pp = new Pen(pillBorder, 1))
                        {
                            e.Graphics.DrawPath(pp, path);
                        }
                    }

                    TextRenderer.DrawText(
                        e.Graphics,
                        pillLabel,
                        SemiboldFont9,
                        pillRect,
                        pillText,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

                    e.Handled = true;
                    return;
                }
            }
        }

        private void TabControl_DrawItem(object sender, DrawItemEventArgs e)
        {
            TabControl tc = (TabControl)sender;
            TabPage page = tc.TabPages[e.Index];
            bool isSelected = tc.SelectedIndex == e.Index;
            Rectangle tabRect = tc.GetTabRect(e.Index);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Background
            Color backColor = isSelected ? Color.White : Color.FromArgb(241, 245, 249);
            using (SolidBrush b = new SolidBrush(backColor))
            {
                e.Graphics.FillRectangle(b, tabRect);
            }

            // Divider line between tabs
            using (Pen p = new Pen(Color.FromArgb(226, 232, 240), 1))
            {
                e.Graphics.DrawLine(p, tabRect.Right - 1, tabRect.Top + 6, tabRect.Right - 1, tabRect.Bottom - 6);
            }

            // Active Tab bottom highlight indicator bar
            if (isSelected)
            {
                using (SolidBrush indicator = new SolidBrush(Color.FromArgb(16, 185, 129))) // Emerald accent
                {
                    e.Graphics.FillRectangle(indicator, tabRect.Left + 8, tabRect.Bottom - 4, tabRect.Width - 16, 4);
                }
            }

            // Tab Text
            Color textColor = isSelected ? Color.FromArgb(15, 23, 42) : Color.FromArgb(100, 116, 139);
            Font tabFont = isSelected
                ? SemiboldFont10_5
                : RegularFont10;

            TextRenderer.DrawText(
                e.Graphics,
                page.Text,
                tabFont,
                tabRect,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
