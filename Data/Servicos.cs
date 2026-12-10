using System.Globalization;
using HowdenServicos.Poc.Models;

namespace HowdenServicos.Poc.Data;

/// <summary>
/// Regras da proposta de serviço: listas dos campos, rótulos traduzidos e a
/// geração do documento (impressão/PDF e Word), no mesmo modelo visual da
/// proposta oficial.
/// </summary>
public static class Servicos
{
    public static readonly string[] Bus = { "HSA-SP", "HSA-ES", "HCHL", "HPU" };

    /// <summary>Escopos de serviço sugeridos (o campo também aceita digitação livre).</summary>
    public static readonly string[] EscoposServico =
    {
        "Comissionamento e startup",
        "Treinamento de princípios básicos de ventiladores",
        "Treinamento para Operação e Manutenção de Ventiladores Centrífugos",
        "Montagem, comissionamento e startup",
        "Serviço de inspeção",
        "Levantamento de campo",
        "Estudo de ventilação",
        "Supervisão técnica de especialista Howden",
        "Levantamento dos pontos operacionais do equipamento",
    };
    /// <summary>
    /// Condições de pagamento sugeridas, nos três idiomas (o campo também
    /// aceita digitação livre). A lista da tela e o documento acompanham o
    /// idioma da proposta.
    /// </summary>
    private static readonly (string Pt, string Es, string En)[] CondicoesPagamento =
    {
        ("100% com o pedido de compra.",
         "100% con la orden de compra.",
         "100% upon purchase order."),
        ("60% com o pedido de compra e 40% com o material pronto para embarque.",
         "60% con la orden de compra y 40% con el material listo para embarque.",
         "60% upon purchase order and 40% upon material ready for shipment."),
        ("100% a 30 dias após o aviso do material pronto para embarque com o envio formal de notificação.",
         "100% a 30 días después del aviso de material listo para embarque, con el envío formal de la notificación.",
         "100% within 30 days after notice of material ready for shipment, upon formal notification."),
        ("100% a 30DDL.",
         "100% a 30 días.",
         "100% net 30 days."),
        ("• 30% com a ordem de compra • 10% com o envio dos desenhos para aprovação • 10% com a compra de matéria-prima • 20% com o aviso do material pronto para embarque • 30% na entrega do material",
         "• 30% con la orden de compra • 10% con el envío de los planos para aprobación • 10% con la compra de materia prima • 20% con el aviso de material listo para embarque • 30% con la entrega del material",
         "• 30% upon purchase order • 10% upon submission of drawings for approval • 10% upon purchase of raw material • 20% upon notice of material ready for shipment • 30% upon delivery of material"),
    };

    private static string NoIdioma((string Pt, string Es, string En) c, string idioma) =>
        idioma switch { "English" => c.En, "Español" => c.Es, _ => c.Pt };

    /// <summary>Condições de pagamento sugeridas no idioma da proposta.</summary>
    public static string[] OpcoesPagamento(string idioma) =>
        CondicoesPagamento.Select(c => NoIdioma(c, idioma)).ToArray();

    /// <summary>
    /// Condição de pagamento no idioma da proposta: uma das sugeridas (em
    /// qualquer idioma) vira a versão do idioma escolhido; texto digitado à
    /// mão sai como foi escrito.
    /// </summary>
    public static string PagamentoNoIdioma(string? texto, string idioma)
    {
        var t = (texto ?? "").Trim();
        foreach (var c in CondicoesPagamento)
            if (t == c.Pt || t == c.Es || t == c.En) return NoIdioma(c, idioma);
        return t;
    }

    public static readonly string[] Idiomas = { "Português", "English", "Español" };
    public static readonly string[] Moedas = { "BRL", "USD", "EUR", "CLP", "PEN" };
    public static readonly string[] Segmentos = { "Service", "NB", "AFM", "Intercompany" };
    public static readonly string[] VendasPara = { "Cliente Final", "Industrialização", "Revenda" };
    public static readonly string[] Destinos = { "Nacional", "Exportação" };
    public static readonly string[] MarketSegments =
    {
        "Mining", "Industrial - Cement", "Industrial - Chemicals", "Industrial - Food & Beverages",
        "Industrial - Metals Processing", "Industrial - Petrochemical", "Industrial - Pulp and Paper",
        "Industrial - Other Industries", "Energy & Renewable Power - Refinery",
        "Infrastructure & Mobility - Tunnel", "Infrastructure & Mobility - Water (Municipal)", "Other",
    };
    public static readonly string[] Estados =
    {
        "AC","AL","AM","AP","BA","CE","DF","ES","GO","MA","MG","MS","MT","PA","PB","PE","PI",
        "PR","RJ","RN","RO","RR","RS","SC","SE","SP","TO","Chile","Peru","Exportação",
    };

    /// <summary>
    /// Margem padrão (Project Margin) por segmento — BD_pricing A21:B25; pode
    /// ser sobrescrita na tela E-mails e Padrões (chaves "margem.&lt;segmento&gt;").
    /// </summary>
    public static string MargemPadrao(string segmento, IReadOnlyDictionary<string, string>? cfg = null)
    {
        if (cfg is not null && cfg.TryGetValue($"margem.{segmento}", out var v) && !string.IsNullOrWhiteSpace(v))
            return v;
        return segmento switch { "NB" => "32", "AFM" => "52", "Intercompany" => "28", _ => "50" };   // Service
    }

    /// <summary>ISS padrão: fixo em 7% para as BUs do Brasil (editável no Pricing caso a caso).</summary>
    public static string IssPadrao(string bu) => "7";

    /// <summary>País da BU emissora: HCHL = Chile, HPU = Peru, demais = Brasil.</summary>
    public static string PaisDaBu(string bu) => bu switch
    {
        "HCHL" => "Chile", "HPU" => "Peru", _ => "Brasil",
    };

    /// <summary>Nome da empresa no alto da proposta, conforme a BU emissora.</summary>
    public static string RazaoSocialBu(string bu) => bu switch
    {
        "HCHL" => "Howden Chile SpA",
        "HPU" => "Howden Perú SRL",
        _ => "Howden South America",
    };

    /// <summary>Nome curto da empresa, usado dentro dos textos das notas.</summary>
    public static string NomeCurtoBu(string bu) => bu switch
    {
        "HCHL" => "Howden Chile",
        "HPU" => "Howden Perú",
        _ => "Howden South America",
    };

    /// <summary>Moeda padrão da BU (como na planilha: HCHL em CLP, HPU em USD).</summary>
    public static string MoedaPadrao(string bu) => bu switch
    {
        "HCHL" => "CLP", "HPU" => "USD", _ => "BRL",
    };

    /// <summary>
    /// Moedas em que a tabela de custos da BU pode estar cadastrada:
    /// Brasil (HSA) em BRL; Chile (HCHL) em CLP e USD; Peru (HPU) em USD e PEN.
    /// A primeira é a padrão da BU.
    /// </summary>
    public static string[] MoedasDaBu(string bu) => PaisDaBu(bu) switch
    {
        "Chile" => new[] { "CLP", "USD" },
        "Peru" => new[] { "USD", "PEN" },
        _ => new[] { "BRL" },
    };

    /// <summary>Moedas da tabela de custos de um país (mesma lista de <see cref="MoedasDaBu"/>).</summary>
    public static string[] MoedasDoPais(string pais) => pais switch
    {
        "Chile" => new[] { "CLP", "USD" },
        "Peru" => new[] { "USD", "PEN" },
        _ => new[] { "BRL" },
    };

    /// <summary>
    /// Moeda da TABELA DE CUSTOS escolhida na proposta. Quando a proposta é
    /// vendida em outra moeda, é dela que se converte — com a taxa e a
    /// segurança informadas na proposta.
    /// </summary>
    public static string MoedaDosCustos(Proposta p, PricingParams par)
    {
        var moedas = MoedasDaBu(p.Bu);
        var escolhida = par.MoedaCusto;
        return moedas.Contains(escolhida) ? escolhida : moedas[0];
    }

    /// <summary>
    /// Países de destino do serviço e a moeda em que a proposta costuma sair.
    /// O técnico sai do Brasil (custos em R$) — é o PAÍS que manda na moeda.
    /// </summary>
    public static readonly (string Pais, string Moeda)[] PaisesDestino =
    {
        ("Brasil", "BRL"),
        ("Argentina", "USD"), ("Bolívia", "USD"), ("Chile", "CLP"), ("Colômbia", "USD"),
        ("Equador", "USD"), ("Paraguai", "USD"), ("Peru", "USD"), ("Uruguai", "USD"),
        ("Venezuela", "USD"), ("México", "USD"), ("Estados Unidos", "USD"), ("Canadá", "USD"),
        ("Guatemala", "USD"), ("Panamá", "USD"), ("Costa Rica", "USD"), ("República Dominicana", "USD"),
        ("Alemanha", "EUR"), ("Espanha", "EUR"), ("França", "EUR"), ("Itália", "EUR"),
        ("Portugal", "EUR"), ("Holanda", "EUR"), ("Bélgica", "EUR"),
        ("África do Sul", "USD"), ("Angola", "USD"), ("Moçambique", "USD"),
        ("Austrália", "USD"), ("China", "USD"), ("Índia", "USD"),
    };

    /// <summary>
    /// Moeda sugerida para o país digitado (ignora maiúsculas e acentos).
    /// Devolve null quando o texto não é um país conhecido — aí a moeda
    /// escolhida na proposta é mantida (ex.: "Jaguarari - BA").
    /// </summary>
    public static string? MoedaDoPais(string? pais)
    {
        var alvo = Simplificar(pais);
        if (alvo.Length == 0) return null;
        foreach (var (nome, moeda) in PaisesDestino)
            if (Simplificar(nome) == alvo) return moeda;
        return null;
    }

    /// <summary>Nome do país como está na lista (null quando o texto não é um país conhecido).</summary>
    public static string? PaisConhecido(string? texto)
    {
        var alvo = Simplificar(texto);
        if (alvo.Length == 0) return null;
        foreach (var (nome, _) in PaisesDestino)
            if (Simplificar(nome) == alvo) return nome;
        return null;
    }

