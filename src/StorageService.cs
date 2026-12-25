using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;

namespace ContasAPagar
{
    // =========================================================================
    // STORAGE SERVICE
    // =========================================================================
    public static class StorageService
    {
        public static readonly string AppVersion = "1.3.0";
        public static readonly string GitHubRepo = "BrenoSGTO/app-contas-a-pagar-mae";

        public static string GetDataFolder()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string dir = Path.Combine(appData, "ContasAPagarMae");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return dir;
        }

        public static string GetDatabasePath()
        {
            return Path.Combine(GetDataFolder(), "contas_dados.json");
        }

        public static string GetBackupFolder()
        {
            string dir = Path.Combine(GetDataFolder(), "Backups");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return dir;
        }

        public static AppDatabase Load()
        {
            string path = GetDatabasePath();
            if (!File.Exists(path))
            {
                var db = new AppDatabase();
                Save(db);
                return db;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                using (var ms = new MemoryStream(bytes))
                {
                    var ser = new DataContractJsonSerializer(typeof(AppDatabase));
                    var loaded = (AppDatabase)ser.ReadObject(ms);
                    if (loaded == null) return new AppDatabase();
                    loaded.EnsureIntegrity();
                    return loaded;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Aviso ao ler banco de dados: " + ex.Message, "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return new AppDatabase();
            }
        }

        public static void Save(AppDatabase db)
        {
            try
            {
                string path = GetDatabasePath();
                using (var ms = new MemoryStream())
                {
                    var ser = new DataContractJsonSerializer(typeof(AppDatabase));
                    ser.WriteObject(ms, db);
                    File.WriteAllBytes(path, ms.ToArray());
                }

                // Daily automatic backup
                string backupFile = Path.Combine(GetBackupFolder(), "contas_backup_" + DateTime.Now.ToString("yyyy-MM-dd") + ".json");
                if (!File.Exists(backupFile))
                {
                    File.Copy(path, backupFile, true);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar dados: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
