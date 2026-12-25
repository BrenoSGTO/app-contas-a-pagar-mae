using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;

namespace ContasAPagar
{
    /// <summary>
    /// O arquivo de contas existe (ou deveria existir), mas não pôde ser lido nem preservado.
    /// O programa não pode continuar com uma planilha vazia, porque o próximo salvamento apagaria as contas.
    /// </summary>
    public class DatabaseUnavailableException : Exception
    {
        public DatabaseUnavailableException(string message, Exception inner) : base(message, inner) { }
    }

    public class LoadResult
    {
        public AppDatabase Database;
        /// <summary>Cópia usada na recuperação, ou null se o arquivo principal foi lido normalmente.</summary>
        public string RecoveredFrom;
        public DateTime RecoveredDate;
        /// <summary>Para onde foi movido o arquivo danificado, ou null.</summary>
        public string DamagedCopy;
    }

    /// <summary>
    /// Leitura e gravação do arquivo de contas em uma pasta, sem interface.
    /// Arquivos: contas_dados.json (principal), .tmp (gravação em andamento), .bak (versão anterior)
    /// e Backups\contas_backup_AAAA-MM-DD.json (última gravação de cada dia).
    /// </summary>
    public class DatabaseFile
    {
        private readonly string folder;

        public DatabaseFile(string folder)
        {
            this.folder = folder;
        }

        public string MainPath { get { return Path.Combine(folder, "contas_dados.json"); } }
        public string TempPath { get { return MainPath + ".tmp"; } }
        public string PreviousPath { get { return MainPath + ".bak"; } }
        public string BackupFolder { get { return Path.Combine(folder, "Backups"); } }

        public string DailyBackupPath(DateTime day)
        {
            return Path.Combine(BackupFolder, "contas_backup_" + day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + ".json");
        }

        // -----------------------------------------------------------------
        // LEITURA
        // -----------------------------------------------------------------
        public LoadResult Load()
        {
            Directory.CreateDirectory(folder);

            bool mainExists = File.Exists(MainPath);
            if (mainExists)
            {
                AppDatabase db = Parse(ReadBytes(MainPath));
                if (db != null) return new LoadResult { Database = db };
            }

            // Arquivo principal ausente ou danificado: guarda o original antes de qualquer gravação
            var result = new LoadResult();
            if (mainExists) result.DamagedCopy = PreserveDamagedFile();

            AppDatabase firstEmpty = null;
            string firstEmptyPath = null;
            foreach (string candidate in RecoveryCandidates())
            {
                AppDatabase db;
                try { db = Parse(ReadBytes(candidate)); }
                catch (DatabaseUnavailableException) { continue; } // tenta a próxima cópia
                if (db == null) continue;
                if (db.Bills.Count > 0)
                {
                    return UseRecovered(result, db, candidate);
                }
                if (firstEmpty == null)
                {
                    firstEmpty = db;
                    firstEmptyPath = candidate;
                }
            }
            if (firstEmpty != null) return UseRecovered(result, firstEmpty, firstEmptyPath);

            result.Database = new AppDatabase();
            return result;
        }

        private static LoadResult UseRecovered(LoadResult result, AppDatabase db, string path)
        {
            result.Database = db;
            result.RecoveredFrom = path;
            result.RecoveredDate = File.GetLastWriteTime(path);
            return result;
        }

        /// <summary>Cópias conhecidas, da mais nova para a mais antiga.</summary>
        private IEnumerable<string> RecoveryCandidates()
        {
            // O .tmp só sobra quando uma gravação não terminou; se estiver completo, é o mais recente
            if (File.Exists(TempPath)) yield return TempPath;
            if (File.Exists(PreviousPath)) yield return PreviousPath;
            if (!Directory.Exists(BackupFolder)) yield break;
            foreach (string file in Directory.GetFiles(BackupFolder, "contas_backup_*.json")
                .OrderByDescending(f => Path.GetFileName(f), StringComparer.Ordinal))
            {
                yield return file;
            }
        }

        private string PreserveDamagedFile()
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", System.Globalization.CultureInfo.InvariantCulture);
            string target = Path.Combine(folder, "contas_dados.danificado-" + stamp + ".json");
            try
            {
                FileRetry.Run(() => File.Move(MainPath, target));
                return target;
            }
            catch (Exception ex)
            {
                throw new DatabaseUnavailableException("Não foi possível guardar o arquivo de contas danificado.", ex);
            }
        }

        /// <summary>Lê o arquivo, insistindo se outro programa (antivírus, backup) o estiver usando.</summary>
        private static byte[] ReadBytes(string path)
        {
            try
            {
                byte[] bytes = null;
                FileRetry.Run(() =>
                {
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var ms = new MemoryStream())
                    {
                        fs.CopyTo(ms);
                        bytes = ms.ToArray();
                    }
                });
                return bytes;
            }
            catch (Exception ex)
            {
                throw new DatabaseUnavailableException("Não foi possível ler o arquivo \"" + Path.GetFileName(path) + "\".", ex);
            }
        }

        /// <summary>Interpreta o conteúdo. Retorna null se não for um arquivo de contas válido.</summary>
        public static AppDatabase Parse(byte[] bytes)
        {
            try
            {
                using (var ms = new MemoryStream(bytes))
                {
                    var db = (AppDatabase)new DataContractJsonSerializer(typeof(AppDatabase)).ReadObject(ms);
                    // Todas as versões gravam a lista de contas, mesmo vazia
                    if (db == null || db.Bills == null) return null;
                    db.EnsureIntegrity();
                    return db;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        // -----------------------------------------------------------------
        // GRAVAÇÃO
        // -----------------------------------------------------------------
        /// <summary>
        /// Grava em arquivo temporário e só então troca pelo principal. Uma queda de energia
        /// deixa o arquivo antigo ou o novo, nunca um pela metade. Lança exceção se falhar.
        /// </summary>
        public void Save(AppDatabase db)
        {
            Directory.CreateDirectory(folder);

            byte[] bytes;
            using (var ms = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(AppDatabase)).WriteObject(ms, db);
                bytes = ms.ToArray();
            }

            WriteAndSwap(bytes, MainPath, TempPath, PreviousPath);
            SaveDailyBackup(bytes);
        }

        private void SaveDailyBackup(byte[] bytes)
        {
            try
            {
                Directory.CreateDirectory(BackupFolder);
                string path = DailyBackupPath(DateTime.Now);
                WriteAndSwap(bytes, path, path + ".tmp", null);
            }
            catch (Exception)
            {
                // As contas já foram salvas no arquivo principal; a cópia do dia é refeita no próximo salvamento
            }
        }

        private static void WriteAndSwap(byte[] bytes, string path, string tempPath, string previousPath)
        {
            FileRetry.Run(() =>
            {
                using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true);
                }
            });

            try
            {
                FileRetry.Run(() =>
                {
                    if (File.Exists(path)) File.Replace(tempPath, path, previousPath, true);
                    else File.Move(tempPath, path);
                });
            }
            catch (IOException)
            {
                // Algumas pastas de rede não aceitam a troca atômica. O .tmp completo só é
                // apagado no fim: se a cópia for interrompida, a próxima abertura recupera dele.
                if (!File.Exists(tempPath)) throw;
                if (previousPath != null && File.Exists(path)) File.Copy(path, previousPath, true);
                File.Copy(tempPath, path, true);
                File.Delete(tempPath);
            }
        }
    }
}
