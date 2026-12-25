using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace ContasAPagar.Tests
{
    /// <summary>Monta as telas sem exibi-las, com dados sintéticos em pasta temporária.</summary>
    public static class TelasTests
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        private static T Field<T>(MainForm form, string name)
        {
            return (T)typeof(MainForm).GetField(name, Private).GetValue(form);
        }

        private static AppDatabase SaveSample()
        {
            var db = new AppDatabase();
            for (int i = 1; i <= 3; i++)
                db.Bills.Add(new BillDefinition { Name = "Conta " + i, DueDay = i, Amount = i * 10m, StartMonth = 1, StartYear = DateTime.Now.Year, RecurrenceCount = 0 });
            StorageService.Save(db);
            return db;
        }

        [Test]
        public static void TodasAsTelasSaoMontadas()
        {
            var db = SaveSample();
            using (var main = new MainForm())
            using (var bill = new BillDialog(db.Bills[0], 11, 2026, db.OrderedPeople(), Person.MainPersonId))
            using (var people = new PeopleManagerDialog(db))
            using (var installer = new InstallerForm())
            {
                main.RefreshAllViews();
                Check.Equal("R$ 720,00", Field<Label>(main, "lblCardTotalValue").Text.Replace('\u00a0', ' '));
            }
        }

        [Test]
        public static void SelecaoDaVisaoAnualSobreviveAoAtualizar()
        {
            var db = SaveSample();
            using (var main = new MainForm())
            {
                var grid = Field<DataGridView>(main, "gridAnnual");
                grid.CreateControl();
                var row = grid.Rows.Cast<DataGridViewRow>().Single(r => (string)r.Tag == db.Bills[2].Id);
                grid.CurrentCell = row.Cells[5];

                main.RefreshAllViews();

                // "Excluir" e "Editar" usam a linha atual: não pode voltar para a primeira conta
                Check.Equal(db.Bills[2].Id, (string)grid.CurrentRow.Tag);
                Check.Equal(5, grid.CurrentCell.ColumnIndex);
            }
        }
    }
}
