using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ContasAPagar
{
    // =========================================================================
    // INSTALLER MODE (When launched as instalador.exe or with --install)
    // =========================================================================
    public class InstallerForm : Form
    {
        private Label lblStatus;
        private ProgressBar progressBar;
        private Button btnInstall;
        private Button btnClose;
        private CheckBox chkDesktopShortcut;
        private CheckBox chkStartMenuShortcut;
        private CheckBox chkLaunchAfter;

        public InstallerForm()
        {
            Text = "Instalador - Contas a Pagar da Mãe (v" + StorageService.AppVersion + ")";
            Size = new Size(540, 390);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.FromArgb(248, 250, 252);
            Font = new Font("Segoe UI", 10F);
            Icon = AppIconBuilder.CreateAppIcon();

            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                BackColor = Color.FromArgb(15, 23, 42)
            };
            header.Paint += (s, e) =>
            {
                using (LinearGradientBrush br = new LinearGradientBrush(
                    header.ClientRectangle,
                    Color.FromArgb(15, 23, 42),
                    Color.FromArgb(30, 41, 59),
                    0f))
                {
                    e.Graphics.FillRectangle(br, header.ClientRectangle);
                }
                using (SolidBrush lineBrush = new SolidBrush(Color.FromArgb(16, 185, 129)))
                {
                    e.Graphics.FillRectangle(lineBrush, 0, header.Height - 3, header.Width, 3);
                }
            };

            PictureBox pic = new PictureBox
            {
                Image = AppIconBuilder.CreateIconBitmap(56),
                Size = new Size(56, 56),
                Location = new Point(22, 17),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Transparent
            };
            header.Controls.Add(pic);

            Label lblTitle = new Label
            {
                Text = "Contas a Pagar - Planilha Fácil",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(92, 18),
                BackColor = Color.Transparent
            };
            header.Controls.Add(lblTitle);

            Label lblSub = new Label
            {
                Text = "Instalador oficial para o computador (Versão " + StorageService.AppVersion + ")",
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9.5F),
                AutoSize = true,
                Location = new Point(94, 50),
                BackColor = Color.Transparent
            };
            header.Controls.Add(lblSub);
            Controls.Add(header);

            Label lblDesc = new Label
            {
                Text = "Este assistente vai instalar o aplicativo Contas a Pagar no seu computador e criar um atalho na sua Área de Trabalho para facilitar o acesso diário.",
                Location = new Point(24, 108),
                Size = new Size(480, 48),
                ForeColor = Color.FromArgb(51, 65, 85),
                Font = new Font("Segoe UI", 10F)
            };
            Controls.Add(lblDesc);

            chkDesktopShortcut = new CheckBox
            {
                Text = "Criar atalho na Área de Trabalho (Recomendado)",
                Checked = true,
                AutoSize = true,
                Location = new Point(28, 165),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59)
            };
            Controls.Add(chkDesktopShortcut);

            chkStartMenuShortcut = new CheckBox
            {
                Text = "Criar atalho no Menu Iniciar do Windows",
                Checked = true,
                AutoSize = true,
                Location = new Point(28, 195),
                ForeColor = Color.FromArgb(30, 41, 59)
            };
            Controls.Add(chkStartMenuShortcut);

            chkLaunchAfter = new CheckBox
            {
                Text = "Abrir o programa automaticamente ao concluir",
                Checked = true,
                AutoSize = true,
                Location = new Point(28, 225),
                ForeColor = Color.FromArgb(30, 41, 59)
            };
            Controls.Add(chkLaunchAfter);

            lblStatus = new Label
            {
                Text = "Pronto para instalar.",
                Location = new Point(24, 262),
                Size = new Size(480, 22),
                ForeColor = Color.FromArgb(71, 85, 105),
                Font = new Font("Segoe UI", 9.5F)
            };
            Controls.Add(lblStatus);

            progressBar = new ProgressBar
            {
                Location = new Point(24, 286),
                Size = new Size(476, 12),
                Value = 0
            };
            Controls.Add(progressBar);

            btnInstall = new Button
            {
                Text = "Instalar Agora",
                Size = new Size(170, 40),
                Location = new Point(195, 308),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnInstall.FlatAppearance.BorderSize = 0;
            btnInstall.Click += BtnInstall_Click;
            Controls.Add(btnInstall);

            btnClose = new Button
            {
                Text = "Cancelar",
                Size = new Size(120, 40),
                Location = new Point(380, 308),
                BackColor = Color.FromArgb(226, 232, 240),
                ForeColor = Color.FromArgb(51, 65, 85),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F),
                Cursor = Cursors.Hand
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => Close();
            Controls.Add(btnClose);
        }

        private async void BtnInstall_Click(object sender, EventArgs e)
        {
            btnInstall.Enabled = false;
            chkDesktopShortcut.Enabled = false;
            chkStartMenuShortcut.Enabled = false;
            chkLaunchAfter.Enabled = false;

            try
            {
                lblStatus.Text = "Preparando pasta de instalação...";
                progressBar.Value = 20;
                await Task.Delay(250);

                string installDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs",
                    "ContasAPagarMae");

                if (!Directory.Exists(installDir))
                    Directory.CreateDirectory(installDir);

                string currentExe = Application.ExecutablePath;
                string targetExe = Path.Combine(installDir, "ContasAPagar.exe");

                lblStatus.Text = "Copiando arquivos do aplicativo...";
                progressBar.Value = 50;
                await Task.Delay(250);

                if (!string.Equals(Path.GetFullPath(currentExe), Path.GetFullPath(targetExe), StringComparison.OrdinalIgnoreCase))
                {
                    // Fechar qualquer instância de ContasAPagar em execução para não travar o arquivo
                    try
                    {
                        int currentPid = System.Diagnostics.Process.GetCurrentProcess().Id;
                        foreach (var p in System.Diagnostics.Process.GetProcessesByName("ContasAPagar"))
                        {
                            if (p.Id != currentPid)
                            {
                                try
                                {
                                    p.CloseMainWindow();
                                    if (!p.WaitForExit(1500))
                                    {
                                        p.Kill();
                                        p.WaitForExit(1000);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }

                    // Remover atributo ReadOnly caso exista
                    if (File.Exists(targetExe))
                    {
                        try { File.SetAttributes(targetExe, FileAttributes.Normal); } catch { }
                    }

                    // Cópia resiliente com fallback de renomeação caso o Windows mantenha o arquivo em uso
                    bool copied = false;
                    for (int attempt = 0; attempt < 3 && !copied; attempt++)
                    {
                        try
                        {
                            File.Copy(currentExe, targetExe, true);
                            copied = true;
                        }
                        catch (Exception)
                        {
                            if (attempt < 2)
                            {
                                try
                                {
                                    string tempOld = targetExe + ".old." + Guid.NewGuid().ToString("N");
                                    File.Move(targetExe, tempOld);
                                    File.Copy(currentExe, targetExe, true);
                                    copied = true;
                                    try { File.Delete(tempOld); } catch { }
                                }
                                catch
                                {
                                    System.Threading.Thread.Sleep(500);
                                }
                            }
                            else
                            {
                                throw;
                            }
                        }
                    }
                }

                // Clear Mark-of-the-Web (Zone.Identifier) on the installed exe so Windows never prompts again
                try
                {
                    DeleteFileW(targetExe + ":Zone.Identifier");
                    DeleteFileW(currentExe + ":Zone.Identifier");
                }
                catch { }

                // Save an .ico file in installDir for shortcut icon if needed
                if (chkDesktopShortcut.Checked)
                {
                    lblStatus.Text = "Criando atalho na Área de Trabalho...";
                    progressBar.Value = 75;
                    await Task.Delay(200);
                    string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    CreateShortcut(Path.Combine(desktopDir, "Contas a Pagar.lnk"), targetExe, installDir, "Controle de Contas Recorrentes");
                }

                if (chkStartMenuShortcut.Checked)
                {
                    lblStatus.Text = "Criando atalho no Menu Iniciar...";
                    progressBar.Value = 90;
                    await Task.Delay(150);
                    string startMenuDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                    CreateShortcut(Path.Combine(startMenuDir, "Contas a Pagar.lnk"), targetExe, installDir, "Controle de Contas Recorrentes");
                }

                progressBar.Value = 100;
                lblStatus.Text = "Instalação concluída com sucesso!";
                lblStatus.ForeColor = Color.FromArgb(16, 185, 129);

                MessageBox.Show(
                    "O aplicativo 'Contas a Pagar' foi instalado com sucesso!\n\n" +
                    "Um atalho foi colocado na sua Área de Trabalho para você abrir sempre que quiser.",
                    "Instalação Concluída",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                if (chkLaunchAfter.Checked)
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = targetExe,
                        WorkingDirectory = installDir,
                        UseShellExecute = true
                    });
                }

                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro durante a instalação:\n" + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnInstall.Enabled = true;
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool DeleteFileW(string lpFileName);

        [ComImport]
        [Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink
        {
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("000214F9-0000-0000-C000-000000000046")]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, int fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short pwHotkey);
            void SetHotkey(short wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
            void Resolve(IntPtr hwnd, int fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        public static void CreateShortcut(string shortcutPath, string targetExe, string workingDir, string description)
        {
            try
            {
                IShellLinkW link = (IShellLinkW)new ShellLink();
                link.SetPath(targetExe);
                link.SetWorkingDirectory(workingDir);
                link.SetDescription(description);
                link.SetIconLocation(targetExe, 0);
                System.Runtime.InteropServices.ComTypes.IPersistFile file = (System.Runtime.InteropServices.ComTypes.IPersistFile)link;
                file.Save(shortcutPath, false);
            }
            catch
            {
                // Ignore shortcut error if restricted environment
            }
        }
    }
}
