using System.Diagnostics;
using HowdenServicos.Poc;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;

namespace HowdenServicos.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Ambiente "Desktop": o servidor lê o appsettings.json principal (o
        // mesmo do site — pasta de dados, login) + appsettings.Desktop.json.
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Desktop");
        // Raiz do app = pasta do .exe (wwwroot e appsettings ficam ao lado),
        // não importa de onde o programa foi aberto.
        Environment.SetEnvironmentVariable("ASPNETCORE_CONTENTROOT", AppContext.BaseDirectory);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.Run(new AppContexto(args));
    }
}

/// <summary>
/// Orquestra a inicialização: splash com % → servidor Kestrel in-process →
/// o sistema abre no NAVEGADOR padrão (Edge/Chrome), com um ícone perto do
/// relógio para reabrir ou sair — ou, com "Desktop:AbrirEm" = "Janela" no
/// appsettings.Desktop.json, na janela própria com WebView2 (como antes).
/// Sair (ícone) ou fechar a janela para o servidor e encerra o processo.
/// </summary>
internal sealed class AppContexto : ApplicationContext
{
    private const int PortaPreferida = 5081;

    private readonly SplashForm _splash = new();
    private WebApplication? _backend;
    private MainForm? _janela;
    private NotifyIcon? _icone;
    private bool _encerrando;

    /// <summary>"Navegador" (padrão) ou "Janela" — appsettings.Desktop.json, seção Desktop:AbrirEm.</summary>
    private static bool NaJanela()
    {
        try
        {
            var cfg = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.Desktop.json", optional: true)
                .Build();
            return string.Equals(cfg["Desktop:AbrirEm"], "Janela", StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    public AppContexto(string[] args)
    {
        MainForm = _splash;
        _splash.Shown += async (_, _) => await IniciarAsync(args);
    }

    private async Task IniciarAsync(string[] args)
    {
        try
        {
            _splash.Reportar(5, "Iniciando…");
            var naJanela = NaJanela();

            // Modo navegador: o SV já está aberto nesta máquina? Só abre outra aba nele.
            if (!naJanela && await JaEstaRodandoAsync())
            {
                _splash.Reportar(100, "O SV já está aberto — abrindo no navegador…");
                AbrirNoNavegador($"http://127.0.0.1:{PortaPreferida}");
                await EncerrarAsync();
                return;
            }

            _splash.Reportar(15, "Subindo o servidor interno…");

            _backend = await Task.Run(() => SubirBackendAsync(args));
            var url = (_backend.Urls.FirstOrDefault() ?? $"http://127.0.0.1:{PortaPreferida}")
                .Replace("localhost", "127.0.0.1");

            if (!naJanela)
            {
                _splash.Reportar(85, "Servidor pronto — abrindo no navegador…");
                AbrirNoNavegador(url);
                CriarIcone(url);
                _splash.Reportar(100, "Pronto!");
                MainForm = null;      // fechar o splash não pode encerrar o app
                _splash.Close();
                _icone?.ShowBalloonTip(6000, "SV aberto no navegador",
                    "O sistema continua rodando aqui. Para reabrir ou fechar, use este ícone (botão direito → Sair).",
                    ToolTipIcon.Info);
                return;
            }

            _splash.Reportar(55, "Servidor pronto — abrindo a janela…");

            _janela = new MainForm(url, _splash.Reportar, JanelaPronta);
            _janela.FormClosed += async (_, _) => await EncerrarAsync();
            _janela.Show();          // fica atrás do splash até o "pronto"
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Não foi possível iniciar o SV.\n\n" + ex.Message +
                "\n\nSe o problema for a pasta de dados na rede, confira o caminho em appsettings.json.",
                "SV", MessageBoxButtons.OK, MessageBoxIcon.Error);
            await EncerrarAsync();
        }
    }

    /// <summary>
    /// Sobe o Kestrel na porta preferida (mantém login e rascunhos do WebView2
    /// entre aberturas, porque a origem não muda). Se estiver ocupada — outra
    /// instância aberta —, deixa o Windows escolher uma porta livre.
    /// </summary>
    private static async Task<WebApplication> SubirBackendAsync(string[] args)
    {
        var app = BackendHost.CreateApp(args, new[] { $"http://127.0.0.1:{PortaPreferida}" });
        try
        {
            await app.StartAsync();
            return app;
        }
        catch (IOException)
        {
            await app.DisposeAsync();
            app = BackendHost.CreateApp(args, new[] { "http://127.0.0.1:0" });
            await app.StartAsync();
            return app;
        }
    }

    /// <summary>Já tem um SV respondendo na porta padrão desta máquina?</summary>
    private static async Task<bool> JaEstaRodandoAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            var html = await http.GetStringAsync($"http://127.0.0.1:{PortaPreferida}/login");
            return html.Contains("Propostas de Servi", StringComparison.Ordinal);
        }
        catch { return false; }
    }

    private static void AbrirNoNavegador(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex)
        {
            MessageBox.Show("Não consegui abrir o navegador. Abra este endereço manualmente:\n\n" + url +
                            "\n\n" + ex.Message, "SV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>O ícone perto do relógio: abrir no navegador (duplo clique) e sair.</summary>
    private void CriarIcone(string url)
    {
        Icon icone;
        try { icone = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? Application.ExecutablePath) ?? SystemIcons.Application; }
        catch { icone = SystemIcons.Application; }

        var menu = new ContextMenuStrip();
        menu.Items.Add("Abrir o SV no navegador", null, (_, _) => AbrirNoNavegador(url));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Sair do SV", null, async (_, _) => await EncerrarAsync());

        _icone = new NotifyIcon
        {
            Icon = icone,
            Text = "SV · Propostas de Serviço (rodando)",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icone.DoubleClick += (_, _) => AbrirNoNavegador(url);
        _icone.BalloonTipClicked += (_, _) => AbrirNoNavegador(url);
    }

    /// <summary>Primeira tela carregada no WebView2: some o splash, mostra o sistema.</summary>
    private void JanelaPronta()
    {
        if (_splash.IsDisposed) return;
        _splash.BeginInvoke(() =>
        {
            MainForm = null;      // fechar o splash não pode encerrar o app
            _splash.Close();
            _janela?.Activate();
        });
    }

    private async Task EncerrarAsync()
    {
        if (_encerrando) return;
        _encerrando = true;
        if (_icone is not null) { _icone.Visible = false; _icone.Dispose(); }
        try
        {
            if (_backend is not null)
            {
                await _backend.StopAsync(TimeSpan.FromSeconds(3));
                await _backend.DisposeAsync();
            }
        }
        catch { /* encerrando de qualquer forma */ }
        ExitThread();
    }
}
