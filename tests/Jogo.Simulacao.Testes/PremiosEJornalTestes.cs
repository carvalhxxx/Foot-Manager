using Jogo.Simulacao.Geracao;
using Jogo.Simulacao.Temporadas;

namespace Jogo.Simulacao.Testes;

public sealed class PremiosEJornalTestes
{
    [Fact]
    public void PremiosDaTemporada_NoFimDaTemporada_CalculaOsQuatroPremios()
    {
        var mundo = GeradorDeMundo.Gerar(seed: 42, temporada: 2026, CatalogoBase.Clubes);
        var carreira = new Carreira(mundo, mundo.Divisoes[0].ClubeIds[0], seed: 42);
        while (!carreira.Temporada.Encerrada)
        {
            if (carreira.Demitido)
            {
                carreira.AceitarProposta(carreira.Propostas[0]);
            }

            carreira.AvancarRodada();
        }

        var premios = PremiosDaTemporada.Calcular(carreira.Temporada, mundo, mundo.Divisoes[0].Id);

        Assert.Equal(mundo.Divisoes[0].Nome, premios.DivisaoNome);
        Assert.NotNull(premios.Craque);
        Assert.NotNull(premios.Artilheiro);
        Assert.NotNull(premios.MelhorGoleiro);
        Assert.NotNull(premios.Revelacao);
    }

    [Fact]
    public void JornalDaRodada_AposRodadaCinco_GeraManchetesDeterministicas()
    {
        var mundo = GeradorDeMundo.Gerar(seed: 7, temporada: 2026, CatalogoBase.Clubes);
        var carreira = new Carreira(mundo, mundo.Divisoes[0].ClubeIds[0], seed: 7);
        for (var i = 0; i < 6; i++)
        {
            carreira.AvancarRodada();
        }

        var noticias1 = JornalDaRodada.Gerar(
            carreira.Temporada,
            mundo,
            carreira.UltimasTransferencias,
            mundo.Divisoes[0].Id);
        var noticias2 = JornalDaRodada.Gerar(
            carreira.Temporada,
            mundo,
            carreira.UltimasTransferencias,
            mundo.Divisoes[0].Id);

        Assert.NotEmpty(noticias1);
        Assert.Equal(noticias1, noticias2);
    }
}
