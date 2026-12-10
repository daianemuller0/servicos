using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using HowdenServicos.Poc.Models;

namespace HowdenServicos.Poc.Data;

/// <summary>
/// O SEGUNDO PADRÃO da proposta: a proposta completa, PREENCHENDO o modelo em
/// Word da equipe (<c>Recursos/proposta-completa.docx</c>, o mesmo modelo
/// "Proposta Técnica Comercial" do AFM_HSA). O arquivo que sai é o de vocês —
/// capa, logos, estilos, cabeçalho e rodapé — e daqui só entram os dados.
///
/// <para>
/// O modelo é escrito para ser preenchido À MÃO e traz alternativas com a
/// instrução de escolher ou apagar. Gerar a proposta é escolher e APAGAR. Na
/// proposta de serviço ficam: capa, contatos, introdução, preço, notas
/// comerciais, impostos, pagamento, prazo, validade, faturamento, notas,
/// sistema de gestão, Assessoria Técnica no Campo (as diárias), Descrição da
/// Assessoria, Anexos e Comentários. As partes de ventilador (Proposta
/// Técnica, limites, itens e exclusos de fornecimento, desenho, tolerâncias,
/// Coanda, padrões e mancais) e o local de entrega saem.
/// </para>
///
/// <para>
/// As ferramentas de preenchimento (Escrever, EscreverNaCelula, Achar,
/// ApagarEntre, os campos ligados, a tradução) são as do AFM_HSA
/// (PropostaWordPreenchimento), que vieram do axiaisvent.
/// </para>
/// </summary>
public static class PropostaCompleta
{
    public static string CaminhoDoModelo =>
        Path.Combine(AppContext.BaseDirectory, "Recursos", "proposta-completa.docx");

    /// <summary>O que o Word precisa, já calculado pela tela.</summary>
    /// <param name="Base">o documento do pricing (antes da apresentação): é dele que sai a diária sem impostos e sem despesas</param>
    /// <param name="Apresentado">o documento como o cliente vê (o mesmo da proposta simples)</param>
    /// <param name="ContatoDoRepresentante">o "Contato" do cadastro do representante, pelo nome</param>
    public sealed record Dados(
        Proposta P, PricingParams Params, Pricing.Documento Base, Pricing.Documento Apresentado,
        BillingInfo? Faturamento, Func<string, string?> ContatoDoRepresentante, string? Bancario = null,
        IReadOnlyList<Servicos.NotaProposta>? Notas = null);  // as notas da tela (com tic), já no idioma

    /// <summary>"Proposta-HSAXXX.AFM.000123-rev0.docx" (Quote / Propuesta no inglês e no espanhol).</summary>
    public static string NomeDoArquivo(Proposta p, string extensao)
    {
        var prefixo = p.Idioma switch { "English" => "Quote", "Español" => "Propuesta", _ => "Proposta" };
        var numero = string.IsNullOrWhiteSpace(p.Numero) ? "rascunho" : p.Numero.Trim();
        var nome = $"{prefixo}-{numero}-rev{PropostaWordOu(p.Revisao, "0")}.{extensao}";
        foreach (var c in Path.GetInvalidFileNameChars()) nome = nome.Replace(c, '_');
        return nome;
    }

    public static byte[] Gerar(Dados dados, string? caminhoDoModelo = null)
    {
        var caminho = caminhoDoModelo ?? CaminhoDoModelo;
        var fluxo = new MemoryStream();
        using (var modelo = File.OpenRead(caminho)) modelo.CopyTo(fluxo);
        fluxo.Position = 0;
        using (var doc = WordprocessingDocument.Open(fluxo, true))
        {
            var termos = TermosDasBusDeFora.Ler(Path.GetDirectoryName(Path.GetFullPath(caminho)) ?? ".");
            new PreenchimentoCompleto(doc, dados, termos).Preencher();
        }
        return fluxo.ToArray();
    }

    /// <summary>O mesmo Word, em PDF (Word do computador ou LibreOffice — ver <see cref="PdfDaProposta"/>).</summary>
    public static byte[] GerarPdf(Dados dados) => PdfDaProposta.Converter(Gerar(dados));

    internal static string PropostaWordOu(string? valor, string padrao) =>
        string.IsNullOrWhiteSpace(valor) ? padrao : valor.Trim();
}

/// <summary>O preenchimento do modelo, seção por seção (ver <see cref="PropostaCompleta"/>).</summary>
internal sealed class PreenchimentoCompleto
{
    private readonly WordprocessingDocument _doc;
    private readonly PropostaCompleta.Dados _d;
    private readonly Proposta _p;
    private readonly Pricing.Documento _a;
    private readonly Body _corpo;
    private readonly string _idioma;
    private readonly IReadOnlyList<TermosDasBusDeFora.Bloco> _termos;
    private static readonly CultureInfo Br = new("pt-BR");

    /// <summary>Chile/Peru (ou sem imposto calculado): a proposta mostra só o valor líquido.</summary>
    private readonly bool _semImpostos;

    /// <summary>BU de fora do Brasil (HCHL / HPU): notas a mais e os Términos y Condiciones no fim.</summary>
    private bool DeFora => Servicos.PaisDaBu(_p.Bu) != "Brasil";

    public PreenchimentoCompleto(WordprocessingDocument doc, PropostaCompleta.Dados dados, IReadOnlyList<TermosDasBusDeFora.Bloco> termos)
    {
        _doc = doc;
        _d = dados;
        _p = dados.P;
        _a = dados.Apresentado;
        _termos = termos;
        _corpo = doc.MainDocumentPart!.Document.Body!;
        _idioma = IdiomasDaProposta.Normalizar(_p.Idioma);
        var c = _a.Calculo;
        _semImpostos = c.Pis + c.Cofins + c.Iss <= 0.005;
    }

    public void Preencher()
    {
        Propriedades();
        CamposLigados();
        Capa();
        EnderecoDaBu();
        Contatos();
        Representante();
        TirarPaginaDeConsulta();
        Revisoes();
        Introducao();
        PropostaTecnicaDeServicos();
        NotasComerciais();
        NotasDoServico();
        Exclusos();
        Precos();
        Impostos();
        Pagamento();
        Validade();
        Faturamento();
        TermosNoFim();
        Indice();
        Traduzir();
        TirarRealce();
        Realcar();

        _doc.MainDocumentPart!.Document.Save();
    }

    // ================= textos e valores =================

    /// <summary>O texto no idioma da proposta.</summary>
    private string T3(string pt, string en, string es) => _idioma switch
    {
        IdiomasDaProposta.Ingles => en,
        IdiomasDaProposta.Espanhol => es,
        _ => pt,
    };

    /// <summary>Nome vindo da tabela de custos (português), no idioma da proposta.</summary>
    private string Item(string? texto) => Traducoes.Item(texto, _p.Idioma);

    private string M(double v) => $"{Servicos.Simbolo(_p.Moeda)} {Pricing.Moeda(v)}";

    /// <summary>Valor dentro de uma frase: no inglês, com ponto decimal (a tabela é convertida na tradução).</summary>
    private string Mx(double v) => _idioma == IdiomasDaProposta.Ingles
        ? $"{Servicos.Simbolo(_p.Moeda)} {v.ToString("#,##0.00", CultureInfo.InvariantCulture)}" : M(v);

    private static string Qtd(double v) => v.ToString("0.##", Br);

    private string Pct(double v) => v.ToString("0.##", _idioma == IdiomasDaProposta.Ingles ? CultureInfo.InvariantCulture : Br) + "%";

    private string Data() => Servicos.FmtData(_p.Data);

    private string Referencia() => Servicos.NumeroCompleto(_p);

    // ================= propriedades e campos ligados =================

    private void Propriedades()
    {
        var props = _doc.PackageProperties;
        props.Title = Referencia();
        props.Category = _p.Projeto;
        props.Description = _p.ContatoNome;
        props.Keywords = _p.Referencia;
        props.Creator = _p.PreparadaPor;

        if (_doc.ExtendedFilePropertiesPart?.Properties is { } extendidas)
        {
            extendidas.Company ??= new DocumentFormat.OpenXml.ExtendedProperties.Company();
            extendidas.Company.Text = _p.Cliente;
            extendidas.Save();
        }

        foreach (var parte in _doc.MainDocumentPart!.CustomXmlParts)
        {
            string xml;
            using (var leitura = parte.GetStream(FileMode.Open, FileAccess.Read))
            using (var leitor = new StreamReader(leitura))
                xml = leitor.ReadToEnd();
            if (!xml.Contains("CoverPageProperties")) continue;

            // o campo de data lê a propriedade como data (storeMappedDataAs=dateTime): vai em ISO
            xml = TrocarTag(xml, "PublishDate", DateTime.TryParse(_p.Data, out var dia)
                ? dia.ToString("yyyy-MM-dd'T'00:00:00", CultureInfo.InvariantCulture) : "");
            xml = TrocarTag(xml, "CompanyAddress", Cidade());

            using var escrita = parte.GetStream(FileMode.Create, FileAccess.Write);
            using var escritor = new StreamWriter(escrita);
            escritor.Write(xml);
        }
    }

    /// <summary>Cidade da proposta; no Brasil, com o estado ("Itatiba - SP").</summary>
    private string Cidade()
    {
        var cidade = (_p.Cidade ?? "").Trim();
        if (_p.Moeda != "BRL" || Servicos.PaisDaBu(_p.Bu) != "Brasil") return cidade;
        var uf = (_p.Estado ?? "").Trim();
        return cidade.Length == 0 ? uf : uf.Length == 0 ? cidade : $"{cidade} - {uf}";
    }

    private static string TrocarTag(string xml, string tag, string valor)
    {
        var seguro = System.Security.SecurityElement.Escape(valor ?? "") ?? "";
        var vazia = $"<{tag}/>";
        if (xml.Contains(vazia)) return xml.Replace(vazia, $"<{tag}>{seguro}</{tag}>");
        var abre = xml.IndexOf($"<{tag}>", StringComparison.Ordinal);
        var fecha = xml.IndexOf($"</{tag}>", StringComparison.Ordinal);
        if (abre < 0 || fecha < abre) return xml;
        return xml[..(abre + tag.Length + 2)] + seguro + xml[fecha..];
    }

    /// <summary>
    /// Os campos da capa, do cabeçalho e da primeira nota, ligados às
    /// propriedades. Sem valor o campo SAI — senão o Word volta a mostrar o
    /// exemplo, e a proposta iria para o cliente escrito "[Categoria]".
    /// </summary>
    private void CamposLigados()
    {
        var valores = new Dictionary<string, string>
        {
            ["Empresa"] = _p.Cliente,
            ["Categoria"] = _p.Projeto,
            ["Comentários"] = _p.ContatoNome,
            ["Título"] = Referencia(),
            ["Endereço da Empresa"] = Cidade(),
            ["Palavras-chave"] = _p.Referencia,
            ["Data de Publicação"] = Data(),
        };

        foreach (var parte in Partes())
        {
            foreach (var sdt in parte.Descendants<SdtElement>().ToList())
            {
                var alias = sdt.SdtProperties?.GetFirstChild<SdtAlias>()?.Val?.Value;
                if (alias is null || !valores.TryGetValue(alias, out var valor)) continue;

                if ((valor ?? "").Trim().Length == 0)
                {
                    Desembrulhar(sdt);
                    continue;
                }

                sdt.SdtProperties?.GetFirstChild<ShowingPlaceholder>()?.Remove();
                // a data fica como texto: sem o vínculo, o Word e o LibreOffice mostram o que foi escrito aqui
                if (alias == "Data de Publicação") sdt.SdtProperties?.GetFirstChild<DataBinding>()?.Remove();
                foreach (var cinza in sdt.Descendants<Color>().ToList()) cinza.Remove();

                var textos = sdt.Descendants<Text>().ToList();
                if (textos.Count == 0) continue;
                textos[0].Text = valor!;
                textos[0].Space = SpaceProcessingModeValues.Preserve;
                foreach (var sobra in textos.Skip(1)) sobra.Remove();
            }
            parte.Save();
        }
    }

