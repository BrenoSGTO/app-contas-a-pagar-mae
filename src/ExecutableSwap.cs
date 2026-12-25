using System;
using System.IO;

namespace ContasAPagar
{
    /// <summary>
    /// Troca do .exe instalado. O Windows permite renomear um .exe em execução, então a versão
    /// anterior fica guardada como ".old" até a nova abrir com sucesso.
    /// </summary>
    public static class ExecutableSwap
    {
        public static string BackupPath(string target) { return target + ".old"; }

        /// <summary>
        /// Coloca source no lugar de target. Se algo falhar, target continua sendo a versão anterior.
        /// </summary>
        public static void Replace(string source, string target)
        {
            // Copia primeiro para o lado do destino: disco cheio ou bloqueio falham aqui, sem tocar no programa atual
            string incoming = target + ".new";
            try
            {
                FileRetry.Run(() => File.Copy(source, incoming, true));
                File.SetAttributes(incoming, FileAttributes.Normal);

                if (!File.Exists(target))
                {
                    FileRetry.Run(() => File.Move(incoming, target));
                    return;
                }

                string backup = BackupPath(target);
                if (File.Exists(backup)) FileRetry.Run(() => DeleteFile(backup));
                FileRetry.Run(() => File.Move(target, backup));
                try
                {
                    FileRetry.Run(() => File.Move(incoming, target));
                }
                catch
                {
                    FileRetry.Run(() => File.Move(backup, target));
                    throw;
                }
            }
            finally
            {
                TryDelete(incoming);
            }
        }

        /// <summary>Volta para a versão guardada em ".old". Retorna false se não houver ou não for possível.</summary>
        public static bool Rollback(string target)
        {
            string backup = BackupPath(target);
            string failed = target + ".failed";
            if (!File.Exists(backup)) return false;
            try
            {
                if (File.Exists(failed)) DeleteFile(failed);
                if (File.Exists(target)) FileRetry.Run(() => File.Move(target, failed));
                try
                {
                    FileRetry.Run(() => File.Move(backup, target));
                }
                catch
                {
                    if (File.Exists(failed)) File.Move(failed, target);
                    throw;
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Remove sobras de atualizações. Chamar só depois que o programa abriu.</summary>
        public static void CleanUp(string target)
        {
            TryDelete(BackupPath(target));
            TryDelete(target + ".new");
            TryDelete(target + ".failed");
            try
            {
                // Nome usado pelo instalador até a versão 1.3.0
                foreach (string file in Directory.GetFiles(Path.GetDirectoryName(target), Path.GetFileName(target) + ".old.*"))
                    TryDelete(file);
            }
            catch (Exception) { }
        }

        private static void DeleteFile(string path)
        {
            File.SetAttributes(path, FileAttributes.Normal);
            File.Delete(path);
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) DeleteFile(path);
            }
            catch (Exception) { }
        }
    }
}
