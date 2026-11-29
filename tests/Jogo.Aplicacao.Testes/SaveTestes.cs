using Jogo.Dominio.Competicoes;
using System.Text.Json.Nodes;
using Jogo.Aplicacao.Saves;
using Jogo.Dominio;
using Jogo.Motor;
using Jogo.Simulacao;
using Jogo.Simulacao.Geracao;

namespace Jogo.Aplicacao.Testes;

public class SaveTestes
{
    private static Mundo NovoMundo() => GeradorDeMundo.Gerar(2027, 2027, CatalogoBase.Clubes);

    /// <summary>Mundo de teste com um estadual de 8 clubes da Série A (turno único, semifinal e final).</summary>
    private static Mundo MundoComEstadual()
    {
        var m = NovoMundo();
        var estadual = new Dominio.Competicoes.Estadual("teste", "XX", "Estadual de Teste",
            new Dominio.Competicoes.FaseDeLiga("Primeira fase", 1, [m.Divisoes[0].ClubeIds.Take(8).ToArray()]),
            new Dominio.Competicoes.FaseMataMata("Mata-mata", Dominio.Competicoes.ChaveamentoMataMata.Geral,
            [
                new("Semifinal", false, Dominio.Competicoes.DesempateMataMata.Penaltis),
                new("Final", true, Dominio.Competicoes.DesempateMataMata.Penaltis),
            ]),
            1);
        return new Mundo(m.TemporadaAtual, m.Divisoes, m.Clubes, m.AgentesLivres, [estadual]);
    }

    private static void JogarRodadas(Carreira carreira, int quantidade)
    {
        for (var i = 0; i < quantidade; i++)
        {
            if (carreira.Temporada.Encerrada)
            {
                carreira.EncerrarTemporada();
            }

            if (carreira.Demitido)
            {
                carreira.AceitarProposta(carreira.Propostas[0]);
            }

            carreira.AvancarRodada();
        }
    }

    /// <summary>
    /// A garantia principal: salvar no meio e continuar dá exatamente o mesmo jogo que jogar direto,
    /// inclusive atravessando o fim de temporada (acesso, evolução, aposentadoria, base).
    /// </summary>
    [Fact]
    public void SalvarNoMeioECarregar_ContinuaIgualAJogarDireto()
    {
        var direto = new Carreira(NovoMundo(), "cerrado", 77);
        var comSave = new Carreira(NovoMundo(), "cerrado", 77);
        comSave.DefinirTatica(comSave.Tatica with { Mentalidade = Mentalidade.Ofensiva });
        direto.DefinirTatica(direto.Tatica with { Mentalidade = Mentalidade.Ofensiva });

        JogarRodadas(direto, 45);

        JogarRodadas(comSave, 12);
        var retomada = ConversorSave.Carregar(ConversorSave.Salvar(comSave));
        JogarRodadas(retomada, 20);
        retomada = ConversorSave.Carregar(ConversorSave.Salvar(retomada));
        JogarRodadas(retomada, 13);

        Assert.Equal(2028, retomada.Mundo.TemporadaAtual);
        Assert.Equal(direto.Temporada.Tabela("serie-a"), retomada.Temporada.Tabela("serie-a"));
        Assert.Equal(ConversorSave.Salvar(direto), ConversorSave.Salvar(retomada));
    }

    /// <summary>A mesma garantia com estaduais: salvando no meio da fase de liga e no meio do mata-mata.</summary>
    [Fact]
    public void SalvarNoMeioDoEstadual_ContinuaIgualAJogarDireto()
    {
        var clube = MundoComEstadual().Estaduais[0].ClubeIds[0];
        var direto = new Carreira(MundoComEstadual(), clube, 31);
        var comSave = new Carreira(MundoComEstadual(), clube, 31);

        JogarRodadas(direto, 14);

        JogarRodadas(comSave, 3);
        var retomada = ConversorSave.Carregar(ConversorSave.Salvar(comSave));
        Assert.Equal(3, retomada.UltimaRodada?.DataEstadual);
        JogarRodadas(retomada, 6);
        retomada = ConversorSave.Carregar(ConversorSave.Salvar(retomada));
        JogarRodadas(retomada, 5);

        Assert.Equal(direto.Temporada.Estadual("teste").Campeao, retomada.Temporada.Estadual("teste").Campeao);
        Assert.Equal(ConversorSave.Salvar(direto), ConversorSave.Salvar(retomada));
    }

