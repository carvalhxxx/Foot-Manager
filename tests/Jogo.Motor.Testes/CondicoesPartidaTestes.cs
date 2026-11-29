using Jogo.Dominio.Aleatoriedade;

namespace Jogo.Motor.Testes;

public sealed class CondicoesPartidaTestes
{
    [Fact]
    public void CondicoesPartida_Resumo_DescreveAltitudeClimaEGramado()
    {
        Assert.Null(CondicoesPartida.Padrao.Resumo());

        var laPaz = new CondicoesPartida(CampoNeutro: false, Clima.Chuva, EstadoGramado.Pesado, AltitudeMetros: 3640);
        var resumo = laPaz.Resumo();

        Assert.NotNull(resumo);
        Assert.Contains("3640 m", resumo, StringComparison.Ordinal);
        Assert.Contains("Chuva", resumo, StringComparison.Ordinal);
        Assert.Contains("Gramado pesado", resumo, StringComparison.Ordinal);
    }

    [Fact]
    public void Desgaste_EmAltitudeElevada_CansaMaisOVisitante()
    {
        var (mandante, visitante) = Apoio.DoisTimes();

        var normal = MotorDePartida.Iniciar(mandante, visitante, new GeradorAleatorio(10), CondicoesPartida.Padrao, mandanteAutomatico: false, visitanteAutomatico: false);
        var altitude = MotorDePartida.Iniciar(mandante, visitante, new GeradorAleatorio(10), new CondicoesPartida(AltitudeMetros: 3640), mandanteAutomatico: false, visitanteAutomatico: false);

        for (var i = 0; i < 45; i++)
        {
            MotorDePartida.AvancarMinuto(normal);
            MotorDePartida.AvancarMinuto(altitude);
        }

        var condicaoNormal = normal.Visitante.EmCampo.Average(j => j.Condicao);
        var condicaoAltitude = altitude.Visitante.EmCampo.Average(j => j.Condicao);

        Assert.True(condicaoAltitude < condicaoNormal, $"Esperado desgaste maior na altitude ({condicaoAltitude:F1} vs {condicaoNormal:F1}).");
    }
}
