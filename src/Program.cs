using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

namespace ContasAPagar
{
    // =========================================================================
    // PROGRAM ENTRY POINT
    // =========================================================================
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                string oldFile = Application.ExecutablePath + ".old";
                if (File.Exists(oldFile)) File.Delete(oldFile);
                InstallerForm.DeleteFileW(Application.ExecutablePath + ":Zone.Identifier");
            }
            catch { }

            string exeName = Path.GetFileName(Application.ExecutablePath) ?? "";
            bool hasInstallFlag = args != null && args.Any(a =>
                string.Equals(a, "--install", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(a, "/install", StringComparison.OrdinalIgnoreCase));

            bool hasUninstallFlag = args != null && args.Any(a =>
                string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase));

            bool hasSelfTestFlag = args != null && args.Any(a =>
                string.Equals(a, "--self-test", StringComparison.OrdinalIgnoreCase));

            if (hasSelfTestFlag)
            {
                Environment.ExitCode = RunSelfTest();
                return;
            }

            if (hasUninstallFlag)
            {
                RunUninstall();
                return;
            }

            // If launched as instalador.exe (or with --install), run the friendly installer wizard!
            if (hasInstallFlag || exeName.IndexOf("instalador", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Application.Run(new InstallerForm());
                return;
            }

            Application.Run(new MainForm());
        }

        private static int RunSelfTest()
        {
            try
            {
                var bill = new BillDefinition
                {
                    Name = "Parcela Geladeira",
                    Category = "Casa / Moradia",
                    Amount = 250.50m,
                    DueDay = 15,
                    StartMonth = 11,
                    StartYear = 2026,
                    RecurrenceCount = 6
                };

                int inst;
                // Before start month -> false
                if (bill.AppliesToMonth(2026, 10, out inst))
                    throw new Exception("Should not apply before start month");

                // 1st month -> true, inst = 1
                if (!bill.AppliesToMonth(2026, 11, out inst) || inst != 1)
                    throw new Exception("Should apply to 1st month with installment 1");

                // 6th month (April 2027) -> true, inst = 6
                if (!bill.AppliesToMonth(2027, 4, out inst) || inst != 6)
                    throw new Exception("Should apply to 6th month with installment 6");

                // 7th month (May 2027) -> false
                if (bill.AppliesToMonth(2027, 5, out inst))
                    throw new Exception("Should not apply after RecurrenceCount months");

                // Due date check including February clamping
                var billDay31 = new BillDefinition { DueDay = 31, StartMonth = 1, StartYear = 2026, RecurrenceCount = 0 };
                DateTime febDue = billDay31.GetDueDateForMonth(2026, 2);
                if (febDue.Day != 28 || febDue.Month != 2)
                    throw new Exception("February due date clamping failed");

                // Version comparison check
                if (!AutoUpdater.IsNewerVersion("1.0.0", "1.0.1") || !AutoUpdater.IsNewerVersion("1.0.0", "1.1.0"))
                    throw new Exception("AutoUpdater version comparison failed");

                // Migração de banco antigo (sem pessoas): cria a pessoa principal e atribui as contas
                var legacyJson = "{\"Bills\":[{\"Id\":\"a1\",\"Name\":\"Luz\",\"Amount\":100,\"DueDay\":5,\"StartMonth\":1,\"StartYear\":2026,\"RecurrenceCount\":0,\"Active\":true}],\"Payments\":[]}";
                AppDatabase legacy;
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(legacyJson)))
                {
                    legacy = (AppDatabase)new DataContractJsonSerializer(typeof(AppDatabase)).ReadObject(ms);
                }
                legacy.EnsureIntegrity();
                if (legacy.People.Count != 1 || !legacy.People[0].IsMain)
                    throw new Exception("Legacy migration should create the main person");
                if (legacy.Bills[0].PersonId != Person.MainPersonId || legacy.Bills[0].IsVariableAmount)
                    throw new Exception("Legacy bills should belong to main person and be fixed-amount");

                // Round-trip das novas propriedades
                var other = new Person { Name = "Vó" };
                legacy.People.Add(other);
                legacy.Bills.Add(new BillDefinition { Name = "Água Vó", PersonId = other.Id, IsVariableAmount = true });
                AppDatabase roundTrip;
                using (var ms = new MemoryStream())
                {
                    var ser = new DataContractJsonSerializer(typeof(AppDatabase));
                    ser.WriteObject(ms, legacy);
                    ms.Position = 0;
                    roundTrip = (AppDatabase)ser.ReadObject(ms);
                }
                roundTrip.EnsureIntegrity();
                var water = roundTrip.Bills.First(b => b.Name == "Água Vó");
                if (water.PersonId != other.Id || !water.IsVariableAmount || roundTrip.People.Count != 2)
                    throw new Exception("Person / variable amount round-trip failed");

                // Instantiate forms to verify UI layout construction
                using (var mainForm = new MainForm())
                using (var dlg = new BillDialog(bill, 11, 2026, roundTrip.OrderedPeople(), other.Id))
                using (var peopleDlg = new PeopleManagerDialog(roundTrip))
                using (var instForm = new InstallerForm())
                {
                    mainForm.RefreshAllViews();
                }

                Console.WriteLine("SELF_TEST_OK");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SELF_TEST_FAILED: " + ex);
                return 1;
            }
        }

        private static void RunUninstall()
        {
            var res = MessageBox.Show(
                "Deseja desinstalar o aplicativo Contas a Pagar do computador?\n(Suas contas salvas continuarão preservadas por segurança).",
                "Desinstalar Contas a Pagar",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (res == DialogResult.Yes)
            {
                try
                {
                    string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Contas a Pagar.lnk");
                    if (File.Exists(desktopLnk)) File.Delete(desktopLnk);

                    string startLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Contas a Pagar.lnk");
                    if (File.Exists(startLnk)) File.Delete(startLnk);
                }
                catch { }

                MessageBox.Show("O aplicativo foi removido dos atalhos com sucesso.", "Desinstalado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
