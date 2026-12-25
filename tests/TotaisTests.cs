using System;

namespace ContasAPagar.Tests
{
    public static class TotaisTests
    {
        private static AppDatabase Sample(out BillDefinition rent, out BillDefinition power, out BillDefinition fridge)
        {
            var db = new AppDatabase();
            rent = new BillDefinition { Name = "Aluguel", Amount = 1000m, StartYear = 2026, StartMonth = 1, RecurrenceCount = 0 };
            power = new BillDefinition { Name = "Luz", Amount = 100m, StartYear = 2026, StartMonth = 1, RecurrenceCount = 0, IsVariableAmount = true };
            fridge = new BillDefinition { Name = "Geladeira", Amount = 250.55m, StartYear = 2026, StartMonth = 11, RecurrenceCount = 4 };
            db.Bills.AddRange(new[] { rent, power, fridge });
            return db;
        }

        [Test]
        public static void TotaisDoMesSeparamPagoEPendente()
        {
            BillDefinition rent, power, fridge;
            var db = Sample(out rent, out power, out fridge);
            BillCalculator.SetPaid(db.GetOrCreatePayment(rent.Id, 2026, 12), true, new DateTime(2026, 12, 9));

            var dec = BillCalculator.SumMonth(db, db.Bills, 2026, 12);
            Check.Equal(1350.55m, dec.Total);
            Check.Equal(1000m, dec.Paid);
            Check.Equal(350.55m, dec.Pending);
            Check.Equal(3, dec.Count);
            Check.Equal(1, dec.PaidCount);
            Check.Equal(2, dec.PendingCount);

            var oct = BillCalculator.SumMonth(db, db.Bills, 2026, 10);
            Check.Equal(1100m, oct.Total, "sem a parcela que só começa em novembro");
        }

        [Test]
        public static void TotaisDoAnoSomamSoAsParcelasDoAno()
        {
            BillDefinition rent, power, fridge;
            var db = Sample(out rent, out power, out fridge);
            var only = new[] { fridge };
            Check.Equal(501.10m, BillCalculator.SumAll(BillCalculator.SumYearByMonth(db, only, 2026)).Total);
            Check.Equal(501.10m, BillCalculator.SumAll(BillCalculator.SumYearByMonth(db, only, 2027)).Total);
            Check.Equal(0, BillCalculator.SumAll(BillCalculator.SumYearByMonth(db, only, 2028)).Count);
        }

        [Test]
        public static void PagamentoForaDaRecorrenciaNaoEntraNoTotal()
        {
            BillDefinition rent, power, fridge;
            var db = Sample(out rent, out power, out fridge);
            BillCalculator.SetPaid(db.GetOrCreatePayment(fridge.Id, 2026, 5), true, DateTime.Now);
            Check.Equal(0m, BillCalculator.SumMonth(db, db.Bills, 2026, 5).Paid);
        }

        [Test]
        public static void ValorVariavelInformadoNaoMudaMesesJaInformados()
        {
            BillDefinition rent, power, fridge;
            var db = Sample(out rent, out power, out fridge);
            Check.True(BillCalculator.IsAmountPending(power, null), "sem registro usa estimativa");

            BillCalculator.SetMonthAmount(db, power, 2026, 1, 180.90m);
            BillCalculator.SetMonthAmount(db, power, 2026, 2, 95m);

            var jan = db.FindPayment(power.Id, 2026, 1);
            Check.Equal(180.90m, BillCalculator.GetMonthAmount(power, jan));
            Check.True(!BillCalculator.IsAmountPending(power, jan), "janeiro foi informado");
            Check.Equal(95m, BillCalculator.GetMonthAmount(power, null), "último valor vira estimativa");
        }

        [Test]
        public static void ValorZeroVoltaParaAEstimativa()
        {
            BillDefinition rent, power, fridge;
            var db = Sample(out rent, out power, out fridge);
            BillCalculator.SetMonthAmount(db, power, 2026, 1, 0m);
            Check.Equal(100m, power.Amount, "zero não apaga a estimativa");
            Check.True(BillCalculator.IsAmountPending(power, db.FindPayment(power.Id, 2026, 1)), "zero = não informado");
        }

        // Comportamento atual, mantido de propósito: meses pagos sem valor próprio acompanham o cadastro.
        [Test]
        public static void MudarValorDoCadastroMudaMesesFixosSemValorProprio()
        {
            BillDefinition rent, power, fridge;
            var db = Sample(out rent, out power, out fridge);
            BillCalculator.SetPaid(db.GetOrCreatePayment(rent.Id, 2026, 1), true, DateTime.Now);
            BillCalculator.SetMonthAmount(db, rent, 2026, 2, 1200m);
            Check.Equal(1200m, BillCalculator.SumMonth(db, new[] { rent }, 2026, 1).Paid);
        }

        [Test]
        public static void MarcarEDesmarcarPagamento()
        {
            var rec = new MonthlyPaymentRecord { CustomAmount = 50m };
            BillCalculator.SetPaid(rec, true, new DateTime(2026, 3, 5));
            Check.Equal("05/03/2026", rec.PaidDateStr);
            BillCalculator.SetPaid(rec, false, DateTime.Now);
            Check.Equal("", rec.PaidDateStr);
            Check.Equal(50m, rec.CustomAmount, "desmarcar mantém o valor");
        }

        [Test]
        public static void ValorDigitadoAceitaVirgulaEPonto()
        {
            Action<string, decimal?> check = (text, expected) =>
                Check.Equal(expected, CellText.ParseAmount(text), "\"" + text + "\"");
            check("180,50", 180.50m);
            check("R$ 1.234,56", 1234.56m);
            check("~ 180,00", 180m);
            check("180.50", 180.50m);
            check("180.5", 180.5m);
            check("1.500", 1500m);
            check("1.234.567", 1234567m);
            check("90", 90m);
            check("0", 0m);
            check("-5", null);
            check("", null);
            check("informar", null);
        }

        [Test]
        public static void ObservacaoDoMesContinuaVisivelDepoisDePagar()
        {
            var bill = new BillDefinition { Notes = "PIX" };
            var rec = new MonthlyPaymentRecord { CustomNotes = "com multa" };
            Check.Equal("com multa", CellText.BuildNote(bill, rec));
            BillCalculator.SetPaid(rec, true, new DateTime(2026, 3, 5));
            Check.Equal("Pago em 05/03/2026 • com multa", CellText.BuildNote(bill, rec));
            Check.Equal("PIX", CellText.BuildNote(bill, null));
        }

        [Test]
        public static void EditarObservacaoNaoGravaADataDePagamento()
        {
            var bill = new BillDefinition { Notes = "PIX" };
            Check.Equal("com multa", CellText.ParseNote(bill, "Pago em 05/03/2026 • com multa"));
            Check.Equal("", CellText.ParseNote(bill, "Pago em 05/03/2026"));
            Check.Equal("", CellText.ParseNote(bill, "Pago em 05/03/2026 • PIX"), "igual ao cadastro");
            Check.Equal("Pago em dinheiro", CellText.ParseNote(bill, "Pago em dinheiro"));

            // Versões até a 1.3.0 gravavam o prefixo junto com a observação
            var old = new MonthlyPaymentRecord { CustomNotes = "Pago em 05/03/2026 • com multa" };
            Check.Equal("com multa", CellText.BuildNote(bill, old));
        }
    }
}