    /// <summary>
    /// País de destino quando uma BU do Brasil vende o serviço para fora
    /// (exportação): o país digitado em Cidade/País, ou "Exportação" quando o
    /// estado/destino marca exportação sem um país conhecido. Null = venda no
    /// Brasil, ou BU do Chile/Peru (venda local, com as regras dela).
    /// </summary>
    public static string? PaisExportacao(Proposta p)
    {
        if (PaisDaBu(p.Bu) != "Brasil") return null;
        var pais = PaisConhecido(p.Cidade);
        if (pais is not null) return pais == "Brasil" ? null : pais;
        return p.Estado == "Exportação" || p.Destino == "Exportação" ? "Exportação" : null;
    }

    /// <summary>Frase da retenção na proposta, no idioma dela.</summary>
    public static string TextoRetencao(PricingParams par, string idioma)
    {
        var pct = Pricing.Num(par.RetencaoPct).ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + "%";
        var pais = par.RetencaoPais;
        return idioma switch
        {
            "English" => $"The prices include the {pct} withholding tax of {pais}, deducted by the CUSTOMER at payment;",
            "Español" => $"Los precios incluyen la retención en la fuente de {pct} de {pais}, descontada por el CONTRATANTE en el pago;",
            _ => $"Os preços incluem a retenção na fonte de {pct} ({pais}), descontada pelo CONTRATANTE no pagamento;",
        };
    }

    /// <summary>Países que já vêm na tela de cadastro de retenção.</summary>
    public static readonly string[] PaisesRetencaoPadrao = { "Colômbia", "Guatemala" };

    /// <summary>Retenção (%) cadastrada para o país (chave "retencao.&lt;país&gt;"); "0" se não houver.</summary>
    public static string RetencaoDoPais(IReadOnlyDictionary<string, string>? cfg, string? pais)
    {
        if (cfg is null || string.IsNullOrWhiteSpace(pais)) return "0";
        var alvo = Simplificar(pais);
        foreach (var (k, v) in cfg)
            if (k.StartsWith("retencao.", StringComparison.Ordinal) && Simplificar(k["retencao.".Length..]) == alvo
                && Pricing.Num(v) > 0)
                return v;
        return "0";
    }

