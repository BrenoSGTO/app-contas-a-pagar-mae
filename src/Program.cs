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

            string exeName = Path.GetFileName(Application.ExecutablePath) ?? "";
            bool hasInstallFlag = args != null && args.Any(a =>
                string.Equals(a, "--install", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(a, "/install", StringComparison.OrdinalIgnoreCase));

            bool hasUninstallFlag = args != null && args.Any(a =>
                string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase));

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

            RunMainForm();
        }

        private static void RunMainForm()
        {
            if (!SingleInstance.TryAcquire(0))
            {
                if (SingleInstance.ActivateOther()) return;
                // Sem janela visível: o outro processo pode estar terminando de fechar
                if (!SingleInstance.TryAcquire(5000))
                {
                    MessageBox.Show("O programa Contas a Pagar já está aberto.", "Contas a Pagar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            string exePath = Application.ExecutablePath;
            MainForm form;
            try
            {
                form = new MainForm();
            }
            catch (DatabaseUnavailableException ex)
            {
                MessageBox.Show(
                    ex.Message + "\n\n" +
                    "O programa vai fechar para não correr o risco de apagar as contas. Nada foi perdido: " +
                    "feche outros programas ou reinicie o computador e tente abrir de novo.\n\n" +
                    "Detalhe: " + (ex.InnerException ?? ex).Message,
                    "Contas a Pagar", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (Exception ex)
            {
                // Primeira abertura depois de atualizar e a tela não abriu: volta para a versão anterior
                if (!ExecutableSwap.Rollback(exePath)) throw;
                MessageBox.Show(
                    "A nova versão não conseguiu abrir. O programa vai voltar para a versão anterior.\n\nDetalhe: " + ex.Message,
                    "Contas a Pagar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                SingleInstance.Release();
                System.Diagnostics.Process.Start(exePath);
                return;
            }

            form.Shown += (s, e) =>
            {
                ExecutableSwap.CleanUp(exePath);
                InstallerForm.DeleteFileW(exePath + ":Zone.Identifier");
            };
            Application.Run(form);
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
