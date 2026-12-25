using System;
using System.Collections.Generic;
using System.Globalization;

namespace ContasAPagar
{
    /// <summary>Totais de um conjunto de contas em um período.</summary>
    public class PeriodTotals
    {
        public decimal Total;
        public decimal Paid;
        public int Count;
        public int PaidCount;

        public decimal Pending { get { return Total - Paid; } }
        public int PendingCount { get { return Count - PaidCount; } }

        public void Add(PeriodTotals other)
        {
            Total += other.Total;
            Paid += other.Paid;
            Count += other.Count;
            PaidCount += other.PaidCount;
        }
    }

    /// <summary>Regras de valor, totais e período. Não depende da interface.</summary>
    public static class BillCalculator
    {
        public const int MinYear = 2020;
        public const int MaxYear = 2100;

        /// <summary>Valor da conta no mês: o informado para o mês ou, sem ele, o do cadastro.</summary>
        public static decimal GetMonthAmount(BillDefinition bill, MonthlyPaymentRecord rec)
        {
            return (rec != null && rec.CustomAmount > 0) ? rec.CustomAmount : bill.Amount;
        }

        /// <summary>Conta variável cujo valor real do mês ainda não foi informado (está usando a estimativa).</summary>
        public static bool IsAmountPending(BillDefinition bill, MonthlyPaymentRecord rec)
        {
            return bill.IsVariableAmount && (rec == null || rec.CustomAmount <= 0);
        }

        /// <summary>Registra o valor de um mês; ele também vira o valor padrão dos meses sem valor informado.</summary>
        public static void SetMonthAmount(AppDatabase db, BillDefinition bill, int year, int month, decimal amount)
        {
            db.GetOrCreatePayment(bill.Id, year, month).CustomAmount = amount;
            if (amount > 0) bill.Amount = amount;
        }

        public static void SetPaid(MonthlyPaymentRecord rec, bool paid, DateTime when)
        {
            rec.IsPaid = paid;
            rec.PaidDateStr = paid ? when.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "";
        }

        public static PeriodTotals SumMonth(AppDatabase db, IEnumerable<BillDefinition> bills, int year, int month)
        {
            var totals = new PeriodTotals();
            foreach (var bill in bills)
            {
                int installment;
                if (!bill.AppliesToMonth(year, month, out installment)) continue;

                var rec = db.FindPayment(bill.Id, year, month);
                decimal amount = GetMonthAmount(bill, rec);
                totals.Total += amount;
                totals.Count++;
                if (rec != null && rec.IsPaid)
                {
                    totals.Paid += amount;
                    totals.PaidCount++;
                }
            }
            return totals;
        }

        /// <summary>Totais de janeiro (posição 0) a dezembro (posição 11).</summary>
        public static PeriodTotals[] SumYearByMonth(AppDatabase db, IEnumerable<BillDefinition> bills, int year)
        {
            var months = new PeriodTotals[12];
            for (int m = 1; m <= 12; m++) months[m - 1] = SumMonth(db, bills, year, m);
            return months;
        }

        public static PeriodTotals SumAll(IEnumerable<PeriodTotals> parts)
        {
            var totals = new PeriodTotals();
            foreach (var part in parts) totals.Add(part);
            return totals;
        }

        /// <summary>Avança ou volta meses sem sair dos anos que a tela consegue mostrar.</summary>
        public static DateTime ShiftMonth(int year, int month, int delta)
        {
            DateTime target = new DateTime(year, month, 1).AddMonths(delta);
            if (target.Year < MinYear) return new DateTime(MinYear, 1, 1);
            if (target.Year > MaxYear) return new DateTime(MaxYear, 12, 1);
            return target;
        }
    }
}
