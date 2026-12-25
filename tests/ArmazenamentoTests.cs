using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ContasAPagar.Tests
{
    public static class ArmazenamentoTests
    {
        // Formato gravado pelas versões 1.0.0 a 1.2.0 (sem pessoas nem valor variável)
        private const string LegacyJson =
            "{\"Bills\":[{\"Active\":true,\"Amount\":100.5,\"Category\":\"Luz\",\"DueDay\":5,\"Id\":\"a1\",\"Name\":\"Conta de Água\",\"Notes\":\"\",\"RecurrenceCount\":0,\"StartMonth\":1,\"StartYear\":2026}]," +
            "\"Payments\":[{\"BillId\":\"a1\",\"CustomAmount\":0,\"CustomNotes\":\"\",\"IsPaid\":true,\"Month\":2,\"PaidDateStr\":\"05\\/02\\/2026\",\"Year\":2026}]}";

        // Formato da versão 1.3.0
        private const string Json130 =
            "{\"Bills\":[{\"Active\":true,\"Amount\":80,\"Category\":\"Luz\",\"DueDay\":5,\"Id\":\"b1\",\"IsVariableAmount\":true,\"Name\":\"Luz\",\"Notes\":\"\",\"PersonId\":\"p1\",\"RecurrenceCount\":12,\"StartMonth\":11,\"StartYear\":2026}]," +
            "\"Payments\":[{\"BillId\":\"b1\",\"CustomAmount\":81.25,\"CustomNotes\":\"x\",\"IsPaid\":true,\"Month\":11,\"PaidDateStr\":\"05\\/11\\/2026\",\"Year\":2026}]," +
            "\"People\":[{\"Id\":\"principal\",\"Name\":\"Minha Casa\"},{\"Id\":\"p1\",\"Name\":\"Pessoa Teste\"}]}";

        private static AppDatabase WithBills(params string[] names)
        {
            var db = new AppDatabase();
            foreach (string n in names) db.Bills.Add(new BillDefinition { Name = n });
            return db;
        }

        private static string Names(AppDatabase db) { return string.Join(",", db.Bills.Select(b => b.Name).ToArray()); }

        [Test]
        public static void PrimeiroUsoCriaPlanilhaVazia(string folder)
        {
            var db = StorageService.Load();
            Check.Equal(0, db.Bills.Count);
            Check.True(File.Exists(new DatabaseFile(folder).MainPath), "arquivo criado");
        }

        [Test]
        public static void AbreArquivoDasVersoesAntigas(string folder)
        {
            File.WriteAllText(new DatabaseFile(folder).MainPath, LegacyJson, new UTF8Encoding(false));
            var db = StorageService.Load();
            var bill = db.Bills.Single();
            Check.Equal("Conta de Água", bill.Name);
            Check.Equal(100.5m, bill.Amount);
            Check.Equal(Person.MainPersonId, bill.PersonId);
            Check.True(!bill.IsVariableAmount, "conta antiga é de valor fixo");
            Check.Equal(1, db.People.Count);
            Check.True(db.FindPayment("a1", 2026, 2).IsPaid, "pagamento mantido");
        }

        [Test]
        public static void AbreERegravaArquivoDa130SemAlterar(string folder)
        {
            var file = new DatabaseFile(folder);
            File.WriteAllText(file.MainPath, Json130, new UTF8Encoding(false));
            StorageService.Save(StorageService.Load());
            Check.Equal(Json130, File.ReadAllText(file.MainPath), "formato no disco");
        }

        [Test]
        public static void SalvarGuardaVersaoAnteriorEBackupDoDia(string folder)
        {
            var file = new DatabaseFile(folder);
            file.Save(WithBills("A"));
            file.Save(WithBills("A", "B"));
            Check.Equal("A,B", Names(file.Load().Database));
            Check.Equal("A", Names(DatabaseFile.Parse(File.ReadAllBytes(file.PreviousPath))));
            Check.Equal("A,B", Names(DatabaseFile.Parse(File.ReadAllBytes(file.DailyBackupPath(DateTime.Now)))), "backup do dia acompanha");
            Check.True(!File.Exists(file.TempPath), "sem temporário");
        }

        [Test]
        public static void ArquivoDanificadoERecuperadoDaVersaoAnterior(string folder)
        {
            byte[] good = Encoding.UTF8.GetBytes(Json130);
            var damaged = new Dictionary<string, byte[]>
            {
                { "vazio", new byte[0] },
                { "zeros", new byte[500] },
                { "cortado", good.Take(good.Length / 2).ToArray() },
                { "null", Encoding.UTF8.GetBytes("null") },
                { "outro", Encoding.UTF8.GetBytes("{}") }
            };
            foreach (var item in damaged)
            {
                var file = new DatabaseFile(Path.Combine(folder, item.Key));
                file.Save(WithBills("A"));
                file.Save(WithBills("A", "B"));
                File.WriteAllBytes(file.MainPath, item.Value);

                LoadResult result = file.Load();
                Check.Equal("A", Names(result.Database), item.Key);
                Check.Equal(file.PreviousPath, result.RecoveredFrom);
                Check.True(File.ReadAllBytes(result.DamagedCopy).SequenceEqual(item.Value), "original preservado: " + item.Key);
            }
        }

        [Test]
        public static void SemVersaoAnteriorUsaOBackupMaisRecenteValido(string folder)
        {
            var file = new DatabaseFile(folder);
            file.Save(WithBills("antiga"));
            Directory.GetFiles(file.BackupFolder).ToList().ForEach(File.Delete);
            File.Copy(file.MainPath, file.DailyBackupPath(new DateTime(2026, 9, 30)));
            file.Save(WithBills("nova"));
            File.Copy(file.MainPath, file.DailyBackupPath(new DateTime(2026, 10, 1)));
            File.WriteAllText(file.DailyBackupPath(new DateTime(2026, 10, 2)), "{\"Bills\":[");
            File.Delete(file.DailyBackupPath(DateTime.Now));
            File.Delete(file.PreviousPath);
            File.WriteAllText(file.MainPath, "lixo");
            Check.Equal("nova", Names(file.Load().Database));
        }

        [Test]
        public static void GravacaoInterrompidaRecuperaDoTemporario(string folder)
        {
            var file = new DatabaseFile(folder);
            file.Save(WithBills("A"));
            File.Move(file.MainPath, file.PreviousPath);
            File.WriteAllText(file.TempPath, Json130);
            Check.Equal("Luz", Names(file.Load().Database));

            File.WriteAllText(file.TempPath, Json130.Substring(0, 60));
            Check.Equal("A", Names(file.Load().Database), "temporário incompleto é ignorado");
        }

        [Test]
        public static void TemporarioIncompletoNaoAtrapalhaArquivoBom(string folder)
        {
            var file = new DatabaseFile(folder);
            file.Save(WithBills("A"));
            File.WriteAllText(file.TempPath, "{\"Bi");
            var result = file.Load();
            Check.Equal("A", Names(result.Database));
            Check.Equal(null, result.RecoveredFrom);
        }

        [Test]
        public static void RecuperacaoAvisaERegrava(string folder)
        {
            var file = new DatabaseFile(folder);
            file.Save(WithBills("A"));
            file.Save(WithBills("A", "B"));
            File.WriteAllText(file.MainPath, "lixo");
            int warnings = 0;
            StorageService.Notify = (text, title, icon) => warnings++;
            StorageService.Load();
            Check.Equal(1, warnings);
            StorageService.Load();
            Check.Equal(1, warnings, "segunda abertura já é normal");
            Check.Equal("A", Names(DatabaseFile.Parse(File.ReadAllBytes(file.PreviousPath))), "cópia boa não é trocada pela danificada");
        }

        [Test]
        public static void SemCopiaAbreVaziaMasGuardaOOriginal(string folder)
        {
            var file = new DatabaseFile(folder);
            File.WriteAllText(file.MainPath, "conteúdo ilegível");
            int warnings = 0;
            StorageService.Notify = (text, title, icon) => warnings++;
            Check.Equal(0, StorageService.Load().Bills.Count);
            Check.Equal(1, warnings);
            string kept = Directory.GetFiles(folder, "contas_dados.danificado-*.json").Single();
            Check.Equal("conteúdo ilegível", File.ReadAllText(kept));
        }

        [Test]
        public static void ArquivoBloqueadoNaoViraPlanilhaVazia(string folder)
        {
            var file = new DatabaseFile(folder);
            file.Save(WithBills("A"));
            using (new FileStream(file.MainPath, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Check.Throws<DatabaseUnavailableException>(() => StorageService.Load());
            }
            Check.Equal("A", Names(StorageService.Load()));
        }

        [Test]
        public static void FalhaAoSalvarAvisaEMantemOArquivo(string folder)
        {
            var file = new DatabaseFile(folder);
            file.Save(WithBills("A"));
            string message = null;
            StorageService.Notify = (text, title, icon) => message = text;
            using (new FileStream(file.MainPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                StorageService.Save(WithBills("A", "B"));
            }
            Check.True(message != null && message.StartsWith("Erro ao salvar"), "avisou");
            Check.Equal("A", Names(file.Load().Database));
        }

        [Test]
        public static void ItensNulosNaoDescartamOResto()
        {
            var db = DatabaseFile.Parse(Encoding.UTF8.GetBytes(
                "{\"Bills\":[null,{\"Name\":\"Luz\",\"Active\":true}],\"Payments\":[null],\"People\":[null]}"));
            Check.Equal("Luz", db.Bills.Single().Name);
            Check.True(!string.IsNullOrEmpty(db.Bills[0].Id), "ganha identificador");
            Check.Equal(0, db.Payments.Count);
        }
    }
}