    private static void Desembrulhar(SdtElement sdt)
    {
        var conteudo = sdt.ChildElements.FirstOrDefault(e =>
            e is SdtContentBlock or SdtContentRun or SdtContentCell or SdtContentRow);
        if (conteudo is null || sdt.Parent is null) { sdt.Remove(); return; }

        foreach (var texto in conteudo.Descendants<Text>().ToList()) texto.Text = "";
        foreach (var filho in conteudo.ChildElements.ToList())
        {
            filho.Remove();
            sdt.Parent.InsertBefore(filho, sdt);
        }
        sdt.Remove();
    }

    private static void Abrir(SdtElement sdt)
    {
        var conteudo = sdt.ChildElements.FirstOrDefault(e =>
            e is SdtContentBlock or SdtContentRun or SdtContentCell or SdtContentRow);
        if (conteudo is null || sdt.Parent is null) { sdt.Remove(); return; }
        foreach (var filho in conteudo.ChildElements.ToList())
        {
            filho.Remove();
            sdt.Parent.InsertBefore(filho, sdt);
        }
        sdt.Remove();
    }

    // ================= capa =================

    private Table Capa0() => Tabelas().First();

    private void Capa()
    {
        var capa = Capa0();
        Rotulo(capa, "E-mail:", _p.ContatoEmail);
        Rotulo(capa, "Fone:", _p.ContatoTelefone);
        MesmaFonteDoCliente(capa);
        Rotulo(capa, "Preparada por:", _p.PreparadaPor);

        // capa nova (dez/2026): cliente em bloco, nossa/sua referência, elaborado e revisado
        Rotulo(capa, "Nossa referência:", Referencia());
        Rotulo(capa, "Sua referência:", _p.Referencia);
        Rotulo(capa, "Elaborado:", _p.PreparadaPor);
        Rotulo(capa, "Revisado:", _p.RevisadaPor);
        MesmoFormato(capa, "Elaborado:", "Nossa referência:");
        BlocoDoCliente(capa);

        // a faixa azul: Howden Chile / Howden Perú (a HSA fica com Howden South America)
        if (DeFora && capa.Descendants<Paragraph>().FirstOrDefault(p => Texto(p).Trim() == "Howden South America") is { } faixa)
            Escrever(faixa, Servicos.NomeCurtoBu(_p.Bu));
    }

    /// <summary>O valor de um rótulo com a mesma fonte do valor de outro (a célula vazia do modelo não tem fonte).</summary>
    private static void MesmoFormato(Table capa, string deRotulo, string paraRotulo)
    {
        var molde = Celula(capa, deRotulo)?.NextSibling<TableCell>()?.Descendants<Run>()
            .FirstOrDefault(r => r.Elements<Text>().Any())?.RunProperties;
        if (molde is null || Celula(capa, paraRotulo)?.NextSibling<TableCell>() is not { } alvo) return;
        foreach (var run in alvo.Descendants<Run>().Where(r => r.Elements<Text>().Any()))
        {
            run.RunProperties?.Remove();
            run.PrependChild((RunProperties)molde.CloneNode(true));
        }
    }

    /// <summary>
    /// O bloco do cliente da capa nova: uma linha por campo ({cliente.nome},
    /// {cliente.cidade}, {cliente.contato.nome}, .telefone, .email). Campo vazio, a linha sai.
    /// </summary>
    private void BlocoDoCliente(Table capa)
    {
        var valores = new Dictionary<string, string>
        {
            ["{cliente.nome}"] = _p.Cliente,
            ["{cliente.cidade}"] = Cidade(),
            ["{cliente.contato.nome}"] = _p.ContatoNome,
            ["{cliente.contato.telefone}"] = _p.ContatoTelefone,
            ["{cliente.contato.email}"] = _p.ContatoEmail,
        };
        foreach (var p in capa.Descendants<Paragraph>().ToList())
        {
            var texto = Texto(p).Trim();
            if (!valores.TryGetValue(texto, out var valor)) continue;
            if (string.IsNullOrWhiteSpace(valor)) p.Remove();
            else Escrever(p, valor.Trim());
        }
    }

    private void MesmaFonteDoCliente(Table capa)
    {
        var empresa = capa.Descendants<SdtElement>()
            .FirstOrDefault(s => s.SdtProperties?.GetFirstChild<SdtAlias>()?.Val?.Value == "Empresa");
        var molde = empresa?.Descendants<Run>().FirstOrDefault(r => r.Elements<Text>().Any(t => t.Text.Trim().Length > 0))?.RunProperties;
        if (molde is null) return;

        var alvos = new List<OpenXmlElement>();
        foreach (var rotulo in new[] { "E-mail:", "Fone:", "Preparada por:" })
            if (Celula(capa, rotulo)?.NextSibling<TableCell>() is { } valor) alvos.Add(valor);
        alvos.AddRange(capa.Descendants<SdtElement>()
            .Where(s => s.SdtProperties?.GetFirstChild<SdtAlias>()?.Val?.Value is
                "Comentários" or "Endereço da Empresa" or "Categoria" or "Título" or "Data de Publicação" or "Palavras-chave"));
        foreach (var alvo in alvos)
            foreach (var run in alvo.Descendants<Run>().Where(r => r.Elements<Text>().Any()))
            {
                run.RunProperties?.Remove();
                run.PrependChild((RunProperties)molde.CloneNode(true));
            }
    }

    private static void Rotulo(Table tabela, string rotulo, string valor)
    {
        if (Celula(tabela, rotulo) is not { } celula) return;
        if (celula.NextSibling<TableCell>() is { } seguinte)
            EscreverNaCelula(seguinte, new[] { valor ?? "" });
    }

    /// <summary>O endereço da BU: o modelo traz os quatro; fica o da BU da proposta e o "Web:".</summary>
    private void EnderecoDaBu()
    {
        var marcas = new Dictionary<string, string>
        {
            ["HSA-SP"] = "Osvaldo Berto", ["HSA-ES"] = "Rua 4E", ["HCHL"] = "Cordillera", ["HPU"] = "Guillermo Marconi",
        };
        var escolhida = marcas.GetValueOrDefault((_p.Bu ?? "").Trim(), "Osvaldo Berto");

        var celula = Capa0().Descendants<TableCell>()
            .FirstOrDefault(c => Texto(c).Contains("Osvaldo Berto", StringComparison.Ordinal));
        if (celula is null) return;

        var blocos = new List<List<Paragraph>> { new() };
        foreach (var p in celula.Elements<Paragraph>())
        {
            if (Texto(p).Trim().Length == 0) blocos.Add(new());
            else blocos[^1].Add(p);
        }
        foreach (var bloco in blocos)
        {
            var texto = string.Join(" ", bloco.Select(Texto));
            if (texto.Contains(escolhida, StringComparison.Ordinal) || texto.Contains("Web:", StringComparison.Ordinal)) continue;
            foreach (var p in bloco) p.Remove();
        }

        var brancos = celula.Elements<Paragraph>().Where(p => Texto(p).Trim().Length == 0).ToList();
        var web = celula.Elements<Paragraph>().FirstOrDefault(p => Texto(p).Contains("Web:", StringComparison.Ordinal));
        foreach (var b in brancos) b.Remove();
        if (web is not null && brancos.Count > 0) celula.InsertBefore((Paragraph)brancos[0].CloneNode(true), web);
    }

    /// <summary>
    /// Os contatos Howden: na capa fica a linha do diretor de vendas e, ao lado
    /// dele, quem assina a proposta (o vendedor) — com o cartão que o modelo já
    /// tem dele, ou com os dados digitados na proposta.
    /// </summary>
    private void Contatos()
    {
        var capa = Capa0();
        var doDiretor = capa.Elements<TableRow>().FirstOrDefault(l => Texto(l).Contains("Geraldini", StringComparison.Ordinal));
        if (doDiretor is null) return;
        var celulas = doDiretor.Elements<TableCell>().ToList();
        if (celulas.Count < 2) return;
        var molde = celulas[^1];

        var linhas = LinhasDoVendedor();
        for (var i = 0; i < celulas.Count - 1; i++)
        {
            if (i == 0 && linhas.Count > 0) ComoOMolde(celulas[i], molde, linhas);
            else EscreverNaCelula(celulas[i], new[] { "" });
        }
    }

