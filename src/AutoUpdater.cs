using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ContasAPagar
{
    // =========================================================================
    // GITHUB AUTO-UPDATER SERVICE
    // =========================================================================
    public static class AutoUpdater
    {
        private static bool running;

        public static async Task CheckAndPromptUpdate(Form parentForm)
        {
            if (running) return; // segundo clique enquanto a consulta anterior não terminou
            running = true;
            Cursor oldCursor = parentForm.Cursor;
            try
            {
                parentForm.Cursor = Cursors.WaitCursor;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                ReleaseInfo latest = await Task.Run(() => FetchLatestRelease());
                parentForm.Cursor = oldCursor;

                if (!ReleaseInfo.IsNewerVersion(AppInfo.Version, latest.VersionString))
                {
                    MessageBox.Show(
                        parentForm,
                        "Seu programa já está na versão mais recente! (v" + AppInfo.Version + ")\n\n" +
                        "Repositório GitHub: " + AppInfo.GitHubRepo,
                        "Programa Atualizado ✓",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                string msg = string.Format(
                    "Uma nova atualização foi encontrada no GitHub!\n\n" +
                    "Versão atual: v{0}\n" +
                    "Nova versão: v{1}\n\n" +
                    "{2}\n\n" +
                    "Deseja baixar e instalar a atualização automaticamente agora?\n" +
                    "(Suas contas cadastradas serão mantidas com total segurança!)",
                    AppInfo.Version,
                    latest.VersionString,
                    string.IsNullOrWhiteSpace(latest.ReleaseNotes) ? "Melhorias e correções de bugs." : latest.ReleaseNotes);

                var res = MessageBox.Show(parentForm, msg, "Nova Atualização Disponível!", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (res == DialogResult.Yes)
                {
                    await DownloadAndApplyUpdate(parentForm, latest);
                }
            }
            catch (Exception ex)
            {
                parentForm.Cursor = oldCursor;
                MessageBox.Show(
                    parentForm,
                    "Erro ao consultar atualizações no GitHub:\n" + ex.Message,
                    "Verificar Atualizações",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            finally
            {
                running = false;
            }
        }

        private static ReleaseInfo FetchLatestRelease()
        {
            try
            {
                string apiUrl = "https://api.github.com/repos/" + AppInfo.GitHubRepo + "/releases/latest";
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(apiUrl);
                req.UserAgent = "ContasAPagarMae-AutoUpdater/" + AppInfo.Version;
                req.Accept = "application/vnd.github.v3+json";
                req.Timeout = 10000;

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream json = resp.GetResponseStream())
                {
                    return ReleaseInfo.FromApi(json);
                }
            }
            catch
            {
                // Fallback direto via redirecionamento de release do GitHub (não consome cota de API e evita rate limit)
                return FetchLatestReleaseWebFallback();
            }
        }

        private static ReleaseInfo FetchLatestReleaseWebFallback()
        {
            string latestUrl = "https://github.com/" + AppInfo.GitHubRepo + "/releases/latest";
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(latestUrl);
            req.UserAgent = "ContasAPagarMae-AutoUpdater/" + AppInfo.Version;
            req.AllowAutoRedirect = false;
            req.Timeout = 10000;

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                return ReleaseInfo.FromRedirect(resp.Headers["Location"], AppInfo.GitHubRepo);
            }
        }

        private static async Task DownloadAndApplyUpdate(Form parentForm, ReleaseInfo release)
        {
            if (string.IsNullOrEmpty(release.DownloadUrl))
            {
                if (!string.IsNullOrEmpty(release.HtmlUrl))
                {
                    System.Diagnostics.Process.Start(release.HtmlUrl);
                }
                return;
            }

            Form progressModal = new Form
            {
                Text = "Baixando Atualização v" + release.VersionString + "...",
                Size = new Size(420, 150),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ControlBox = false,
                Font = new Font("Segoe UI", 10F)
            };

            Label lbl = new Label
            {
                Text = "Baixando nova versão do GitHub, aguarde...",
                Location = new Point(20, 22),
                AutoSize = true
            };
            ProgressBar pb = new ProgressBar
            {
                Location = new Point(20, 56),
                Size = new Size(365, 22),
                Style = ProgressBarStyle.Marquee
            };
            progressModal.Controls.Add(lbl);
            progressModal.Controls.Add(pb);
            // Bloqueia a janela principal para ninguém editar nem fechar no meio da troca
            parentForm.Enabled = false;
            progressModal.Show(parentForm);
            Action closeProgress = () =>
            {
                parentForm.Enabled = true;
                progressModal.Dispose();
            };

            try
            {
                string currentExe = Application.ExecutablePath;
                string appDir = Path.GetDirectoryName(currentExe) ?? StorageService.GetDataFolder();
                string workDir = Path.Combine(StorageService.GetDataFolder(), "UpdateStaging");
                if (Directory.Exists(workDir)) Directory.Delete(workDir, true);
                Directory.CreateDirectory(workDir);

                string downloadedFile = Path.Combine(workDir, release.IsZip ? "pacote.zip" : ReleaseInfo.ExeName);
                await Task.Run(() =>
                {
                    DownloadFile(release.DownloadUrl, downloadedFile);
                    release.VerifyDownload(downloadedFile);

                    string newExePath = release.IsZip ? ExtractExecutable(downloadedFile, workDir) : downloadedFile;
                    release.VerifyExecutable(newExePath);

                    ExecutableSwap.Replace(newExePath, currentExe);
                });
                InstallerForm.DeleteFileW(currentExe + ":Zone.Identifier");
                try { Directory.Delete(workDir, true); } catch { }

                closeProgress();

                MessageBox.Show(
                    parentForm,
                    "Download concluído! O aplicativo será reiniciado agora na nova versão v" + release.VersionString + ".",
                    "Atualização Concluída",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                SingleInstance.Release(); // senão a nova versão acharia que o programa já está aberto
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = currentExe,
                        WorkingDirectory = appDir,
                        UseShellExecute = true
                    });
                }
                catch (Exception)
                {
                    SingleInstance.TryAcquire(0);
                    ExecutableSwap.Rollback(currentExe);
                    throw;
                }

                Application.Exit();
            }
            catch (Exception ex)
            {
                closeProgress();
                MessageBox.Show(
                    parentForm,
                    "Não foi possível aplicar a atualização automática:\n" + ex.Message,
                    "Erro na Atualização",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static void DownloadFile(string url, string path)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "ContasAPagarMae-AutoUpdater";
            req.Timeout = 30000;
            req.ReadWriteTimeout = 60000;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream input = resp.GetResponseStream())
            using (FileStream output = File.Create(path))
            {
                input.CopyTo(output);
                // Uma conexão interrompida pode terminar a leitura sem erro
                if (resp.ContentLength >= 0 && output.Length != resp.ContentLength)
                    throw new IOException("O download foi interrompido. Tente novamente.");
            }
        }

        private static string ExtractExecutable(string zipPath, string workDir)
        {
            string extractDir = Path.Combine(workDir, "extracted");
            ZipFile.ExtractToDirectory(zipPath, extractDir);
            string[] exes = Directory.GetFiles(extractDir, "*.exe", SearchOption.AllDirectories);
            if (exes.Length == 0)
                throw new Exception("Nenhum arquivo .exe encontrado no pacote de atualização.");
            return exes[0];
        }
    }
}