    /// <summary>
    /// Com copa paralela e grupo do rebaixamento (formato do Carioca): salvando quando as três trilhas correm juntas.
    /// </summary>
    [Fact]
    public void SalvarComCopaEGrupoDoRebaixamento_ContinuaIgualAJogarDireto()
    {
        static Mundo ComCarioca()
        {
            var m = NovoMundo();
            var ids = m.Divisoes[0].ClubeIds.Take(12).ToArray();
            static EtapaMataMata Etapa(string nome, bool idaEVolta, bool sorteio = false) => new(nome, idaEVolta, DesempateMataMata.Penaltis, sorteio);
            var estadual = new Dominio.Competicoes.Estadual("teste", "XX", "Estadual de Teste",
                new FaseDeLiga("Taça", 1, [ids[..6], ids[6..]], ModoDeLiga.Cruzado),
                new FaseMataMata("Mata-mata", ChaveamentoMataMata.DentroDoGrupo,
                    [Etapa("Quartas", false), Etapa("Semifinal", true, sorteio: true), Etapa("Final", false)]),
                1,
                new CopaParalela("Taça Rio", 1, [Etapa("Semifinal", true, sorteio: true), Etapa("Final", false)]),
                new GrupoDeRebaixamento("Grupo X", 2, 2, 1, 1));
            return new Mundo(m.TemporadaAtual, m.Divisoes, m.Clubes, m.AgentesLivres, [estadual]);
        }

        var clube = ComCarioca().Estaduais[0].ClubeIds[0];
        var direto = new Carreira(ComCarioca(), clube, 9);
        var comSave = new Carreira(ComCarioca(), clube, 9);

        JogarRodadas(direto, 14);

        JogarRodadas(comSave, 8);
        var retomada = ConversorSave.Carregar(ConversorSave.Salvar(comSave));
        JogarRodadas(retomada, 2);
        retomada = ConversorSave.Carregar(ConversorSave.Salvar(retomada));
        JogarRodadas(retomada, 4);

        var estadual = retomada.Temporada.Estadual("teste");
        Assert.True(estadual.Encerrado);
        Assert.NotNull(estadual.CampeaoDaCopa);
        Assert.Single(estadual.Rebaixados);
        Assert.Equal(ConversorSave.Salvar(direto), ConversorSave.Salvar(retomada));
    }

    /// <summary>A mesma garantia com o playoff de acesso: salvando entre a ida e a volta e atravessando a virada.</summary>
    [Fact]
    public void SalvarNoMeioDoPlayoff_ContinuaIgualAJogarDireto()
    {
        static Mundo ComPlayoff()
        {
            var mundo = NovoMundo();
            mundo.ReorganizarDivisoes(mundo.Divisoes.Select(d => d.Nivel == 1
                ? d
                : new Dominio.Competicoes.Divisao(d.Id, d.Nome, d.Nivel, d.ClubeIds, d.VagasAcesso, d.VagasRebaixamento, vagasDiretas: 2)));
            return mundo;
        }

        var direto = new Carreira(ComPlayoff(), "serra-gaucha", 11);
        var comSave = new Carreira(ComPlayoff(), "serra-gaucha", 11);

        while (comSave.Temporada.RodadaAtual < 39)
        {
            comSave.AvancarRodada();
        }

        var retomada = ConversorSave.Carregar(ConversorSave.Salvar(comSave));
        Assert.Equal(comSave.Temporada.Playoff("serie-b"), retomada.Temporada.Playoff("serie-b"));
        while (!retomada.Temporada.Encerrada)
        {
            retomada.AvancarRodada();
        }
        retomada.EncerrarTemporada();
        JogarRodadas(retomada, 2);

        while (!direto.Temporada.Encerrada)
        {
            direto.AvancarRodada();
        }
        direto.EncerrarTemporada();
        JogarRodadas(direto, 2);

        Assert.Equal(2028, retomada.Mundo.TemporadaAtual);
        Assert.Equal(2, retomada.Mundo.Divisoes[1].VagasDiretas);
        Assert.Equal(ConversorSave.Salvar(direto), ConversorSave.Salvar(retomada));
    }

