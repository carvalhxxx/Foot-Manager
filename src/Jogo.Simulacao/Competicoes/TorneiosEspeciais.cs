using Jogo.Dominio;
using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Clubes;
using Jogo.Dominio.Jogadores;
using Jogo.Motor;
using Jogo.Simulacao.Copas;
using Jogo.Simulacao.Geracao;
using Jogo.Simulacao.Ia;

namespace Jogo.Simulacao.Competicoes;

public sealed record TorneioEspecialPendente(
    string Tipo,
    string Nome,
    string AdversarioId,
    string AdversarioNome,
    string AdversarioSigla,
    decimal PremioCampeao);

public sealed record ResultadoTorneioEspecial(
    string Tipo,
    string Nome,
    string MeuNome,
    string AdversarioNome,
    int GolsMeu,
    int GolsAdversario,
    int? PenaltisMeu,
    int? PenaltisAdversario,
    bool Venci,
    decimal PremioRecebido);

/// <summary>
/// Torneios de campeões (D-060): Supercopa Rei (Brasileirão × Copa do Brasil),
/// Recopa Sul-Americana (Libertadores × Sul-Americana) e Mundial de Clubes (Libertadores × Europa).
/// </summary>
public static class TorneiosEspeciais
{
    public const decimal PremioSupercopa = 10_000_000m;
    public const decimal PremioRecopa = 12_000_000m;
    public const decimal PremioMundial = 30_000_000m;

    public static IReadOnlyList<CatalogoContinental.ClubeEstrangeiro> GigantesEuropeus { get; } =
    [
        new("eur-real-madrid", "Real Madrid", "RMA", "ESP", 96, 82, "#FFFFFF", "#F5C400"),
        new("eur-man-city", "Manchester City", "MCI", "ING", 94, 81, "#6CABDD", "#FFFFFF"),
        new("eur-bayern", "Bayern de Munique", "BAY", "ALE", 94, 81, "#DC052D", "#FFFFFF"),
        new("eur-psg", "Paris Saint-Germain", "PSG", "FRA", 93, 81, "#004170", "#DA291C"),
        new("eur-liverpool", "Liverpool", "LIV", "ING", 93, 80, "#C8102E", "#FFFFFF"),
        new("eur-inter", "Inter de Milão", "INT", "ITA", 91, 79, "#0068A8", "#111111"),
    ];

    public static CatalogoContinental.ClubeEstrangeiro SortearEuropeu(int ano, ulong seed)
    {
        var rng = new GeradorAleatorio(seed ^ GeradorDeMundo.HashEstavel($"mundial-eur/{ano}"));
        return GigantesEuropeus[rng.Proximo(0, GigantesEuropeus.Count)];
    }

    public static ResultadoTorneioEspecial Jogar(
        TorneioEspecialPendente torneio,
        Clube meuClube,
        TimeEscalado minhaEscalacao,
        Mundo mundo,
        int ano,
        ulong seed)
    {
        ArgumentNullException.ThrowIfNull(torneio);
        ArgumentNullException.ThrowIfNull(meuClube);
        ArgumentNullException.ThrowIfNull(minhaEscalacao);
        ArgumentNullException.ThrowIfNull(mundo);

        Clube adversario;
        var europeu = GigantesEuropeus.FirstOrDefault(e => e.Id == torneio.AdversarioId);
        if (europeu is not null)
        {
            adversario = CatalogoContinental.CriarClubeTemporario(europeu, ano, seed);
        }
        else if (CatalogoContinental.Buscar(torneio.AdversarioId) is { } ext)
        {
            adversario = CatalogoContinental.CriarClubeTemporario(ext, ano, seed);
        }
        else
        {
            adversario = mundo.Clube(torneio.AdversarioId);
        }

        var escalacaoAdv = Escalador.Escalar(adversario);
        var rng = new GeradorAleatorio(seed ^ GeradorDeMundo.HashEstavel($"especial/{ano}/{torneio.Tipo}/{meuClube.Id}"));
        var resultado = MotorDePartida.SimularRapido(minhaEscalacao, escalacaoAdv, rng, new CondicoesPartida(CampoNeutro: true));

        var gm = resultado.GolsMandante;
        var gv = resultado.GolsVisitante;
        int? pm = null;
        int? pv = null;
        bool venci;
        if (gm != gv)
        {
            venci = gm > gv;
        }
        else
        {
            var pen = Penaltis.Disputar(
                minhaEscalacao.Titulares, minhaEscalacao.CobradorId,
                escalacaoAdv.Titulares, escalacaoAdv.CobradorId,
                new GeradorAleatorio(seed ^ GeradorDeMundo.HashEstavel($"especial-pen/{ano}/{torneio.Tipo}")));
            pm = pen.Mandante;
            pv = pen.Visitante;
            venci = pm > pv;
        }

        var premio = venci ? torneio.PremioCampeao : Math.Round(torneio.PremioCampeao * 0.35m);
        meuClube.Lancar(CategoriaFinanceira.Premiacao, premio);

        return new ResultadoTorneioEspecial(
            torneio.Tipo, torneio.Nome, meuClube.Nome, adversario.Nome,
            gm, gv, pm, pv, venci, premio);
    }
}
