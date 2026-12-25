using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ContasAPagar
{
    /// <summary>Conversão entre os dados e o texto das células editáveis da planilha mensal.</summary>
    public static class CellText
    {
        private const string PaidPrefix = "Pago em ";
        private const string Separator = " • ";

        /// <summary>
        /// Lê um valor em reais digitado na planilha. "180.50" (ponto do teclado numérico) vale
        /// R$ 180,50; "1.500" continua sendo mil e quinhentos. Null se não for um valor válido.
        /// </summary>
        public static decimal? ParseAmount(string text)
        {
            string raw = (text ?? "").Replace("R$", "").Replace("~", "").Trim();
            if (Regex.IsMatch(raw, @"^\d+\.\d{1,2}$")) raw = raw.Replace('.', ',');

            decimal value;
            if (decimal.TryParse(raw, NumberStyles.Any, new CultureInfo("pt-BR"), out value) && value >= 0) return value;
            return null;
        }

        /// <summary>Observação do mês ou, sem ela, a do cadastro; com a data na frente se já foi paga.</summary>
        public static string BuildNote(BillDefinition bill, MonthlyPaymentRecord payment)
        {
            string note = payment != null ? RemovePaidPrefix(payment.CustomNotes) : "";
            if (string.IsNullOrWhiteSpace(note)) note = bill.Notes ?? "";

            if (payment == null || !payment.IsPaid || string.IsNullOrEmpty(payment.PaidDateStr)) return note;
            string paid = PaidPrefix + payment.PaidDateStr;
            return string.IsNullOrWhiteSpace(note) ? paid : paid + Separator + note;
        }

        /// <summary>Observação própria do mês a partir do texto da célula, sem a data de pagamento.</summary>
        public static string ParseNote(BillDefinition bill, string cellText)
        {
            string note = RemovePaidPrefix(cellText);
            return note == (bill.Notes ?? "") ? "" : note;
        }

        private static string RemovePaidPrefix(string text)
        {
            return Regex.Replace(text ?? "", "^" + PaidPrefix + @"\d{2}/\d{2}/\d{4}(" + Separator + "|$)", "");
        }
    }
}
