using System;
using System.IO;
using System.Windows.Forms;

namespace ContasAPagar
{
    // =========================================================================
    // STORAGE SERVICE
    // =========================================================================
    public static class StorageService
    {
        /// <summary>Pasta alternativa para testes. Null = pasta de dados do usuário.</summary>
        internal static string DataFolderOverride = null;

        /// <summary>Exibição de avisos, substituível nos testes.</summary>
        internal static Action<string, string, MessageBoxIcon> Notify = (text, title, icon) =>
            MessageBox.Show(text, title, MessageBoxButtons.OK, icon);

        public static string GetDataFolder()
        {
            string dir = DataFolderOverride ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ContasAPagarMae");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>
        /// Abre as contas. Lança DatabaseUnavailableException se o arquivo existir mas estiver
        /// inacessível: nesse caso o programa deve fechar, e não continuar com uma planilha vazia.
        /// </summary>
        public static AppDatabase Load()
        {
            LoadResult result = new DatabaseFile(GetDataFolder()).Load();

            if (result.RecoveredFrom != null)
            {
                Notify(
                    "O arquivo das contas estava com problema e foi recuperado de uma cópia de segurança de " +
                    result.RecoveredDate.ToString("dd/MM/yyyy 'às' HH:mm") + ".\n\n" +
                    "Confira se as últimas alterações estão na planilha." +
                    (result.DamagedCopy != null ? "\n\nO arquivo com problema foi guardado em:\n" + result.DamagedCopy : ""),
                    "Contas Recuperadas", MessageBoxIcon.Warning);
            }
            else if (result.DamagedCopy != null)
            {
                Notify(
                    "O arquivo das contas está com problema e não há cópia de segurança para recuperar. A planilha vai abrir vazia.\n\n" +
                    "O arquivo com problema foi guardado em:\n" + result.DamagedCopy,
                    "Aviso", MessageBoxIcon.Error);
            }

            if (result.RecoveredFrom != null || result.DamagedCopy != null || !File.Exists(new DatabaseFile(GetDataFolder()).MainPath))
                Save(result.Database);
            return result.Database;
        }

        public static void Save(AppDatabase db)
        {
            try
            {
                new DatabaseFile(GetDataFolder()).Save(db);
            }
            catch (Exception ex)
            {
                Notify("Erro ao salvar dados: " + ex.Message, "Erro", MessageBoxIcon.Error);
            }
        }
    }
}
