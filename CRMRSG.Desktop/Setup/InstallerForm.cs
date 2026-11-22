using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRMRSG.Setup
{
    public class InstallerForm : Form
    {
        private Label _lblTitle;
        private Label _lblStatus;
        private ProgressBar _progressBar;
        private Button _btnClose;

        public InstallerForm()
        {
            InitializeComponent();
            Shown += InstallerForm_Shown;
        }

        private void InitializeComponent()
        {
            this.Text = "Instalador CRM RSG";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.ClientSize = new Size(520, 280);
            this.BackColor = Color.FromArgb(21, 23, 30); // Tema oscuro RSG

            // Cargar icono si existe
            string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
            if (File.Exists(icoPath))
            {
                try { this.Icon = new Icon(icoPath); } catch { }
            }

            _lblTitle = new Label
            {
                Text = "Instalando CRM RSG",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.FromArgb(87, 124, 220),
                Location = new Point(35, 35),
                AutoSize = true
            };

            _lblStatus = new Label
            {
                Text = "Preparando instalación...",
                Font = new Font("Segoe UI", 10, FontStyle.Regular),
                ForeColor = Color.FromArgb(160, 174, 192),
                Location = new Point(35, 85),
                Size = new Size(450, 45)
            };

            _progressBar = new ProgressBar
            {
                Location = new Point(35, 140),
                Size = new Size(450, 10),
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30
            };

            _btnClose = new Button
            {
                Text = "Cerrar",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(87, 124, 220),
                FlatStyle = FlatStyle.Flat,
                Location = new Point(365, 215),
                Size = new Size(120, 36),
                Visible = false,
                Cursor = Cursors.Hand
            };
            _btnClose.FlatAppearance.BorderSize = 0;
            _btnClose.Click += (s, e) => Application.Exit();

            this.Controls.Add(_lblTitle);
            this.Controls.Add(_lblStatus);
            this.Controls.Add(_progressBar);
            this.Controls.Add(_btnClose);
        }

        private async void InstallerForm_Shown(object sender, EventArgs e)
        {
            await RunInstallationAsync();
        }

        private async Task RunInstallationAsync()
        {
            try
            {
                string targetDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs",
                    "CRM RSG"
                );

                _lblStatus.Text = "Cerrando instancias previas si están abiertas...";
                await Task.Run(() => {
                    try
                    {
                        foreach (var p in Process.GetProcessesByName("CRM RSG"))
                        {
                            p.Kill();
                            p.WaitForExit(2000);
                        }
                    }
                    catch { }
                });

                _lblStatus.Text = "Extrayendo archivos del sistema en su equipo...";
                await Task.Run(() => {
                    if (!Directory.Exists(targetDir))
                    {
                        Directory.CreateDirectory(targetDir);
                    }

                    // Extraer payload.zip incrustado
                    using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
                    {
                        if (stream == null)
                        {
                            throw new Exception("No se encontró el recurso payload.zip dentro del instalador.");
                        }

                        using (ZipArchive archive = new ZipArchive(stream))
                        {
                            foreach (ZipArchiveEntry entry in archive.Entries)
                            {
                                string destPath = Path.Combine(targetDir, entry.FullName);
                                string dir = Path.GetDirectoryName(destPath);
                                if (!Directory.Exists(dir))
                                {
                                    Directory.CreateDirectory(dir);
                                }

                                if (!string.IsNullOrEmpty(entry.Name))
                                {
                                    entry.ExtractToFile(destPath, true);
                                }
                            }
                        }
                    }
                });

                _lblStatus.Text = "Creando acceso directo en el Escritorio y Menú Inicio...";
                await Task.Run(() => {
                    string exePath = Path.Combine(targetDir, "CRM RSG.exe");
                    string icoPath = Path.Combine(targetDir, "Resources", "app.ico");

                    // 1. Escritorio
                    string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    string desktopShortcut = Path.Combine(desktop, "CRM RSG.lnk");
                    CreateShortcut(desktopShortcut, exePath, icoPath, "CRM RSG - Sistema de Gestión Comercial");

                    // 2. Menú Inicio
                    string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                    string startMenuFolder = Path.Combine(programs, "CRM RSG");
                    if (!Directory.Exists(startMenuFolder))
                    {
                        Directory.CreateDirectory(startMenuFolder);
                    }
                    string menuShortcut = Path.Combine(startMenuFolder, "CRM RSG.lnk");
                    CreateShortcut(menuShortcut, exePath, icoPath, "CRM RSG - Sistema de Gestión Comercial");
                });

                _progressBar.Style = ProgressBarStyle.Continuous;
                _progressBar.Value = 100;
                _lblTitle.Text = "¡Instalación Exitosa!";
                _lblTitle.ForeColor = Color.FromArgb(46, 213, 115);
                _lblStatus.Text = "CRM RSG ha sido instalado en su Escritorio. Iniciando aplicación...";
                _lblStatus.ForeColor = Color.FromArgb(200, 200, 200);

                await Task.Delay(1000);

                // Iniciar la aplicación
                string exeToRun = Path.Combine(targetDir, "CRM RSG.exe");
                if (File.Exists(exeToRun))
                {
                    Process.Start(new ProcessStartInfo(exeToRun) { WorkingDirectory = targetDir });
                }

                await Task.Delay(1200);
                Application.Exit();
            }
            catch (Exception ex)
            {
                _progressBar.Visible = false;
                _lblTitle.Text = "Error en la instalación";
                _lblTitle.ForeColor = Color.FromArgb(239, 68, 68);
                _lblStatus.Text = ex.Message;
                _lblStatus.ForeColor = Color.FromArgb(239, 68, 68);
                _btnClose.Visible = true;
            }
        }

        private void CreateShortcut(string shortcutPath, string targetPath, string iconPath, string description)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                shortcut.TargetPath = targetPath;
                shortcut.WorkingDirectory = Path.GetDirectoryName(targetPath);
                shortcut.Description = description;
                if (File.Exists(iconPath))
                {
                    shortcut.IconLocation = iconPath;
                }
                shortcut.Save();
            }
            catch { }
        }
    }
}
