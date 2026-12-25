using System;

namespace ContasAPagar.Tests
{
    public static class RecorrenciaTests
    {
        private static BillDefinition Bill(int startYear, int startMonth, int count, int dueDay = 10)
        {
            return new BillDefinition { StartYear = startYear, StartMonth = startMonth, RecurrenceCount = count, DueDay = dueDay };
        }

        private static int Installment(BillDefinition bill, int year, int month)
        {
            int number;
            return bill.AppliesToMonth(year, month, out number) ? number : 0;
        }

        [Test]
        public static void ParcelasAtravessamAViradaDoAno()
        {
            var bill = Bill(2026, 11, 6);
            Check.Equal(0, Installment(bill, 2026, 10), "antes do início");
            Check.Equal(1, Installment(bill, 2026, 11));
            Check.Equal(2, Installment(bill, 2026, 12));
            Check.Equal(3, Installment(bill, 2027, 1));
            Check.Equal(6, Installment(bill, 2027, 4));
            Check.Equal(0, Installment(bill, 2027, 5), "depois da última");
        }

        [Test]
        public static void ParcelaUnicaApareceSoNoPrimeiroMes()
        {
            var bill = Bill(2026, 12, 1);
            Check.Equal(1, Installment(bill, 2026, 12));
            Check.Equal(0, Installment(bill, 2027, 1));
        }

        [Test]
        public static void ContaFixaNaoTermina()
        {
            var bill = Bill(2026, 3, 0);
            Check.Equal(0, Installment(bill, 2026, 2));
            Check.Equal(1, Installment(bill, 2026, 3));
            Check.Equal(11, Installment(bill, 2027, 1));
            Check.Equal(74 * 12 + 10, Installment(bill, 2100, 12));
        }

        [Test]
        public static void ContaInativaNaoAparece()
        {
            var bill = Bill(2026, 1, 0);
            bill.Active = false;
            Check.Equal(0, Installment(bill, 2026, 1));
        }

        [Test]
        public static void VencimentoSeAjustaAoTamanhoDoMes()
        {
            var bill = Bill(2026, 1, 0, 31);
            Check.Equal(new DateTime(2026, 1, 31), bill.GetDueDateForMonth(2026, 1));
            Check.Equal(new DateTime(2026, 2, 28), bill.GetDueDateForMonth(2026, 2));
            Check.Equal(new DateTime(2028, 2, 29), bill.GetDueDateForMonth(2028, 2), "bissexto");
            Check.Equal(new DateTime(2026, 4, 30), bill.GetDueDateForMonth(2026, 4));
            Check.Equal(new DateTime(2026, 12, 31), bill.GetDueDateForMonth(2026, 12));
            Check.Equal(new DateTime(2026, 5, 1), Bill(2026, 1, 0, 0).GetDueDateForMonth(2026, 5), "dia inválido");
        }

        [Test]
        public static void NavegacaoViraOMesEOAno()
        {
            Check.Equal(new DateTime(2027, 1, 1), BillCalculator.ShiftMonth(2026, 12, 1));
            Check.Equal(new DateTime(2026, 12, 1), BillCalculator.ShiftMonth(2027, 1, -1));
            Check.Equal(new DateTime(2020, 1, 1), BillCalculator.ShiftMonth(2020, 1, -1), "limite inferior");
            Check.Equal(new DateTime(2100, 12, 1), BillCalculator.ShiftMonth(2100, 12, 1), "limite superior");
        }
    }
}
