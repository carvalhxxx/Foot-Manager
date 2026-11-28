using Jogo.Dominio;
using Jogo.Dominio.Competicoes;
using Jogo.Simulacao.Geracao;
using Jogo.Simulacao.Temporadas;

namespace Jogo.Simulacao.Testes.Estaduais;

public class TemporadaComEstadualTestes
{
    /// <summary>Mundo de teste com um estadual de 8 clubes da Série A: turno único e semifinal + final.</summary>
    public static Mundo MundoComEstadual()
    {
        var m = GeradorDeMundo.Gerar(2027, 2027, CatalogoBase.Clubes);
        var clubes = m.Divisoes[0].ClubeIds.Take(8).ToArray();
        var estadual = new Estadual("teste", "XX", "Estadual de Teste",
            new FaseDeLiga("Primeira fase", 1, [clubes]),
            new FaseMataMata("Mata-mata", ChaveamentoMataMata.Geral,
                [new("Semifinal", false, DesempateMataMata.Penaltis), new("Final", true, DesempateMataMata.Penaltis)]),
            1);
        return new Mundo(m.TemporadaAtual, m.Divisoes, m.Clubes, m.AgentesLivres, [estadual]);
    }

    [Fact]
    public void Temporada_EstadualVemAntesDaPrimeiraRodada()
    {
        var temporada = new Temporada(MundoComEstadual(), 5);

        Assert.Equal(7 + 1 + 2, temporada.DatasEstaduais);
        var primeira = temporada.JogarRodada();

        Assert.Equal(1, primeira.DataEstadual);
        Assert.Equal(0, temporada.RodadaAtual);
        Assert.Equal(4, primeira.JogosEstaduais.Count);
        Assert.Empty(primeira.JogosPorDivisao);
    }

    [Fact]
    public void Temporada_JogadaInteira_TemCampeaoEstadualEBrasileiraoCompleto()
    {
        var temporada = new Temporada(MundoComEstadual(), 5);

        temporada.JogarAteOFim();

        var estadual = temporada.Estadual("teste");
        Assert.True(estadual.Encerrado);
        Assert.NotNull(estadual.Campeao);
        Assert.Equal(temporada.TotalRodadas, temporada.RodadaAtual);
        Assert.Equal(380, temporada.Competicao("serie-a").Disputados.Count);
    }

    [Fact]
    public void Temporada_DataEstadual_NaoCobraSalarioNemTv()
    {
        var mundo = MundoComEstadual();
        var temporada = new Temporada(mundo, 5);
        var foraDoEstadual = mundo.Clube(mundo.Divisoes[0].ClubeIds[^1]);
        var caixa = foraDoEstadual.Caixa;

        temporada.JogarRodada();

        Assert.Equal(caixa, foraDoEstadual.Caixa);
    }

    [Fact]
    public void Temporada_MesmaSeed_MesmoCampeaoEstadual()
    {
        static string? Campeao()
        {
            var t = new Temporada(MundoComEstadual(), 9);
            while (t.EmEstaduais)
            {
                t.JogarRodada();
            }

            return t.Estadual("teste").Campeao;
        }

        Assert.Equal(Campeao(), Campeao());
    }

    [Fact]
    public void Carreira_ClubeDoEstadual_JogaAsDatasEDepoisOBrasileirao()
    {
        var mundo = MundoComEstadual();
        var clubeId = mundo.Estaduais[0].ClubeIds[0];
        var carreira = new Carreira(mundo, clubeId, 3);

        var relatorio = carreira.AvancarRodada();

        Assert.Contains(relatorio.JogosEstaduais, j => j.Jogo.MandanteId == clubeId || j.Jogo.VisitanteId == clubeId);
        while (carreira.Temporada.EmEstaduais)
        {
            carreira.AvancarRodada();
        }

        Assert.Equal(1, carreira.AvancarRodada().Rodada);
    }
}
