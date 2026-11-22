using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace CRMRSG.Desktop
{
    public class MainForm : Form
    {
        private const string DefaultTargetUrl = "https://crm-rsg-proyecto-fbarcnc7ckgehkc9.eastus-01.azurewebsites.net/";
        private WebView2 _webView;
        private Panel _splashPanel;
        private Label _lblSplashTitle;
        private Label _lblSplashStatus;
        private Button _btnRetry;
        private ProgressBar _progressBar;
        private bool _isInitialLoadDone = false;

        private string GetTargetUrl()
        {
            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
            if (File.Exists(configPath))
            {
                try
                {
                    string content = File.ReadAllText(configPath);
                    var match = System.Text.RegularExpressions.Regex.Match(content, @"""(?:ServidorUrl|Url)""\s*:\s*""([^""]+)""");
                    if (match.Success && !string.IsNullOrWhiteSpace(match.Groups[1].Value))
                    {
                        return match.Groups[1].Value.Trim();
                    }
                }
                catch { }
            }
            return DefaultTargetUrl;
        }

        public MainForm()
        {
            InitializeComponent();
            Load += MainForm_Load;
        }

        private void InitializeComponent()
        {
            this.Text = "CRM RSG";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(1366, 860);
            this.MinimumSize = new Size(1024, 700);
            this.BackColor = Color.FromArgb(21, 23, 30); // Color base del CRM

            // Cargar ícono de la app
            string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "app.ico");
            if (File.Exists(icoPath))
            {
                try
                {
                    this.Icon = new Icon(icoPath);
                }
                catch { }
            }

            // Panel de carga inicial / Splash
            _splashPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(21, 23, 30)
            };

            _lblSplashTitle = new Label
            {
                Text = "CRM RSG",
                Font = new Font("Segoe UI", 28, FontStyle.Bold),
                ForeColor = Color.FromArgb(87, 124, 220),
                AutoSize = true
            };

            _lblSplashStatus = new Label
            {
                Text = "Iniciando sistema comercial...",
                Font = new Font("Segoe UI", 12, FontStyle.Regular),
                ForeColor = Color.FromArgb(160, 174, 192),
                AutoSize = true
            };

            _progressBar = new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Size = new Size(300, 6)
            };

            _btnRetry = new Button
            {
                Text = "Reintentar Conexión",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(87, 124, 220),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(200, 42),
                Cursor = Cursors.Hand,
                Visible = false
            };
            _btnRetry.FlatAppearance.BorderSize = 0;
            _btnRetry.Click += (s, e) => {
                _btnRetry.Visible = false;
                _progressBar.Visible = true;
                _lblSplashStatus.Text = "Reconectando con el servidor...";
                _lblSplashStatus.ForeColor = Color.FromArgb(160, 174, 192);
                string url = GetTargetUrl();
                if (_webView != null && _webView.CoreWebView2 != null)
                {
                    _webView.CoreWebView2.Navigate(url);
                }
                else
                {
                    _ = InitWebViewAsync();
                }
            };

            _splashPanel.Controls.Add(_lblSplashTitle);
            _splashPanel.Controls.Add(_lblSplashStatus);
            _splashPanel.Controls.Add(_progressBar);
            _splashPanel.Controls.Add(_btnRetry);
            _splashPanel.Resize += (s, e) => CenterSplashControls();

            // WebView2 Control
            _webView = new WebView2
            {
                Dock = DockStyle.Fill,
                Visible = false
            };

            this.Controls.Add(_webView);
            this.Controls.Add(_splashPanel);
            CenterSplashControls();
        }

        private void CenterSplashControls()
        {
            int cx = _splashPanel.ClientSize.Width / 2;
            int cy = _splashPanel.ClientSize.Height / 2;

            _lblSplashTitle.Location = new Point(cx - (_lblSplashTitle.Width / 2), cy - 90);
            _lblSplashStatus.Location = new Point(cx - (_lblSplashStatus.Width / 2), cy - 25);
            _progressBar.Location = new Point(cx - (_progressBar.Width / 2), cy + 15);
            _btnRetry.Location = new Point(cx - (_btnRetry.Width / 2), cy + 50);
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            await InitWebViewAsync();
        }

        private async Task InitWebViewAsync()
        {
            try
            {
                string userDataFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CRMRSG",
                    "WebViewData"
                );

                if (!Directory.Exists(userDataFolder))
                {
                    Directory.CreateDirectory(userDataFolder);
                }

                var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
                await _webView.EnsureCoreWebView2Async(env);

                // Configuración de WebView2
                _webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
                _webView.CoreWebView2.Settings.AreDevToolsEnabled = true;
                _webView.CoreWebView2.Settings.IsZoomControlEnabled = true;

                _webView.CoreWebView2.DocumentTitleChanged += (s, e) => {
                    string title = _webView.CoreWebView2.DocumentTitle;
                    if (!string.IsNullOrWhiteSpace(title))
                    {
                        this.Text = title.Contains("CRM") ? title : title + " - CRM RSG";
                    }
                };

                // Manejo de eventos de descarga: no interrumpir la navegación
                _webView.CoreWebView2.DownloadStarting += (s, e) => {
                    // Permitir que WebView2 gestione la descarga limpiamente
                };

                _webView.CoreWebView2.NavigationCompleted += CoreWebView2_NavigationCompleted;

                _lblSplashStatus.Text = "Cargando datos en la nube...";
                CenterSplashControls();

                string startUrl = GetTargetUrl();
                _webView.CoreWebView2.Navigate(startUrl);
            }
            catch (Exception ex)
            {
                ShowConnectionError("Error al iniciar el motor de visualización: " + ex.Message);
            }
        }

        private void CoreWebView2_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (e.IsSuccess)
            {
                _isInitialLoadDone = true;
                _splashPanel.Visible = false;
                _webView.Visible = true;
                _webView.Focus();
            }
            else
            {
                // 1. Si la navegación se canceló por descarga de archivo (como reporte de Excel)
                // o cancelación de sub-navegación/redirección, NO es un error de conexión.
                if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled)
                {
                    return;
                }

                // 2. Si la app ya había cargado exitosamente (el usuario ya está adentro del sistema navegando),
                // NUNCA debemos ocultar el WebView ni bloquear al usuario con la pantalla de error.
                if (_isInitialLoadDone)
                {
                    return;
                }

                ShowConnectionError("No se pudo conectar al servidor. Verifique su conexión a Internet.");
            }
        }

        private void ShowConnectionError(string message)
        {
            _webView.Visible = false;
            _splashPanel.Visible = true;
            _progressBar.Visible = false;
            _lblSplashStatus.Text = message;
            _lblSplashStatus.ForeColor = Color.FromArgb(239, 68, 68);
            _btnRetry.Visible = true;
            CenterSplashControls();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Atajos de teclado nativos para la app de escritorio
            if (keyData == Keys.F5 || keyData == (Keys.Control | Keys.R))
            {
                if (_webView != null && _webView.CoreWebView2 != null)
                {
                    _webView.CoreWebView2.Reload();
                    return true;
                }
            }
            else if (keyData == (Keys.Alt | Keys.Left))
            {
                if (_webView != null && _webView.CoreWebView2 != null && _webView.CoreWebView2.CanGoBack)
                {
                    _webView.CoreWebView2.GoBack();
                    return true;
                }
            }
            else if (keyData == (Keys.Alt | Keys.Right))
            {
                if (_webView != null && _webView.CoreWebView2 != null && _webView.CoreWebView2.CanGoForward)
                {
                    _webView.CoreWebView2.GoForward();
                    return true;
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
