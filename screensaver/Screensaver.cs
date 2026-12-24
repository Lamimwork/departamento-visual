// Panorama: a screensaver that shows a local HTML page full screen, using WebView2.
// Built by build.ps1 with the csc.exe of .NET Framework 4, which only accepts C# 5.
//
// Modes:
//   /s                        full-screen screensaver
//   /p <hwnd>                 preview in the small window of the Windows settings
//   /c or no argument         notice that there are no options
//   /window [seconds]         test: ordinary window, closes by itself if a number is given
//   /shot <png> [seconds]     test: takes a picture of the page and exits (0 = ok, 1 = error)

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace PanoramaScreensaver
{
    internal static class Nativo
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        public const int GWL_STYLE = -16;
        public const int WS_CHILD = 0x40000000;
        public const int WS_POPUP = unchecked((int)0x80000000);
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr contexto);

        [DllImport("user32.dll")]
        public static extern bool GetLastInputInfo(ref LASTINPUTINFO info);

        [DllImport("user32.dll")]
        public static extern IntPtr SetParent(IntPtr filha, IntPtr pai);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr janela, int indice);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr janela, int indice, int valor);

        [DllImport("user32.dll")]
        public static extern bool GetClientRect(IntPtr janela, out RECT area);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr janela);
    }

    // Options read from the config.txt that sits next to the executable.
    internal class Configuracao
    {
        public string Pagina;
        public string Dados;
        public bool TodasAsTelas;

        public static string Caminho
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.txt"); }
        }

        public static Configuracao Ler()
        {
            string pagina = "panorama.html";
            string dados = null;
            string telas = "primary";
            try
            {
                if (File.Exists(Caminho))
                {
                    foreach (string bruta in File.ReadAllLines(Caminho, Encoding.UTF8))
                    {
                        string linha = bruta.Trim();
                        if (linha.Length == 0 || linha.StartsWith("#")) continue;
                        int igual = linha.IndexOf('=');
                        if (igual < 1) continue;
                        string chave = linha.Substring(0, igual).Trim().ToLowerInvariant();
                        string valor = linha.Substring(igual + 1).Trim();
                        if (valor.Length == 0) continue;
                        if (chave == "page") pagina = valor;
                        else if (chave == "data") dados = valor;
                        else if (chave == "screens") telas = valor;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            Configuracao c = new Configuracao();
            c.Pagina = Resolver(pagina);
            c.Dados = dados == null ? null : Resolver(dados);
            c.TodasAsTelas = string.Equals(telas, "all", StringComparison.OrdinalIgnoreCase);
            return c;
        }

        // A relative path starts from the executable's folder.
        private static string Resolver(string caminho)
        {
            try
            {
                return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, caminho));
            }
            catch (ArgumentException) { return caminho; }
            catch (NotSupportedException) { return caminho; }
            catch (PathTooLongException) { return caminho; }
        }
    }

    // Window with a black background that holds the WebView2 or a message.
    internal class JanelaPagina : Form
    {
        public bool SemAtivar;
        private WebView2 navegador;

        public JanelaPagina()
        {
            Text = "Panorama";
            BackColor = Color.Black;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
        }

        protected override bool ShowWithoutActivation
        {
            get { return SemAtivar; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                if (SemAtivar) p.ExStyle |= Nativo.WS_EX_NOACTIVATE | Nativo.WS_EX_TOOLWINDOW;
                return p;
            }
        }

        public Label MostrarMensagem(string texto)
        {
            if (navegador != null)
            {
                Controls.Remove(navegador);
                navegador.Dispose();
                navegador = null;
            }
            Label rotulo = new Label();
            rotulo.Dock = DockStyle.Fill;
            rotulo.TextAlign = ContentAlignment.MiddleCenter;
            rotulo.ForeColor = Color.Gray;
            rotulo.BackColor = Color.Black;
            rotulo.Font = new Font("Segoe UI", 14f);
            rotulo.Padding = new Padding(40);
            rotulo.Text = texto;
            Controls.Add(rotulo);
            return rotulo;
        }

        // Creates the WebView2, applies the settings, injects the contract with the page and navigates.
        // The "aoTerminar" callback gets null if it worked, or the description of the error.
        public async Task Carregar(CoreWebView2Environment ambiente, Configuracao config, Action<string> aoTerminar)
        {
            navegador = new WebView2();
            navegador.DefaultBackgroundColor = Color.Black;
            navegador.Dock = DockStyle.Fill;
            Controls.Add(navegador);

            await navegador.EnsureCoreWebView2Async(ambiente);
            if (IsDisposed) return;

            CoreWebView2 web = navegador.CoreWebView2;
            CoreWebView2Settings ajustes = web.Settings;
            ajustes.AreDefaultContextMenusEnabled = false;
            ajustes.AreDevToolsEnabled = false;
            ajustes.IsStatusBarEnabled = false;
            ajustes.AreBrowserAcceleratorKeysEnabled = false;
            ajustes.IsZoomControlEnabled = false;
            // An alert() box would freeze the screensaver.
            ajustes.AreDefaultScriptDialogsEnabled = false;

            web.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs e)
            {
                e.Handled = true;
            };
            web.NavigationStarting += delegate(object s, CoreWebView2NavigationStartingEventArgs e)
            {
                if (!EhAPagina(e.Uri, config.Pagina)) e.Cancel = true;
            };
            if (aoTerminar != null)
            {
                web.NavigationCompleted += delegate(object s, CoreWebView2NavigationCompletedEventArgs e)
                {
                    aoTerminar(e.IsSuccess ? null : "Navigation failed: " + e.WebErrorStatus);
                };
                web.ProcessFailed += delegate(object s, CoreWebView2ProcessFailedEventArgs e)
                {
                    aoTerminar("The WebView2 process failed: " + e.ProcessFailedKind);
                };
            }

            await web.AddScriptToExecuteOnDocumentCreatedAsync(MontarScript(config));
            if (IsDisposed) return;
            web.Navigate(new Uri(config.Pagina).AbsoluteUri);
        }

        public async Task Fotografar(Stream destino)
        {
            await navegador.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, destino);
        }

        private static bool EhAPagina(string endereco, string pagina)
        {
            Uri uri;
            if (!Uri.TryCreate(endereco, UriKind.Absolute, out uri) || !uri.IsFile) return false;
            return string.Equals(uri.LocalPath, pagina, StringComparison.OrdinalIgnoreCase);
        }

        private static string MontarScript(Configuracao config)
        {
            string script = "window.PANORAMA_PROTETOR = true;";
            if (config.Dados != null)
            {
                try
                {
                    // ReadAllText recognizes the BOM and drops it; the page gets plain UTF-8.
                    byte[] bytes = new UTF8Encoding(false).GetBytes(File.ReadAllText(config.Dados, Encoding.UTF8));
                    script += "\nwindow.PANORAMA_DADOS_B64 = '" + Convert.ToBase64String(bytes) + "';";
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (ArgumentException) { }
                catch (NotSupportedException) { }
            }
            return script;
        }
    }

    // Child window shown inside the preview of the Windows settings.
    internal class JanelaPrevia : Form
    {
        private readonly IntPtr pai;

        public JanelaPrevia(IntPtr pai)
        {
            this.pai = pai;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(0x03, 0x07, 0x0a);
            // Off screen until it becomes a child, so it doesn't flash in the corner.
            Location = new Point(-32000, -32000);
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        public void Encaixar()
        {
            int estilo = Nativo.GetWindowLong(Handle, Nativo.GWL_STYLE);
            Nativo.SetWindowLong(Handle, Nativo.GWL_STYLE, (estilo & ~Nativo.WS_POPUP) | Nativo.WS_CHILD);
            Nativo.SetParent(Handle, pai);
            Nativo.RECT area;
            Nativo.GetClientRect(pai, out area);
            Bounds = new Rectangle(0, 0, area.Right - area.Left, area.Bottom - area.Top);

            Label rotulo = new Label();
            rotulo.Dock = DockStyle.Fill;
            rotulo.TextAlign = ContentAlignment.MiddleCenter;
            rotulo.ForeColor = Color.LightGray;
            rotulo.Font = new Font("Segoe UI", Math.Max(8f, ClientSize.Height / 12f), GraphicsUnit.Pixel);
            rotulo.Text = "Panorama";
            Controls.Add(rotulo);
        }
    }

    internal static class Programa
    {
        private const int CarenciaMs = 1200;
        private const int DistanciaMinima = 12;

        private static bool modoFoto;
        private static string arquivoFoto;

        [STAThread]
        private static int Main(string[] args)
        {
            CienteDeDpi();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // No .NET error box: a screensaver can't sit stuck on a box.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                if (modoFoto) RegistrarErro(e.Exception.ToString());
                else Environment.ExitCode = 1;
                Application.ExitThread();
            };

            string primeiro = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            string opcao = primeiro;
            string colado = null; // value stuck to the option, as in /p:1234
            int doisPontos = primeiro.IndexOf(':');
            if (doisPontos > 0)
            {
                opcao = primeiro.Substring(0, doisPontos);
                colado = primeiro.Substring(doisPontos + 1);
            }

            if (opcao == "/s") TelaCheia();
            else if (opcao == "/p") Previa(colado != null ? colado : (args.Length > 1 ? args[1] : null));
            else if (opcao == "/window") Janela(args.Length > 1 ? Segundos(args[1], 0) : 0);
            else if (opcao == "/shot")
            {
                if (args.Length < 2) return 1;
                Foto(args[1], args.Length > 2 ? Segundos(args[2], 6) : 6);
            }
            else
            {
                MessageBox.Show("Panorama has no options on this screen.\n\nThe settings are in the file:\n" + Configuracao.Caminho,
                    "Panorama", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return Environment.ExitCode;
        }

        // Per-monitor DPI aware (Windows 10 1703 and later): the size of each screen comes in real
        // pixels, and the window covers the whole screen even when monitors use different scales.
        // On older Windows it is only aware of the system DPI.
        private static void CienteDeDpi()
        {
            try
            {
                if (Nativo.SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            }
            catch (EntryPointNotFoundException) { }
            Nativo.SetProcessDPIAware();
        }

        private static int Segundos(string texto, int padrao)
        {
            int valor;
            if (int.TryParse(texto, NumberStyles.Integer, CultureInfo.InvariantCulture, out valor) && valor >= 0 && valor <= 86400)
                return valor;
            return padrao;
        }

        // Returns null if the page can be shown, or the message saying why not.
        private static string Impedimento(Configuracao config)
        {
            if (!File.Exists(config.Pagina))
                return "Page not found at " + config.Pagina + ". Run build.ps1 again.";
            try
            {
                if (string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString()))
                    return "Microsoft's WebView2 Runtime is missing on this computer.";
            }
            catch (Exception)
            {
                return "Microsoft's WebView2 Runtime is missing on this computer.";
            }
            return null;
        }

        private static Task<CoreWebView2Environment> CriarAmbiente()
        {
            string pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PanoramaScreensaver", "WebView2");
            return CoreWebView2Environment.CreateAsync(null, pasta);
        }

        // ---------------------------------------------------------------- /s

        private static void TelaCheia()
        {
            bool primeira;
            using (Mutex unica = new Mutex(true, "PanoramaScreensaver.FullScreen", out primeira))
            {
                if (!primeira) return;

                Configuracao config = Configuracao.Ler();
                string impedimento = Impedimento(config);
                List<JanelaPagina> janelas = new List<JanelaPagina>();
                List<JanelaPagina> comPagina = new List<JanelaPagina>();
                JanelaPagina principal = null;
                bool saindo = false;

                Action sair = delegate
                {
                    if (saindo) return;
                    saindo = true;
                    Application.ExitThread();
                };

                foreach (Screen tela in Screen.AllScreens)
                {
                    JanelaPagina janela = new JanelaPagina();
                    janela.FormBorderStyle = FormBorderStyle.None;
                    janela.StartPosition = FormStartPosition.Manual;
                    janela.ShowInTaskbar = false;
                    janela.TopMost = true;
                    janela.Bounds = tela.Bounds;
                    janela.KeyDown += delegate { sair(); };
                    janela.MouseDown += delegate { sair(); };
                    janela.FormClosed += delegate { sair(); };
                    janelas.Add(janela);
                    if (tela.Primary) principal = janela;
                    if (tela.Primary || config.TodasAsTelas) comPagina.Add(janela);
                }

                Cursor.Hide();
                foreach (JanelaPagina janela in janelas) janela.Show();
                if (principal != null) principal.Activate();

                if (impedimento != null)
                {
                    foreach (JanelaPagina janela in comPagina) MensagemQueSai(janela, impedimento, sair);
                }
                else
                {
                    CarregarTodas(comPagina, config, sair);
                }

                System.Windows.Forms.Timer vigia = VigiarEntrada(sair);
                Application.Run();
                vigia.Dispose();
                foreach (JanelaPagina janela in janelas) janela.Dispose();
                Cursor.Show();
            }
        }

        private static void MensagemQueSai(JanelaPagina janela, string texto, Action sair)
        {
            janela.MostrarMensagem(texto).MouseDown += delegate { sair(); };
        }

        private static async void CarregarTodas(List<JanelaPagina> janelas, Configuracao config, Action sair)
        {
            try
            {
                CoreWebView2Environment ambiente = await CriarAmbiente();
                foreach (JanelaPagina janela in janelas)
                {
                    if (janela.IsDisposed) return;
                    await janela.Carregar(ambiente, config, null);
                }
            }
            catch (Exception erro)
            {
                foreach (JanelaPagina janela in janelas)
                {
                    if (!janela.IsDisposed) MensagemQueSai(janela, "Could not open the page: " + erro.Message, sair);
                }
            }
        }

        // Exits on any input. GetLastInputInfo also sees what goes to the WebView2
        // process, which the window events never receive.
        private static System.Windows.Forms.Timer VigiarEntrada(Action sair)
        {
            int inicio = Environment.TickCount;
            uint tiqueAnterior = UltimaEntrada();
            Point posicaoInicial = Cursor.Position;
            Point posicaoAnterior = posicaoInicial;

            System.Windows.Forms.Timer vigia = new System.Windows.Forms.Timer();
            vigia.Interval = 100;
            vigia.Tick += delegate
            {
                uint tique = UltimaEntrada();
                Point posicao = Cursor.Position;
                if (unchecked(Environment.TickCount - inicio) < CarenciaMs)
                {
                    // During the grace period, only update the reference.
                    tiqueAnterior = tique;
                    posicaoInicial = posicao;
                    posicaoAnterior = posicao;
                    return;
                }
                if (tique == tiqueAnterior) return;
                tiqueAnterior = tique;

                double dx = posicao.X - posicaoInicial.X;
                double dy = posicao.Y - posicaoInicial.Y;
                bool andouLonge = Math.Sqrt(dx * dx + dy * dy) > DistanciaMinima;
                bool parado = posicao == posicaoAnterior; // key, click or wheel
                posicaoAnterior = posicao;
                if (andouLonge || parado) sair();
            };
            vigia.Start();
            return vigia;
        }

        private static uint UltimaEntrada()
        {
            Nativo.LASTINPUTINFO info = new Nativo.LASTINPUTINFO();
            info.cbSize = (uint)Marshal.SizeOf(typeof(Nativo.LASTINPUTINFO));
            return Nativo.GetLastInputInfo(ref info) ? info.dwTime : 0;
        }

        // ---------------------------------------------------------------- /p

        private static void Previa(string textoHwnd)
        {
            long numero;
            if (!long.TryParse(textoHwnd, NumberStyles.Integer, CultureInfo.InvariantCulture, out numero)) return;
            IntPtr pai = new IntPtr(numero);
            if (!Nativo.IsWindow(pai)) return;

            JanelaPrevia janela = new JanelaPrevia(pai);
            janela.Show();
            janela.Encaixar();

            System.Windows.Forms.Timer vigia = new System.Windows.Forms.Timer();
            vigia.Interval = 500;
            vigia.Tick += delegate
            {
                if (!Nativo.IsWindow(pai)) Application.ExitThread();
            };
            vigia.Start();
            Application.Run();
            vigia.Dispose();
            janela.Dispose();
        }

        // ---------------------------------------------------------------- /window

        private static void Janela(int segundos)
        {
            Configuracao config = Configuracao.Ler();
            string impedimento = Impedimento(config);

            using (JanelaPagina janela = new JanelaPagina())
            {
                janela.ClientSize = new Size(960, 540);
                janela.StartPosition = FormStartPosition.CenterScreen;
                // A time limit means an automated test: open without stealing focus.
                janela.SemAtivar = segundos > 0;
                if (impedimento != null) janela.MostrarMensagem(impedimento);
                else janela.Shown += delegate
                {
                    CarregarTodas(new List<JanelaPagina> { janela }, config, delegate { });
                };

                System.Windows.Forms.Timer relogio = new System.Windows.Forms.Timer();
                if (segundos > 0)
                {
                    relogio.Interval = segundos * 1000;
                    relogio.Tick += delegate
                    {
                        relogio.Stop();
                        janela.Close();
                    };
                    relogio.Start();
                }
                Application.Run(janela);
                relogio.Dispose();
            }
        }

        // ---------------------------------------------------------------- /shot

        private static void Foto(string arquivo, int segundos)
        {
            modoFoto = true;
            try
            {
                arquivoFoto = Path.GetFullPath(arquivo);
                File.Delete(arquivoFoto);
                File.Delete(arquivoFoto + ".error.txt");

                Configuracao config = Configuracao.Ler();
                string impedimento = Impedimento(config);
                if (impedimento != null)
                {
                    RegistrarErro(impedimento);
                    return;
                }

                using (JanelaPagina janela = new JanelaPagina())
                using (System.Windows.Forms.Timer limite = new System.Windows.Forms.Timer())
                {
                    Rectangle area = Screen.PrimaryScreen.WorkingArea;
                    janela.SemAtivar = true;
                    janela.FormBorderStyle = FormBorderStyle.None;
                    janela.ShowInTaskbar = false;
                    janela.StartPosition = FormStartPosition.Manual;
                    janela.Bounds = new Rectangle(area.Right - 960, area.Bottom - 540, 960, 540);

                    // If something hangs, no window is left forgotten on the screen.
                    limite.Interval = (segundos + 60) * 1000;
                    limite.Tick += delegate
                    {
                        limite.Stop();
                        RegistrarErro("Timed out waiting for the page.");
                        Application.ExitThread();
                    };
                    limite.Start();

                    janela.Shown += delegate { TirarFoto(janela, config, segundos); };
                    Application.Run(janela);
                }
            }
            catch (Exception erro)
            {
                RegistrarErro(erro.ToString());
            }
        }

        private static async void TirarFoto(JanelaPagina janela, Configuracao config, int segundos)
        {
            try
            {
                TaskCompletionSource<string> navegacao = new TaskCompletionSource<string>();
                CoreWebView2Environment ambiente = await CriarAmbiente();
                await janela.Carregar(ambiente, config, delegate(string erro) { navegacao.TrySetResult(erro); });

                string falha = await navegacao.Task;
                if (falha != null)
                {
                    RegistrarErro(falha);
                }
                else
                {
                    await Task.Delay(segundos * 1000);
                    using (MemoryStream imagem = new MemoryStream())
                    {
                        await janela.Fotografar(imagem);
                        File.WriteAllBytes(arquivoFoto, imagem.ToArray());
                    }
                    Environment.ExitCode = 0;
                }
            }
            catch (Exception erro)
            {
                RegistrarErro(erro.ToString());
            }
            Application.ExitThread();
        }

        private static void RegistrarErro(string mensagem)
        {
            Environment.ExitCode = 1;
            if (arquivoFoto == null) return;
            try
            {
                File.WriteAllText(arquivoFoto + ".error.txt", mensagem, new UTF8Encoding(false));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