    private List<string> LinhasDoVendedor()
    {
        var nomeVendedor = (_p.AssinaNome ?? "").Trim();
        if (nomeVendedor.Length == 0) return new();
        // o mesmo diretor que já está na capa não se repete
        if (Textos.Simples(nomeVendedor).Contains("geraldini")) return new();

        var nome = Textos.Simples(nomeVendedor);
        var partes = nome.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var contatos = Tabelas().Skip(1).FirstOrDefault(t => Texto(t).Contains("@chartindustries.com", StringComparison.Ordinal));
        if (contatos is not null && partes.Length > 0)
        {
            foreach (var cel in contatos.Descendants<TableCell>())
            {
                var ps = cel.Elements<Paragraph>().Select(Texto).Where(t => t.Trim().Length > 0).ToList();
                if (ps.Count == 0) continue;
                var doCartao = Textos.Simples(ps[0]);
                if (partes.All(doCartao.Contains) || doCartao == nome) return ps;
            }
        }
        var fones = (_p.AssinaFones ?? "").Split(new[] { '/', '|', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new[] { nomeVendedor, _p.AssinaCargo ?? "" }.Concat(fones).Append(_p.AssinaEmail ?? "")
            .Where(s => s.Trim().Length > 0).Select(s => s.Trim()).ToList();
    }

    private static void ComoOMolde(TableCell celula, TableCell molde, IReadOnlyList<string> linhas)
    {
        foreach (var antigo in celula.Elements<Paragraph>().ToList()) antigo.Remove();
        foreach (var p in molde.Elements<Paragraph>()) celula.Append((Paragraph)p.CloneNode(true));
        if (molde.TableCellProperties?.GetFirstChild<TableCellVerticalAlignment>() is { } alinhamento)
        {
            celula.TableCellProperties ??= new TableCellProperties();
            celula.TableCellProperties.GetFirstChild<TableCellVerticalAlignment>()?.Remove();
            celula.TableCellProperties.Append((TableCellVerticalAlignment)alinhamento.CloneNode(true));
        }
        EscreverNaCelula(celula, linhas);
    }

    /// <summary>
    /// O representante: fica só o desta proposta (Rep 1 e Rep 2), com o
    /// contato do cadastro — ou o que o modelo traz dele. Sem representante, a linha sai.
    /// </summary>
    private void Representante()
    {
        var celula = Capa0().Descendants<TableCell>()
            .FirstOrDefault(c => Texto(c).TrimStart().StartsWith("Representante:", StringComparison.Ordinal));
        if (celula is null) return;

        var reps = new[] { _p.Representante, _p.Representante2 }
            .Select(r => (r ?? "").Trim()).Where(r => r.Length > 0 && r != "-").Distinct().ToList();
        if (reps.Count == 0)
        {
            celula.Ancestors<TableRow>().FirstOrDefault()?.Remove();
            return;
        }

        var linhas = new List<string> { "Representante:" };
        linhas.AddRange(reps.Select(r => _d.ContatoDoRepresentante(r) is { Length: > 0 } c ? c : ContatoNoModelo(r)));
        EscreverNaCelula(celula, linhas);
    }

    private string ContatoNoModelo(string nome)
    {
        var chave = nome;
        foreach (var corte in new[] { " (", " <", " >" })
            if (chave.IndexOf(corte, StringComparison.Ordinal) is var i and > 0) chave = chave[..i];
        chave = Textos.Simples(chave);
        if (chave.Length < 3) return nome;

        var inicio = Achar("Representante:");
        var fim = Achar("Consulta REPRESENTANTES");
        if (inicio is null || fim is null) return nome;
        var linha = Entre(inicio, fim).OfType<Paragraph>()
            .FirstOrDefault(p => Textos.Simples(Texto(p)).Contains(chave));
        return linha is null ? nome : Texto(linha).Trim();
    }

    /// <summary>A página de CONSULTA (contatos e representantes) sai inteira, com a quebra de página dela.</summary>
    private void TirarPaginaDeConsulta()
    {
        var contatos = Tabelas().Skip(1).FirstOrDefault(t => Texto(t).Contains("@chartindustries.com", StringComparison.Ordinal));
        var consulta = Achar("Consulta REPRESENTANTES");
        if (contatos is null || consulta is null) return;

        var fim = _corpo.ChildElements.SkipWhile(e => e != consulta).Skip(1)
            .OfType<Paragraph>().FirstOrDefault(p => p.Descendants<Break>().Any(b => b.Type?.Value == BreakValues.Page));

        var apagar = new List<OpenXmlElement>();
        var dentro = false;
        foreach (var e in _corpo.ChildElements)
        {
            if (e == contatos) dentro = true;
            if (dentro) apagar.Add(e);
            if (e == (fim ?? (OpenXmlElement)consulta)) break;
        }
        foreach (var e in apagar) e.Remove();

        if (Capa0().NextSibling<Paragraph>() is { } quebra &&
            quebra.Descendants<Break>().Any(b => b.Type?.Value == BreakValues.Page) && Texto(quebra).Trim().Length == 0 &&
            // a capa nova tem a foto, os logos e o "Service" ancorados neste parágrafo: aí ele fica
            !quebra.Descendants<Drawing>().Any() && !quebra.Descendants<AlternateContent>().Any() &&
            quebra.NextSibling<Paragraph>() is { } seguinte)
        {
            quebra.Remove();
            seguinte.ParagraphProperties ??= new ParagraphProperties();
            seguinte.ParagraphProperties.PageBreakBefore = new PageBreakBefore();
        }
    }

    private void Revisoes()
    {
        var tabela = Tabelas().FirstOrDefault(t => Texto(t).StartsWith("Rev.", StringComparison.Ordinal));
        if (tabela is null) return;
        var linhas = tabela.Elements<TableRow>().ToList();
        if (linhas.Count < 2) return;

        var celulas = linhas[1].Elements<TableCell>().ToList();
        if (celulas.Count < 4) return;
        EscreverNaCelula(celulas[0], new[] { PropostaCompleta.PropostaWordOu(_p.Revisao, "0") });
        EscreverNaCelula(celulas[1], new[] { _p.PreparadaPor ?? "" });
        EscreverNaCelula(celulas[2], new[] { _p.RevisadaPor ?? "" });
        foreach (var vazia in linhas.Skip(2)) vazia.Remove();

        // a coluna "Descrição:" sai (como no AFM, pedido da equipe): a largura dela vai para "Exec"
        var colunas = tabela.GetFirstChild<TableGrid>()?.Elements<GridColumn>().ToList();
        if (colunas is { Count: 4 })
        {
            int N(StringValue? v) => int.TryParse(v?.Value, out var n) ? n : 0;
            colunas[1].Width = (N(colunas[1].Width) + N(colunas[3].Width)).ToString();
            colunas[3].Remove();
            foreach (var linha in tabela.Elements<TableRow>())
                if (linha.Elements<TableCell>().ToList() is { Count: 4 } cels) cels[3].Remove();
            var total = colunas.Take(3).Sum(c => N(c.Width));
            if (total > 0)
                foreach (var linha in tabela.Elements<TableRow>())
                {
                    var cels = linha.Elements<TableCell>().ToList();
                    if (cels.Count != 3) continue;
                    for (var i = 0; i < 3; i++)
                    {
                        var props = cels[i].TableCellProperties ??= new TableCellProperties();
                        props.TableCellWidth = new TableCellWidth { Type = TableWidthUnitValues.Pct, Width = (N(colunas[i].Width) * 5000 / total).ToString() };
                    }
                }
        }
    }

    // ================= introdução e preço =================

    private void Introducao()
    {
        var contato = (_p.ContatoNome ?? "").Trim();
        if (Achar("Prezado Sr.") is { } saudacao)
            Escrever(saudacao, contato.Length > 0
                ? T3($"Prezado(a) Sr(a). {contato},", $"Dear {contato},", $"Estimado/a {contato},")
                : T3("Prezados Senhores,", "Dear Sirs,", "Estimados señores,"));

        var cliente = PropostaCompleta.PropostaWordOu(_p.Cliente, "—");
        var escopo = string.IsNullOrWhiteSpace(_p.EscopoServico) ? "" : " – " + Item(_p.EscopoServico);
        if (Achar("Howden tem a satisfação de apresentar") is { } apresentacao)
            Escrever(apresentacao, T3(
                $"Howden tem a satisfação de apresentar para {cliente} sua oferta para a prestação de serviços de assessoria técnica{escopo}.",
                $"Howden is pleased to present {cliente} with its proposal for technical assistance services{escopo}.",
                $"Howden tiene la satisfacción de presentar a {cliente} su oferta para la prestación de servicios de asesoría técnica{escopo}."));
    }

    /// <summary>
    /// A apresentação de preços no padrão da proposta de serviços da equipe
    /// ("Proposta Comercial de Serviços"): o título vira PREÇOS, a data prevista
    /// do serviço, a tabela ASSESSORIA TÉCNICA (serviços, obs, horas, valor hora,
    /// valor 1 diária, qtd. diária, total), a tabela DESPESAS, o TOTAL C/
    /// IMPOSTOS, o resumo (sem impostos / c/ PIS e COFINS / c/ PIS, COFINS e
    /// ISS), os itens opcionais (INFORMAÇÕES COMPLEMENTARES — NÃO INCLUSO) e
    /// as notas (*) e (**). Os valores são os mesmos da proposta simples.
    /// </summary>
    private void Precos()
    {
        if (Titulo1("Proposta Comercial de Serviços") is { } secao)
            Escrever(secao, T3("Proposta Comercial de Serviços", "Commercial Proposal for Services", "Oferta Comercial de Servicios"));

        var titulo = Titulo2("Preço");
        if (titulo is null) return;
        Escrever(titulo, T3("Preços", "Prices", "Precios"));

        // o exemplo do modelo (data prevista, tabelas, resumo, opcionais e as
        // notas (*) e (**)) sai até as NOTAS IMPORTANTES: a apresentação é montada aqui
        var fim = _corpo.ChildElements.SkipWhile(e => e != titulo).Skip(1).FirstOrDefault(e =>
            e is Table t && Texto(t).TrimStart().StartsWith("NOTAS IMPORTANTES", StringComparison.Ordinal) ||
            e is Paragraph p && EhTitulo2(p) || e is SectionProperties);
        if (fim is not null)
            foreach (var e in Entre(titulo, fim)) e.Remove();

        OpenXmlElement depois = titulo;
        void Por(OpenXmlElement e) { depois.InsertAfterSelf(e); depois = e; }
        foreach (var e in BlocoDePrecos()) Por(e);
    }

    // ---------- a apresentação de preços (tabelas montadas aqui, no estilo do modelo) ----------

    private const string AzulHowden = "004785";
    private const string Linha = "404040";

    private int LarguraUtil()
    {
        var sp = _corpo.Elements<SectionProperties>().LastOrDefault();
        var w = (int?)(sp?.GetFirstChild<PageSize>()?.Width?.Value) ?? 11906;
        var m = sp?.GetFirstChild<PageMargin>();
        var util = w - (int)(m?.Left?.Value ?? 851) - (int)(m?.Right?.Value ?? 851);
        return util > 3000 ? util : 10204;
    }

    private static Run Rx(string t, bool negrito = false, int tamanho = 16, string? cor = null)
    {
        var rp = new RunProperties(new RunFonts { Ascii = "Arial", HighAnsi = "Arial", ComplexScript = "Arial" });
        if (negrito) { rp.Append(new Bold()); rp.Append(new BoldComplexScript()); }
        if (cor is not null) rp.Append(new Color { Val = cor });
        rp.Append(new FontSize { Val = tamanho.ToString(CultureInfo.InvariantCulture) });
        rp.Append(new FontSizeComplexScript { Val = tamanho.ToString(CultureInfo.InvariantCulture) });
        return new Run(rp, new Text(t) { Space = SpaceProcessingModeValues.Preserve });
    }

    private static Paragraph Px(JustificationValues alinhar, int antes, int depois, params Run[] runs)
    {
        var p = new Paragraph(new ParagraphProperties(
            new SpacingBetweenLines { Before = antes.ToString(CultureInfo.InvariantCulture), After = depois.ToString(CultureInfo.InvariantCulture), Line = "240", LineRule = LineSpacingRuleValues.Auto },
            new Justification { Val = alinhar }));
        foreach (var r in runs) p.Append(r);
        return p;
    }

    [Flags]
    private enum Bordas { Nenhuma = 0, Cima = 1, Baixo = 2, Esquerda = 4, Direita = 8, Todas = 15 }

    private static TableCell Cx(int largura, Paragraph p, int span = 1, string? fundo = null, Bordas bordas = Bordas.Nenhuma)
    {
        var props = new TableCellProperties(new TableCellWidth { Width = largura.ToString(CultureInfo.InvariantCulture), Type = TableWidthUnitValues.Dxa });
        if (span > 1) props.Append(new GridSpan { Val = span });
        if (bordas != Bordas.Nenhuma)
        {
            BorderType B<TB>(Bordas qual) where TB : BorderType, new() => bordas.HasFlag(qual)
                ? new TB { Val = BorderValues.Single, Size = 6, Color = Linha, Space = 0 }
                : new TB { Val = BorderValues.Nil };
            props.Append(new TableCellBorders(B<TopBorder>(Bordas.Cima), B<LeftBorder>(Bordas.Esquerda),
                B<BottomBorder>(Bordas.Baixo), B<RightBorder>(Bordas.Direita)));
        }
        if (fundo is not null) props.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = fundo });
        props.Append(new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center });
        return new TableCell(props, p);
    }

    private Table Tx(int[] larguras)
    {
        var total = larguras.Sum();
        var t = new Table(new TableProperties(
            new TableWidth { Width = total.ToString(CultureInfo.InvariantCulture), Type = TableWidthUnitValues.Dxa },
            new TableBorders(
                new TopBorder { Val = BorderValues.Nil }, new LeftBorder { Val = BorderValues.Nil },
                new BottomBorder { Val = BorderValues.Nil }, new RightBorder { Val = BorderValues.Nil },
                new InsideHorizontalBorder { Val = BorderValues.Nil }, new InsideVerticalBorder { Val = BorderValues.Nil }),
            new TableLayout { Type = TableLayoutValues.Fixed },
            new TableCellMarginDefault(
                new TopMargin { Width = "30", Type = TableWidthUnitValues.Dxa },
                new TableCellLeftMargin { Width = 70, Type = TableWidthValues.Dxa },
                new BottomMargin { Width = "30", Type = TableWidthUnitValues.Dxa },
                new TableCellRightMargin { Width = 70, Type = TableWidthValues.Dxa })));
        var grade = new TableGrid();
        foreach (var l in larguras) grade.Append(new GridColumn { Width = l.ToString(CultureInfo.InvariantCulture) });
        t.Append(grade);
        return t;
    }

    /// <summary>As larguras das colunas (em %) na largura útil da página.</summary>
    private int[] Colunas(params int[] pcts)
    {
        var util = LarguraUtil();
        var ws = pcts.Select(p => util * p / 100).ToArray();
        ws[^1] += util - ws.Sum();
        return ws;
    }

    private static TableRow LinhaNaoQuebra(params TableCell[] celulas)
    {
        var r = new TableRow(new TableRowProperties(new CantSplit()));
        foreach (var c in celulas) r.Append(c);
        return r;
    }

    /// <summary>A faixa azul com o nome da tabela (ASSESSORIA TÉCNICA, DESPESAS...).</summary>
    private static TableRow Faixa(string titulo, int[] w) =>
        LinhaNaoQuebra(Cx(w.Sum(), Px(JustificationValues.Left, 20, 20, Rx(titulo, true, 18, "FFFFFF")), w.Length, AzulHowden));

    private static TableRow Cabecalho(int[] w, JustificationValues[] al, params string[] textos) =>
        LinhaNaoQuebra(textos.Select((t, i) => Cx(w[i], Px(al[i], 0, 0, Rx(t, true, 14)), bordas: Bordas.Todas)).ToArray());

    private static TableRow LinhaDeValores(int[] w, JustificationValues[] al, params string[] textos) =>
        LinhaNaoQuebra(textos.Select((t, i) => Cx(w[i], Px(al[i], 0, 0, Rx(t, false, 15)))).ToArray());

    /// <summary>A linha de total, numa caixa: o rótulo ocupa as colunas até a última, o valor fica na última.</summary>
    private static TableRow LinhaDeTotal(int[] w, string rotulo, string valor) =>
        LinhaNaoQuebra(
            Cx(w.Take(w.Length - 1).Sum(), Px(JustificationValues.Left, 20, 20, Rx(rotulo, true, 15)), w.Length - 1,
               bordas: Bordas.Cima | Bordas.Baixo | Bordas.Esquerda),
            Cx(w[^1], Px(JustificationValues.Right, 20, 20, Rx(valor, true, 15)), bordas: Bordas.Cima | Bordas.Baixo | Bordas.Direita));

    private static Paragraph Espaco(int depois = 120) => Px(JustificationValues.Left, 0, depois, Rx("", false, 8));

    private IEnumerable<OpenXmlElement> BlocoDePrecos()
    {
        var L = Servicos.Labels(_p.Idioma);
        var en = _idioma == IdiomasDaProposta.Ingles;
        var es = _idioma == IdiomasDaProposta.Espanhol;
        string Mx0(double v) => Pricing.Moeda0(v);
        var E = JustificationValues.Left; var C = JustificationValues.Center; var D = JustificationValues.Right;

        // Chile/Peru (sem impostos): só o valor líquido, sem "c/ impostos" nos rótulos
        var totalAssessoria = _semImpostos ? T3("TOTAL ASSESSORIA TÉCNICA", "TOTAL TECHNICAL ASSISTANCE", "TOTAL ASESORÍA TÉCNICA") : L.TotalAssessoria;
        var totalDespesas = _semImpostos ? T3("TOTAL DESPESAS", "TOTAL EXPENSES", "TOTAL GASTOS") : L.TotalDespesas;
        var totalGeral = _semImpostos ? T3("VALOR TOTAL", "TOTAL AMOUNT", "VALOR TOTAL") : L.TotalComImpostos;

        // data prevista para o serviço (em branco: pede ao cliente, em vermelho)
        var data = (_p.DataPrevistaServico ?? "").Trim();
        yield return Px(JustificationValues.Left, 60, 60,
            Rx(T3("DATA PREVISTA PARA O SERVIÇO: ", "EXPECTED SERVICE DATE: ", "FECHA PREVISTA PARA EL SERVICIO: "), false, 18),
            data.Length > 0 ? Rx(data, true, 18) : Rx(T3("FAVOR INFORMAR", "PLEASE INFORM", "FAVOR INFORMAR"), false, 18, "C00000"));
        yield return Px(JustificationValues.Left, 120, 160,
            Rx(T3("Preços conforme Proposta Técnica de Serviços.",
                  "Prices according to the Technical Proposal for Services.",
                  "Precios según la Propuesta Técnica de Servicios."), false, 18));

        // ---- ASSESSORIA TÉCNICA ----
        if (_a.MO.Count > 0)
        {
            var w = Colunas(22, 17, 7, 12, 13, 11, 18);
            var al = new[] { E, E, C, D, D, C, D };
            var t = Tx(w);
            t.Append(Faixa(L.Assessoria, w));
            t.Append(Cabecalho(w, al, L.Servico, L.Obs, L.Horas, L.ValorHora, L.ValorDiaria, L.QtdDiaria, L.ValorTotal));
            foreach (var l in _a.MO)
                t.Append(LinhaDeValores(w, al, "- " + Item(l.Servico), Item(l.Obs), Mx0(l.Horas), M(l.ValorHora),
                    l.ValorDiaria <= 0 ? "—" : M(l.ValorDiaria), Mx0(l.QtdDiaria), M(l.ValorTotal)));
            t.Append(LinhaDeTotal(w, totalAssessoria, M(_a.TotalMO)));
            yield return t;
            yield return Espaco(200);
        }

        // ---- DESPESAS (a custo + taxa administrativa) ----
        if (_a.Despesas.Count > 0)
        {
            var w = Colunas(26, 36, 8, 14, 16);
            var al = new[] { E, E, C, D, D };
            var titulo = L.Despesas;
            if (_a.TaxaAdmPct > 0)
            {
                var adm = Pricing.Moeda0(_a.TaxaAdmPct);
                titulo += en ? $" (includes {adm}% administrative fee)" : es ? $" (incluye {adm}% de tasa administrativa)" : $" (incluso {adm}% de taxa administrativa)";
            }
            var t = Tx(w);
            t.Append(Faixa(titulo, w));
            t.Append(Cabecalho(w, al, L.Despesas, L.Obs, L.Qtd, L.ValorUnit, L.ValorTotal));
            foreach (var d in _a.Despesas)
                t.Append(LinhaDeValores(w, al, "- " + Item(d.Despesa), Item(d.Obs), Mx0(d.Qtd), M(d.ValorUnitario), M(d.ValorTotal)));
            t.Append(LinhaDeTotal(w, totalDespesas, M(_a.TotalDespesas)));
            yield return t;
            yield return Espaco(200);
        }

        // ---- deslocamento (sem despesas: táxi + passagem numa linha própria) ----
        if (_a.Deslocamento > 0.004)
        {
            var adm = Pricing.Moeda0(_a.TaxaAdmPct);
            var obs = _a.TaxaAdmPct <= 0 ? L.DeslocamentoObs : T3(
                $"Táxi + passagem aérea — custo + {adm}% de taxa administrativa",
                $"Taxi + airfare — cost + {adm}% administrative fee",
                $"Taxi + pasaje aéreo — costo + {adm}% de tasa administrativa");
            var t = Tx(Colunas(80, 20));
            t.Append(LinhaDeTotal(Colunas(80, 20), $"{L.Deslocamento} — {obs}", M(_a.Deslocamento)));
            yield return t;
            yield return Espaco(200);
        }

        // ---- TOTAL C/ IMPOSTOS ----
        {
            var w = Colunas(80, 20);
            var t = Tx(w);
            t.Append(LinhaDeTotal(w, totalGeral, M(_a.Total)));
            yield return t;
            yield return Espaco(240);
        }

        // ---- valor sem impostos / c/ PIS e COFINS / c/ PIS, COFINS e ISS ----
        if (!_semImpostos)
        {
            var (semImp, comPisCofins) = Pricing.ResumoDoTotal(_a);
            var w = Colunas(45, 25, 30);
            var t = Tx(w);
            foreach (var (rotulo, valor) in new[] { (L.SemImpostos, semImp), (L.ComPisCofins, comPisCofins), (L.ComPisCofinsIss, _a.Total) })
                t.Append(LinhaNaoQuebra(
                    Cx(w[0], Px(E, 10, 10, Rx(rotulo, true, 15))),
                    Cx(w[1], Px(D, 10, 10, Rx(M(valor), true, 15))),
                    Cx(w[2], Px(E, 10, 10, Rx("", false, 15)))));
            yield return t;
            yield return Espaco(240);
        }

        // ---- itens opcionais: diárias adicionais e horas extras (não inclusos) ----
        var adicionais = Pricing.DiariasAdicionais(_a);
        if (adicionais.Count > 0)
        {
            yield return Px(E, 120, 120, Rx(T3("Preços dos Itens Opcionais (Não Inclusos)", "Prices of Optional Items (Not Included)",
                                                "Precios de los Ítems Opcionales (No Incluidos)"), false, 20));
            var w = Colunas(24, 46, 8, 22);
            var al = new[] { E, E, C, D };
            var t = Tx(w);
            t.Append(Faixa(L.Complementares, w));
            t.Append(Cabecalho(w, al, L.Descricao, L.Obs, L.Qtd, _semImpostos ? L.ValorTotal : L.ComPisCofinsIss));
            foreach (var a in adicionais)
                t.Append(LinhaDeValores(w, al, "- " + Item(a.Servico), Item(a.Obs), "1", M(a.Valor)));
            yield return t;
            yield return Espaco(200);
        }

        // ---- notas (*) e (**) ----
        yield return Px(JustificationValues.Both, 120, 20, Rx(T3(
            "(*) A descrição do serviço deverá estar presente na ordem de compra, assim como os valores de diárias adicionais e horas extras não inclusas.",
            "(*) The description of the service must appear on the purchase order, as well as the rates for additional days and overtime not included.",
            "(*) La descripción del servicio deberá estar en la orden de compra, así como los valores de días adicionales y horas extras no incluidos."), false, 18));
        yield return Px(JustificationValues.Both, 0, 200, Rx(T3(
            "(**) Importante nos informar a data prevista para a realização do serviço com antecedência, visando analisarmos a disponibilidade dos técnicos na data requerida.",
            "(**) Please inform us in advance of the expected date for the service, so that we can check the availability of our technicians on the requested date.",
            "(**) Es importante informarnos con anticipación la fecha prevista para la realización del servicio, para analizar la disponibilidad de los técnicos en la fecha requerida."), false, 18));
    }

    /// <summary>HCHL / HPU: as Notas Comerciais começam com as duas notas a mais da equipe de lá.</summary>
    private void NotasComerciais()
    {
        if (!DeFora || _corpo.Descendants<Paragraph>().FirstOrDefault(p => Texto(p).Contains("Excluso de nosso fornecimento qualquer item", StringComparison.Ordinal)) is not { } primeira)
            return;
        foreach (var texto in new[]
        {
            "Os preços e condições considerados nesta oferta aplicam-se somente se forem comprados todos os itens aqui ofertados. Caso contrário, os preços e condições podem estar sujeitos a alterações.",
            "Não está incluído no escopo qualquer documento associado para realizar a importação (certificado EUR1, catálogos, ficha técnica etc.). Caso necessário, solicitar junto com o pedido ou com a ordem de compra para ser incorporado ao pedido.",
        })
        {
            var nota = (Paragraph)primeira.CloneNode(true);
            Escrever(nota, texto);
            primeira.InsertBeforeSelf(nota);
        }
    }

    // ================= impostos =================

    /// <summary>
    /// Impostos Vigentes de serviço: PIS, COFINS e ISS, inclusos no preço (as
    /// alíquotas da proposta). ICMS e IPI são de produto e saem. Chile/Peru:
    /// só o valor líquido, sem a lei brasileira e sem o detalhamento.
    /// </summary>
    private void Impostos()
    {
        var pis = Achar("PIS: 1,65%");
        var cofins = Achar("COFINS: 7,6%");
        var iss = Paragrafos().FirstOrDefault(p => Texto(p).TrimStart().StartsWith("ISS:", StringComparison.Ordinal));
        // os códigos fiscais do modelo: fica só o do serviço desta proposta
        var codigoAssessoria = Achar("Código fiscal: 17.01");
        var codigoTreinamento = Achar("Código fiscal: 8.02");
        var apagar = new List<Paragraph?>
        {
            Achar("IMPOSTO ISS SERRA"), Achar("Código fiscal: 14.01"), Achar("Código fiscal: 7.01"),
        };

        if (_semImpostos)
        {
            var empresa = Servicos.NomeCurtoBu(_p.Bu);
            // país com retenção cadastrada (Colômbia, Guatemala…): só a linha da retenção
            if (pis is not null && _a.Calculo.Retencao > 0.005)
                Escrever(pis, Servicos.TextoRetencao(_d.Params, _p.Idioma));
            // exportação sem retenção cadastrada para o país
            else if (pis is not null && Servicos.PaisExportacao(_p) is not null)
                Escrever(pis, T3("Impostos ou retenções não inclusos.", "Taxes or withholdings not included.", "Impuestos o retenciones no incluidos."));
            else if (pis is not null) Escrever(pis, T3(
                $"Os preços cotados não incluem nenhum tipo de imposto ou retenção; são os valores líquidos a serem pagos à {empresa}.",
                $"The quoted prices do not include any kind of tax or withholding; they are the net amounts to be paid to {empresa}.",
                $"Los precios cotizados no incluyen ningún tipo de impuesto o retención; son los valores netos a pagar a {empresa}."));
            apagar.AddRange(new[] { cofins, iss, codigoAssessoria, codigoTreinamento });
            apagar.AddRange(new[]
            {
                Achar("Fundamento Legal"),
                Achar("Nota sobre Legislação Tributária"), Achar("A presente proposta comercial foi elaborada com base na legislação tributária"),
                Achar("Dessa forma, a Howden South America se reserva o direito de revisar"),
            });
        }
        else
        {
            var (aPis, aCofins, aIss) = Servicos.AliquotasDoc(_a);
            var incluso = T3("incluso", "included", "incluido");
            if (pis is not null) Escrever(pis, $"PIS: {Pct(aPis)} {incluso};");
            if (cofins is not null) Escrever(cofins, $"COFINS: {Pct(aCofins)} {incluso};");
            if (iss is not null)
            {
                if (aIss > 0.004)
                {
                    Escrever(iss, T3($"ISS: {Pct(aIss)} incluso (recolhido no município do prestador, conforme lei 3667/2003);",
                                     $"ISS: {Pct(aIss)} included (paid in the service provider's municipality, according to law 3667/2003);",
                                     $"ISS: {Pct(aIss)} incluido (recaudado en el municipio del prestador, según la ley 3667/2003);"));
                    // o código fiscal do serviço (o modelo traz os quatro)
                    var treinamento = (_p.EscopoServico ?? "").ToUpperInvariant().Contains("TREINAMENTO");
                    if (treinamento)
                    {
                        if (codigoTreinamento is not null) Escrever(codigoTreinamento, T3("Código fiscal: 8.02 Treinamento;", "Tax code: 8.02 Training;", "Código fiscal: 8.02 Capacitación;"));
                        apagar.Add(codigoAssessoria);
                    }
                    else
                    {
                        if (codigoAssessoria is not null) Escrever(codigoAssessoria, T3("Código fiscal: 17.01 Assessoria Técnica;", "Tax code: 17.01 Technical Assistance;", "Código fiscal: 17.01 Asesoría Técnica;"));
                        apagar.Add(codigoTreinamento);
                    }
                }
                else apagar.AddRange(new[] { iss, codigoAssessoria, codigoTreinamento });
            }
        }
        foreach (var p in apagar) p?.Remove();

        // os parágrafos vazios que separavam ICMS/IPI ficam sobrando entre os impostos
        if (Titulo2("Impostos Vigentes") is { } titulo)
            foreach (var vazio in _corpo.ChildElements.SkipWhile(e => e != titulo).Skip(1)
                         .TakeWhile(e => e is Paragraph p && Texto(p).Trim() is var t && !t.StartsWith("Nota sobre") && !t.StartsWith("Detalhamento"))
                         .OfType<Paragraph>().Where(p => Texto(p).Trim().Length == 0 && !p.Descendants<Break>().Any()).ToList())
                vazio.Remove();

        DetalhamentoDosImpostos();
    }

    /// <summary>
    /// O "Detalhamento para adição dos Impostos" sai: o mesmo resumo (sem
    /// impostos / c/ PIS e COFINS / c/ PIS, COFINS e ISS) já está embaixo do
    /// total, na apresentação de preços — como no modelo de serviços.
    /// </summary>
    private void DetalhamentoDosImpostos()
    {
        Tabelas().FirstOrDefault(t => Texto(t).StartsWith("Valor Total Líquido", StringComparison.Ordinal))?.Remove();
        Achar("Detalhamento para adição dos Impostos")?.Remove();
    }

    // ================= pagamento, prazo, entrega e validade =================

    /// <summary>
    /// O modelo traz as faixas de pagamento por valor; fica só a condição
    /// desta proposta (a escolhida na tela, no idioma da proposta). Cada "•"
    /// vira uma linha com o marcador do modelo.
    /// </summary>
    private void Pagamento()
    {
        // o modelo traz duas condições de exemplo: fica a primeira, com a desta proposta
        var escolhida = Achar("100% com o pedido de compra");
        if (escolhida is null) return;
        Achar("60% com pedido de compra")?.Remove();

        var texto = Servicos.PagamentoNoIdioma(_p.CondicaoPagamento, _p.Idioma);
        var partes = texto.Replace("\r\n", "\n").Split('\n', '•')
            .Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        if (partes.Count == 0) partes.Add(T3("A combinar.", "To be agreed.", "A convenir."));

        Escrever(escolhida, partes[0]);
        var depois = escolhida;
        foreach (var parte in partes.Skip(1))
        {
            var p = (Paragraph)escolhida.CloneNode(true);
            Escrever(p, parte);
            depois.InsertAfterSelf(p);
            depois = p;
        }
    }

    private void Validade()
    {
        if (Achar("Esta proposta é válida por") is { } texto)
            Escrever(texto, $"Esta proposta é válida por {PropostaCompleta.PropostaWordOu(_p.ValidadeDias, "30")} dias.");
    }

    // ================= dados para faturamento =================

    /// <summary>
    /// "Dados para faturamento": a empresa da BU (tela Faturamento) no lugar
    /// da que o modelo traz, e a conta bancária. Sem banco cadastrado, a caixa sai.
    /// </summary>
    private void Faturamento()
    {
        var fat = _d.Faturamento ?? Servicos.FaturamentoPadrao(_p.Bu);
        var titulo = Titulo2("Dados para Faturamento") ?? Titulo2("Dados Para Faturamento");
        if (titulo is not null) Escrever(titulo, T3("Dados para Faturamento", "Billing Information", "Datos para Facturación"));
        var depoisDoTitulo = _corpo.ChildElements.SkipWhile(e => e != titulo).ToList();
        Paragraph? Depois(string trecho) => depoisDoTitulo.OfType<Paragraph>()
            .FirstOrDefault(p => Texto(p).Contains(trecho, StringComparison.Ordinal));
        var razao = Depois("Howden South America Ventiladores e Compressores");
        var endereco = Depois("Av. Osvaldo Berto, 475");
        var registro = Depois("CNPJ: 01.094.363");
        var banco = depoisDoTitulo.OfType<Table>().FirstOrDefault(t => Texto(t).TrimStart().StartsWith("Banco:", StringComparison.Ordinal));

        // o modelo traz os dois endereços da HSA (Itatiba e Serra): fica um, o da proposta
        if (registro is not null && banco is not null)
        {
            var sobra = Entre(registro, banco).ToList();
            foreach (var e in sobra.Take(Math.Max(0, sobra.Count - 1))) e.Remove();
        }

        if (razao is not null) Escrever(razao, PropostaCompleta.PropostaWordOu(fat.Razao, Servicos.RazaoSocialBu(_p.Bu)));
        if (endereco is not null)
        {
            if ((fat.Endereco ?? "").Trim().Length > 0) Escrever(endereco, fat.Endereco!.Trim());
            else endereco.Remove();
        }
        if (registro is not null)
        {
            if ((fat.Registro ?? "").Trim().Length > 0) Escrever(registro, fat.Registro!.Trim());
            else registro.Remove();
        }
        // título, empresa e endereço ficam na mesma página da conta bancária
        foreach (var junto in new[] { titulo, razao, endereco, registro })
            if (junto is not null && junto.Parent is not null)
            {
                junto.ParagraphProperties ??= new ParagraphProperties();
                junto.ParagraphProperties.KeepNext ??= new KeepNext();
            }

        if (banco is null) return;
        if (DadosBancarios.Linhas(_d.Bancario) is { Count: > 0 } linhas) { BlocoBancario(banco, linhas); return; }
        if ((fat.BancoNome ?? "").Trim().Length == 0) { banco.Remove(); return; }

        // "Banco: X" em negrito e o resto normal, como no modelo
        var p = banco.Descendants<Paragraph>().FirstOrDefault(x => Texto(x).Contains("Banco:", StringComparison.Ordinal));
        if (p is null) return;
        var runs = p.Elements<Run>().Where(r => r.Elements<Text>().Any()).ToList();
        var negrito = runs.FirstOrDefault()?.RunProperties?.CloneNode(true) as RunProperties;
        var normal = runs.FirstOrDefault(r => r.RunProperties?.Bold is null)?.RunProperties?.CloneNode(true) as RunProperties
                     ?? (negrito?.CloneNode(true) as RunProperties);
        if (normal is not null) { normal.Bold = null; normal.BoldComplexScript = null; }
        p.RemoveAllChildren<Run>();
        Run R(RunProperties? rp, string t)
        {
            var r = new Run();
            if (rp is not null) r.Append(rp.CloneNode(true));
            r.Append(new Text(t) { Space = SpaceProcessingModeValues.Preserve });
            return r;
        }
        p.Append(R(negrito, $"{T3("Banco", "Bank", "Banco")}: {fat.BancoNome!.Trim()}"));
        var resto = "";
        if ((fat.Agencia ?? "").Trim().Length > 0) resto += $" – {T3("Agência", "Branch", "Agencia")}: {fat.Agencia!.Trim()}";
        if ((fat.Conta ?? "").Trim().Length > 0) resto += $" {T3("Conta", "Account", "Cuenta")}: {fat.Conta!.Trim()}";
        if (resto.Length > 0) p.Append(R(normal, resto));
    }

    /// <summary>
    /// Os dados bancários da moeda da proposta (tela Dados de Faturamento) no
    /// lugar da caixa do banco: o título ("Dólar Americano – USD") e o quadro
    /// "esquerda | direita", tudo junto na mesma página.
    /// </summary>
    private void BlocoBancario(Table banco, List<LinhaBancaria> linhas)
    {
        var duas = linhas.Any(l => l.Direita.Length > 0);
        var esquerda = DadosBancarios.LarguraDaEsquerda(linhas);
        var w = duas ? Colunas(esquerda, 100 - esquerda) : Colunas(100);
        TableCell Celula(int largura, string texto)
        {
            var c = Cx(largura, Px(JustificationValues.Left, 0, 0,
                DadosBancarios.Trechos(texto).Select(x => Rx(x.Texto, x.Negrito, 17)).DefaultIfEmpty(Rx("", false, 17)).ToArray()));
            c.TableCellProperties!.GetFirstChild<TableCellVerticalAlignment>()!.Val = TableVerticalAlignmentValues.Top;
            return c;
        }

        var titulo = Px(JustificationValues.Left, 120, 60, Rx(DadosBancarios.Titulo(_p.Moeda, _p.Idioma), true, 18));
        var t = Tx(w);
        foreach (var l in linhas)
            t.Append(duas
                ? LinhaNaoQuebra(Celula(w[0], l.Esquerda), Celula(w[1], l.Direita))
                : LinhaNaoQuebra(Celula(w[0], l.Esquerda)));
        // o quadro não se divide entre páginas: cada linha "segura" a próxima
        foreach (var p in new[] { titulo }.Concat(t.Elements<TableRow>().SkipLast(1).SelectMany(r => r.Descendants<Paragraph>())))
        {
            p.ParagraphProperties ??= new ParagraphProperties();
            p.ParagraphProperties.KeepNext ??= new KeepNext();
        }
        banco.InsertBeforeSelf(titulo);
        banco.InsertBeforeSelf(t);
        banco.Remove();
    }

    // ================= títulos =================

    private Paragraph? Titulo1(string texto) => Paragrafos().FirstOrDefault(p =>
        Texto(p).Trim() == texto &&
        (p.ParagraphProperties?.ParagraphStyleId?.Val?.Value ?? "").Contains("Ttulo1", StringComparison.OrdinalIgnoreCase));

    private Paragraph? Titulo2(string inicio) => Paragrafos().FirstOrDefault(p =>
        Texto(p).Trim().StartsWith(inicio, StringComparison.Ordinal) &&
        (p.ParagraphProperties?.ParagraphStyleId?.Val?.Value ?? "").Contains("TTULO2", StringComparison.OrdinalIgnoreCase));

    private static bool EhTitulo2(Paragraph p) =>
        (p.ParagraphProperties?.ParagraphStyleId?.Val?.Value ?? "").Contains("TTULO2", StringComparison.OrdinalIgnoreCase);

    // ================= 2 · Proposta Técnica de Serviços =================

    /// <summary>Trechos que saem com realce amarelo (para quem monta a proposta conferir/alterar).</summary>
    private readonly List<Run> _realcar = new();

    /// <summary>
    /// A seção "Proposta Técnica de Serviços" do modelo: ASSESSORIA TÉCNICA →
    /// Escopo de Fornecimento, NOTAS, atividades, entregáveis, recursos,
    /// infraestrutura e equipe de apoio. O exemplo do modelo dá lugar ao desta
    /// proposta (escopo escolhido, tópicos com tic, texto digitado); as Notas
    /// Comerciais, os Exclusos e o Sistema de Gestão do modelo continuam.
    /// </summary>
    private void PropostaTecnicaDeServicos()
    {
        if (Titulo1("Proposta Técnica de Serviços") is { } secao)
            Escrever(secao, T3("Proposta Técnica de Serviços", "Technical Proposal for Services", "Propuesta Técnica de Servicios"));
        var assessoria = Titulo2("Assessoria Técnica");
        if (assessoria is null) return;
        Escrever(assessoria, T3("Assessoria Técnica", "Technical Assistance", "Asesoría Técnica"));

        var notas = _corpo.ChildElements.SkipWhile(e => e != assessoria).Skip(1).OfType<Paragraph>()
            .FirstOrDefault(p => Texto(p).Trim().StartsWith("Notas Comerciais", StringComparison.Ordinal) || EhTitulo2(p));
        if (notas is null) return;
        // a quebra de página antes das Notas Comerciais fica
        OpenXmlElement fim = notas.PreviousSibling() is Paragraph quebra && Texto(quebra).Trim().Length == 0 &&
                             quebra.Descendants<Break>().Any(b => b.Type?.Value == BreakValues.Page) ? quebra : notas;
        foreach (var e in Entre(assessoria, fim)) e.Remove();

        OpenXmlElement depois = assessoria;
        foreach (var e in TextoDaPropostaTecnica()) { depois.InsertAfterSelf(e); depois = e; }
    }

    /// <summary>
    /// As Notas Comerciais da assessoria: as duas linhas de ISS do modelo
    /// viram uma (e saem sem ISS / fora do Brasil); o "90 dias" e o "dia XX"
    /// recebem o prazo e a data da proposta.
    /// </summary>
    private void NotasDoServico()
    {
        var (_, _, aIss) = Servicos.AliquotasDoc(_a);
        Achar("Imposto: ISS a ser incluído")?.Remove();
        if (Achar("Imposto: ISS incluso") is { } issIncluso)
        {
            if (_semImpostos || DeFora || aIss <= 0.004) issIncluso.Remove();
            else Escrever(issIncluso, T3(
                "Imposto: ISS incluso “ISS recolhido no município do prestador conforme lei 3667/2003.”;",
                "Tax: ISS included “ISS paid in the service provider's municipality according to law 3667/2003.”;",
                "Impuesto: ISS incluido “ISS recaudado en el municipio del prestador según la ley 3667/2003.”;"));
        }

        var dias = (_p.PrazoEntregaDias ?? "").Trim();
        if (Pricing.Num(dias) > 0 && Achar("Os serviços deverão ser executados no prazo máximo de") is { } prazo)
        {
            var n = Pricing.Moeda0(Pricing.Num(dias));
            Escrever(prazo, T3(
                $"Os serviços deverão ser executados no prazo máximo de {n} dias após o recebimento do Pedido de Compra.",
                $"The services shall be performed within a maximum period of {n} days after receipt of the Purchase Order.",
                $"Los servicios deberán ejecutarse en un plazo máximo de {n} días tras la recepción de la Orden de Compra."));
        }

        var adm = Pricing.Moeda0(Pricing.Num(_d.Params.TaxaAdmPct));
        if (Achar("Outros recursos eventualmente necessários") is { } outros)
            Escrever(outros, T3(
                $"Outros recursos eventualmente necessários devem ser providenciados e custeados pelo CONTRATANTE. Caso contrário, as despesas serão acrescidas de taxa administrativa de {adm}% somadas ao valor dos serviços e cobradas via Nota de Débito usada para reembolso de despesas.",
                $"Any other resources that may be required shall be provided and paid for by the CUSTOMER. Otherwise, the expenses will be subject to an administrative fee of {adm}%, added to the value of the services and charged via a Debit Note used for reimbursement of expenses.",
                $"Otros recursos eventualmente necesarios deben ser proporcionados y costeados por el CONTRATANTE. En caso contrario, los gastos tendrán un recargo de tasa administrativa del {adm}%, sumados al valor de los servicios y cobrados mediante Nota de Débito utilizada para el reembolso de gastos."));

        // o modelo numera "Informações Adicionais" como 3 (a Comercial também é 3)
        if (Titulo1("Informações Adicionais") is { } adicionais &&
            adicionais.PreviousSibling<Paragraph>() is { } numero && Texto(numero).Trim() is { Length: > 0 } n0 && n0.All(char.IsDigit))
            Escrever(numero, "4");

        if (Achar("custos vigentes no dia") is { } custos)
            Escrever(custos, T3(
                $"Os preços apresentados nesta proposta foram compostos de acordo com os custos vigentes no dia {Data()} e não preveem qualquer expectativa inflacionária. A HOWDEN reserva-se no direito de reavaliar e rediscutir com V.Sas. as condições comerciais deste fornecimento caso haja uma comprovada elevação nos custos dos insumos e mão-de-obra que comprometam o seu equilíbrio econômico-financeiro.",
                $"The prices in this proposal were based on the costs in force on {Data()} and do not include any inflation expectation. HOWDEN reserves the right to reassess and renegotiate with you the commercial conditions of this supply should there be a proven increase in the cost of materials and labor that compromises its economic and financial balance.",
                $"Los precios presentados en esta propuesta se compusieron de acuerdo con los costos vigentes el día {Data()} y no prevén ninguna expectativa inflacionaria. HOWDEN se reserva el derecho de reevaluar y renegociar con ustedes las condiciones comerciales de este suministro en caso de un aumento comprobado en los costos de insumos y mano de obra que comprometa su equilibrio económico-financiero."));
    }

    /// <summary>
    /// INCLUSO NO FORNECIMENTO DA HOWDEN / EXCLUSOS DO FORNECIMENTO DA HOWDEN /
    /// Notas Gerais: as notas da tela da proposta (as do programa e as
    /// acrescentadas ao padrão, só as com tic), no lugar da lista de exclusos
    /// do modelo — com o título e o marcador do modelo.
    /// </summary>
    private void Exclusos()
    {
        var titulo = Paragrafos().FirstOrDefault(p => Textos.Simples(Texto(p)).StartsWith("exclusos do fornecimento da howden"));
        if (titulo is null) return;
        var itens = _corpo.ChildElements.SkipWhile(e => e != titulo).Skip(1)
            .TakeWhile(e => e is Paragraph p && Texto(p).Trim().Length > 0).OfType<Paragraph>().ToList();
        if (itens.Count == 0) return;

        // sem as notas da tela (chamada antiga): a lista do modelo fica
        if (_d.Notas is null) return;

        var molde = (Paragraph)itens[0].CloneNode(true);
        var moldeTitulo = (Paragraph)titulo.CloneNode(true);
        var (tInc, tExc, tGer) = Traducoes.TitulosNotas(_p.Idioma, DeFora);
        OpenXmlElement depois = titulo;
        void Por(OpenXmlElement e) { depois.InsertAfterSelf(e); depois = e; }

        var primeiro = true;
        foreach (var (secao, nome) in new[] { ("incluso", tInc), ("excluso", tExc), ("gerais", tGer) })
        {
            var notas = _d.Notas.Where(n => n.Secao == secao).Select(n => SemHtml(n.Texto)).Where(t => t.Length > 0).ToList();
            if (notas.Count == 0) continue;
            var t = (Paragraph)moldeTitulo.CloneNode(true);
            Escrever(t, nome);
            if (!primeiro)
            {
                t.ParagraphProperties ??= new ParagraphProperties();
                t.ParagraphProperties.SpacingBetweenLines = new SpacingBetweenLines { Before = "200" };
            }
            Por(t);
            primeiro = false;
            foreach (var n in notas)
            {
                var item = (Paragraph)molde.CloneNode(true);
                Escrever(item, n);
                Por(item);
            }
        }
        foreach (var p in itens) p.Remove();
        titulo.Remove();
    }

    /// <summary>O texto da nota sem as marcas de HTML da tela (&lt;b&gt;...).</summary>
    private static string SemHtml(string html) =>
        System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(html ?? "", "<[^>]+>", "")).Trim();

    private Run Rt(string texto, bool negrito = false, bool italico = false, bool realce = false)
    {
        var rp = new RunProperties(new RunFonts { Ascii = "Arial", HighAnsi = "Arial", ComplexScript = "Arial" });
        if (negrito) { rp.Append(new Bold()); rp.Append(new BoldComplexScript()); }
        if (italico) { rp.Append(new Italic()); rp.Append(new ItalicComplexScript()); }
        rp.Append(new FontSize { Val = "19" });
        rp.Append(new FontSizeComplexScript { Val = "19" });
        var r = new Run(rp, new Text(texto) { Space = SpaceProcessingModeValues.Preserve });
        if (realce) _realcar.Add(r);
        return r;
    }

    private static Paragraph Pt(int antes, int depois, int esquerda, params Run[] runs)
    {
        var pp = new ParagraphProperties(
            new SpacingBetweenLines { Before = antes.ToString(CultureInfo.InvariantCulture), After = depois.ToString(CultureInfo.InvariantCulture), Line = "252", LineRule = LineSpacingRuleValues.Auto });
        if (esquerda > 0) pp.Append(new Indentation { Left = esquerda.ToString(CultureInfo.InvariantCulture) });
        pp.Append(new Justification { Val = JustificationValues.Both });
        var p = new Paragraph(pp);
        foreach (var r in runs) p.Append(r);
        return p;
    }

    private Paragraph Marcador(string texto)
    {
        var p = new Paragraph(new ParagraphProperties(
            new Tabs(new TabStop { Val = TabStopValues.Left, Position = 1080 }),
            new SpacingBetweenLines { Before = "0", After = "20" },
            new Indentation { Left = "1080", Hanging = "360" }));
        p.Append(Rt("•"));
        var tab = Rt("");
        tab.RemoveAllChildren<Text>();
        tab.Append(new TabChar());
        p.Append(tab);
        p.Append(Rt(texto));
        return p;
    }

    private IEnumerable<OpenXmlElement> TextoDaPropostaTecnica()
    {
        // o escopo escolhido/digitado no sistema; em branco, o exemplo do modelo em amarelo
        var escolhido = Item(_p.EscopoServico).Trim().TrimEnd('.');
        var escopoVazio = escolhido.Length == 0;
        var escopo = escopoVazio
            ? T3("manutenção, supervisão de montagem, comissionamento e startup para equipamentos",
                 "maintenance, assembly supervision, commissioning and start-up of equipment",
                 "mantenimiento, supervisión de montaje, comisionamiento y puesta en marcha de equipos")
            : _idioma == IdiomasDaProposta.Ingles || escolhido == escolhido.ToUpperInvariant() ? escolhido.ToLowerInvariant()
            : char.ToLowerInvariant(escolhido[0]) + escolhido[1..];

        yield return Pt(80, 0, 0, Rt(T3("Escopo de Fornecimento:", "Scope of Supply:", "Alcance del Suministro:"), negrito: true));
        yield return Pt(0, 60, 0,
            Rt(T3("A HOWDEN fornecerá serviços de assessoria técnica de ", "HOWDEN will provide technical assistance services for ",
                  "HOWDEN proporcionará servicios de asesoría técnica de ")),
            Rt(escopo, realce: escopoVazio),
            Rt(T3(", através da disponibilização de profissional de campo qualificado para acompanhamento das atividades nas instalações do cliente, a qual consiste:",
                  ", through the provision of a qualified field professional to follow up the activities at the customer's facilities, consisting of:",
                  ", mediante la disponibilidad de un profesional de campo calificado para el acompañamiento de las actividades en las instalaciones del cliente, que consiste en:")));
        yield return Marcador(T3("Especialista HOWDEN;", "HOWDEN specialist;", "Especialista HOWDEN;"));
        yield return Marcador(T3("Mobilização e Desmobilização;", "Mobilization and Demobilization;", "Movilización y Desmovilización;"));
        yield return Marcador(T3("Diárias de serviço.", "Service days.", "Días de servicio."));

        yield return Pt(60, 120, 720, Rt(T3(
            "Todos os serviços serão executados conforme cronograma acordado entre as partes e em conformidade com os procedimentos de segurança e requisitos operacionais do cliente. A integração EHS dos profissionais está contemplada no período de serviços de campo.",
            "All services will be performed according to the schedule agreed between the parties and in compliance with the customer's safety procedures and operational requirements. The EHS induction of the professionals is included in the field service period.",
            "Todos los servicios se ejecutarán según el cronograma acordado entre las partes y de conformidad con los procedimientos de seguridad y requisitos operacionales del cliente. La inducción EHS de los profesionales está contemplada en el período de servicios en campo.")));

        yield return Pt(60, 0, 0, Rt(T3("NOTAS:", "NOTES:", "NOTAS:")));
        // o horário de trabalho escolhido na proposta (padrão ou texto editado)
        yield return Pt(0, 20, 0, Rt(Jornada.NoIdioma(_p.Jornada, _p.Idioma) + ";"));
        yield return Pt(0, 20, 0, Rt(T3(
            "O tempo de viagem e/ou de locomoção na origem e no destino e horas de integração será apurado como período trabalhado;",
            "Travel and/or commuting time at origin and destination and induction hours will be counted as time worked;",
            "El tiempo de viaje y/o de traslado en el origen y en el destino y las horas de inducción se computarán como período trabajado;")));
        yield return Pt(0, 20, 0, Rt(T3(
            "As partes devem estabelecer o prazo técnico razoável para execução do Serviço, sendo que, a partir do comunicado do Cliente, a HOWDEN definirá o(s) Técnico(s) responsável(eis) e providenciará a documentação necessária para integração do(s) mesmo(s), de acordo com as exigências do Cliente.",
            "The parties shall establish a reasonable technical period for the performance of the Service; upon the Customer's notice, HOWDEN will appoint the responsible Technician(s) and will provide the documentation required for their induction, in accordance with the Customer's requirements.",
            "Las partes deben establecer un plazo técnico razonable para la ejecución del Servicio; a partir del aviso del Cliente, HOWDEN definirá el/los Técnico(s) responsable(s) y gestionará la documentación necesaria para su inducción, de acuerdo con las exigencias del Cliente.")));
        yield return Pt(0, 20, 0, Rt(T3(
            "O Cliente deve informar com mínimo de 20 dias de antecedência à HOWDEN para que se proceda a mobilização dos profissionais.",
            "The Customer must inform HOWDEN at least 20 days in advance so that the mobilization of the professionals can proceed.",
            "El Cliente debe informar a HOWDEN con un mínimo de 20 días de anticipación para que se proceda con la movilización de los profesionales.")));
        yield return Pt(0, 120, 0, Rt(T3(
            "A execução de serviços em equipamentos, peças ou componentes Howden (manutenção, desmontagem, montagem ou outros) realizados pelo cliente ou terceiros, sem supervisão Howden, cessa automaticamente a garantia contratual concedida inicialmente. Em caso de danos causados em decorrência destas intervenções, estas são de total responsabilidade do cliente.",
            "Services on Howden equipment, parts or components (maintenance, disassembly, assembly or others) performed by the customer or third parties without Howden supervision automatically terminate the contractual warranty initially granted. Any damage resulting from such interventions is the sole responsibility of the customer.",
            "La ejecución de servicios en equipos, piezas o componentes Howden (mantenimiento, desmontaje, montaje u otros) realizados por el cliente o terceros, sin supervisión de Howden, cesa automáticamente la garantía contractual otorgada inicialmente. En caso de daños causados como consecuencia de estas intervenciones, estos son de total responsabilidad del cliente."), italico: true));

        // a Descrição das Atividades de Assessoria e os padrões de escopo marcados (tic)
        foreach (var g in Topicos.Marcados(_p.AtividadesMarcadas).Concat(Topicos.Marcados(_p.EscopoMarcado)))
        {
            yield return Pt(160, 20, 0, Rt(Item(g.Titulo) + ":", negrito: true));
            for (var i = 0; i < g.Itens.Count; i++)
                yield return Marcador(Topicos.ComPontuacao(Item(g.Itens[i]), i == g.Itens.Count - 1));
        }

        // o texto livre do escopo (outras informações)
        var livre = (_p.EscopoDetalhado ?? "").Replace("\r\n", "\n").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        for (var i = 0; i < livre.Count; i++)
            yield return Pt(i == 0 ? 160 : 20, 0, 0, Rt(livre[i]));

        // entregáveis e recursos da Howden: saem sempre
        foreach (var (titulo, itens) in new[]
        {
            (T3("Entregáveis:", "Deliverables:", "Entregables:"), Topicos.Entregaveis),
            (T3("Recursos Fornecidos pela Howden:", "Resources Provided by Howden:", "Recursos Proporcionados por Howden:"), Topicos.RecursosHowden),
        })
        {
            yield return Pt(160, 20, 0, Rt(titulo, negrito: true));
            for (var i = 0; i < itens.Length; i++)
                yield return Marcador(Topicos.ComPontuacao(Item(itens[i]), i == itens.Length - 1));
        }

        // infraestrutura e recursos por conta do cliente (o que estiver com tic)
        foreach (var g in Topicos.Marcados(_p.InfraestruturaMarcada))
        {
            yield return Pt(160, 20, 0, Rt(Item(g.Titulo) + ":", negrito: true));
            for (var i = 0; i < g.Itens.Count; i++)
                yield return Marcador(Topicos.ComPontuacao(Item(g.Itens[i]), i == g.Itens.Count - 1));
        }

        // equipe de apoio do cliente (se marcada): só as funções com quantidade
        if (_p.EquipeApoio == "Sim")
        {
            var funcoes = new (string Qtd, string Pt, string En, string Es)[]
            {
                (_p.EquipeMecanicos, "Mecânicos", "Mechanics", "Mecánicos"),
                (_p.EquipeAjudantes, "Ajudantes", "Helpers", "Ayudantes"),
                (_p.EquipeEletricistas, "Eletricistas", "Electricians", "Electricistas"),
                (_p.EquipeTecSeguranca, "Técnico de segurança", "Safety technician", "Técnico de seguridad"),
            }.Where(f => Pricing.Num(f.Qtd) > 0).ToList();
            if (funcoes.Count > 0)
            {
                yield return Pt(160, 20, 0, Rt(T3("Equipe de apoio – Responsabilidade CONTRATANTE:", "Support Team – CUSTOMER's Responsibility:",
                    "Equipo de apoyo – Responsabilidad del CONTRATANTE:"), negrito: true));
                foreach (var f in funcoes)
                {
                    var n = Pricing.Num(f.Qtd);
                    var prof = n == 1 ? T3("profissional", "professional", "profesional") : T3("profissionais", "professionals", "profesionales");
                    yield return Marcador($"{T3(f.Pt, f.En, f.Es)} – {Pricing.Moeda0(n)} {prof}");
                }
            }
        }
    }

    /// <summary>Realce amarelo nos trechos para conferir (depois de tirar os realces do modelo).</summary>
    private void Realcar()
    {
        foreach (var r in _realcar)
            r.RunProperties?.Append(new Highlight { Val = HighlightColorValues.Yellow });
        _doc.MainDocumentPart!.Document.Save();
    }

    /// <summary>
    /// Informações Adicionais: em Anexos fica a T&amp;C (que a nota comercial
    /// cita como anexa) e ficam os Comentários e Desvios; o resto (LTSA,
    /// desenhos, FD, documentos do cliente, tolerâncias ISO 13348, Coanda,
    /// padrões, mancais) é de ventilador e sai.
    /// </summary>
    // ================= HCHL / HPU: os Términos y Condiciones no fim =================

    private void TermosNoFim()
    {
        if (!DeFora || _termos.Count == 0) return;
        var ancora = _corpo.ChildElements.LastOrDefault(e => e is SectionProperties);
        var quebra = new Paragraph(new Run(new Break { Type = BreakValues.Page }));
        if (ancora is not null) ancora.InsertBeforeSelf(quebra); else _corpo.Append(quebra);
        char anterior = ' ';
        foreach (var b in _termos)
        {
            var p = ParagrafoDosTermos(b, anterior);
            if (ancora is not null) ancora.InsertBeforeSelf(p); else _corpo.Append(p);
            anterior = b.Tipo;
        }
    }

    private static Paragraph ParagrafoDosTermos(TermosDasBusDeFora.Bloco b, char anterior)
    {
        const int Texto = 17, Secao = 18, Titulo = 22;
        Run R(string t, bool negrito = false, int tamanho = Texto, string? cor = null)
        {
            var rp = new RunProperties();
            if (negrito) { rp.Append(new Bold()); rp.Append(new BoldComplexScript()); }
            if (cor is not null) rp.Append(new Color { Val = cor });
            rp.Append(new FontSize { Val = tamanho.ToString(CultureInfo.InvariantCulture) });
            rp.Append(new FontSizeComplexScript { Val = tamanho.ToString(CultureInfo.InvariantCulture) });
            return new Run(rp, new Text(t) { Space = SpaceProcessingModeValues.Preserve });
        }
        Run Tab()
        {
            var r = R("");
            r.RemoveAllChildren<Text>();
            r.Append(new TabChar());
            return r;
        }
        Paragraph P(int antes, int depois, int esquerda, int pendurado, bool juntoAoProximo, JustificationValues alinhar, params Run[] runs)
        {
            var pp = new ParagraphProperties();
            if (juntoAoProximo) pp.Append(new KeepNext());
            pp.Append(new SpacingBetweenLines { Before = antes.ToString(CultureInfo.InvariantCulture), After = depois.ToString(CultureInfo.InvariantCulture) });
            if (esquerda > 0 || pendurado > 0)
                pp.Append(new Indentation { Left = esquerda.ToString(CultureInfo.InvariantCulture), Hanging = pendurado > 0 ? pendurado.ToString(CultureInfo.InvariantCulture) : null });
            pp.Append(new Justification { Val = alinhar });
            var p = new Paragraph(pp);
            foreach (var r in runs) p.Append(r);
            return p;
        }

        switch (b.Tipo)
        {
            case 'T':
                return P(anterior == ' ' ? 360 : 480, 160, 0, 0, true, JustificationValues.Left, R(b.Texto, true, Titulo, "1F4E79"));
            case 'S':
                return P(200, 80, 0, 0, true, JustificationValues.Left, R(b.Texto, true, Secao));
            case 'D':
                return P(0, 100, 567, 0, false, JustificationValues.Both, R(b.Termo + ": ", true), R(b.Texto));
            case 'I':
            {
                var m = System.Text.RegularExpressions.Regex.Match(b.Texto, @"^(\([ivx]+\))\s+(.*)$");
                return m.Success
                    ? P(0, 100, 1134, 567, false, JustificationValues.Both, R(m.Groups[1].Value), Tab(), R(m.Groups[2].Value))
                    : P(0, 100, 1134, 0, false, JustificationValues.Both, R(b.Texto));
            }
            case 'B':
                return P(0, 60, 1134, 283, false, JustificationValues.Both, R("–"), Tab(), R(b.Texto));
            default:
            {
                var m = System.Text.RegularExpressions.Regex.Match(b.Texto, @"^(\d{1,2}\.\d{1,2}\.?)\s+(.*)$");
                if (m.Success)
                    return P(0, 100, 567, 567, false, JustificationValues.Both, R(m.Groups[1].Value, true), Tab(), R(m.Groups[2].Value));
                return P(0, 100, anterior == 'T' ? 0 : 567, 0, false, JustificationValues.Both, R(b.Texto));
            }
        }
    }

    // ================= índice =================

    /// <summary>O documento pede ao Word para atualizar o índice ao abrir — as páginas mudaram.</summary>
    private void Indice()
    {
        var settings = _doc.MainDocumentPart!.DocumentSettingsPart?.Settings;
        if (settings is not null)
        {
            settings.RemoveAllChildren<UpdateFieldsOnOpen>();
            var depois = settings.ChildElements.FirstOrDefault(e => e is HeaderShapeDefaults or FootnoteDocumentWideProperties
                or EndnoteDocumentWideProperties or Compatibility or DocumentVariables or Rsids
                or DocumentFormat.OpenXml.Math.MathProperties or AttachedSchema or ThemeFontLanguages or ColorSchemeMapping
                or DoNotIncludeSubdocsInStats or DoNotAutoCompressPictures or ForceUpgrade or Captions or ReadModeInkLockDown
                or ShapeDefaults or DecimalSymbol or ListSeparator);
            var atualizar = new UpdateFieldsOnOpen { Val = true };
            if (depois is not null) settings.InsertBefore(atualizar, depois);
            else settings.Append(atualizar);
            settings.Save();
        }
    }

    // ================= inglês e espanhol =================

    /// <summary>
    /// O texto fixo do modelo em inglês ou espanhol (<see cref="TraducaoDaProposta"/>).
    /// O que este preenchimento escreve já sai no idioma da proposta; o que
    /// não tem tradução (nome do cliente, texto digitado) fica como está.
    /// </summary>
    private void Traduzir()
    {
        if (_idioma == IdiomasDaProposta.Portugues) return;
        foreach (var parte in Partes())
        {
            // o modelo escreve alguns hífens como símbolo ("reserva‑se", "mão‑de‑obra"): viram texto,
            // senão sobram soltos depois da tradução ("financiero.----")
            foreach (var sym in parte.Descendants<SymbolChar>().Where(s => s.Char?.Value is "F02D" or "002D").ToList())
            {
                sym.InsertAfterSelf(new Text("-"));
                sym.Remove();
            }
            foreach (var p in parte.Descendants<Paragraph>().Where(p => !p.Descendants<Paragraph>().Any()).ToList())
            {
                var comCampo = p.Descendants<FieldChar>().Any() || p.Descendants<SimpleField>().Any();
                foreach (var trecho in Trechos(p))
                {
                    var texto = TextoDos(trecho);
                    if (TraducaoDaProposta.Traduzir(texto, _idioma, comCampo) is not { } traducao) continue;
                    if (traducao == texto.Trim()) continue;
                    Reescrever(trecho, texto, traducao);
                }
            }
            parte.Save();
        }
        Lingua();
    }

    private static List<List<Run>> Trechos(Paragraph p)
    {
        var trechos = new List<List<Run>>();
        var atual = new List<Run>();
        var campos = new Stack<bool>();
        void Fechar()
        {
            if (atual.Count > 0 && atual.Any(r => r.Elements<Text>().Any(t => t.Text.Length > 0))) trechos.Add(atual);
            atual = new List<Run>();
        }
        void Andar(OpenXmlElement pai)
        {
            foreach (var e in pai.ChildElements)
            {
                switch (e)
                {
                    case Run r:
                        if (r.GetFirstChild<FieldChar>() is { } fc)
                        {
                            Fechar();
                            var tipo = fc.FieldCharType?.Value;
                            if (tipo == FieldCharValues.Begin) campos.Push(true);
                            else if (tipo == FieldCharValues.Separate && campos.Count > 0) { campos.Pop(); campos.Push(false); }
                            else if (tipo == FieldCharValues.End && campos.Count > 0) campos.Pop();
                        }
                        else if (campos.Contains(true) || r.GetFirstChild<FieldCode>() is not null) Fechar();
                        else if (r.Elements<Text>().Any() || r.Elements<TabChar>().Any() || r.Elements<NoBreakHyphen>().Any()) atual.Add(r);
                        break;
                    case Hyperlink or InsertedRun or CustomXmlRun:
                        Andar(e);
                        break;
                    case SdtElement or SimpleField:
                        Fechar();
                        break;
                }
            }
        }
        Andar(p);
        Fechar();
        return trechos;
    }

    private static string TextoDos(List<Run> runs) => string.Concat(runs.SelectMany(r => r.ChildElements)
        .Select(e => e switch { Text t => t.Text, TabChar => "\t", NoBreakHyphen => "-", _ => "" }));

    private static void Reescrever(List<Run> trecho, string original, string traducao)
    {
        var partes = traducao.Split(TraducaoDaProposta.Parte);
        if (original.Length > 0 && char.IsWhiteSpace(original[0]) && !char.IsWhiteSpace(partes[0].FirstOrDefault(' ')))
            partes[0] = " " + partes[0];
        if (original.Length > 0 && original[^1] == ' ' && partes[^1].Length > 0 && partes[^1][^1] != ' ')
            partes[^1] += " ";

        var comTexto = trecho.Where(r => r.Elements<Text>().Any() || r.Elements<NoBreakHyphen>().Any()).ToList();
        var grupos = new List<List<Run>>();
        string? anterior = null;
        foreach (var r in comTexto)
        {
            var formato = Formato(r);
            if (grupos.Count == 0 || formato != anterior) grupos.Add(new List<Run>());
            grupos[^1].Add(r);
            anterior = formato;
        }
        if (grupos.Count == 0) return;
        if (partes.Length != grupos.Count)
        {
            partes = new[] { string.Concat(partes) };
            grupos = new List<List<Run>> { comTexto };
        }
        for (var i = 0; i < grupos.Count; i++)
        {
            var primeiro = true;
            foreach (var r in grupos[i])
            {
                foreach (var h in r.Elements<NoBreakHyphen>().ToList()) h.Remove();
                foreach (var h in r.Elements<SoftHyphen>().ToList()) h.Remove();
                var textos = r.Elements<Text>().ToList();
                if (primeiro && textos.Count == 0)
                {
                    r.Append(new Text());
                    textos = r.Elements<Text>().ToList();
                }
                foreach (var t in textos)
                {
                    if (primeiro)
                    {
                        t.Text = partes[i];
                        t.Space = SpaceProcessingModeValues.Preserve;
                        primeiro = false;
                    }
                    else t.Remove();
                }
            }
        }
    }

    private static string Formato(Run r)
    {
        var rp = r.RunProperties;
        if (rp is null) return "";
        return string.Join("|", new OpenXmlElement?[] { rp.Bold, rp.Italic, rp.Underline, rp.VerticalTextAlignment, rp.Color, rp.FontSize, rp.Highlight }
            .Select(e => e?.OuterXml ?? "-"));
    }

    private void Lingua()
    {
        var lingua = _idioma == IdiomasDaProposta.Ingles ? "en-US" : "es-ES";
        var raizes = new List<OpenXmlPartRootElement>(Partes());
        if (_doc.MainDocumentPart!.StyleDefinitionsPart?.Styles is { } estilos) raizes.Add(estilos);
        foreach (var raiz in raizes)
        {
            foreach (var l in raiz.Descendants<Languages>())
                if (l.Val?.Value is { } v && v.StartsWith("pt", StringComparison.OrdinalIgnoreCase)) l.Val = lingua;
            raiz.Save();
        }
    }

    /// <summary>Tira o realce de todo o documento: no modelo ele é a marca de "preencher/escolher".</summary>
    private void TirarRealce()
    {
        foreach (var parte in Partes())
        {
            foreach (var realce in parte.Descendants<Highlight>().ToList()) realce.Remove();
            parte.Save();
        }
    }

    // ================= ferramentas (as do AFM_HSA / axiaisvent) =================

    private List<OpenXmlPartRootElement> Partes()
    {
        var partes = new List<OpenXmlPartRootElement> { _doc.MainDocumentPart!.Document };
        partes.AddRange(_doc.MainDocumentPart.HeaderParts.Where(h => h.Header is not null).Select(h => (OpenXmlPartRootElement)h.Header));
        partes.AddRange(_doc.MainDocumentPart.FooterParts.Where(f => f.Footer is not null).Select(f => (OpenXmlPartRootElement)f.Footer));
        return partes;
    }

    private List<Paragraph> Paragrafos() => _corpo.Elements<Paragraph>().ToList();
    private List<Table> Tabelas() => _corpo.Elements<Table>().ToList();

    private Paragraph? Achar(string trecho) => Paragrafos()
        .FirstOrDefault(p => Texto(p).Contains(trecho, StringComparison.Ordinal));

    private static TableCell? Celula(Table tabela, string rotulo) => tabela.Descendants<TableCell>()
        .FirstOrDefault(c => Texto(c).Trim() == rotulo.Trim());

    private static string Texto(OpenXmlElement e)
    {
        var partes = new List<string>();
        foreach (var n in e.Descendants())
        {
            if (n is Text t) partes.Add(t.Text);
            else if (n is TabChar) partes.Add(" ");
        }
        return string.Join("", partes);
    }

    /// <summary>Escreve o texto no parágrafo com a formatação do primeiro run que tinha texto; "\n" vira quebra de linha e "\t" tabulação.</summary>
    private static void Escrever(Paragraph p, string texto)
    {
        var modelo = p.Elements<Run>().FirstOrDefault(r => r.Elements<Text>().Any())
                     ?? p.Descendants<Run>().FirstOrDefault(r => r.Elements<Text>().Any())
                     ?? p.Elements<Run>().FirstOrDefault();
        var formato = modelo?.RunProperties?.CloneNode(true) as RunProperties;

        p.RemoveAllChildren<Run>();
        p.RemoveAllChildren<Hyperlink>();
        foreach (var campo in p.ChildElements.OfType<SdtElement>().ToList()) campo.Remove();

        var run = new Run();
        if (formato is not null) run.Append(formato);
        var primeiro = true;
        foreach (var linha in texto.Split('\n'))
        {
            if (!primeiro) run.Append(new Break());
            var pedacos = linha.Split('\t');
            for (var i = 0; i < pedacos.Length; i++)
            {
                if (i > 0) run.Append(new TabChar());
                run.Append(new Text(pedacos[i]) { Space = SpaceProcessingModeValues.Preserve });
            }
            primeiro = false;
        }
        p.Append(run);
    }

    private static void EscreverNaCelula(TableCell celula, IReadOnlyList<string> linhas)
    {
        var paragrafos = celula.Elements<Paragraph>().ToList();
        if (paragrafos.Count == 0)
        {
            celula.Append(new Paragraph());
            paragrafos = celula.Elements<Paragraph>().ToList();
        }
        for (var i = 0; i < linhas.Count; i++)
        {
            if (i < paragrafos.Count) { Escrever(paragrafos[i], linhas[i]); continue; }
            var novo = (Paragraph)paragrafos[^1].CloneNode(true);
            Escrever(novo, linhas[i]);
            celula.Append(novo);
        }
        foreach (var sobra in paragrafos.Skip(Math.Max(linhas.Count, 1))) sobra.Remove();
    }

    private List<OpenXmlElement> Entre(OpenXmlElement de, OpenXmlElement ate)
    {
        var achou = false;
        var lista = new List<OpenXmlElement>();
        foreach (var filho in _corpo.ChildElements)
        {
            if (filho == de) { achou = true; continue; }
            if (filho == ate) break;
            if (achou) lista.Add(filho);
        }
        return lista;
    }

}
