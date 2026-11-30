using System.Text.Json;
using System.Text.Json.Nodes;

namespace Jogo.Aplicacao.Testes;

/// <summary>Testa a API exatamente como o JavaScript a usa: texto JSON entrando e saindo.</summary>
public class ApiJsonTestes
{
    private static readonly string ArquivosDaBase = JsonSerializer.Serialize(LerBase());

    private static Dictionary<string, string> LerBase()
    {
        var raiz = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(raiz!.FullName, "FootManagerBR.slnx")))
        {
            raiz = raiz.Parent;
        }

        var pasta = Path.Combine(raiz.FullName, "dados", "definicoes");
        return Directory.GetFiles(pasta, "*.json", SearchOption.AllDirectories)
            .ToDictionary(f => Path.GetRelativePath(pasta, f).Replace('\\', '/'), File.ReadAllText);
    }

    private static JsonNode Ok(string resposta)
    {
        var no = JsonNode.Parse(resposta)!;
        Assert.True(no["ok"]!.GetValue<bool>(), resposta.Length > 400 ? resposta[..400] : resposta);
        return no["dados"]!;
    }

    private static string Falha(string resposta)
    {
        var no = JsonNode.Parse(resposta)!;
        Assert.False(no["ok"]!.GetValue<bool>());
        return no["erros"]![0]!["mensagem"]!.GetValue<string>();
    }

    /// <summary>Carreira nova; por padrão já com os estaduais jogados (a maioria dos testes é do Brasileirão).</summary>
    private static ApiJson ComCarreira(string clube = "internacional", bool pularEstaduais = true)
    {
        var api = new ApiJson();
        Ok(api.CarregarDefinicoes(ArquivosDaBase));
        Ok(api.NovaCarreira(clube, "42"));
        while (pularEstaduais && Ok(api.Estado())["estaduais"]?["emAndamento"]?.GetValue<bool>() == true)
        {
            Ok(api.AvancarRodada());
        }

        return api;
    }

    [Fact]
    public void Estaduais_ClubeDoPaulistao_JogaAsDatasAntesDoBrasileirao()
    {
        var api = ComCarreira("santos", pularEstaduais: false);
        var estado = Ok(api.Estado());
        Assert.Equal("paulista", estado["estaduais"]!["meu"]!["id"]!.GetValue<string>());
        Assert.Equal(1, estado["estaduais"]!["meu"]!["proximoJogo"]!["data"]!.GetValue<int>());

        var rodada = Ok(api.AvancarRodada());

        Assert.Equal(1, rodada["dataEstadual"]!.GetValue<int>());
        Assert.Equal(0, rodada["rodada"]!.GetValue<int>());
        Assert.NotNull(rodada["minhaEstadual"]);
        Assert.Equal(8, rodada["jogosEstaduais"]![0]!["jogos"]!.AsArray().Count);
        var paulistao = Ok(api.Estaduais())["estaduais"]![0]!;
        Assert.Equal(16, paulistao["grupos"]![0]!["linhas"]!.AsArray().Count);
        Assert.True(paulistao["meu"]!.GetValue<bool>());
    }

    [Fact]
    public void Estaduais_JogadosInteiros_TemCampeaoEDepoisRodada1()
    {
        var api = ComCarreira("santos", pularEstaduais: false);
        var datas = Ok(api.Estado())["estaduais"]!["totalDatas"]!.GetValue<int>();
        for (var i = 0; i < datas; i++)
        {
            Ok(api.AvancarRodada());
        }

        var paulistao = Ok(api.Estaduais())["estaduais"]![0]!;
        Assert.NotNull(paulistao["campeaoNome"]);
        Assert.Equal(3, paulistao["etapas"]!.AsArray().Count);
        Assert.Equal(2, paulistao["rebaixadosNomes"]!.AsArray().Count);
        Assert.False(Ok(api.Estado())["estaduais"]!["emAndamento"]!.GetValue<bool>());
        Assert.Equal(1, Ok(api.AvancarRodada())["rodada"]!.GetValue<int>());
    }

    [Fact]
    public void NovaCarreira_ClubeSoDoEstadual_Recusa()
    {
        var api = new ApiJson();
        Ok(api.CarregarDefinicoes(ArquivosDaBase));

        Assert.Contains("só disputa o estadual", Falha(api.NovaCarreira("capivariano", "1")), StringComparison.Ordinal);
    }

    [Fact]
    public void CarregarDefinicoes_DevolveResumoEmCamelCase()
    {
        var api = new ApiJson();

        var dados = Ok(api.CarregarDefinicoes(ArquivosDaBase));

        Assert.Equal(2026, dados["temporada"]!.GetValue<int>());
        Assert.Equal(4, dados["divisoes"]!.AsArray().Count);
        Assert.Equal(20, dados["divisoes"]![0]!["clubes"]!.AsArray().Count);
    }

    [Fact]
    public void EntradaMalformada_ViraErroSemExcecao()
    {
        var api = new ApiJson();

        Falha(api.CarregarDefinicoes("{isto não é json"));
        Falha(api.NovaCarreira("internacional", "abc"));
        Assert.Contains("Nenhuma carreira", Falha(api.Estado()), StringComparison.Ordinal);
    }

    [Fact]
    public void NovaCarreira_ClubeInexistente_Falha()
    {
        var api = new ApiJson();
        Ok(api.CarregarDefinicoes(ArquivosDaBase));

        Assert.Contains("não existe", Falha(api.NovaCarreira("nao-existe", "1")), StringComparison.Ordinal);
    }

    [Fact]
    public void Estado_NoComeco_MostraProximoJogoEPosicao()
    {
        var api = ComCarreira();

        var estado = Ok(api.Estado());

        Assert.Equal((2026, 0, 40), (estado["ano"]!.GetValue<int>(), estado["rodadaAtual"]!.GetValue<int>(), estado["totalRodadas"]!.GetValue<int>()));
        Assert.Equal("internacional", estado["clube"]!["id"]!.GetValue<string>());
        Assert.Equal("serie-a", estado["divisaoId"]!.GetValue<string>());
        Assert.Equal(1, estado["proximoJogo"]!["rodada"]!.GetValue<int>());
        Assert.Empty(estado["ultimosResultados"]!.AsArray());
    }

    [Fact]
    public void Elenco_TrazJogadoresComStatusEAtributos()
    {
        var api = ComCarreira();

        var elenco = Ok(api.Elenco()).AsArray();

        Assert.InRange(elenco.Count, 25, 30);
        var primeiro = elenco[0]!;
        Assert.Equal("GOL", primeiro["posicao"]!.GetValue<string>());
        Assert.Contains(elenco, j => j!["disponivel"]!.GetValue<bool>());
        Assert.InRange(primeiro["atributos"]!["reflexos"]!.GetValue<int>(), 1, 20);
    }

    [Fact]
    public void Tatica_DefinirValidaEInvalida()
    {
        var api = ComCarreira();
        var tatica = Ok(api.Tatica());
        var titulares = tatica["titulares"]!.AsArray().Select(t => t!["jogadorId"]!.GetValue<int>()).ToArray();
        Assert.Equal(11, titulares.Length);
        Assert.Equal(7, tatica["formacoes"]!.AsArray().Count);
        Assert.Equal(
            ["MuitoDefensiva", "Defensiva", "Equilibrada", "Ofensiva", "MuitoOfensiva"],
            tatica["mentalidades"]!.AsArray().Select(m => m!.GetValue<string>()));

        var nova = JsonSerializer.Serialize(new { formacao = "4-4-2", mentalidade = "Ofensiva", titulares, reservas = Array.Empty<int>() });
        var definida = Ok(api.DefinirTatica(nova));
        Assert.Equal(("4-4-2", "Ofensiva"), (definida["formacao"]!.GetValue<string>(), definida["mentalidade"]!.GetValue<string>()));

        var poucos = JsonSerializer.Serialize(new { formacao = "4-4-2", mentalidade = "Ofensiva", titulares = titulares[..10], reservas = Array.Empty<int>() });
        Assert.Contains("11 titulares", Falha(api.DefinirTatica(poucos)), StringComparison.Ordinal);

        Assert.Equal("Normal", definida["marcacao"]!.GetValue<string>());
        Assert.NotNull(definida["capitaoEfetivo"]);
        Assert.Null(definida["capitaoId"]);

        // Marcação, concentração, capitão e cobrador; capitão no banco volta para o automático.
        var estilo = JsonSerializer.Serialize(new
        {
            formacao = "4-4-2", mentalidade = "Ofensiva", titulares, reservas = Array.Empty<int>(),
            marcacao = "Forte", concentracao = "Esquerda", capitaoId = titulares[3], cobradorId = titulares[9],
        });
        var comEstilo = Ok(api.DefinirTatica(estilo));
        Assert.Equal(("Forte", "Esquerda", titulares[3], titulares[9]), (
            comEstilo["marcacao"]!.GetValue<string>(), comEstilo["concentracao"]!.GetValue<string>(),
            comEstilo["capitaoId"]!.GetValue<int>(), comEstilo["cobradorId"]!.GetValue<int>()));
        Assert.Equal(3, comEstilo["sugestaoDeCobradores"]!.AsArray().Count);
        var foraDoTime = Ok(api.Elenco()).AsArray().Select(j => j!["id"]!.GetValue<int>()).First(id => !titulares.Contains(id));
        var capitaoNoBanco = JsonSerializer.Serialize(new
        {
            formacao = "4-4-2", mentalidade = "Ofensiva", titulares = titulares.Select(id => id == titulares[3] ? foraDoTime : id), reservas = Array.Empty<int>(),
            capitaoId = titulares[3],
        });
        var normalizada = Ok(api.DefinirTatica(capitaoNoBanco));
        Assert.Null(normalizada["capitaoId"]);
        Assert.Equal("Forte", normalizada["marcacao"]!.GetValue<string>());

        var semFormacao = JsonSerializer.Serialize(new { formacao = "9-9-9", mentalidade = "Ofensiva", titulares, reservas = Array.Empty<int>() });
        Assert.Contains("Formação", Falha(api.DefinirTatica(semFormacao)), StringComparison.Ordinal);
    }

    [Fact]
    public void AvancarRodada_DevolveMinhaPartidaEOsOutrosJogos()
    {
        var api = ComCarreira();

        var rodada = Ok(api.AvancarRodada());

        Assert.Equal(1, rodada["rodada"]!.GetValue<int>());
        var minha = rodada["minhaPartida"]!;
        Assert.True(minha["mandante"]!["id"]!.GetValue<string>() == "internacional" || minha["visitante"]!["id"]!.GetValue<string>() == "internacional");
        Assert.Contains(minha["eventos"]!.AsArray(), e => e!["tipo"]!.GetValue<string>() == "FimDeJogo");
        Assert.Equal(10, rodada["divisoes"]![0]!["jogos"]!.AsArray().Count);
        Assert.Equal(1, Ok(api.Estado())["rodadaAtual"]!.GetValue<int>());
    }

    [Fact]
    public void AoVivo_PausaNoIntervaloDecideEConclui()
    {
        var api = ComCarreira();

        var inicio = Ok(api.IniciarAoVivo());
        Assert.Equal(1, inicio["rodada"]!.GetValue<int>());
        Assert.Equal(0, inicio["minhaPartida"]!["minuto"]!.GetValue<int>());
        Assert.True(Ok(api.Estado())["rodadaAoVivo"]!.GetValue<bool>());

        // Pede muitos minutos: tem que parar sozinho no intervalo.
        var intervalo = Ok(api.AvancarAoVivo(200));
        Assert.Equal("intervalo", intervalo["pausa"]!.GetValue<string>());
        Assert.Equal(45, intervalo["minhaPartida"]!["minuto"]!.GetValue<int>());
        Assert.Equal(4, intervalo["placares"]!.AsArray().Count);

        var minha = intervalo["minhaPartida"]!;
        var sai = minha["emCampo"]!.AsArray().First(j => j!["posicao"]!.GetValue<string>() != "GOL")!["id"]!.GetValue<int>();
        var entra = minha["reservas"]!.AsArray().First(j => j!["posicao"]!.GetValue<string>() != "GOL")!["id"]!.GetValue<int>();

        var depois = Ok(api.DecidirAoVivo(JsonSerializer.Serialize(new { tipo = "substituicao", saiId = sai, entraId = entra })));
        Assert.Equal(4, depois["minhaPartida"]!["substituicoesRestantes"]!.GetValue<int>());

        var formacao = Ok(api.DecidirAoVivo(JsonSerializer.Serialize(new { tipo = "formacao", formacao = "3-5-2" })));
        Assert.Equal("3-5-2", formacao["minhaPartida"]!["formacao"]!.GetValue<string>());

        var mentalidade = Ok(api.DecidirAoVivo(JsonSerializer.Serialize(new { tipo = "mentalidade", mentalidade = "MuitoOfensiva" })));
        Assert.Equal("MuitoOfensiva", mentalidade["minhaPartida"]!["mentalidade"]!.GetValue<string>());

        var estilo = Ok(api.DecidirAoVivo(JsonSerializer.Serialize(new { tipo = "estilo", marcacao = "Forte", concentracao = "Direita" })));
        Assert.Equal(("Forte", "Direita"), (estilo["minhaPartida"]!["marcacao"]!.GetValue<string>(), estilo["minhaPartida"]!["concentracao"]!.GetValue<string>()));
        Assert.Contains("Marcação", Falha(api.DecidirAoVivo(JsonSerializer.Serialize(new { tipo = "estilo", marcacao = "Zona", concentracao = "Meio" }))), StringComparison.Ordinal);

        Assert.Contains("desconhecida", Falha(api.DecidirAoVivo(JsonSerializer.Serialize(new { tipo = "magica" }))), StringComparison.Ordinal);
        Assert.Contains("rodada em andamento", Falha(api.AvancarRodada()), StringComparison.Ordinal);

        var rodada = Ok(api.ConcluirAoVivo());
        Assert.Equal(1, rodada["rodada"]!.GetValue<int>());
        Assert.Contains(rodada["minhaPartida"]!["eventos"]!.AsArray(), e => e!["tipo"]!.GetValue<string>() == "Substituicao");
        var estado = Ok(api.Estado());
        Assert.Equal((1, false), (estado["rodadaAtual"]!.GetValue<int>(), estado["rodadaAoVivo"]!.GetValue<bool>()));
    }

    [Fact]
    public void Save_ExportarECarregarEmOutraInstancia()
    {
        var api = ComCarreira("bahia");
        Ok(api.AvancarRodada());
        Ok(api.AvancarRodada()); // Pré-Libertadores (ida) do Bahia após a rodada 1
        Ok(api.AvancarRodada());

        var save = Ok(api.ExportarSave());
        Assert.Equal(("bahia", 2026, 2, "Série A"),
            (save["clubeId"]!.GetValue<string>(), save["ano"]!.GetValue<int>(), save["rodada"]!.GetValue<int>(), save["divisao"]!.GetValue<string>()));

        // Outra aba/aparelho: sem carregar definições, só o save.
        var outra = new ApiJson();
        var estado = Ok(outra.CarregarSave(save["conteudo"]!.GetValue<string>()));
        Assert.Equal(("bahia", 2), (estado["clube"]!["id"]!.GetValue<string>(), estado["rodadaAtual"]!.GetValue<int>()));
        Assert.Equal(2, Ok(outra.UltimaRodada())["rodada"]!.GetValue<int>());
        Ok(outra.AvancarRodada()); // Pré-Libertadores (volta) do Bahia após a rodada 2
        Assert.Equal(3, Ok(outra.AvancarRodada())["rodada"]!.GetValue<int>());
    }

    [Fact]
    public void Financas_ExtratoEPrecoDoIngresso()
    {
        var api = ComCarreira();
        Ok(api.AvancarRodada());

        var financas = Ok(api.Financas());
        Assert.Contains(financas["extrato"]!.AsArray(), l => l!["categoria"]!.GetValue<string>() == "Salarios");
        Assert.True(financas["folhaMensal"]!.GetValue<decimal>() > 0);
        Assert.False(financas["precoPersonalizado"]!.GetValue<bool>());

        var novo = Ok(api.DefinirPrecoIngresso("75.5"));
        Assert.Equal((75.5m, true), (novo["precoIngresso"]!.GetValue<decimal>(), novo["precoPersonalizado"]!.GetValue<bool>()));

        var sugerido = Ok(api.DefinirPrecoIngresso(""));
        Assert.False(sugerido["precoPersonalizado"]!.GetValue<bool>());
        Assert.Contains("entre R$ 1", Falha(api.DefinirPrecoIngresso("0")), StringComparison.Ordinal);
    }

    [Fact]
    public void Contratos_RenovarEDispensarPelaApi()
    {
        var api = ComCarreira();
        var elenco = Ok(api.Elenco()).AsArray();
        Assert.All(elenco, j => Assert.True(j!["valorDeMercado"]!.GetValue<decimal>() > 0));

        var renovavel = elenco.FirstOrDefault(j => j!["podeRenovar"]!.GetValue<bool>());
        if (renovavel is not null)
        {
            var id = renovavel["id"]!.GetValue<int>();
            var depois = Ok(api.RenovarContrato(id, 2)).AsArray().First(j => j!["id"]!.GetValue<int>() == id)!;
            Assert.False(depois["podeRenovar"]!.GetValue<bool>());
        }

        var naoRenovavel = elenco.First(j => !j!["podeRenovar"]!.GetValue<bool>())!["id"]!.GetValue<int>();
        Assert.Contains("último ano", Falha(api.RenovarContrato(naoRenovavel, 2)), StringComparison.Ordinal);

        var dispensado = elenco[0]!["id"]!.GetValue<int>();
        var restante = Ok(api.Dispensar(dispensado)).AsArray();
        Assert.Equal(elenco.Count - 1, restante.Count);
        Assert.Contains("não é do seu elenco", Falha(api.Dispensar(dispensado)), StringComparison.Ordinal);
    }

    [Fact]
    public void Mercado_BuscarComprarEVender()
    {
        var api = ComCarreira();
        Assert.True(Ok(api.Estado())["janelaAberta"]!.GetValue<bool>());

        var mercado = Ok(api.Mercado("""{"posicao":"ATA","forcaMinima":60,"apenasLivres":false}"""));
        var jogadores = mercado["jogadores"]!.AsArray();
        Assert.NotEmpty(jogadores);
        Assert.All(jogadores, j => Assert.Equal("ATA", j!["posicao"]!.GetValue<string>()));

        var compravel = jogadores.First(j => j!["impedimento"] is null)!;
        var id = compravel["id"]!.GetValue<int>();
        var elenco = Ok(api.Comprar(id)).AsArray();
        Assert.Contains(elenco, j => j!["id"]!.GetValue<int>() == id);

        var oferta = Ok(api.OfertaPor(id));
        Assert.True(oferta["valor"]!.GetValue<decimal>() > 0);
        Assert.DoesNotContain(Ok(api.Vender(id)).AsArray(), j => j!["id"]!.GetValue<int>() == id);
        Assert.Contains("Posição", Falha(api.Mercado("""{"posicao":"XYZ","forcaMinima":0,"apenasLivres":false}""")), StringComparison.Ordinal);
    }

    [Fact]
    public void Save_DuranteJogoAoVivo_FalhaComMensagem()
    {
        var api = ComCarreira();
        Ok(api.IniciarAoVivo());

        Assert.Contains("ao vivo", Falha(api.ExportarSave()), StringComparison.Ordinal);
    }

    [Fact]
    public void Save_ArquivoInvalido_FalhaComMensagem()
    {
        Assert.Contains("save válido", Falha(new ApiJson().CarregarSave("{\"oi\": 1}")), StringComparison.Ordinal);
    }

    [Fact]
    public void AoVivo_SemRodadaIniciada_Falha()
    {
        var api = ComCarreira();

        Assert.Contains("Não há rodada ao vivo", Falha(api.AvancarAoVivo(1)), StringComparison.Ordinal);
        Assert.Contains("Não há rodada ao vivo", Falha(api.ConcluirAoVivo()), StringComparison.Ordinal);
    }

    /// <summary>Na rodada do playoff da Série B, um clube da Série A não joga: o ao vivo mostra só os outros jogos.</summary>
    [Fact]
    public void AoVivo_RodadaSemJogoDoMeuClube_MostraOsOutrosJogos()
    {
        var api = ComCarreira("bahia");
        while (Ok(api.Estado())["rodadaAtual"]!.GetValue<int>() < 38)
        {
            Ok(api.AvancarRodada());
        }

        var inicio = Ok(api.IniciarAoVivo());
        Assert.Null(inicio["minhaPartida"]);
        Assert.Equal("Série B", Assert.Single(inicio["placares"]!.AsArray())!["divisaoNome"]!.GetValue<string>());

        var fim = Ok(api.AvancarAoVivo(200));
        Assert.True(fim["rodadaEncerrada"]!.GetValue<bool>());
        var rodada = Ok(api.ConcluirAoVivo());
        Assert.Null(rodada["minhaPartida"]);
        Assert.Equal(39, rodada["rodada"]!.GetValue<int>());
    }

    /// <summary>O mesmo depois de carregar um save feito entre a ida e a volta do playoff.</summary>
    [Fact]
    public void AoVivo_DepoisDeCarregarNoMeioDoPlayoff_Funciona()
    {
        var api = ComCarreira("bahia");
        while (Ok(api.Estado())["rodadaAtual"]!.GetValue<int>() < 39)
        {
            Ok(api.AvancarRodada());
        }

        var outra = new ApiJson();
        Ok(outra.CarregarDefinicoes(ArquivosDaBase));
        Ok(outra.CarregarSave(Ok(api.ExportarSave())["conteudo"]!.GetValue<string>()));
        Ok(outra.Estado());
        Ok(outra.UltimaRodada());
        Ok(outra.Classificacao("serie-b"));
        Ok(outra.IniciarAoVivo());
        Ok(outra.Estado());
        Ok(outra.Tatica());
        Ok(outra.AoVivo());
        Ok(outra.Elenco());
        Ok(outra.AvancarAoVivo(1));
        Ok(outra.AvancarAoVivo(200));
        Assert.Equal(40, Ok(outra.ConcluirAoVivo())["rodada"]!.GetValue<int>());
        Assert.True(Ok(outra.Estado())["temporadaEncerrada"]!.GetValue<bool>());
    }

    [Fact]
    public void TemporadaInteira_EncerrarEComecarAProxima()
    {
        var api = ComCarreira("bahia");
        // 38 rodadas de pontos corridos + etapas da Copa + ida e volta do playoff de acesso da Série B.
        while (!Ok(api.Estado())["temporadaEncerrada"]!.GetValue<bool>())
        {
            Ok(api.AvancarRodada());
        }

        Assert.True(Ok(api.Estado())["temporadaEncerrada"]!.GetValue<bool>());
        Assert.Contains("acabou", Falha(api.AvancarRodada()), StringComparison.Ordinal);

        var tabela = Ok(api.Classificacao("serie-a"));
        Assert.All(tabela["linhas"]!.AsArray(), l => Assert.Equal(38, l!["jogos"]!.GetValue<int>()));
        Assert.Equal(10, tabela["artilharia"]!.AsArray().Count);

        var fim = Ok(api.EncerrarTemporada());
        Assert.Equal((2026, 2027), (fim["ano"]!.GetValue<int>(), fim["proximoAno"]!.GetValue<int>()));
        Assert.Equal(4, fim["divisoes"]![0]!["rebaixados"]!.AsArray().Count);
        Assert.Equal(4, fim["divisoes"]![1]!["promovidos"]!.AsArray().Count);

        var estado = Ok(api.Estado());
        Assert.Equal((2027, 0, false), (estado["ano"]!.GetValue<int>(), estado["rodadaAtual"]!.GetValue<int>(), estado["temporadaEncerrada"]!.GetValue<bool>()));
        Assert.Contains("ainda não terminou", Falha(api.EncerrarTemporada()), StringComparison.Ordinal);
    }

    [Fact]
    public void Copa_DepoisDaTerceiraRodada_PrimeiraFaseDisputadaENoChaveamento()
    {
        var api = ComCarreira();
        JsonNode rodada = null!;
        while (Ok(api.Estado())["rodadaAtual"]!.GetValue<int>() < 3)
        {
            rodada = Ok(api.AvancarRodada());
        }

        // Se o meu clube joga a 1ª fase, ela vira etapa própria (pode jogar ao vivo ou simular rápido).
        if (Ok(api.Estado())["copa"]!["emAndamento"]?.GetValue<bool>() == true)
        {
            rodada = Ok(api.AvancarRodada());
        }

        var copa = Ok(api.Copa());
        var primeira = copa["fases"]![0]!;
        Assert.Equal("PrimeiraFase", primeira["fase"]!.GetValue<string>());
        var confrontos = primeira["confrontos"]!.AsArray();
        Assert.Equal(32, confrontos.Count);
        Assert.All(confrontos, c => Assert.NotNull(c!["vencedorSigla"]));
        Assert.Equal(32, rodada["jogosDaCopa"]!.AsArray().Count);
        Assert.Equal(confrontos.Any(c => c!["meu"]!.GetValue<bool>()), rodada["minhaCopa"] is not null);
        Assert.Equal("SegundaFase", copa["fases"]![1]!["fase"]!.GetValue<string>());

        var situacao = Ok(api.Estado())["copa"]!["situacao"]!.GetValue<string>();
        Assert.Contains(situacao, new[] { "vivo", "eliminado" });
    }
}
