using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Clubes;
using Jogo.Motor;
using Jogo.Simulacao.Geracao;

namespace Jogo.Simulacao.Temporadas;

/// <summary>
/// Gera de forma determinística o clima, o estado do gramado e a altitude de uma partida
/// a partir da região do mandante (UF ou clube sul-americano) e da seed (D-056).
/// </summary>
public static class ClimaEAltitude
{
    private static readonly HashSet<string> RegiaoQuente = new(StringComparer.OrdinalIgnoreCase)
    {
        "AC", "AL", "AM", "AP", "BA", "CE", "DF", "GO", "MA", "MT", "MS", "PA", "PB", "PE", "PI", "RN", "RO", "RR", "SE", "TO",
    };

    private static readonly HashSet<string> RegiaoSul = new(StringComparer.OrdinalIgnoreCase)
    {
        "PR", "RS", "SC",
    };

    public static int AltitudeDoClube(string clubeId) => clubeId switch
    {
        "ext-bolivar" or "ext-the-strongest" or "bolivar" or "the-strongest" => 3640,
        "ext-ldu" or "ext-del-valle" or "ldu" or "independiente-del-valle" => 2850,
        "ext-millonarios" or "ext-santa-fe" or "millonarios" or "santa-fe" => 2640,
        _ => 0,
    };

    public static CondicoesPartida ParaPartida(
        ulong seed,
        int ano,
        int rodada,
        string mandanteId,
        Clube? mandanteNacional = null,
        bool campoNeutro = false)
    {
        var altitude = campoNeutro ? 0 : AltitudeDoClube(mandanteId);
        var rng = new GeradorAleatorio(seed ^ GeradorDeMundo.HashEstavel($"clima/{ano}/{rodada}/{mandanteId}"));
        var sorteio = rng.Proximo(0, 100);

        Clima clima;
        if (mandanteNacional is not null && RegiaoQuente.Contains(mandanteNacional.Uf))
        {
            clima = sorteio < 35 ? Clima.Calor : sorteio < 50 ? Clima.Chuva : Clima.Ameno;
        }
        else if (mandanteNacional is not null && RegiaoSul.Contains(mandanteNacional.Uf))
        {
            clima = sorteio < 28 ? Clima.Chuva : sorteio < 38 ? Clima.Calor : Clima.Ameno;
        }
        else
        {
            clima = sorteio < 20 ? Clima.Chuva : sorteio < 40 ? Clima.Calor : Clima.Ameno;
        }

        var gramadoPesado = (clima == Clima.Chuva && rng.Proximo(0, 100) < 60)
            || (mandanteNacional is not null && mandanteNacional.Estadio.Capacidade < 12_000 && rng.Proximo(0, 100) < 15);

        return new CondicoesPartida(campoNeutro, clima, gramadoPesado ? EstadoGramado.Pesado : EstadoGramado.Bom, altitude);
    }
}