    [Fact]
    public void SalvarCarregarSalvar_TextoIdentico()
    {
        var carreira = new Carreira(NovoMundo(), "pampa", 3);
        JogarRodadas(carreira, 5);

        var primeiro = ConversorSave.Salvar(carreira);
        var segundo = ConversorSave.Salvar(ConversorSave.Carregar(primeiro));

        Assert.Equal(primeiro, segundo);
    }

    [Fact]
    public void Carregar_RestauraEstadoDeCarreiraDosJogadores()
    {
        var carreira = new Carreira(NovoMundo(), "pampa", 3);
        while (carreira.Temporada.RodadaAtual < 8)
        {
            if (carreira.Demitido)
            {
                carreira.AceitarProposta(carreira.Propostas[0]);
            }

            carreira.AvancarRodada();
        }
        var antes = carreira.Mundo.Clubes.SelectMany(c => c.Elenco)
            .Select(j => (j.Id, j.Condicao, j.Moral, j.RodadasLesionado, j.RodadasSuspenso, j.AmarelosAcumulados, j.SequenciaComoTitular, j.Atributos))
            .ToArray();

        var carregada = ConversorSave.Carregar(ConversorSave.Salvar(carreira));

        Assert.Equal(antes, carregada.Mundo.Clubes.SelectMany(c => c.Elenco)
            .Select(j => (j.Id, j.Condicao, j.Moral, j.RodadasLesionado, j.RodadasSuspenso, j.AmarelosAcumulados, j.SequenciaComoTitular, j.Atributos)));
        Assert.Equal(8, carregada.Temporada.RodadaAtual);
        Assert.Equal(carreira.Temporada.Artilharia("serie-a"), carregada.Temporada.Artilharia("serie-a"));
        Assert.Equal(carreira.Tatica.Titulares, carregada.Tatica.Titulares);
    }

    [Fact]
    public void Carregar_ReconstroiAUltimaRodadaComOsLancesDoMeuJogo()
    {
        var carreira = new Carreira(NovoMundo(), "pampa", 3);
        JogarRodadas(carreira, 3);
        var meuJogoAntes = carreira.UltimaRodada!.JogosPorDivisao["serie-a"].Single(j => j.Resultado.MandanteId == "pampa" || j.Resultado.VisitanteId == "pampa");

        var carregada = ConversorSave.Carregar(ConversorSave.Salvar(carreira));

        var meuJogo = carregada.UltimaRodada!.JogosPorDivisao["serie-a"].Single(j => j.Resultado.MandanteId == "pampa" || j.Resultado.VisitanteId == "pampa");
        Assert.Equal(3, carregada.UltimaRodada.Rodada);
        Assert.Equal(meuJogoAntes.Resultado.Eventos, meuJogo.Resultado.Eventos);
        Assert.Equal(meuJogoAntes.Resultado.PosseMandante, meuJogo.Resultado.PosseMandante);
    }

    [Fact]
    public void Carregar_MantemMarcacaoConcentracaoCapitaoECobrador()
    {
        var carreira = new Carreira(NovoMundo(), "cerrado", 5);
        var t = carreira.Tatica;
        carreira.DefinirTatica(t with { Marcacao = Marcacao.Leve, Concentracao = Concentracao.Meio, CapitaoId = t.Titulares[2], CobradorId = t.Titulares[8] });

        var carregada = ConversorSave.Carregar(ConversorSave.Salvar(carreira));

        Assert.Equal(carreira.Tatica.Marcacao, carregada.Tatica.Marcacao);
        Assert.Equal(carreira.Tatica.Concentracao, carregada.Tatica.Concentracao);
        Assert.Equal((t.Titulares[2], t.Titulares[8]), (carregada.Tatica.CapitaoId!.Value, carregada.Tatica.CobradorId!.Value));
    }

