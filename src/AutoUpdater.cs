using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ContasAPagar
{
    // =========================================================================
    // GITHUB AUTO-UPDATER SERVICE
    // =========================================================================
    public static class AutoUpdater
    {
        public class ReleaseInfo
        {
            public string TagName;
            public string VersionString;
            public string DownloadUrl;
            public string AssetName;
            public string ReleaseNotes;
            public string HtmlUrl;
        }

        public static async Task CheckAndPromptUpdate(Form parentForm, bool silentIfUpToDate = false)
        {
            Cursor oldCursor = parentForm.Cursor;
            try
            {
                parentForm.Cursor = Cursors.WaitCursor;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                ReleaseInfo latest = await Task.Run(() => FetchLatestRelease());
                parentForm.Cursor = oldCursor;

                if (latest == null || string.IsNullOrEmpty(latest.VersionString))
                {
                    if (!silentIfUpToDate)
                    {
                        MessageBox.Show(
                            parentForm,
                            "Não foi possível verificar atualizações no momento ou ainda não há versões publicadas no GitHub.",
                            "Verificar Atualizações",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    return;
                }

                bool isNewer = IsNewerVersion(StorageService.AppVersion, latest.VersionString);
                if (!isNewer)
                {
                    if (!silentIfUpToDate)
                    {
                        MessageBox.Show(
                            parentForm,
                            "Seu programa já está na versão mais recente! (v" + StorageService.AppVersion + ")\n\n" +
                            "Repositório GitHub: " + StorageService.GitHubRepo,
                            "Programa Atualizado ✓",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    return;
                }

                string msg = string.Format(
                    "Uma nova atualização foi encontrada no GitHub!\n\n" +
                    "Versão atual: v{0}\n" +
                    "Nova versão: v{1}\n\n" +
                    "{2}\n\n" +
                    "Deseja baixar e instalar a atualização automaticamente agora?\n" +
                    "(Suas contas cadastradas serão mantidas com total segurança!)",
                    StorageService.AppVersion,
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
                if (!silentIfUpToDate)
                {
                    MessageBox.Show(
                        parentForm,
                        "Erro ao consultar atualizações no GitHub:\n" + ex.Message,
                        "Verificar Atualizações",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }
        }

        private static ReleaseInfo FetchLatestRelease()
        {
            try
            {
                string apiUrl = "https://api.github.com/repos/" + StorageService.GitHubRepo + "/releases/latest";
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(apiUrl);
                req.UserAgent = "ContasAPagarMae-AutoUpdater/" + StorageService.AppVersion;
                req.Accept = "application/vnd.github.v3+json";
                req.Timeout = 10000;

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string json = reader.ReadToEnd();
                    string tag = ExtractJsonValue(json, "tag_name");
                    string body = ExtractJsonValue(json, "body");
                    string htmlUrl = ExtractJsonValue(json, "html_url");

                    // Find browser_download_url for .exe or .zip
                    var matches = Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"");
                    string bestUrl = null;
                    string bestName = null;

                    foreach (Match m in matches)
                    {
                        string url = m.Groups[1].Value;
                        if (url.EndsWith("ContasAPagar.exe", StringComparison.OrdinalIgnoreCase))
                        {
                            bestUrl = url;
                            bestName = Path.GetFileName(new Uri(url).LocalPath);
                            break;
                        }
                        if (url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && bestUrl == null)
                        {
                            bestUrl = url;
                            bestName = Path.GetFileName(new Uri(url).LocalPath);
                        }
                    }

                    string cleanVer = (tag ?? "").Trim().TrimStart('v', 'V');
                    return new ReleaseInfo
                    {
                        TagName = tag,
                        VersionString = cleanVer,
                        DownloadUrl = bestUrl,
                        AssetName = bestName,
                        ReleaseNotes = UnescapeJson(body),
                        HtmlUrl = htmlUrl
                    };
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
            string latestUrl = "https://github.com/" + StorageService.GitHubRepo + "/releases/latest";
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(latestUrl);
            req.UserAgent = "ContasAPagarMae-AutoUpdater/" + StorageService.AppVersion;
            req.AllowAutoRedirect = false;
            req.Timeout = 10000;

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                string location = resp.Headers["Location"];
                if (string.IsNullOrEmpty(location))
                {
                    throw new Exception("Não foi possível obter a versão mais recente via GitHub.");
                }

                string tag = location.Substring(location.LastIndexOf('/') + 1);
                string cleanVer = tag.Trim().TrimStart('v', 'V');
                string downloadUrl = "https://github.com/" + StorageService.GitHubRepo + "/releases/latest/download/ContasAPagar.exe";

                return new ReleaseInfo
                {
                    TagName = tag,
                    VersionString = cleanVer,
                    DownloadUrl = downloadUrl,
                    AssetName = "ContasAPagar.exe",
                    ReleaseNotes = "Atualização automática obtida via GitHub Releases.",
                    HtmlUrl = location
                };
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
            progressModal.Show(parentForm);

            try
            {
                string currentExe = Application.ExecutablePath;
                string appDir = Path.GetDirectoryName(currentExe) ?? StorageService.GetDataFolder();
                string workDir = Path.Combine(StorageService.GetDataFolder(), "UpdateStaging");
                if (Directory.Exists(workDir)) Directory.Delete(workDir, true);
                Directory.CreateDirectory(workDir);

                string downloadedFile = Path.Combine(workDir, release.AssetName ?? "update_pkg.exe");

                await Task.Run(() =>
                {
                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "ContasAPagarMae-AutoUpdater");
                        wc.DownloadFile(release.DownloadUrl, downloadedFile);
                    }
                });

                string newExePath = downloadedFile;
                if (downloadedFile.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    string extractDir = Path.Combine(workDir, "extracted");
                    ZipFile.ExtractToDirectory(downloadedFile, extractDir);
                    string[] exes = Directory.GetFiles(extractDir, "*.exe", SearchOption.AllDirectories);
                    if (exes.Length == 0)
                        throw new Exception("Nenhum arquivo .exe encontrado no pacote de atualização.");
                    newExePath = exes[0];
                }

                // Native Windows in-place rename (Windows allows renaming a running .exe and placing the new one in its place without any .bat script!)
                string backupExe = currentExe + ".old";
                if (File.Exists(backupExe))
                {
                    try { File.Delete(backupExe); } catch { }
                }

                File.Move(currentExe, backupExe);
                File.Copy(newExePath, currentExe, true);
                try { InstallerForm.DeleteFileW(currentExe + ":Zone.Identifier"); } catch { }

                progressModal.Close();

                MessageBox.Show(
                    parentForm,
                    "Download concluído! O aplicativo será reiniciado agora na nova versão v" + release.VersionString + ".",
                    "Atualização Concluída",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = currentExe,
                    WorkingDirectory = appDir,
                    UseShellExecute = true
                });

                Application.Exit();
            }
            catch (Exception ex)
            {
                progressModal.Close();
                MessageBox.Show(
                    parentForm,
                    "Não foi possível aplicar a atualização automática:\n" + ex.Message,
                    "Erro na Atualização",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        public static bool IsNewerVersion(string currentVer, string remoteVer)
        {
            try
            {
                Version v1 = new Version(NormalizeVer(currentVer));
                Version v2 = new Version(NormalizeVer(remoteVer));
                return v2 > v1;
            }
            catch
            {
                return !string.Equals(currentVer, remoteVer, StringComparison.OrdinalIgnoreCase);
            }
        }

        private static string NormalizeVer(string v)
        {
            string clean = Regex.Replace(v ?? "1.0.0", @"[^0-9\.]", "");
            string[] parts = clean.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1) return parts[0] + ".0.0";
            if (parts.Length == 2) return parts[0] + "." + parts[1] + ".0";
            return string.Join(".", parts.Take(4));
        }

        private static string ExtractJsonValue(string json, string key)
        {
            var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:\\\\\"|[^\"])*)\"");
            return m.Success ? m.Groups[1].Value : "";
        }

        private static string UnescapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\r\\n", "\n").Replace("\\n", "\n").Replace("\\\"", "\"").Replace("\\\\", "\\");
        }
    }
}
