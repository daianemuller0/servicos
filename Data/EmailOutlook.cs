using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;

namespace HowdenServicos.Poc.Data;

/// <summary>
/// Abre um e-mail novo direto no Outlook clássico deste computador (via COM,
/// o mesmo jeito do Controle Técnico), já com destinatário, assunto e corpo,
/// e com a assinatura padrão de quem envia. Não depende do programa de e-mail
/// padrão do Windows (que hoje manda os links mailto: para o Outlook novo).
/// Só funciona no Windows com o Outlook clássico instalado e com o sistema
/// rodando no computador de quem envia (o app desktop do SV).
/// </summary>
public static class EmailOutlook
{
    private const string Script = @"
$ErrorActionPreference = 'Stop'
$d = Get-Content -Raw -Encoding UTF8 -LiteralPath $args[0] | ConvertFrom-Json
$o = New-Object -ComObject Outlook.Application
$m = $o.CreateItem(0)
$m.Display()                      # carrega a assinatura padrão de quem envia
$sig = [string]$m.HTMLBody
$m.To = $d.para
$m.Subject = $d.assunto
$i = $sig.IndexOf('<body', [StringComparison]::OrdinalIgnoreCase)
if ($i -ge 0) { $j = $sig.IndexOf('>', $i); $m.HTMLBody = $sig.Insert($j + 1, $d.html) } else { $m.HTMLBody = $d.html + $sig }
";

    /// <summary>Texto simples (com quebras de linha) → HTML no padrão de e-mail da empresa.</summary>
    public static string HtmlDoTexto(string texto)
    {
        var linhas = WebUtility.HtmlEncode(texto ?? "").Replace("\r", "").Replace("\n", "<br>");
        return $"<div style=\"font-family:Calibri,Arial,sans-serif;font-size:11pt;color:#000\">{linhas}<br><br></div>";
    }

    /// <summary>
    /// Abre o e-mail no Outlook clássico. Retorna ok=false com a mensagem do
    /// problema quando não dá (sem Windows, sem Outlook, Outlook travado).
    /// </summary>
    public static async Task<(bool Ok, string Msg)> AbrirAsync(string para, string assunto, string corpoTexto)
    {
        if (!OperatingSystem.IsWindows())
            return (false, "O Outlook só pode ser aberto quando o sistema roda no Windows.");

        var raiz = Path.Combine(Path.GetTempPath(), "HowdenServicos", "email");
        try
        {
            if (Directory.Exists(raiz))
                foreach (var d in Directory.GetDirectories(raiz))
                    if (Directory.GetCreationTimeUtc(d) < DateTime.UtcNow.AddDays(-2)) Directory.Delete(d, true);
        }
        catch { /* limpeza é opcional */ }

        var pasta = Path.Combine(raiz, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(pasta);
        var json = Path.Combine(pasta, "email.json");
        await File.WriteAllTextAsync(json,
            JsonSerializer.Serialize(new { para, assunto, html = HtmlDoTexto(corpoTexto) }), new UTF8Encoding(true));
        var ps1 = Path.Combine(pasta, "abrir.ps1");
        await File.WriteAllTextAsync(ps1, Script, new UTF8Encoding(true));

        var psi = new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardError = true, RedirectStandardOutput = true,
        };
        foreach (var a in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-STA", "-File", ps1, json })
            psi.ArgumentList.Add(a);
        try
        {
            using var p = Process.Start(psi)!;
            var erro = p.StandardError.ReadToEndAsync();
            _ = p.StandardOutput.ReadToEndAsync();
            if (!await Task.Run(() => p.WaitForExit(60000)))
            {
                try { p.Kill(); } catch { }
                return (false, "O Outlook demorou a responder. Verifique se ele está aberto e tente de novo.");
            }
            var e = (await erro).Trim();
            return p.ExitCode == 0
                ? (true, "E-mail aberto no Outlook com a sua assinatura. Confira, anexe o PDF/Word e clique em Enviar.")
                : (false, "Não foi possível abrir o Outlook clássico" + (e == "" ? "." : ": " + e.Split('\n')[0].Trim()));
        }
        catch (Exception ex)
        {
            return (false, "Não foi possível abrir o Outlook clássico: " + ex.Message);
        }
    }
}