    private static string Simplificar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return "";
        var normal = texto.Trim().ToUpperInvariant().Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder();
        foreach (var c in normal)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                != System.Globalization.UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        return sb.ToString();
    }

    /// <summary>
    /// País no formato aceito pela planilha (lista "Exportação_" da guia
    /// BD_pricing, usada na célula J6 do PRICING quando o destino é
    /// exportação). O que não estiver na lista vira "Outro País".
    /// </summary>
    public static string PaisDaPlanilha(string? pais)
    {
        var alvo = Simplificar(pais);
        if (alvo.Length == 0) return "Outro País";
        return alvo switch
        {
            "BRASIL" => "Brasil",
            "CHILE" => "Chile",
            "COLOMBIA" => "Colombia",
            "PANAMA" => "Panama",
            "PERU" => "Peru",
            "REP DOMINICANA" or "REPUBLICA DOMINICANA" => "Rep Dominicana",
            _ => "Outro País",
        };
    }

    /// <summary>Verdadeiro quando a proposta é vendida numa moeda diferente da dos custos.</summary>
    public static bool PrecisaConverter(Proposta p, PricingParams par) =>
        p.Moeda != MoedaDosCustos(p, par);

    /// <summary>
    /// Como a moeda aparece nos valores. As estrangeiras saem pelo CÓDIGO
    /// (USD, EUR, CLP, PEN) — sem ambiguidade para o cliente lá fora; o real
    /// segue como R$.
    /// </summary>
    public static string Simbolo(string moeda) => moeda switch
    {
        "USD" => "USD", "EUR" => "EUR", "CLP" => "CLP", "PEN" => "PEN", _ => "R$",
    };

    public static string FmtData(string iso) =>
        DateTime.TryParse(iso, out var d) ? d.ToString("dd/MM/yyyy") : (iso ?? "");

    public static string ValidadeData(Proposta p)
    {
        if (!DateTime.TryParse(p.Data, out var d)) return $"{p.ValidadeDias} dias";
        var dias = (int)Pricing.Num(p.ValidadeDias);
        return d.AddDays(dias <= 0 ? 30 : dias).ToString("dd/MM/yyyy");
    }

    public static string NumeroCompleto(Proposta p) =>
        string.IsNullOrWhiteSpace(p.Numero) ? "—" : $"{p.Numero} · Rev. {p.Revisao}";

    /// <summary>
    /// Alíquotas efetivas do documento (PIS, COFINS e ISS em %), deduzidas dos
    /// próprios valores calculados — é o que sai escrito na frente do
    /// detalhamento de impostos.
    /// </summary>
    public static (double Pis, double Cofins, double Iss) AliquotasDoc(Pricing.Documento doc)
    {
        var c = doc.Calculo;
        if (c.ComImpostos <= 0.005) return (0, 0, 0);
        return (c.Pis / c.ComImpostos * 100, c.Cofins / c.ComImpostos * 100, c.Iss / c.ComImpostos * 100);
    }

    /// <summary>Alíquotas escritas na linha "VALOR C/ PIS E COFINS".</summary>
    public static string PctPisCofins(Pricing.Documento doc)
    {
        var a = AliquotasDoc(doc);
        return $"PIS {Pct2(a.Pis)} + COFINS {Pct2(a.Cofins)}";
    }

    /// <summary>Alíquota escrita na linha "VALOR C/ PIS, COFINS E ISS".</summary>
    public static string PctPisCofinsIss(Pricing.Documento doc)
    {
        var a = AliquotasDoc(doc);
        return $"+ ISS {Pct2(a.Iss)}";
    }

    private static string Pct2(double v) =>
        v.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + "%";

    /// <summary>
    /// Nome do arquivo da planilha, no padrão que ela usa na rede:
    /// "R_HSAJOM.AFM.000427-0.xlsm" (R_ + número da proposta + "-" + revisão).
    /// </summary>
    public static string NomeArquivoPlanilha(Proposta p)
    {
        var numero = (p.Numero ?? "").Trim();
        var rev = (p.Revisao ?? "").Trim();
        if (numero.Length == 0) numero = "rascunho";
        if (rev.Length == 0) rev = "0";
        var nome = $"R_{numero}-{rev}";
        foreach (var c in System.IO.Path.GetInvalidFileNameChars())
            nome = nome.Replace(c, '_');
        return nome + ".xlsm";
    }

    public static BillingInfo FaturamentoPadrao(string bu) =>
        Seed.Faturamento().FirstOrDefault(b => b.Id == bu) ?? new BillingInfo { Id = bu };

    /// <summary>Id novo para um cadastro de proposta (mesmo formato do "Cadastrar").</summary>
    public static string NovoIdProposta() => $"prop-{Guid.NewGuid():N}"[..17];

    /// <summary>
    /// Diária normal (com impostos) de uma proposta GRAVADA, exatamente como
    /// apresentada ao cliente — recalculada a partir dos itens salvos.
    /// </summary>
    public static double DiariaNormalGravada(Proposta p)
    {
        try
        {
            var mo = System.Text.Json.JsonSerializer.Deserialize<List<ItemMO>>(p.ItensMoJson) ?? new();
            var desp = System.Text.Json.JsonSerializer.Deserialize<List<ItemDespesa>>(p.ItensDespesaJson) ?? new();
            var par = System.Text.Json.JsonSerializer.Deserialize<PricingParams>(p.PricingJson) ?? new PricingParams();
            var doc = Pricing.Montar(mo, desp, par, Pricing.Num(p.PrazoEntregaDias));
            var docA = Pricing.Apresentar(doc, p.ModoApresentacao, Pricing.Num(par.TaxaAdmPct),
                Pricing.Num(par.DiariaTravada), Pricing.Num(par.TotalTravado),
                PrecisaConverter(p, par) ? Pricing.TaxaCambioNormalizada(par) : 0,
                Pricing.Num(par.SegurancaCambioPct));
            return Pricing.DiariaNormalApresentada(docA);
        }
        catch { return 0; }
    }

    /// <summary>
    /// Cópia fiel de uma proposta gravada como cadastro NOVO: id e data de
    /// criação próprios, status Rascunho — a original não é tocada.
    /// </summary>
    public static Proposta DuplicarProposta(Proposta p)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(p);
        var copia = System.Text.Json.JsonSerializer.Deserialize<Proposta>(json)!;
        copia.Id = NovoIdProposta();
        copia.CriadaEm = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        copia.Status = "Rascunho";
        // a cópia entra no pricing atual (a original fica como estava)
        if (System.Text.Json.JsonSerializer.Deserialize<PricingParams>(string.IsNullOrWhiteSpace(copia.PricingJson) ? "{}" : copia.PricingJson) is { } par)
        {
            Rascunho.AtualizarPricingAntigo(par);
            copia.PricingJson = System.Text.Json.JsonSerializer.Serialize(par);
        }
        return copia;
    }

    // ---- rótulos traduzidos (PT/EN/ES) ----
    public sealed record DocLabels(
        string DadosCliente, string Cliente, string AosCuidados, string Email, string Telefone,
        string Proposta, string Data, string Validade, string Projeto, string Cidade, string Estado,
        string PrazoEntrega, string Dias, string Assessoria, string Servico, string Obs, string Horas,
        string ValorHora, string ValorDiaria, string QtdDiaria, string ValorTotal,
        string Despesas, string Qtd, string ValorUnit, string TotalAssessoria, string TotalDespesas,
        string TotalComImpostos, string SemImpostos, string ComPisCofins, string ComPisCofinsIss,
        string Complementares, string Descricao, string Faturamento, string Banco, string Agencia,
        string Conta, string PreparadaPor, string RevisadaPor, string Deslocamento, string DeslocamentoObs)
    {
        /// <summary>Título da tabela de diárias adicionais (fim da proposta).</summary>
        public string DiariasAdicionais { get; init; } = "DIÁRIAS ADICIONAIS";
        /// <summary>Observação sob o título da tabela de diárias adicionais.</summary>
        public string DiariasAdicionaisObs { get; init; } =
            "Valores para dias e horas além do contratado — não incluem despesas de deslocamento (táxi e passagem aérea): o técnico já está na planta";
    }

    public static DocLabels Labels(string idioma) => idioma switch
    {
        "English" => new DocLabels(
            "CUSTOMER DATA", "Customer:", "To the care of:", "E-mail:", "Phone:",
            "QUOTE", "DATE", "EXPIRATION DATE", "PROJECT", "CITY", "STATE / PROVINCE",
            "Delivery time:", "days", "TECHNICAL ASSISTANCE", "SERVICE", "NOTES", "HOURS",
            "HOUR RATE", "DAILY RATE", "DAYS", "TOTAL",
            "EXPENSES", "QTY", "UNIT PRICE", "TOTAL TECHNICAL ASSISTANCE (WITH TAXES)",
            "TOTAL EXPENSES (WITH TAXES)", "TOTAL WITH TAXES", "AMOUNT WITHOUT TAXES",
            "AMOUNT WITH PIS AND COFINS", "AMOUNT WITH PIS, COFINS AND ISS",
            "ADDITIONAL INFORMATION — NOT INCLUDED", "DESCRIPTION", "INVOICING INFORMATION",
            "Bank", "Branch", "Account", "Prepared by:", "Reviewed by:",
            "TRAVEL EXPENSES", "Taxi + airfare, administrative fee included")
        { DiariasAdicionais = "ADDITIONAL DAILY RATES", DiariasAdicionaisObs = "Rates for days and hours beyond the contracted scope — travel expenses (taxi and airfare) not included: the technician is already on site" },
        "Español" => new DocLabels(
            "DATOS DEL CLIENTE", "Cliente:", "Al cuidado de:", "E-mail:", "Fono:",
            "OFERTA COMERCIAL", "FECHA", "VALIDEZ", "PROYECTO", "CIUDAD", "ESTADO / PROVINCIA",
            "Plazo de entrega:", "días", "ASESORÍA TÉCNICA", "SERVICIO", "OBS", "HORAS",
            "VALOR HORA", "VALOR DÍA", "CTD. DÍAS", "VALOR TOTAL",
            "GASTOS", "CTD", "VALOR UNITARIO", "TOTAL ASESORÍA (CON IMPUESTOS)",
            "TOTAL GASTOS (CON IMPUESTOS)", "TOTAL CON IMPUESTOS", "VALOR SIN IMPUESTOS",
            "VALOR CON PIS Y COFINS", "VALOR CON PIS, COFINS E ISS",
            "INFORMACIONES COMPLEMENTARIAS — NO INCLUIDO", "DESCRIPCIÓN", "DATOS PARA FACTURACIÓN",
            "Banco", "Sucursal", "Cuenta", "Preparado por:", "Revisado por:",
            "GASTOS DE DESPLAZAMIENTO", "Taxi + pasaje aéreo, tasa administrativa incluida")
        { DiariasAdicionais = "DÍAS ADICIONALES", DiariasAdicionaisObs = "Valores para días y horas además de lo contratado — no incluyen gastos de desplazamiento (taxi y pasaje aéreo): el técnico ya está en la planta" },
        _ => new DocLabels(
            "DADOS DO CLIENTE", "Cliente:", "Aos cuidados de:", "E-mail:", "Telefone:",
            "Proposta", "DATA", "VALIDADE", "PROJETO", "CIDADE", "ESTADO",
            "Prazo de entrega:", "dias", "ASSESSORIA TÉCNICA", "SERVIÇOS", "OBS", "HORAS",
            "VALOR HORA", "VALOR 1 DIARIA", "QTD. DIARIA", "VALOR TOTAL",
            "DESPESAS", "QTD", "VALOR UNITARIO", "TOTAL ASSESSORIA C/ IMPOSTOS",
            "TOTAL DESPESAS C/ IMPOSTOS", "TOTAL C/ IMPOSTOS", "VALOR SEM IMPOSTOS",
            "VALOR C/ PIS E COFINS", "VALOR C/ PIS, COFINS E ISS",
            "INFORMAÇÕES COMPLEMENTARES — NÃO INCLUSO", "DESCRIÇÃO", "DADOS PARA FATURAMENTO",
            "Banco", "Agência", "Conta", "Preparada por:", "Revisada por:",
            "DESPESAS DE DESLOCAMENTO", "Táxi + passagem aérea, taxa administrativa inclusa"),
    };

    // ---- e-mails prontos (substituem as macros de Outlook da planilha) ----
    // Os botões abrem o e-mail no Outlook clássico (EmailOutlook, com a
    // assinatura de quem envia). Sem Outlook clássico, caem no link mailto:,
    // que abre o programa de e-mail padrão do Windows.

    private static string Mailto(string para, string assunto, string corpo) =>
        $"mailto:{Uri.EscapeDataString(para)}?subject={Uri.EscapeDataString(assunto)}&body={Uri.EscapeDataString(corpo)}";

    /// <summary>
    /// Modelo padrão do e-mail de envio, com variáveis entre chaves — o texto
    /// pode ser personalizado na tela "E-mails e Padrões" (chaves
    /// email.envio.pt/en/es.assunto e .corpo).
    /// </summary>
    public static (string Assunto, string Corpo) ModeloEnvioPadrao(string idioma) => idioma switch
    {
        "English" => (
            "Quote {numero} - {cliente}",
            "Dear {contato},\r\n\r\nPlease find attached our quote {numero} (rev. {rev}) - {referencia}.\r\n\r\n" +
            "Total amount (taxes included): {total}\r\nValidity: {validade}\r\nDelivery time: {prazo}\r\n\r\n" +
            "We remain at your disposal.\r\n\r\nBest regards,\r\n{preparada_por}"),
        "Español" => (
            "Oferta {numero} - {cliente}",
            "Estimado(a) {contato}:\r\n\r\nAdjuntamos nuestra oferta {numero} (rev. {rev}) - {referencia}.\r\n\r\n" +
            "Valor total (con impuestos): {total}\r\nValidez: {validade}\r\nPlazo de entrega: {prazo}\r\n\r\n" +
            "Quedamos a su disposición.\r\n\r\nSaludos cordiales,\r\n{preparada_por}"),
        _ => (
            "Proposta {numero} - {cliente}",
            "Prezado(a) {contato},\r\n\r\nSegue em anexo a nossa proposta {numero} (rev. {rev}) - {referencia}.\r\n\r\n" +
            "Valor total (com impostos): {total}\r\nValidade: {validade}\r\nPrazo de entrega: {prazo}\r\n\r\n" +
            "Ficamos à disposição para qualquer esclarecimento.\r\n\r\nAtenciosamente,\r\n{preparada_por}"),
    };

    /// <summary>Modelo padrão do e-mail interno de aprovação (chaves email.aprovacao.*).</summary>
    public static (string Assunto, string Corpo) ModeloAprovacaoPadrao() => (
        "Aprovação de pricing - {numero} - {cliente}",
        "Solicito aprovação do pricing abaixo.\r\n\r\n" +
        "Proposta: {numero} (rev. {rev})\r\nCliente: {cliente} - {cidade}\r\nEscopo: {referencia}\r\nBU: {bu}\r\n\r\n" +
        "Custo total: R$ {custo_total}\r\nCusto com riscos: R$ {custo_riscos}\r\n" +
        "Venda liquida (sem impostos): R$ {venda_liquida}\r\nValor com impostos: R$ {valor_impostos}\r\n" +
        "Protected Margin: {protected_margin}\r\nRisco/Contingência: {risco}\r\n" +
        "Project Margin: {pm}\r\nProtected PM: {protected_pm}\r\nTotal Project Margin: {total_pm}\r\n" +
        "Contribution Margin: {cm}\r\nMarkup: {markup}\r\n\r\n" +
        "Preparada por: {preparada_por}");

    /// <summary>Substitui as variáveis {…} de um modelo pelos dados da proposta.</summary>
    public static string PreencherModelo(string modelo, Proposta p, Pricing.Documento doc)
    {
        var c = doc.Calculo;
        var cif = Simbolo(p.Moeda);
        return modelo
            .Replace("{numero}", string.IsNullOrWhiteSpace(p.Numero) ? NumeroCompleto(p) : p.Numero)
            .Replace("{rev}", p.Revisao)
            .Replace("{cliente}", p.Cliente)
            .Replace("{cidade}", p.Cidade)
            .Replace("{contato}", p.ContatoNome)
            .Replace("{referencia}", p.Referencia)
            .Replace("{bu}", p.Bu)
            .Replace("{total}", $"{cif} {Pricing.Moeda(doc.Total)}")
            .Replace("{validade}", ValidadeData(p))
            .Replace("{prazo}", p.PrazoEntregaDias)
            .Replace("{preparada_por}", p.PreparadaPor)
            .Replace("{custo_total}", Pricing.Moeda(c.CustoTotal))
            .Replace("{custo_riscos}", Pricing.Moeda(c.CustoComRisco))
            .Replace("{venda_liquida}", Pricing.Moeda(c.VendaLiquida))
            .Replace("{valor_impostos}", Pricing.Moeda(doc.Total))
            .Replace("{protected_margin}", $"R$ {Pricing.Moeda(c.ProtectedMargin)} ({Pricing.Porcento(c.ProtectedSobreVenda)} da venda)")
            .Replace("{risco}", "R$ " + Pricing.Moeda(c.Contingencia))
            .Replace("{protected_pm}", Pricing.Porcento(c.ProtectedSobreVenda))
            .Replace("{total_pm}", Pricing.Porcento(c.MargemComProtected))
            .Replace("{pm}", Pricing.Porcento(c.ProjectMargin))
            .Replace("{cm}", Pricing.Porcento(c.ContributionMargin))
            .Replace("{markup}", c.Markup.ToString("0.0000"));
    }

    private static string? Cfg(IReadOnlyDictionary<string, string>? cfg, string chave) =>
        cfg is not null && cfg.TryGetValue(chave, out var v) && !string.IsNullOrWhiteSpace(v) ? v : null;

    /// <summary>E-mail de envio da proposta ao cliente, no idioma da proposta.</summary>
    public static (string Para, string Assunto, string Corpo) EmailEnvio(Proposta p, Pricing.Documento doc, IReadOnlyDictionary<string, string>? cfg = null)
    {
        var chave = p.Idioma switch { "English" => "en", "Español" => "es", _ => "pt" };
        var padrao = ModeloEnvioPadrao(p.Idioma);
        var assunto = Cfg(cfg, $"email.envio.{chave}.assunto") ?? padrao.Assunto;
        var corpo = Cfg(cfg, $"email.envio.{chave}.corpo") ?? padrao.Corpo;
        return (p.ContatoEmail, PreencherModelo(assunto, p, doc), PreencherModelo(corpo, p, doc));
    }

    public static string MailtoEnvio(Proposta p, Pricing.Documento doc, IReadOnlyDictionary<string, string>? cfg = null)
    {
        var (para, assunto, corpo) = EmailEnvio(p, doc, cfg);
        return Mailto(para, assunto, corpo);
    }

    /// <summary>E-mail interno de aprovação do pricing.</summary>
    public static (string Para, string Assunto, string Corpo) EmailAprovacao(Proposta p, Pricing.Documento doc, IReadOnlyDictionary<string, string>? cfg = null)
    {
        var padrao = ModeloAprovacaoPadrao();
        var assunto = Cfg(cfg, "email.aprovacao.assunto") ?? padrao.Assunto;
        var corpo = Cfg(cfg, "email.aprovacao.corpo") ?? padrao.Corpo;
        var para = Cfg(cfg, "email.aprovacao.para") ?? "";
        return (para, PreencherModelo(assunto, p, doc), PreencherModelo(corpo, p, doc));
    }

    public static string MailtoAprovacao(Proposta p, Pricing.Documento doc, IReadOnlyDictionary<string, string>? cfg = null)
    {
        var (para, assunto, corpo) = EmailAprovacao(p, doc, cfg);
        return Mailto(para, assunto, corpo);
    }

    /// <summary>Largura e altura (pixels) de uma imagem em data URI — PNG, JPEG, GIF ou SVG; null se não der para ler.</summary>
    public static (int Largura, int Altura)? TamanhoDaImagem(string dataUri)
    {
        try
        {
            var virgula = dataUri.IndexOf(',');
            if (!dataUri.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || virgula < 0) return null;
            var cabeca = dataUri[..virgula];
            var dados = dataUri[(virgula + 1)..];
            byte[] b = cabeca.Contains(";base64", StringComparison.OrdinalIgnoreCase)
                ? Convert.FromBase64String(dados)
                : System.Text.Encoding.UTF8.GetBytes(Uri.UnescapeDataString(dados));

            int Be16(int i) => (b[i] << 8) | b[i + 1];
            int Be32(int i) => (b[i] << 24) | (b[i + 1] << 16) | (b[i + 2] << 8) | b[i + 3];

            // PNG: IHDR logo no começo
            if (b.Length > 24 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47)
                return (Be32(16), Be32(20));
            // GIF
            if (b.Length > 10 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F')
                return (b[6] | (b[7] << 8), b[8] | (b[9] << 8));
            // JPEG: anda pelos marcadores até o SOF
            if (b.Length > 4 && b[0] == 0xFF && b[1] == 0xD8)
            {
                var i = 2;
                while (i + 9 < b.Length)
                {
                    if (b[i] != 0xFF) { i++; continue; }
                    var m = b[i + 1];
                    if (m is >= 0xC0 and <= 0xCF && m is not (0xC4 or 0xC8 or 0xCC))
                        return (Be16(i + 7), Be16(i + 5));
                    if (m is 0xD8 or 0x01 or (>= 0xD0 and <= 0xD7)) { i += 2; continue; }
                    i += 2 + Be16(i + 2);
                }
                return null;
            }
            // SVG: width/height do <svg> ou o viewBox
            var texto = System.Text.Encoding.UTF8.GetString(b);
            var svg = System.Text.RegularExpressions.Regex.Match(texto, @"<svg\b[^>]*>", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!svg.Success) return null;
            double? Attr(string nome)
            {
                var a = System.Text.RegularExpressions.Regex.Match(svg.Value, $@"\b{nome}\s*=\s*[""']([\d.]+)(px)?[""']");
                return a.Success ? double.Parse(a.Groups[1].Value, CultureInfo.InvariantCulture) : null;
            }
            if (Attr("width") is { } w && Attr("height") is { } h) return ((int)w, (int)h);
            var vb = System.Text.RegularExpressions.Regex.Match(svg.Value, @"viewBox\s*=\s*[""'][\d.\-]+[\s,]+[\d.\-]+[\s,]+([\d.]+)[\s,]+([\d.]+)");
            if (vb.Success)
                return ((int)double.Parse(vb.Groups[1].Value, CultureInfo.InvariantCulture), (int)double.Parse(vb.Groups[2].Value, CultureInfo.InvariantCulture));
            return null;
        }
        catch (Exception) { return null; }
    }

    /// <summary>Logo do cabeçalho: imagem enviada em Identidade Visual ou o wordmark padrão.</summary>
    public static string LogoHtml(string? logoDataUri = null)
    {
        if (!string.IsNullOrEmpty(logoDataUri))
        {
            // o Word ignora o "height" do CSS e abre a imagem no tamanho original:
            // vai a largura e a altura também como atributos, na proporção da imagem
            const int altura = 72;
            var largura = TamanhoDaImagem(logoDataUri) is { } t && t.Altura > 0
                ? (int)Math.Round(altura * (double)t.Largura / t.Altura) : 0;
            var tamanho = largura > 0
                ? $"width='{largura}' height='{altura}' style='width:{largura}px;height:{altura}px'"
                : $"height='{altura}' style='height:{altura}px'";
            return $"<img src='{logoDataUri}' alt='Howden' {tamanho} />";
        }

        return
            "<div style='font-family:Arial,sans-serif;line-height:1'>" +
            "<span style='font-weight:bold;font-size:30pt;color:#00539B;letter-spacing:.5px'>Howden</span>" +
            "<div style='font-style:italic;font-size:9pt;color:#00539B;margin-top:2px'>A Chart Industries Company</div>" +
            "</div>";
    }

    /// <summary>Documento completo em HTML (usado no download em Word).</summary>
    /// <summary>
    /// Uma nota da proposta: a chave é estável (é o que o tic de seleção grava),
    /// a seção diz onde ela sai ("incluso", "excluso" ou "gerais").
    /// </summary>
    public record NotaProposta(string Chave, string Secao, string Texto);

    /// <summary>Chaves das notas desmarcadas na proposta (tic desligado = não sai).</summary>
    public static HashSet<string> NotasDesmarcadas(Proposta p) =>
        (p.NotasDesmarcadas ?? "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet();

    /// <summary>
    /// Notas da proposta (INCLUSO / EXCLUSOS / Notas Gerais), montadas a partir
    /// do que está no CUSTO: despesa considerada entra no "incluso", despesa
    /// não considerada vai para o "excluso". Vínculos: Estadias acompanha
    /// HOSPEDAGEM; Lanches acompanha REFEIÇÕES; Traslado acompanha TAXI;
    /// Locomoções acompanha LOCAÇÃO DE CARRO; Transporte acompanha
    /// locação/combustível/pedágios. Itens "EM CASO DE TREINAMENTOS" só saem
    /// quando há treinamento; "trabalho em período noturno" sai dos exclusos
    /// quando há diária de 2º turno; a frase de mobilização se adapta a
    /// sáb/dom e 2º turno. Cada nota tem chave estável para o tic de seleção.
    /// </summary>
    public static List<NotaProposta> NotasDaProposta(Proposta p, List<ItemMO> itensMO, List<ItemDespesa> itensDespesa,
        PricingParams par, Pricing.Documento apresentado, IReadOnlyDictionary<string, string>? cfg = null)
    {
        var notas = NotasFixas(p, itensMO, itensDespesa, par, apresentado);
        // os itens que a equipe acrescentou ao padrão de cada tópico (no fim do tópico)
        foreach (var e in NotasExtras(cfg))
            notas.Add(new(e.Chave, e.Secao, System.Net.WebUtility.HtmlEncode(e.Texto)));
        return notas;
    }

    /// <summary>Configuração com os itens acrescentados ao padrão das notas (JSON de <see cref="NotaExtra"/>).</summary>
    public const string ChaveNotasExtras = "notas.extras";

    /// <summary>Item acrescentado ao padrão de um tópico das notas ("incluso", "excluso" ou "gerais").</summary>
    public sealed record NotaExtra(string Chave, string Secao, string Texto);

    public static List<NotaExtra> NotasExtras(IReadOnlyDictionary<string, string>? cfg)
    {
        if (cfg is null || !cfg.TryGetValue(ChaveNotasExtras, out var json) || string.IsNullOrWhiteSpace(json)) return new();
        try { return System.Text.Json.JsonSerializer.Deserialize<List<NotaExtra>>(json) ?? new(); }
        catch { return new(); }
    }

    public static string GravarNotasExtras(List<NotaExtra> extras) => System.Text.Json.JsonSerializer.Serialize(extras);

    /// <summary>As notas que saem no documento: as do programa e as acrescentadas, sem as desmarcadas no tic.</summary>
    public static List<NotaProposta> NotasSelecionadas(Proposta p, List<ItemMO> itensMO, List<ItemDespesa> itensDespesa,
        PricingParams par, Pricing.Documento apresentado, IReadOnlyDictionary<string, string>? cfg = null)
    {
        var fora = NotasDesmarcadas(p);
        return NotasDaProposta(p, itensMO, itensDespesa, par, apresentado, cfg).Where(n => !fora.Contains(n.Chave)).ToList();
    }

    private static List<NotaProposta> NotasFixas(Proposta p, List<ItemMO> itensMO, List<ItemDespesa> itensDespesa,
        PricingParams par, Pricing.Documento apresentado)
    {
        var notas = new List<NotaProposta>();
        var idioma = p.Idioma;
        var tec = Math.Max(Pricing.Inteiro(par.QtdTecnicos), 1);

        bool Desp(Func<string, bool> m) => itensDespesa.Any(d =>
            m((d.Despesa ?? "").ToUpperInvariant()) && Pricing.CustoDespesa(d, tec) > 0);
        var temPassagem = Desp(n => n.Contains("PASSAGEM"));
        var temTaxi = Desp(n => n.Contains("TAXI") || n.Contains("TÁXI"));
        var temHosp = Desp(n => n.Contains("HOSPEDAGEM"));
        var temCarro = Desp(n => n.Contains("LOCA"));
        var temComb = Desp(n => n.Contains("COMBUST"));
        var temPedagio = Desp(n => n.Contains("PEDÁGIO") || n.Contains("PEDAGIO"));
        var temRefei = Desp(n => n.Contains("REFEI"));
        var temTransporte = temCarro || temComb || temPedagio;
        var temQualquerDespesa = temPassagem || temTaxi || temHosp || temCarro || temComb || temRefei;

        bool Mo(Func<string, bool> m) => itensMO.Any(i =>
            m(((i.Servico ?? "") + " " + (i.Obs ?? "")).ToUpperInvariant()) && Pricing.CustoMO(i, tec) > 0);
        var tem2Turno = Mo(n => n.Contains("TURNO") && n.Contains("2"));
        var temFds = Mo(n => n.Contains("EXTRAS"));
        var temTrein = Mo(n => n.Contains("TREINAMENTO")) ||
            (p.EscopoServico ?? "").ToUpperInvariant().Contains("TREINAMENTO");
        var semImpostos = apresentado.Calculo.Pis + apresentado.Calculo.Cofins + apresentado.Calculo.Iss <= 0.005;
        var taxaAdm = Pricing.Moeda0(apresentado.TaxaAdmPct > 0 ? apresentado.TaxaAdmPct : Pricing.Num(par.TaxaAdmPct));

        // ---- itens variáveis (o custo decide de que lado saem) ----
        var variaveis = new (bool Incluso, string Chave, string Texto)[]
        {
            (temPassagem, "var.passagem", "Passagem Aérea;"),
            (temTaxi, "var.traslado", "Traslado;"),
            (temHosp, "var.hospedagem", "Hospedagem;"),
            (temCarro, "var.locomocoes", "Locomoções;"),
            (temHosp, "var.estadias", "Estadias;"),
            (temRefei, "var.lanches", "Lanches;"),
            (temRefei, "var.alimentacao", "Alimentação;"),
            (temTransporte, "var.transporte", "Transporte (Carro, Pedágios, Combustível, etc.);"),
        };
        // Cada nota sai no idioma da proposta (o texto em português é o padrão
        // quando ainda não há tradução para aquela chave).
        void Add(string chave, string secao, string textoPt) =>
            notas.Add(new(chave, secao, Traducoes.Nota(chave, idioma) ?? textoPt));
        void Inc(string chave, string texto) => Add(chave, "incluso", texto);
        void Exc(string chave, string texto) => Add(chave, "excluso", texto);
        void Ger(string chave, string texto) => Add(chave, "gerais", texto);

        foreach (var v in variaveis.Where(v => v.Incluso))
            Inc(v.Chave, v.Texto);
        // horário de trabalho: com o padrão, o texto automático (fim de semana / 2º turno);
        // com outro texto escolhido na proposta, ele
        if (!Jornada.EhDeFabrica(p.Jornada))
            notas.Add(new("inc.mobilizacao", "incluso", Jornada.DaProposta(p.Jornada) + ";"));
        else Inc("inc.mobilizacao", idioma switch
        {
            "English" => "This quotation covers all services, mobilization and demobilization" +
                (temFds ? "" : " on weekdays (Monday to Friday, except holidays)") +
                (tem2Turno ? "" : " during daytime, from 08:00 to 17:00, including 01 hour of rest") + ";",
            "Español" => "La oferta considera todos los servicios, movilización y desmovilización" +
                (temFds ? "" : " durante la semana (lunes a viernes, excepto feriados)") +
                (tem2Turno ? "" : " en el período diurno de 08h00 a 17h00, incluyendo 01 hora de descanso") + ";",
            _ => "Proposta está considerando todos os serviços, Mobilização e Desmobilização" +
                (temFds ? "" : " durante semana (Segunda a Sexta, exceto feriados)") +
                (tem2Turno ? "" : " no período diurno das 08h00 às 17h00 incluindo 01 hora de descanso") + ";",
        });
        Inc("inc.tempo-viagem", "O tempo de viagem e/ou de locomoção na origem e no destino e horas de integração será apurado como período trabalhado;");
        Inc("inc.20dias", "É facultado ao Cliente, dentro do prazo mínimo de 20 dias acionar a Howden para que a mesma proceda com a execução do Serviço. O não manifesto do Cliente no prazo e a execução do Serviço por conta própria ou por terceiros cessa automaticamente a garantia contratual concedida inicialmente;");
        Inc("inc.prazo-tecnico", "As partes devem estabelecer o prazo técnico razoável para execução do Serviço, sendo que, a partir do comunicado do Cliente, a Howden definirá o(s) Técnico(s) responsável(eis) e providenciará a documentação necessária para integração do(s) mesmo(s), de acordo com as exigências do Cliente;");
        Inc("inc.epi", "Equipamento de Proteção Individual (EPI).");

        foreach (var v in variaveis.Where(v => !v.Incluso))
            Exc(v.Chave, v.Texto);
        if (temTrein)
        {
            Exc("exc.trein.didatico-digital", "Fornecimento de material didático do treinamento em mídia digital (e-mail) – EM CASO DE TREINAMENTOS;");
            Exc("exc.trein.projetor", "Fornecimento de projetor para apresentações do treinamento – EM CASO DE TREINAMENTOS;");
            Exc("exc.trein.didatico-impresso", "Fornecimento de material didático do treinamento impresso – EM CASO DE TREINAMENTOS;");
            Exc("exc.trein.desenhos", "Fornecimento de desenhos e informações construtivas – EM CASO DE TREINAMENTOS;");
            Exc("exc.trein.procedimentos", "Fornecimento de procedimentos de fabricação – EM CASO DE TREINAMENTOS;");
        }
        Exc("exc.area-classificada", "Não estamos considerando trabalho em área classificada/explosiva;");
        Exc("exc.art", "Não estamos considerando recolhimento de ART;");
        Exc("exc.pgr", "Não estamos contemplando PGR, PCMSO e outros documentos específicos para este serviço;");
        if (!tem2Turno) Exc("exc.noturno", "Trabalho em período noturno;");
        Exc("exc.covid", "Não estamos prevendo tempo para protocolo de COVID 19;");
        Exc("exc.pintura", "Não estamos prevendo pintura em nosso escopo;");
        Exc("exc.materiais-instalacao", "Fornecimento de materiais de instalação/aplicação;");
        Exc("exc.eletricista", "Fornecimento de mão de obra de eletricista para os serviços;");
        Exc("exc.andaimes", "Fornecimento de andaimes, plataformas elevatórias e guindastes;");
        Exc("exc.civil", "Mão de obra de civil;");
        Exc("exc.eletrica-instrumentacao", "Materiais e acessórios relacionados à elétrica e instrumentação;");
        Exc("exc.fundacoes", "Projeto, equipamentos e mão-de-obra para fundações, obras civis;");
        Exc("exc.engenharia-adicional", "Serviços adicionais de nosso departamento de Engenharia, gerados por alterações ocorridas após a colocação do pedido de compra e que forem solicitadas pelo cliente;");
        Exc("exc.protocolos-comunicacao", "Quaisquer protocolos de comunicação, tais como Hart, Modbus, Profibus, etc., para os instrumentos inclusos na presente proposta;");
        Exc("exc.nao-consta", "Excluso de nosso fornecimento qualquer item ou acessórios que não conste claramente em nossa proposta;");
        Exc("exc.quantidade-total", "Os valores aqui apresentados são válidos somente se adquiridos na quantidade total ofertada; caso esta quantidade seja alterada, os valores citados deverão ser recalculados e apresentados em uma revisão da proposta;");
        Exc("exc.lucros-cessantes", "<b>Exclusão de Lucros Cessantes.</b> A Howden não será, em nenhuma hipótese, responsável por lucros cessantes e/ou danos indiretos de qualquer tipo incluindo, mas não se limitando a perda de negócio, lucro ou produtividade, <b>conforme item 12 das condições de fornecimento</b>;");
        Exc("exc.taxa-adm", idioma switch
        {
            "English" => $"Any other resources eventually required must be arranged and paid by the CUSTOMER. Otherwise, the expenses will be increased by an administrative fee of {taxaAdm}%, added to the value of the services and charged through a Debit Note used for expense reimbursement.",
            "Español" => $"Otros recursos eventualmente necesarios deben ser provistos y costeados por el CONTRATANTE. De lo contrario, los gastos se incrementarán con una tasa administrativa del {taxaAdm}%, sumados al valor de los servicios y cobrados mediante Nota de Débito utilizada para el reembolso de gastos.",
            _ => $"Outros recursos eventualmente necessários devem ser providenciados e custeados pelo CONTRATANTE. Caso contrário, as despesas serão acrescidas de taxa administrativa de {taxaAdm}% somadas ao valor dos serviços e cobradas via Nota de Débito usada para reembolso de despesas.",
        });

        // BU do Chile / Peru: no lugar das Notas Gerais entram os
        // "Comentarios/Observaciones" próprios dessas BUs.
        if (Servicos.PaisDaBu(p.Bu) != "Brasil")
        {
            var empresa = NomeCurtoBu(p.Bu);
            // horas de trabalho por diária (linha da diária normal do 1º turno)
            var umX = itensMO.Where(i => Pricing.Num(i.Mult) is > 0.99 and < 1.01 && Pricing.Num(i.QtdDiaria) > 0).ToList();
            var horasDia = Pricing.Num((umX.FirstOrDefault(i => (i.Servico ?? "").TrimStart().ToUpperInvariant().StartsWith("DIARIAS NORMAIS"))
                                        ?? umX.FirstOrDefault())?.Horas);
            if (horasDia <= 0) horasDia = 8;
            var horas = Pricing.Moeda0(horasDia);

            Ger("com.sem-impostos", idioma switch
            {
                "English" => $"The quoted prices do not include any tax or withholding; they are the net amounts to be paid to {empresa}.",
                "Português" => $"Os preços cotados não incluem nenhum tipo de imposto ou retenção; são os valores líquidos a serem pagos à {empresa}.",
                _ => $"Los precios cotizados no incluyen ningún tipo de impuesto o retención, son los valores netos que deben ser pagados a {empresa}.",
            });
            Ger("com.referenciais", idioma switch
            {
                "English" => "Prices are for reference only, not a lump sum. At the end of the service an invoice will be issued with the final amount due.",
                "Português" => "Os preços são referenciais, não são valor fechado. Ao fim do serviço será enviada uma fatura com o valor final a pagar.",
                _ => "Los precios son referenciales, no es suma a mano alzada. Al final del servicio se enviará una factura con el monto final a pagar.",
            });
            Ger("com.documentacao", idioma switch
            {
                "English" => "Should any documentation not considered in this quotation be required, the customer must inform us and it will be charged in the invoice.",
                "Português" => "Caso seja necessária alguma documentação não considerada nesta proposta, o cliente deve informar — ela será cobrada na fatura.",
                _ => "De necesitarse algún tipo de documentación no considerada en la oferta, deberá ser informado por el cliente y será cobrada en la factura.",
            });
            Ger("com.horas-diarias", idioma switch
            {
                "English" => $"{horas} working hours per day are considered. Overtime and service extensions will be charged in the invoice, according to the prices above.",
                "Português" => $"São consideradas {horas} horas diárias de trabalho. Horas extras e extensões do serviço serão cobradas no envio da fatura, conforme os preços acima.",
                _ => $"Se consideran {horas} horas diarias de trabajo. Horas extras y extensiones del servicio se cobrarán con el envío de la factura, según los precios indicados arriba.",
            });
            Ger("com.sem-pecas", idioma switch
            {
                "English" => "This quotation does not include the supply of any spare parts or components for the service.",
                "Português" => "Esta proposta não considera o fornecimento de nenhuma peça ou sobressalente para o serviço.",
                _ => "Esta oferta no considera el suministro de ningún repuesto ni piezas para el servicio.",
            });
            return notas;
        }

        Ger("ger.adicional-noturno", "(*) Acréscimo - adicional noturno (22h00min às 05h00min) de 50% sobre os preços informados acima;");
        if (!semImpostos)
            Ger("ger.iss", "Imposto: ISS incluso — \"ISS recolhido no município do prestador conforme lei 3667/2003.\";");
        if (PaisExportacao(p) is not null)
        {
            // país com retenção cadastrada: a linha da retenção; sem retenção: impostos não inclusos
            if (apresentado.Calculo.Retencao > 0.005)
                Ger("ger.retencao", TextoRetencao(par, idioma));
            else
                Ger("ger.sem-impostos", idioma switch
                {
                    "English" => "Taxes or withholdings not included.",
                    "Español" => "Impuestos o retenciones no incluidos.",
                    _ => "Impostos ou retenções não inclusos.",
                });
        }
        Ger("ger.medicao", "O valor total será apurado após o término dos serviços e conforme medição realizada;");
        Ger("ger.valor-minimo", "O valor mínimo é o correspondente a 01 (um) dia normal de trabalho, ou seja, 08 horas;");
        Ger("ger.carga-horaria", "Carga horária máxima por dia de 08 horas; casos especiais serão cobradas horas adicionais (50% semana, 100% Sábado, Domingos e Feriados);");
        Ger("ger.reajuste-180", "Os valores poderão ser reajustados após 180 dias do aceite da ordem de compra;");
        Ger("ger.periodo-diarias", idioma switch
        {
            "English" => tem2Turno
                ? "1st shift working hours: from 08:00 to 17:00, including 01 hour of rest;"
                : "Daily working hours: from 08:00 to 17:00, including 01 hour of rest;",
            "Español" => tem2Turno
                ? "Período de los días del 1er turno: de 08h00 a 17h00, incluyendo 01 hora de descanso;"
                : "Período de los días: de 08h00 a 17h00, incluyendo 01 hora de descanso;",
            _ => tem2Turno
                ? "Período das diárias do 1º turno: das 08h00 às 17h00 incluindo 01 hora de descanso;"
                : "Período das diárias: das 08h00 às 17h00 incluindo 01 hora de descanso;",
        });
        if (temQualquerDespesa)
            Ger("ger.despesas-howden", "Passagens, translado, locomoções, hospedagens, estadias, lanches, alimentação devem ser providenciados e custeados pela Howden exclusivamente para esta proposta;");
        Ger("ger.materia-prima", "A Howden não está considerando fornecimento de matéria prima e/ou acessórios;");
        Ger("ger.politica-viagens", "Em caso de contratação das despesas pela empresa contratante, essa deverá seguir a política de viagens e estadias seguindo o padrão adotado pela Howden;");
        Ger("ger.periculosidade", "Em caso de trabalhos em áreas classificadas com periculosidade, será acrescida uma taxa de 30% ao valor ofertado pelo técnico;");
        Ger("ger.subcontratacao", "Está sujeito para execução dos serviços a subcontratação;");
        Ger("ger.legislacao-tributaria", "<b>Legislação Tributária e Reforma Tributária:</b> informamos que a presente proposta comercial foi elaborada com base na legislação tributária vigente até a data de sua emissão. Qualquer alteração decorrente da reforma tributária ou legislação vigente, que venha a ser implementada, poderá impactar os valores e condições aqui apresentados. Dessa forma, reservamo-nos o direito de revisar e ajustar esta proposta conforme necessário, para refletir as mudanças na legislação tributária e seus respectivos impactos. Agradecemos a compreensão e estamos à disposição para quaisquer esclarecimentos adicionais;");
        Ger("ger.kyc", "O presente orçamento ou a presente proposta estão sujeitos à conclusão satisfatória dos nossos procedimentos habituais de conhecimento do cliente e de conformidade (KYC). As condições contratuais finais serão posteriormente acordadas por escrito;");
        Ger("ger.prazo-90dias", "<b>Os serviços deverão ser executados no prazo máximo de 90 dias após o recebimento do Pedido de Compra.</b>");

        return notas;
    }

    /// <summary>
    /// As notas prontas para o documento, já sem as desmarcadas no tic da
    /// proposta. Seção que ficar vazia não sai (nem o título).
    /// </summary>
    public static string NotasHtml(Proposta p, List<ItemMO> itensMO, List<ItemDespesa> itensDespesa,
        PricingParams par, Pricing.Documento apresentado, IReadOnlyDictionary<string, string>? cfg = null)
    {
        var notas = NotasSelecionadas(p, itensMO, itensDespesa, par, apresentado, cfg);
        if (notas.Count == 0) return "";

        const string navy = "#141E32";
        const string corpo = "#3C465A";
        string Lista(IEnumerable<string> itens, string marcador) => "<ul style='margin:4px 0 0;padding-left:20px'>" +
            string.Join("", itens.Select(i =>
                $"<li style='margin:3px 0;color:{corpo};font-size:8.5pt;list-style-type:\"{marcador}  \"'>{i}</li>")) + "</ul>";
        string Secao(string secao, string titulo, string cor, string marcador, string margem)
        {
            var itens = notas.Where(n => n.Secao == secao).Select(n => n.Texto).ToList();
            return itens.Count == 0 ? "" :
                $"<p style='margin:{margem} 0 2px;font-weight:bold;font-size:10pt;color:{cor};text-decoration:underline'>{titulo}</p>" +
                Lista(itens, marcador);
        }

        var (tIncluso, tExcluso, tGerais) =
            Traducoes.TitulosNotas(p.Idioma, PaisDaBu(p.Bu) != "Brasil");
        return Secao("incluso", tIncluso, "#004785", "•", "20px") +
               Secao("excluso", tExcluso, "#004785", "•", "14px") +
               Secao("gerais", tGerais, navy, "✓", "14px");
    }

    /// <summary>Os dados bancários da moeda (título + quadro) ou, sem bloco, a linha do banco do cadastro.</summary>
    private static string BancarioHtml(Proposta p, string? bancario, string bancoLinha)
    {
        var linhas = DadosBancarios.Linhas(bancario);
        if (linhas.Count == 0)
            return bancoLinha == "" ? "" : $"<p style='margin:12px 0 0'><span style='border:1px solid #d5dae4;border-radius:3px;padding:5px 12px;display:inline-block;color:#23253F'><b>{bancoLinha}</b></span></p>";
        string Celula(string t) => string.Concat(DadosBancarios.Trechos(DadosBancarios.NoIdioma(t, p.Idioma)).Select(x =>
            x.Negrito ? $"<b>{System.Net.WebUtility.HtmlEncode(x.Texto)}</b>" : System.Net.WebUtility.HtmlEncode(x.Texto)));
        var duas = linhas.Any(l => l.Direita.Length > 0);
        var sb = new System.Text.StringBuilder();
        sb.Append($"<p style='margin:12px 0 4px;font-weight:bold;color:#23253F'>{System.Net.WebUtility.HtmlEncode(DadosBancarios.Titulo(p.Moeda, p.Idioma))}</p>");
        sb.Append("<table style='border-collapse:collapse;font-size:8.5pt;color:#23253F'>");
        foreach (var l in linhas)
            sb.Append(duas
                ? $"<tr><td style='padding:1px 18px 1px 0;vertical-align:top'>{Celula(l.Esquerda)}</td><td style='padding:1px 0;vertical-align:top'>{Celula(l.Direita)}</td></tr>"
                : $"<tr><td style='padding:1px 0'>{Celula(l.Esquerda)}</td></tr>");
        sb.Append("</table>");
        return sb.ToString();
    }

    public static string DocHtml(Proposta p, Pricing.Documento doc, string? logo, BillingInfo? fat, string? repInfo = null, string? notas = null, string? bancario = null) =>
        $@"<html><head><meta charset='utf-8'><title>Proposta {System.Net.WebUtility.HtmlEncode(p.Numero)}</title>
<style>body {{ font-family: Arial, sans-serif; color: #3C465A; font-size: 9pt; margin: 32px; }}</style>
</head><body>{DocBody(p, doc, logo, fat, repInfo, notas, bancario)}</body></html>";

    /// <summary>
    /// Miolo do documento — compartilhado entre a impressão/PDF e o Word.
    /// Mesmas cores do modelo oficial: Arial, títulos navy #141E32, texto
    /// #3C465A e caixas/tabelas em azul #004785. Estilos inline por causa do Word.
    /// </summary>
    /// <param name="bancario">O bloco de dados bancários da BU na moeda da proposta (<see cref="DadosBancarios"/>); vazio = o banco do cadastro da BU.</param>
    public static string DocBody(Proposta p, Pricing.Documento doc, string? logo, BillingInfo? billing, string? repInfo = null, string? notas = null, string? bancario = null)
    {
        const string azul = "#004785";
        const string navy = "#141E32";
        const string corpo = "#3C465A";
        const string sec = "#46506E";
        const string rod = "#6E7890";
        const string ft = "font-family:Arial,sans-serif";
        const string bd = "border:1px solid #d5dae4;padding:6px 8px";
        static string E(string? s) => System.Net.WebUtility.HtmlEncode(s ?? "");
        static string D(string? s) => string.IsNullOrWhiteSpace(s) ? "—" : System.Net.WebUtility.HtmlEncode(s);

        var L = Labels(p.Idioma);
        var cif = Simbolo(p.Moeda);
        var resumo = Pricing.ResumoDoTotal(doc);

        // Chile/Peru (impostos zerados): o documento mostra só o valor líquido —
        // sem o bloco de PIS/COFINS/ISS e sem "c/ impostos" nos rótulos.
        var semImp = doc.Calculo.Pis + doc.Calculo.Cofins + doc.Calculo.Iss <= 0.005;
        if (semImp)
            L = L with
            {
                TotalComImpostos = p.Idioma == "English" ? "TOTAL AMOUNT" : "VALOR TOTAL",
                TotalAssessoria = p.Idioma switch
                {
                    "English" => "TOTAL TECHNICAL ASSISTANCE",
                    "Español" => "TOTAL ASESORÍA TÉCNICA",
                    _ => "TOTAL ASSESSORIA TÉCNICA",
                },
                TotalDespesas = p.Idioma switch
                {
                    "English" => "TOTAL EXPENSES",
                    "Español" => "TOTAL GASTOS",
                    _ => "TOTAL DESPESAS",
                },
            };

        string M(double v) => $"{cif} {Pricing.Moeda(v)}";

        string Th(string t, string align = "left") =>
            $"<th style='background:{azul};color:#fff;padding:6px 8px;text-align:{align};font-size:8pt'>{t}</th>";

        // Os nomes vêm da tabela de custos (em português) — no documento saem
        // no idioma da proposta.
        string T(string? texto) => E(Traducoes.Item(texto, p.Idioma));

        var linhasMO = string.Join("", doc.MO.Select(i =>
            "<tr>" +
            $"<td style='{bd};color:{corpo}'><b style='color:{navy}'>{T(i.Servico)}</b></td>" +
            $"<td style='{bd};color:{corpo}'>{T(i.Obs)}</td>" +
            $"<td style='{bd};text-align:center;color:{corpo}'>{Pricing.Moeda0(i.Horas)}</td>" +
            $"<td style='{bd};text-align:right;color:{corpo}'>{Pricing.Moeda(i.ValorHora)}</td>" +
            $"<td style='{bd};text-align:right;color:{corpo}'>{(i.ValorDiaria <= 0 ? "—" : Pricing.Moeda(i.ValorDiaria))}</td>" +
            $"<td style='{bd};text-align:center;color:{corpo}'>{Pricing.Moeda0(i.QtdDiaria)}</td>" +
            $"<td style='{bd};text-align:right;color:{corpo}'>{M(i.ValorTotal)}</td></tr>"));

        var adicionais = Pricing.DiariasAdicionais(doc);
        var linhasAdic = string.Join("", adicionais.Select(a =>
            "<tr>" +
            $"<td style='{bd};color:{corpo}'><b style='color:{navy}'>{T(a.Servico)}</b></td>" +
            $"<td style='{bd};color:{corpo}'>{T(a.Obs)}</td>" +
            $"<td style='{bd};text-align:right;color:{corpo}'>{M(a.Valor)}</td></tr>"));

        var linhasDesp = string.Join("", doc.Despesas.Select(i =>
            "<tr>" +
            $"<td style='{bd};color:{corpo}'><b style='color:{navy}'>{T(i.Despesa)}</b></td>" +
            $"<td style='{bd};color:{corpo}'>{T(i.Obs)}</td>" +
            $"<td style='{bd};text-align:center;color:{corpo}'>{Pricing.Moeda0(i.Qtd)}</td>" +
            $"<td style='{bd};text-align:right;color:{corpo}'>{Pricing.Moeda(i.ValorUnitario)}</td>" +
            $"<td style='{bd};text-align:right;color:{corpo}'>{M(i.ValorTotal)}</td></tr>"));

        var linhasComp = string.Join("", doc.Complementares.Select(c =>
            "<tr>" +
            $"<td style='{bd};color:{corpo}'><b style='color:{navy}'>{T(c.Descricao)}</b></td>" +
            $"<td style='{bd};color:{corpo}'>{T(c.Obs)}</td>" +
            $"<td style='{bd};text-align:center;color:{corpo}'>{Pricing.Moeda0(c.Qtd)}</td>" +
            $"<td style='{bd};text-align:right;color:{corpo}'>{M(c.Valor)}</td></tr>"));

        // Escopo detalhado (texto livre): só entra no documento se foi digitado.
        var tituloEscopo = p.Idioma switch
        {
            "English" => "SCOPE OF SERVICES",
            "Español" => "ALCANCE DEL SERVICIO",
            _ => "ESCOPO DO SERVIÇO",
        };
        // Atividades de assessoria e padrões de escopo marcados (tic), no idioma da proposta.
        string Topicos(List<GrupoDeTopicos> grupos) => string.Concat(grupos.Select(g =>
            $"<p style='margin:8px 0 2px;font-weight:bold;font-size:8.5pt;color:{navy}'>{E(Traducoes.Item(g.Titulo, p.Idioma))}:</p>" +
            "<ul style='margin:0;padding-left:18px'>" +
            string.Concat(g.Itens.Select((i, n) => $"<li style='margin:1px 0;color:{corpo};font-size:8.5pt'>{E(Data.Topicos.ComPontuacao(Traducoes.Item(i, p.Idioma), n == g.Itens.Count - 1))}</li>")) +
            "</ul>"));
        var atividades = Data.Topicos.Marcados(p.AtividadesMarcadas);
        var padroesEscopo = Data.Topicos.Marcados(p.EscopoMarcado);
        var temTexto = !string.IsNullOrWhiteSpace(p.EscopoDetalhado);
        var escopoHtml = atividades.Count == 0 && padroesEscopo.Count == 0 && !temTexto ? "" : $@"
<p style='margin:18px 0 4px;font-weight:bold;font-size:10pt;color:{navy}'>{tituloEscopo}</p>
{Topicos(atividades)}{Topicos(padroesEscopo)}
{(temTexto ? $"<p style='margin:6px 0 0;color:{corpo};font-size:8.5pt'>{E(p.EscopoDetalhado.Trim()).Replace("\r\n", "\n").Replace("\n", "<br/>")}</p>" : "")}";

        // Condição de pagamento: logo acima do escopo, só se foi preenchida.
        // Cada "•" vira uma linha.
        var tituloPagamento = p.Idioma switch
        {
            "English" => "PAYMENT TERMS",
            "Español" => "CONDICIONES DE PAGO",
            _ => "CONDIÇÕES DE PAGAMENTO",
        };
        var pagamento = PagamentoNoIdioma(p.CondicaoPagamento, p.Idioma);
        var pagamentoHtml = pagamento == "" ? "" : $@"
<p style='margin:18px 0 4px;font-weight:bold;font-size:10pt;color:{navy}'>{tituloPagamento}</p>
<p style='margin:0;color:{corpo};font-size:8.5pt'>{string.Join("<br/>", pagamento.Replace("\r\n", "\n").Split('\n', '•')
            .Select(l => l.Trim()).Where(l => l != "").Select(l => (pagamento.Contains('•') ? "• " : "") + E(l)))}</p>";

        var fat = billing ?? FaturamentoPadrao(p.Bu);
        var bancoLinha = string.IsNullOrWhiteSpace(fat.BancoNome) ? "" :
            $"{L.Banco}: {E(fat.BancoNome)} – {L.Agencia}: {E(fat.Agencia)} {L.Conta}: {E(fat.Conta)}";

        // Observação da linha de translado com a taxa da proposta (custo + %).
        var obsTranslado = doc.TaxaAdmPct <= 0 ? L.DeslocamentoObs : p.Idioma switch
        {
            "English" => $"Taxi + airfare — cost + {Pricing.Moeda0(doc.TaxaAdmPct)}% administrative fee",
            "Español" => $"Taxi + pasaje aéreo — costo + {Pricing.Moeda0(doc.TaxaAdmPct)}% de tasa administrativa",
            _ => $"Táxi + passagem aérea — custo + {Pricing.Moeda0(doc.TaxaAdmPct)}% de taxa administrativa",
        };

        var totalTabela = (doc.Deslocamento <= 0 ? "" : $@"
<table style='width:100%;border-collapse:collapse;margin-top:10px;font-size:8.5pt'><tr>
<td style='{bd}'><b style='color:{navy}'>{L.Deslocamento}</b> <span style='color:{rod};font-size:8pt'>— {obsTranslado}</span></td>
<td style='width:150px;{bd};text-align:right;font-weight:bold;color:{navy}'>{M(doc.Deslocamento)}</td>
</tr></table>") + $@"
<table style='width:100%;border-collapse:collapse;margin-top:10px'><tr>
<td style='padding:0'></td>
<td style='width:210px;background:{azul};color:#fff;padding:9px 14px;font-weight:bold'>{L.TotalComImpostos}</td>
<td style='width:150px;background:{azul};color:#fff;padding:9px 14px;font-weight:bold;text-align:right'>{M(doc.Total)}</td>
</tr></table>";

        return $@"
<div style='{ft};color:{corpo};font-size:9pt'>
<table style='width:100%;border-collapse:collapse'><tr>
<td style='vertical-align:top;padding:0'>
  <p style='margin:0;{ft};font-weight:bold;font-size:12pt;color:{navy}'>{E(RazaoSocialBu(p.Bu))}</p>
  <p style='margin:10px 0 0;{ft};font-weight:bold;font-size:8.5pt;color:{sec}'>{D(p.AssinaNome)}</p>
  <p style='margin:0;{ft};font-size:8.5pt;color:{sec}'>{E(p.AssinaCargo)}<br/>
  <a href='mailto:{E(p.AssinaEmail)}' style='color:{sec}'>{E(p.AssinaEmail)}</a><br/>{E(p.AssinaFones)}</p>
</td>
<td style='vertical-align:top;text-align:right;padding:0'>{LogoHtml(logo)}</td></tr></table>

<table style='width:100%;border-collapse:collapse;margin-top:22px'><tr>
<td style='vertical-align:top;padding:0'>
  <p style='margin:0;font-weight:bold;font-size:10pt;color:{navy}'>{L.DadosCliente}</p>
  <p style='margin:8px 0 0;color:{corpo}'>{L.Cliente} {D(p.Cliente)}</p>
  {(string.IsNullOrWhiteSpace(p.ContatoNome) ? "" : $"<p style='margin:2px 0 0;color:{corpo}'>{L.AosCuidados} {E(p.ContatoNome)}</p>")}
  {(string.IsNullOrWhiteSpace(p.ContatoEmail) ? "" : $"<p style='margin:2px 0 0;color:{corpo}'>{L.Email} {E(p.ContatoEmail)}</p>")}
  {(string.IsNullOrWhiteSpace(p.ContatoTelefone) ? "" : $"<p style='margin:2px 0 0;color:{corpo}'>{L.Telefone} {E(p.ContatoTelefone)}</p>")}
  {(p.Representante is "" or "-" ? "" : $"<p style='margin:8px 0 0;color:{sec}'><b style='color:{navy}'>Representante:</b> {E(p.Representante)}{(string.IsNullOrWhiteSpace(repInfo) ? "" : $"<br/>{E(repInfo)}")}</p>")}
</td>
<td style='vertical-align:top;width:310px;padding:0'>
  <table style='width:100%;border-collapse:collapse'>
    <tr><td colspan='2' style='background:{azul};color:#fff;padding:8px 14px;font-weight:bold;font-size:8.5pt;border-bottom:2px solid #fff'>{L.Proposta} {E(p.Numero)} · Rev. {E(p.Revisao)}</td></tr>
    <tr><td style='background:{azul};color:#fff;padding:8px 14px;font-size:8.5pt;font-weight:bold;border-bottom:2px solid #fff'>{L.Data}</td>
        <td style='background:{azul};color:#fff;padding:8px 14px;font-size:8.5pt;text-align:right;border-bottom:2px solid #fff'>{FmtData(p.Data)}</td></tr>
    <tr><td style='background:{azul};color:#fff;padding:8px 14px;font-size:8.5pt;font-weight:bold'>{L.Validade}</td>
        <td style='background:{azul};color:#fff;padding:8px 14px;font-size:8.5pt;text-align:right'>{ValidadeData(p)}</td></tr>
  </table>
</td></tr></table>

<hr style='border:none;border-top:3px solid {azul};margin:16px 0 12px'/>

<table style='width:100%;border-collapse:collapse'><tr>
<td style='padding:0;width:40%'><b style='color:{navy}'>{L.Projeto}</b><br/><span style='color:{corpo}'>{D(p.Projeto)}</span></td>
<td style='padding:0;width:30%'><b style='color:{navy}'>{(p.Moeda == "BRL" ? L.Cidade : p.Idioma == "English" ? "COUNTRY" : "PAÍS")}</b><br/><span style='color:{corpo}'>{D(p.Cidade)}</span></td>
{(p.Moeda == "BRL" ? $"<td style='padding:0;width:30%'><b style='color:{navy}'>{L.Estado}</b><br/><span style='color:{corpo}'>{D(p.Estado)}</span></td>" : "<td style='padding:0;width:30%'></td>")}
</tr></table>
{(string.IsNullOrWhiteSpace(p.Referencia) ? "" : $"<p style='color:{corpo};margin:10px 0 0'><b style='color:{navy}'>Ref.:</b> {E(p.Referencia)}</p>")}
<p style='color:{corpo};margin:10px 0 16px'>{L.PrazoEntrega} {D(p.PrazoEntregaDias)}</p>

<p style='margin:0 0 4px;font-weight:bold;font-size:10pt;color:{navy}'>{L.Assessoria}{(string.IsNullOrWhiteSpace(p.EscopoServico) ? "" : $" - {T(p.EscopoServico)}")}</p>
<table style='width:100%;border-collapse:collapse;font-size:8.5pt'>
<tr>{Th(L.Servico)}{Th(L.Obs)}{Th(L.Horas, "center")}{Th(L.ValorHora, "right")}{Th(L.ValorDiaria, "right")}{Th(L.QtdDiaria, "center")}{Th(L.ValorTotal, "right")}</tr>
{linhasMO}
<tr><td colspan='6' style='{bd};font-weight:bold;color:{navy}'>{L.TotalAssessoria}</td>
    <td style='{bd};text-align:right;font-weight:bold;color:{navy}'>{M(doc.TotalMO)}</td></tr>
</table>

{(doc.Despesas.Count == 0 ? "" : $@"
<p style='margin:18px 0 4px;font-weight:bold;font-size:10pt;color:{navy}'>{L.Despesas}{(doc.TaxaAdmPct <= 0 ? "" : $" <span style='font-weight:normal;font-size:8pt;color:{sec}'>({(p.Idioma == "English" ? $"includes {Pricing.Moeda0(doc.TaxaAdmPct)}% administrative fee" : p.Idioma == "Español" ? $"incluye {Pricing.Moeda0(doc.TaxaAdmPct)}% de tasa administrativa" : $"Incluso {Pricing.Moeda0(doc.TaxaAdmPct)}% de taxa administrativa")})</span>")}</p>
<table style='width:100%;border-collapse:collapse;font-size:8.5pt'>
<tr>{Th(L.Despesas)}{Th(L.Obs)}{Th(L.Qtd, "center")}{Th(L.ValorUnit, "right")}{Th(L.ValorTotal, "right")}</tr>
{linhasDesp}
<tr><td colspan='4' style='{bd};font-weight:bold;color:{navy}'>{L.TotalDespesas}</td>
    <td style='{bd};text-align:right;font-weight:bold;color:{navy}'>{M(doc.TotalDespesas)}</td></tr>
</table>")}

{totalTabela}

{(!semImp || doc.Calculo.Retencao <= 0.005 ? "" : $@"
<table style='width:100%;border-collapse:collapse;margin-top:16px;font-size:8.5pt'>
<tr><td style='{bd};color:{corpo}'>{(p.Idioma == "English" ? "NET VALUE (WITHOUT WITHHOLDING)" : p.Idioma == "Español" ? "VALOR NETO (SIN RETENCIÓN)" : "VALOR LÍQUIDO (SEM RETENÇÃO)")}</td><td style='{bd};text-align:right;color:{corpo}'>{M(resumo.SemImpostos)}</td></tr>
<tr><td style='{bd};color:{navy};font-weight:bold'>{(p.Idioma == "English" ? "VALUE WITH WITHHOLDING" : p.Idioma == "Español" ? "VALOR CON RETENCIÓN" : "VALOR COM RETENÇÃO")} <span style='font-size:7.5pt;font-weight:normal;color:{sec}'>({System.Net.WebUtility.HtmlEncode(PaisExportacao(p) ?? "")} {(doc.Calculo.ComImpostos > 0 ? doc.Calculo.Retencao / doc.Calculo.ComImpostos * 100 : 0).ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))}%)</span></td><td style='{bd};text-align:right;color:{navy};font-weight:bold'>{M(doc.Total)}</td></tr>
</table>")}

{(semImp ? "" : $@"
<table style='width:100%;border-collapse:collapse;margin-top:16px;font-size:8.5pt'>
<tr><td style='{bd};color:{corpo}'>{L.SemImpostos}</td><td style='{bd};text-align:right;color:{corpo}'>{M(resumo.SemImpostos)}</td></tr>
<tr><td style='{bd};color:{corpo}'>{L.ComPisCofins} <span style='font-size:7.5pt;color:{sec}'>({PctPisCofins(doc)})</span></td><td style='{bd};text-align:right;color:{corpo}'>{M(resumo.ComPisCofins)}</td></tr>
<tr><td style='{bd};color:{navy};font-weight:bold'>{L.ComPisCofinsIss} <span style='font-size:7.5pt;font-weight:normal;color:{sec}'>({PctPisCofinsIss(doc)})</span></td><td style='{bd};text-align:right;color:{navy};font-weight:bold'>{M(doc.Total)}</td></tr>
</table>")}

{(adicionais.Count == 0 ? "" : $@"
<p style='margin:18px 0 2px;font-weight:bold;font-size:10pt;color:{navy}'>{L.DiariasAdicionais}</p>
<p style='margin:0 0 4px;font-size:8pt;color:{sec}'>{L.DiariasAdicionaisObs}</p>
<table style='width:100%;border-collapse:collapse;font-size:8.5pt'>
<tr>{Th(L.Servico)}{Th(L.Obs)}{Th(L.ValorTotal, "right")}</tr>
{linhasAdic}
</table>")}

{pagamentoHtml}

{escopoHtml}

{notas}

<p style='margin:26px 0 4px;font-weight:bold;font-size:10pt;color:{navy}'>{L.Faturamento}</p>
<p style='margin:0;color:{corpo}'><b style='color:{navy}'>{E(fat.Razao)}</b><br/>{E(fat.Endereco)}{(string.IsNullOrWhiteSpace(fat.Registro) ? "" : $"<br/><span style='color:{sec}'>{E(fat.Registro)}</span>")}</p>
{BancarioHtml(p, bancario, bancoLinha)}

<p style='color:{rod};font-style:italic;margin-top:26px'>{L.PreparadaPor} {D(p.PreparadaPor)}{(string.IsNullOrWhiteSpace(p.RevisadaPor) ? "" : $" · {L.RevisadaPor} {E(p.RevisadaPor)}")} · {E(p.Ano)} · BU {E(p.Bu)}</p>
</div>";
    }
}