    [Fact]
    public void Carregar_MantemAgentesLivres()
    {
        var carreira = new Carreira(NovoMundo(), "cerrado", 5);
        var dispensado = carreira.Clube.Elenco[0];
        carreira.Dispensar(dispensado.Id);

        var carregada = ConversorSave.Carregar(ConversorSave.Salvar(carreira));

        Assert.Equal(carreira.Mundo.AgentesLivres.Select(j => j.Id), carregada.Mundo.AgentesLivres.Select(j => j.Id));
        var livre = carregada.Mundo.AgentesLivres.Single(j => j.Id == dispensado.Id);
        Assert.Equal((dispensado.Id, dispensado.Nome, dispensado.ForcaGeral), (livre.Id, livre.Nome, livre.ForcaGeral));
        Assert.Null(livre.Contrato);
    }

    [Fact]
    public void Save_FicaPequeno()
    {
        var carreira = new Carreira(NovoMundo(), "pampa", 3);
        JogarRodadas(carreira, 38);

        var tamanho = ConversorSave.Salvar(carreira).Length;

        Assert.True(tamanho < 900_000, $"save com {tamanho / 1024} KB");
    }

    [Fact]
    public void Salvar_NoMeioDoJogoAoVivo_Lanca()
    {
        var carreira = new Carreira(NovoMundo(), "pampa", 3);
        carreira.IniciarRodadaAoVivo();

        Assert.Throws<InvalidOperationException>(() => ConversorSave.Salvar(carreira));
    }

    [Theory]
    [InlineData("isto não é json")]
    [InlineData("{}")]
    [InlineData("{\"versaoFormato\": 1}")]
    public void Carregar_ArquivoInvalido_MensagemClara(string conteudo)
    {
        var erro = Assert.Throws<SaveInvalidoException>(() => ConversorSave.Carregar(conteudo));

        Assert.Contains("save válido", erro.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Carregar_SaveDaEscalaAntiga_ConverteSalariosECaixa()
    {
        // Arrange: save da versão 2, com o elenco do Pampa ganhando o salário antigo de força 72.
        var no = JsonNode.Parse(ConversorSave.Salvar(new Carreira(NovoMundo(), "pampa", 3)))!;
        no["versaoFormato"] = 2;
        var pampa = no["clubes"]!.AsArray().First(c => c!["id"]!.GetValue<string>() == "pampa")!;
        foreach (var j in pampa["elenco"]!.AsArray())
        {
            j!["salario"] = GeradorDeJogadores.SalarioAntigo(72);
        }

        pampa["caixa"] = 1_000_000m;
        pampa["precoIngresso"] = 30m;

        // Act
        var carreira = ConversorSave.Carregar(no.ToJsonString());

        // Assert
        var clube = carreira.Mundo.Clube("pampa");
        Assert.All(clube.Elenco, j => Assert.Equal(GeradorDeJogadores.Salario(72), j.Contrato!.SalarioMensal));
        Assert.Equal(Math.Round(1_000_000m * GeradorDeJogadores.Salario(72) / GeradorDeJogadores.SalarioAntigo(72)), clube.Caixa);
        Assert.True(clube.PrecoIngresso > 30m);
        Assert.Contains("\"versaoFormato\":3", ConversorSave.Salvar(carreira), StringComparison.Ordinal);
    }

    [Fact]
    public void Carregar_VersaoMaisNova_PedeParaAtualizar()
    {
        var no = JsonNode.Parse(ConversorSave.Salvar(new Carreira(NovoMundo(), "pampa", 3)))!;
        no["versaoFormato"] = 99;

        var erro = Assert.Throws<SaveInvalidoException>(() => ConversorSave.Carregar(no.ToJsonString()));

        Assert.Contains("versão mais nova", erro.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Carregar_JogoQueNaoBateComOCalendario_Corrompido()
    {
        var carreira = new Carreira(NovoMundo(), "pampa", 3);
        JogarRodadas(carreira, 2);
        var no = JsonNode.Parse(ConversorSave.Salvar(carreira))!;
        no["temporada"]!["jogos"]![0]!["m"] = "jalapao";

        var erro = Assert.Throws<SaveInvalidoException>(() => ConversorSave.Carregar(no.ToJsonString()));

        Assert.Contains("corrompido", erro.Message, StringComparison.Ordinal);
    }
}
