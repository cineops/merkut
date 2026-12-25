using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace CineOPS.Merkut
{
    public class MainForm : Form
    {
        public const string APP_VERSION = "1.0.0";
        private const string CINEOPS_WEB_URL = "https://www.cineops.com.tr";

        private readonly string[] _initialArgs;
        private readonly WebView2 _webView;
        private Panel _splashPanel;
        private Task _engineInitTask;
        private string _uiLang = "tr";

        private readonly ConcurrentDictionary<string, byte[]> _ramAssetCache =
            new ConcurrentDictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x02;

        public MainForm(string[] initialArgs)
        {
            _initialArgs = initialArgs ?? Array.Empty<string>();

            Text = "CINEOPS · MERKÜT v" + APP_VERSION;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1360, 900);
            MinimumSize = new Size(1160, 760);
            BackColor = Color.FromArgb(245, 247, 251);

            bool iconLoaded = false;
            try
            {
                using (Stream s = typeof(MainForm).Assembly.GetManifestResourceStream("Merkut.Assets.merkut.ico"))
                {
                    if (s != null) { Icon = new Icon(s); iconLoaded = true; }
                }
            }
            catch { }
            if (!iconLoaded)
            {
                try
                {
                    string exePath = Environment.ProcessPath;
                    if (!string.IsNullOrWhiteSpace(exePath) && File.Exists(exePath))
                        Icon = Icon.ExtractAssociatedIcon(exePath);
                }
                catch { }
            }
            Task.Run(() => DesktopShortcutHelper.NotifyShellExeIconRefresh());

            _webView = new WebView2
            {
                Dock = DockStyle.Fill,
                DefaultBackgroundColor = Color.FromArgb(245, 247, 251)
            };
            Controls.Add(_webView);

            _splashPanel = BuildInstantSplashPanel();
            Controls.Add(_splashPanel);
            _splashPanel.BringToFront();

            string argsJson = JsonSerializer.Serialize(_initialArgs);
            _engineInitTask = Task.Run(() =>
            {
                PurgeLegacyDiskUiFolders();
                NativeBridge.Initialize(OnNativeEngineEvent, argsJson);
            });

            Load += MainForm_Load;
        }

        private static void PurgeLegacyDiskUiFolders()
        {
            try
            {
                string baseDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CINEOPS", "MERKUT");
                if (!Directory.Exists(baseDir)) return;
                foreach (string sub in Directory.GetDirectories(baseDir, "UI_*"))
                {
                    try { Directory.Delete(sub, recursive: true); } catch { }
                }
            }
            catch { }
        }

        private void OnNativeEngineEvent(string eventJson)
        {
            if (IsDisposed || string.IsNullOrEmpty(eventJson)) return;
            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(new Action(() => ForwardJsonToWebView(eventJson)));
                }
                else
                {
                    ForwardJsonToWebView(eventJson);
                }
            }
            catch { }
        }

        private void ForwardJsonToWebView(string eventJson)
        {
            try
            {
                if (!IsDisposed && _webView?.CoreWebView2 != null)
                    _webView.CoreWebView2.PostWebMessageAsJson(eventJson);
            }
            catch { }
        }

        private Panel BuildInstantSplashPanel()
        {
            Panel overlay = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(245, 247, 251)
            };

            TableLayoutPanel center = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.FromArgb(245, 247, 251)
            };
            center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            center.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            center.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            center.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            FlowLayoutPanel card = new FlowLayoutPanel
            {
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Anchor = AnchorStyles.None,
                BackColor = Color.White,
                Padding = new Padding(36, 28, 36, 28)
            };

            try
            {
                using (Stream s = typeof(MainForm).Assembly.GetManifestResourceStream("Merkut.UI.merkut-icon-256.png"))
                {
                    if (s != null)
                    {
                        PictureBox pic = new PictureBox
                        {
                            Image = Image.FromStream(s),
                            SizeMode = PictureBoxSizeMode.Zoom,
                            Size = new Size(72, 72),
                            Margin = new Padding(84, 0, 84, 12)
                        };
                        card.Controls.Add(pic);
                    }
                }
            }
            catch { }

            Label titleLbl = new Label
            {
                Text = "CINEOPS · MERKÜT v" + APP_VERSION,
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(24, 36, 59),
                AutoSize = true,
                Anchor = AnchorStyles.None,
                Margin = new Padding(0, 2, 0, 4)
            };
            Label subLbl = new Label
            {
                Text = "Ağ arayüzleri ve güvenli çalışma alanı hazırlanıyor...",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(94, 110, 134),
                AutoSize = true,
                Anchor = AnchorStyles.None
            };

            card.Controls.Add(titleLbl);
            card.Controls.Add(subLbl);
            center.Controls.Add(card, 0, 1);
            overlay.Controls.Add(center);
            return overlay;
        }

        private void HideSplashOverlay()
        {
            if (_splashPanel != null)
            {
                var sp = _splashPanel;
                _splashPanel = null;
                sp.Visible = false;
                Controls.Remove(sp);
                sp.Dispose();
            }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x84;
            const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;

            if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
            {
                base.WndProc(ref m);
                Point pt = PointToClient(new Point(m.LParam.ToInt32()));
                int grip = 6;
                if (pt.X <= grip && pt.Y <= grip) { m.Result = (IntPtr)HTTOPLEFT; return; }
                if (pt.X >= ClientSize.Width - grip && pt.Y <= grip) { m.Result = (IntPtr)HTTOPRIGHT; return; }
                if (pt.X <= grip && pt.Y >= ClientSize.Height - grip) { m.Result = (IntPtr)HTBOTTOMLEFT; return; }
                if (pt.X >= ClientSize.Width - grip && pt.Y >= ClientSize.Height - grip) { m.Result = (IntPtr)HTBOTTOMRIGHT; return; }
                if (pt.X <= grip) { m.Result = (IntPtr)HTLEFT; return; }
                if (pt.X >= ClientSize.Width - grip) { m.Result = (IntPtr)HTRIGHT; return; }
                if (pt.Y <= grip) { m.Result = (IntPtr)HTTOP; return; }
                if (pt.Y >= ClientSize.Height - grip) { m.Result = (IntPtr)HTBOTTOM; return; }
                return;
            }
            base.WndProc(ref m);
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            try
            {
                if (_engineInitTask != null)
                    await _engineInitTask;

                string userDataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CINEOPS", "MERKUT", "WebView2");
                Directory.CreateDirectory(userDataDir);

                var envOpts = new CoreWebView2EnvironmentOptions(
                    "--disable-background-networking --no-first-run --no-default-browser-check --disable-features=TranslateUI");
                CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, userDataDir, envOpts);
                await _webView.EnsureCoreWebView2Async(env);

                var settings = _webView.CoreWebView2.Settings;
                settings.AreDefaultContextMenusEnabled = false;
                settings.AreDevToolsEnabled = false;
                settings.AreBrowserAcceleratorKeysEnabled = false;
                settings.IsStatusBarEnabled = false;
                settings.IsZoomControlEnabled = false;

                // Zero-Disk Encrypted In-Memory UI Serving (nothing extracted to disk)
                _webView.CoreWebView2.AddWebResourceRequestedFilter("https://merkut.local/*", CoreWebView2WebResourceContext.All);
                _webView.CoreWebView2.WebResourceRequested += CoreWebView2_WebResourceRequested;
                _webView.CoreWebView2.NavigationCompleted += (s, ne) => HideSplashOverlay();
                _webView.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;

                _webView.CoreWebView2.Navigate("https://merkut.local/index.html");
            }
            catch (Exception ex)
            {
                HideSplashOverlay();
                MessageBox.Show(
                    "Runtime initialization error:\n\n" + ex.Message,
                    "CINEOPS · MERKÜT v" + APP_VERSION,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void CoreWebView2_WebResourceRequested(object sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            try
            {
                Uri uri = new Uri(e.Request.Uri);
                if (!string.Equals(uri.Host, "merkut.local", StringComparison.OrdinalIgnoreCase))
                    return;

                string path = (uri.AbsolutePath ?? "/").TrimStart('/');
                if (string.IsNullOrEmpty(path))
                    path = "index.html";

                byte[] bytes = _ramAssetCache.GetOrAdd(path, key => NativeBridge.GetAssetBytes(key));
                if (bytes == null || bytes.Length == 0)
                {
                    e.Response = _webView.CoreWebView2.Environment.CreateWebResourceResponse(
                        Stream.Null, 404, "Not Found", "Content-Type: text/plain\r\nCache-Control: no-store");
                    return;
                }

                string mime = GetMimeType(path);
                // Do not dispose MemoryStream synchronously; WebView2 reads it asynchronously
                MemoryStream ms = new MemoryStream(bytes, writable: false);
                e.Response = _webView.CoreWebView2.Environment.CreateWebResourceResponse(
                    ms,
                    200,
                    "OK",
                    "Content-Type: " + mime + "\r\nCache-Control: no-store, no-cache\r\nX-Content-Type-Options: nosniff");
            }
            catch
            {
            }
        }

        private static string GetMimeType(string path)
        {
            string ext = (Path.GetExtension(path) ?? "").ToLowerInvariant();
            switch (ext)
            {
                case ".html": return "text/html; charset=utf-8";
                case ".css": return "text/css; charset=utf-8";
                case ".js": return "application/javascript; charset=utf-8";
                case ".svg": return "image/svg+xml";
                case ".png": return "image/png";
                case ".ico": return "image/x-icon";
                default: return "application/octet-stream";
            }
        }

        private async void CoreWebView2_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string rawJson = e.WebMessageAsJson;
                using (JsonDocument doc = JsonDocument.Parse(rawJson))
                {
                    JsonElement root = doc.RootElement;
                    string action = root.TryGetProperty("action", out JsonElement aEl) ? (aEl.GetString() ?? "") : "";
                    if (root.TryGetProperty("lang", out JsonElement lEl) && lEl.ValueKind == JsonValueKind.String)
                        _uiLang = NormalizeLang(lEl.GetString());

                    switch (action)
                    {
                        case "ui_ready":
                            HideSplashOverlay();
                            NativeBridge.Call(rawJson);
                            ForwardJsonToWebView(JsonSerializer.Serialize(new
                            {
                                type = "shortcut_result",
                                payload = new { ok = true, exists = DesktopShortcutHelper.ShortcutExists() }
                            }));
                            break;

                        case "create_desktop_shortcut":
                            {
                                string scMsg;
                                bool scOk = DesktopShortcutHelper.TryCreateOnDesktop(_uiLang, out scMsg);
                                ForwardJsonToWebView(JsonSerializer.Serialize(new
                                {
                                    type = "shortcut_result",
                                    payload = new { ok = scOk, exists = DesktopShortcutHelper.ShortcutExists(), message = scMsg }
                                }));
                                ShowLocalToast(scMsg);
                            }
                            break;

                        case "win_drag":
                            ReleaseCapture();
                            SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
                            break;

                        case "win_minimize":
                            WindowState = FormWindowState.Minimized;
                            break;

                        case "win_maximize":
                            WindowState = WindowState == FormWindowState.Maximized
                                ? FormWindowState.Normal
                                : FormWindowState.Maximized;
                            break;

                        case "win_close":
                            NativeBridge.Call("{\"action\":\"stop_scan\"}");
                            Close();
                            break;

                        case "copy_text":
                            {
                                string txt = root.TryGetProperty("text", out JsonElement tEl) ? tEl.GetString() : "";
                                if (!string.IsNullOrEmpty(txt))
                                {
                                    Clipboard.SetText(txt, TextDataFormat.UnicodeText);
                                    ShowLocalToast(PickLang("Panoya kopyalandı.", "Copied to clipboard.", "In Zwischenablage kopiert.", "Copiado al portapapeles."));
                                }
                            }
                            break;

                        case "open_url":
                            {
                                string url = root.TryGetProperty("url", out JsonElement uEl) ? uEl.GetString() : CINEOPS_WEB_URL;
                                if (!string.IsNullOrWhiteSpace(url) &&
                                    (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                                     url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)))
                                {
                                    Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
                                }
                            }
                            break;

                        case "open_device_web":
                            {
                                string ipRaw = root.TryGetProperty("ip", out JsonElement ipEl) ? (ipEl.GetString() ?? "") : "";
                                string portsRaw = root.TryGetProperty("ports", out JsonElement pEl) ? (pEl.GetString() ?? "") : "";
                                string resJson = NativeBridge.Call(JsonSerializer.Serialize(new
                                {
                                    action = "resolve_device_endpoint",
                                    lang = _uiLang,
                                    ip = ipRaw,
                                    ports = portsRaw
                                }));
                                using (JsonDocument rDoc = JsonDocument.Parse(resJson))
                                {
                                    JsonElement rRoot = rDoc.RootElement;
                                    string url = rRoot.TryGetProperty("url", out JsonElement uEl) ? uEl.GetString() : "";
                                    string vnc = rRoot.TryGetProperty("vnc", out JsonElement vEl) ? vEl.GetString() : "";
                                    if (!string.IsNullOrEmpty(url))
                                    {
                                        try { Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true }); } catch { }
                                    }
                                    else if (!string.IsNullOrEmpty(vnc))
                                    {
                                        Clipboard.SetText(vnc, TextDataFormat.UnicodeText);
                                    }
                                }
                            }
                            break;

                        case "import_cred_json":
                            using (OpenFileDialog dlg = new OpenFileDialog())
                            {
                                dlg.Title = PickLang(
                                    "JSON Şifre / Kimlik Profili Seçin",
                                    "Select JSON Credential Profile",
                                    "JSON-Zugangsdatenprofil auswählen",
                                    "Seleccionar perfil JSON de credenciales");
                                dlg.Filter = "JSON Credential Profile (*.json)|*.json|All Files (*.*)|*.*";
                                if (dlg.ShowDialog(this) == DialogResult.OK)
                                {
                                    NativeBridge.Call(JsonSerializer.Serialize(new
                                    {
                                        action = "import_cred_json_path",
                                        lang = _uiLang,
                                        path = dlg.FileName
                                    }));
                                }
                            }
                            break;

                        case "export_cred_json":
                            {
                                string curExtra = root.TryGetProperty("extraCredentials", out JsonElement ecEl) ? (ecEl.GetString() ?? "") : "";
                                using (SaveFileDialog sfd = new SaveFileDialog())
                                {
                                    sfd.Title = PickLang(
                                        "JSON Şifre Profilini Dışa Aktar",
                                        "Export JSON Credential Profile",
                                        "JSON-Zugangsdatenprofil exportieren",
                                        "Exportar perfil JSON de credenciales");
                                    sfd.Filter = "JSON Credential Profile (*.json)|*.json";
                                    sfd.FileName = "merkut_sifre_profili.json";
                                    if (sfd.ShowDialog(this) == DialogResult.OK)
                                    {
                                        NativeBridge.Call(JsonSerializer.Serialize(new
                                        {
                                            action = "export_cred_json_path",
                                            lang = _uiLang,
                                            path = sfd.FileName,
                                            extraCredentials = curExtra
                                        }));
                                    }
                                }
                            }
                            break;

                        case "drop_pem_files":
                            if (e.AdditionalObjects != null && e.AdditionalObjects.Count > 0)
                            {
                                var paths = new List<string>();
                                foreach (object obj in e.AdditionalObjects)
                                {
                                    if (obj is CoreWebView2File wf && !string.IsNullOrWhiteSpace(wf.Path))
                                        paths.Add(wf.Path);
                                }
                                if (paths.Count > 0)
                                {
                                    string targetAud = root.TryGetProperty("auditoriumKey", out JsonElement akEl) ? (akEl.GetString() ?? "") : "";
                                    NativeBridge.Call(JsonSerializer.Serialize(new
                                    {
                                        action = "import_pem_paths",
                                        lang = _uiLang,
                                        auditoriumKey = targetAud,
                                        paths
                                    }));
                                }
                            }
                            break;

                        case "pick_pem_files":
                            {
                                string targetAud = root.TryGetProperty("auditoriumKey", out JsonElement akEl) ? (akEl.GetString() ?? "") : "";
                                using (OpenFileDialog dlg = new OpenFileDialog())
                                {
                                    dlg.Title = PickLang(
                                        ".PEM / .CER / .CRT Sertifika Dosyalarını Seçin",
                                        "Select .PEM / .CER / .CRT Certificate Files",
                                        ".PEM / .CER / .CRT Zertifikatsdateien auswählen",
                                        "Seleccionar archivos de certificado .PEM / .CER / .CRT");
                                    dlg.Filter = "DCI Certificates (*.pem;*.cer;*.crt)|*.pem;*.cer;*.crt|All Files (*.*)|*.*";
                                    dlg.Multiselect = true;
                                    if (dlg.ShowDialog(this) == DialogResult.OK)
                                    {
                                        NativeBridge.Call(JsonSerializer.Serialize(new
                                        {
                                            action = "import_pem_paths",
                                            lang = _uiLang,
                                            auditoriumKey = targetAud,
                                            paths = dlg.FileNames
                                        }));
                                    }
                                }
                            }
                            break;

                        case "save_single_pem":
                            {
                                string pemId = root.TryGetProperty("id", out JsonElement pidEl) ? (pidEl.GetString() ?? "") : "";
                                string resJson = NativeBridge.Call(JsonSerializer.Serialize(new
                                {
                                    action = "get_single_pem_export",
                                    lang = _uiLang,
                                    id = pemId
                                }));
                                using (JsonDocument rDoc = JsonDocument.Parse(resJson))
                                {
                                    JsonElement rRoot = rDoc.RootElement;
                                    bool hasFlag = rRoot.TryGetProperty("hasFlag", out JsonElement hf) && hf.GetBoolean();
                                    string fName = rRoot.TryGetProperty("fileName", out JsonElement fn) ? (fn.GetString() ?? "cert.pem") : "cert.pem";
                                    string rawTxt = rRoot.TryGetProperty("rawText", out JsonElement rt) ? (rt.GetString() ?? "") : "";
                                    if (hasFlag && !string.IsNullOrEmpty(rawTxt))
                                    {
                                        using (SaveFileDialog sfd = new SaveFileDialog())
                                        {
                                            sfd.Filter = "PEM Certificate (*.pem)|*.pem";
                                            sfd.FileName = fName;
                                            if (sfd.ShowDialog(this) == DialogResult.OK)
                                            {
                                                File.WriteAllText(sfd.FileName, rawTxt, new UTF8Encoding(false));
                                                ShowLocalToast(PickLang("PEM kaydedildi: ", "PEM saved: ", "PEM gespeichert: ", "PEM guardado: ") + Path.GetFileName(sfd.FileName));
                                            }
                                        }
                                    }
                                }
                            }
                            break;

                        case "export_all_pems_folder":
                            {
                                string chkJson = NativeBridge.Call(JsonSerializer.Serialize(new { action = "has_any_pems", lang = _uiLang }));
                                using (JsonDocument rDoc = JsonDocument.Parse(chkJson))
                                {
                                    if (!rDoc.RootElement.TryGetProperty("hasFlag", out JsonElement hf) || !hf.GetBoolean())
                                        break;
                                }
                                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                                {
                                    fbd.Description = PickLang(
                                        "Tüm .PEM sertifikalarının kaydedileceği klasörü seçin",
                                        "Select destination folder for all .PEM certificates",
                                        "Zielordner für alle .PEM-Zertifikate auswählen",
                                        "Seleccione carpeta para guardar todos los certificados .PEM");
                                    if (fbd.ShowDialog(this) == DialogResult.OK)
                                    {
                                        NativeBridge.Call(JsonSerializer.Serialize(new
                                        {
                                            action = "export_all_pems_dir",
                                            lang = _uiLang,
                                            dirPath = fbd.SelectedPath
                                        }));
                                    }
                                }
                            }
                            break;

                        case "save_diag_log":
                            {
                                string chkJson = NativeBridge.Call(JsonSerializer.Serialize(new { action = "has_diag_log", lang = _uiLang }));
                                string defName = "CineOPS_Merkut_Log.txt";
                                using (JsonDocument rDoc = JsonDocument.Parse(chkJson))
                                {
                                    if (!rDoc.RootElement.TryGetProperty("hasFlag", out JsonElement hf) || !hf.GetBoolean())
                                        break;
                                    if (rDoc.RootElement.TryGetProperty("fileName", out JsonElement fn) && !string.IsNullOrWhiteSpace(fn.GetString()))
                                        defName = fn.GetString();
                                }
                                using (SaveFileDialog dlg = new SaveFileDialog())
                                {
                                    dlg.Filter = "Diagnostic Log (*.txt)|*.txt";
                                    dlg.FileName = defName;
                                    if (dlg.ShowDialog(this) == DialogResult.OK)
                                    {
                                        NativeBridge.Call(JsonSerializer.Serialize(new
                                        {
                                            action = "save_diag_log_path",
                                            lang = _uiLang,
                                            path = dlg.FileName
                                        }));
                                    }
                                }
                            }
                            break;

                        case "report_copy":
                            {
                                string resJson = NativeBridge.Call(rawJson.Replace("\"report_copy\"", "\"build_report\""));
                                using (JsonDocument rDoc = JsonDocument.Parse(resJson))
                                {
                                    string plain = rDoc.RootElement.TryGetProperty("plainText", out JsonElement pt) ? (pt.GetString() ?? "") : "";
                                    if (!string.IsNullOrEmpty(plain))
                                    {
                                        Clipboard.SetText(plain, TextDataFormat.UnicodeText);
                                        ShowLocalToast(PickLang(
                                            "Rapor metin özeti panoya kopyalandı.",
                                            "Report summary copied to clipboard.",
                                            "Berichtszusammenfassung kopiert.",
                                            "Resumen del informe copiado al portapapeles."));
                                    }
                                }
                            }
                            break;

                        case "report_export":
                            await ExportReportOrPackageAsync(root, rawJson);
                            break;

                        default:
                            NativeBridge.Call(rawJson);
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowLocalToast(ex.Message);
            }
        }

        private async Task ExportReportOrPackageAsync(JsonElement root, string rawMsgJson)
        {
            JsonElement optsEl = root.TryGetProperty("options", out JsonElement oEl) ? oEl : default;
            string fmt = "XLSX";
            if (optsEl.ValueKind == JsonValueKind.Object && optsEl.TryGetProperty("format", out JsonElement fEl))
                fmt = (fEl.GetString() ?? "XLSX").Trim().ToUpperInvariant();

            string buildReq = rawMsgJson.Replace("\"report_export\"", "\"build_report\"");
            string resJson = NativeBridge.Call(buildReq);

            string safeBase = "MERKUT_Bilgi_Formu";
            string htmlSheet = "";
            using (JsonDocument rDoc = JsonDocument.Parse(resJson))
            {
                if (rDoc.RootElement.TryGetProperty("safeBaseName", out JsonElement sb) && !string.IsNullOrWhiteSpace(sb.GetString()))
                    safeBase = sb.GetString();
                if (rDoc.RootElement.TryGetProperty("htmlSheet", out JsonElement hs))
                    htmlSheet = hs.GetString() ?? "";
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                switch (fmt)
                {
                    case "XLSX":
                        sfd.Filter = "Excel Dijital Sinema Bilgi Formu (*.xlsx)|*.xlsx";
                        sfd.FileName = safeBase + ".xlsx";
                        break;
                    case "TXT":
                        sfd.Filter = "Text Document (*.txt)|*.txt";
                        sfd.FileName = safeBase + ".txt";
                        break;
                    case "XML":
                        sfd.Filter = "XML Inventory (*.xml)|*.xml";
                        sfd.FileName = safeBase + ".xml";
                        break;
                    case "CSV":
                        sfd.Filter = "CSV Spreadsheet (*.csv)|*.csv";
                        sfd.FileName = safeBase + ".csv";
                        break;
                    case "ZIP":
                        sfd.Filter = "ZIP Bilgi Formu & Sertifika Paketi (*.zip)|*.zip";
                        sfd.FileName = safeBase + "_Paketi.zip";
                        break;
                    default:
                        fmt = "PDF";
                        sfd.Filter = "PDF Document (*.pdf)|*.pdf";
                        sfd.FileName = safeBase + ".pdf";
                        break;
                }

                if (sfd.ShowDialog(this) != DialogResult.OK)
                    return;

                string escapedHtml = JsonSerializer.Serialize(htmlSheet);
                await _webView.CoreWebView2.ExecuteScriptAsync("document.getElementById('printOnlyContainer').innerHTML = " + escapedHtml + ";");

                if (fmt == "PDF")
                {
                    CoreWebView2PrintSettings ps = CreateA4PrintSettings();
                    bool ok = await _webView.CoreWebView2.PrintToPdfAsync(sfd.FileName, ps);
                    if (!ok)
                    {
                        ShowLocalToast(PickLang("PDF oluşturma hatası.", "Failed to generate PDF.", "Fehler beim PDF-Export.", "Error al generar PDF."));
                        return;
                    }
                    ForwardJsonToWebView(JsonSerializer.Serialize(new
                    {
                        type = "toast",
                        payload = new
                        {
                            message = PickLang("Dışa aktarma tamamlandı: ", "Export saved: ", "Export gespeichert: ", "Exportación guardada: ") + Path.GetFileName(sfd.FileName),
                            canClear = true
                        }
                    }));
                    return;
                }

                string tempPdf = "";
                try
                {
                    if (fmt == "ZIP")
                    {
                        tempPdf = Path.Combine(Path.GetTempPath(), "Merkut_Readiness_" + Guid.NewGuid().ToString("N") + ".pdf");
                        CoreWebView2PrintSettings ps = CreateA4PrintSettings();
                        await _webView.CoreWebView2.PrintToPdfAsync(tempPdf, ps);
                    }

                    string writeReq = JsonSerializer.Serialize(new
                    {
                        action = "write_export_file",
                        lang = _uiLang,
                        format = fmt,
                        outPath = sfd.FileName,
                        tempPdfPath = tempPdf,
                        options = optsEl.ValueKind == JsonValueKind.Object ? JsonSerializer.Deserialize<JsonElement>(optsEl.GetRawText()) : default
                    });
                    await Task.Run(() => NativeBridge.Call(writeReq));
                }
                finally
                {
                    if (!string.IsNullOrEmpty(tempPdf))
                    {
                        try { if (File.Exists(tempPdf)) File.Delete(tempPdf); } catch { }
                    }
                }
            }
        }

        private CoreWebView2PrintSettings CreateA4PrintSettings()
        {
            CoreWebView2PrintSettings ps = _webView.CoreWebView2.Environment.CreatePrintSettings();
            ps.ShouldPrintBackgrounds = true;
            ps.ShouldPrintHeaderAndFooter = false;
            ps.PageWidth = 8.27;
            ps.PageHeight = 11.69;
            ps.MarginTop = 0.35;
            ps.MarginBottom = 0.35;
            ps.MarginLeft = 0.35;
            ps.MarginRight = 0.35;
            return ps;
        }

        private void ShowLocalToast(string message)
        {
            ForwardJsonToWebView(JsonSerializer.Serialize(new
            {
                type = "toast",
                payload = new { message = message ?? "", canClear = false }
            }));
        }

        private static string NormalizeLang(string lang)
        {
            if (string.IsNullOrWhiteSpace(lang)) return "tr";
            string l = lang.Trim().ToLowerInvariant();
            if (l.StartsWith("en")) return "en";
            if (l.StartsWith("de")) return "de";
            if (l.StartsWith("es")) return "es";
            return "tr";
        }

        private string PickLang(string tr, string en, string de, string es)
        {
            switch (_uiLang)
            {
                case "en": return en;
                case "de": return de;
                case "es": return es;
                default: return tr;
            }
        }
    }
}
