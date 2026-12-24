// Panorama: protetor de tela que mostra uma página HTML local em tela cheia, usando WebView2.
// Compilado pelo montar.ps1 com o csc.exe do .NET Framework 4, que só aceita C# 5.
//
// Modos:
//   /s                        protetor em tela cheia
//   /p <hwnd>                 prévia na janelinha das configurações do Windows
//   /c ou sem argumento       aviso de que não há opções
//   /janela [segundos]        teste: janela comum, fecha sozinha se vier o número
//   /foto <png> [segundos]    teste: fotografa a página e sai (0 = ok, 1 = erro)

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

namespace PanoramaProtetor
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

    // Opções lidas do config.txt que fica ao lado do executável.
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
            string telas = "principal";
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
                        if (chave == "pagina") pagina = valor;
                        else if (chave == "dados") dados = valor;
                        else if (chave == "telas") telas = valor;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            Configuracao c = new Configuracao();
            c.Pagina = Resolver(pagina);
            c.Dados = dados == null ? null : Resolver(dados);
            c.TodasAsTelas = string.Equals(telas, "todas", StringComparison.OrdinalIgnoreCase);
            return c;
        }

        // Caminho relativo vale a partir da pasta do executável.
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

    // Janela com fundo preto que hospeda o WebView2 ou uma mensagem.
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

        // Cria o WebView2, aplica os ajustes, injeta o contrato com a página e navega.
        // O aviso "aoTerminar" recebe null se deu certo ou a descrição do erro.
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
            // Uma caixa de alert() travaria o protetor.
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
                    aoTerminar(e.IsSuccess ? null : "A navegação falhou: " + e.WebErrorStatus);
                };
                web.ProcessFailed += delegate(object s, CoreWebView2ProcessFailedEventArgs e)
                {
                    aoTerminar("O processo do WebView2 falhou: " + e.ProcessFailedKind);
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
                    // ReadAllText reconhece o BOM e o descarta; a página recebe UTF-8 puro.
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

    // Janela filha mostrada dentro da prévia das configurações do Windows.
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
            // Fora da tela até virar filha, para não piscar no canto.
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
            // Sem a caixa de erro do .NET: um protetor não pode ficar parado numa caixa.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                if (modoFoto) RegistrarErro(e.Exception.ToString());
                else Environment.ExitCode = 1;
                Application.ExitThread();
            };

            string primeiro = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            string opcao = primeiro;
            string colado = null; // valor grudado na opção, como em /p:1234
            int doisPontos = primeiro.IndexOf(':');
            if (doisPontos > 0)
            {
                opcao = primeiro.Substring(0, doisPontos);
                colado = primeiro.Substring(doisPontos + 1);
            }

            if (opcao == "/s") TelaCheia();
            else if (opcao == "/p") Previa(colado != null ? colado : (args.Length > 1 ? args[1] : null));
            else if (opcao == "/janela") Janela(args.Length > 1 ? Segundos(args[1], 0) : 0);
            else if (opcao == "/foto")
            {
                if (args.Length < 2) return 1;
                Foto(args[1], args.Length > 2 ? Segundos(args[2], 6) : 6);
            }
            else
            {
                MessageBox.Show("O Panorama não tem opções nesta tela.\n\nAs configurações ficam no arquivo:\n" + Configuracao.Caminho,
                    "Panorama", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return Environment.ExitCode;
        }

        // Ciente de DPI por monitor (Windows 10 1703 em diante): as medidas de cada tela vêm em pixels
        // de verdade, e a janela cobre a tela inteira mesmo com escalas diferentes entre os monitores.
        // Em Windows mais antigo, fica ciente só do DPI do sistema.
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

        // Devolve null se dá para mostrar a página, ou a mensagem explicando por que não.
        private static string Impedimento(Configuracao config)
        {
            if (!File.Exists(config.Pagina))
                return "Não achei a página em " + config.Pagina + ". Rode o montar.ps1 de novo.";
            try
            {
                if (string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString()))
                    return "Falta o WebView2 Runtime da Microsoft neste computador.";
            }
            catch (Exception)
            {
                return "Falta o WebView2 Runtime da Microsoft neste computador.";
            }
            return null;
        }

        private static Task<CoreWebView2Environment> CriarAmbiente()
        {
            string pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PanoramaProtetor", "WebView2");
            return CoreWebView2Environment.CreateAsync(null, pasta);
        }

        // ---------------------------------------------------------------- /s

        private static void TelaCheia()
        {
            bool primeira;
            using (Mutex unica = new Mutex(true, "PanoramaProtetor.TelaCheia", out primeira))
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
                    if (!janela.IsDisposed) MensagemQueSai(janela, "Não consegui abrir a página: " + erro.Message, sair);
                }
            }
        }

        // Sai com qualquer entrada. O GetLastInputInfo enxerga também o que vai para o
        // processo do WebView2, que os eventos das janelas não recebem.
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
                    // Na carência, só atualiza a referência.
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
                bool parado = posicao == posicaoAnterior; // tecla, clique ou roda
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

        // ---------------------------------------------------------------- /janela

        private static void Janela(int segundos)
        {
            Configuracao config = Configuracao.Ler();
            string impedimento = Impedimento(config);

            using (JanelaPagina janela = new JanelaPagina())
            {
                janela.ClientSize = new Size(960, 540);
                janela.StartPosition = FormStartPosition.CenterScreen;
                // Com tempo marcado é teste automático: abre sem roubar o foco.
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

        // ---------------------------------------------------------------- /foto

        private static void Foto(string arquivo, int segundos)
        {
            modoFoto = true;
            try
            {
                arquivoFoto = Path.GetFullPath(arquivo);
                File.Delete(arquivoFoto);
                File.Delete(arquivoFoto + ".erro.txt");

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

                    // Se algo travar, não fica uma janela esquecida na tela.
                    limite.Interval = (segundos + 60) * 1000;
                    limite.Tick += delegate
                    {
                        limite.Stop();
                        RegistrarErro("Tempo esgotado esperando a página.");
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
                File.WriteAllText(arquivoFoto + ".erro.txt", mensagem, new UTF8Encoding(false));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
