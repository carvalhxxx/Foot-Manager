using Jogo.Dominio;
using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Clubes;
using Jogo.Dominio.Jogadores;
using Jogo.Motor;
using Jogo.Simulacao.Copas;
using Jogo.Simulacao.Geracao;
using Jogo.Simulacao.Ia;

namespace Jogo.Simulacao.Competicoes;

public sealed record ConvocadoSelecao(
    string Nome,
    Posicao Posicao,
    string ClubeNome,
    int Forca);

public sealed record JogoSelecao(
    string Fase,
    string AdversarioNome,
    string AdversarioSigla,
    int GolsBrasil,
    int GolsAdversario,
    int? PenaltisBrasil,
    int? PenaltisAdversario,
    bool BrasilVenceu);

public sealed record ResultadoTorneioSelecao(
    string NomeTorneio,
    int Ano,
    IReadOnlyList<ConvocadoSelecao> Convocados,
    IReadOnlyList<JogoSelecao> Jogos,
    bool Campeao,
    string ResumoFinal);

/// <summary>
/// Convocação e disputa de torneios internacionais pela Seleção Brasileira (Copa do Mundo em anos pares,
/// Copa América em anos ímpares). Puro e determinístico.
/// </summary>
public static class SelecaoBrasileira
{
    private static readonly CatalogoContinental.ClubeEstrangeiro[] RivaisCopaAmerica =
    [
        new("sel-uruguai", "Uruguai", "URU", "URU", 89, 77, "#5CBFEB", "#FFFFFF"),
        new("sel-colombia", "Colômbia", "COL", "COL", 87, 76, "#FCD116", "#003893"),
        new("sel-equador", "Equador", "EQU", "EQU", 83, 74, "#FFD100", "#0033A0"),
        new("sel-argentina", "Argentina", "ARG", "ARG", 95, 80, "#75AADB", "#FFFFFF"),
        new("sel-chile", "Chile", "CHI", "CHI", 81, 72, "#D52B1E", "#FFFFFF"),
        new("sel-paraguai", "Paraguai", "PAR", "PAR", 80, 72, "#D52B1E", "#0038A8"),
    ];

    private static readonly CatalogoContinental.ClubeEstrangeiro[] RivaisCopaMundo =
    [
        new("sel-franca", "França", "FRA", "FRA", 95, 81, "#002395", "#FFFFFF"),
        new("sel-espanha", "Espanha", "ESP", "ESP", 94, 81, "#AA151B", "#F1BF00"),
        new("sel-argentina", "Argentina", "ARG", "ARG", 95, 80, "#75AADB", "#FFFFFF"),
        new("sel-inglaterra", "Inglaterra", "ING", "ING", 93, 80, "#FFFFFF", "#CF081F"),
        new("sel-alemanha", "Alemanha", "ALE", "ALE", 92, 79, "#FFFFFF", "#111111"),
        new("sel-portugal", "Portugal", "POR", "POR", 92, 79, "#FF0000", "#006600"),
        new("sel-holanda", "Holanda", "HOL", "HOL", 90, 78, "#FF6600", "#FFFFFF"),
        new("sel-uruguai", "Uruguai", "URU", "URU", 89, 77, "#5CBFEB", "#FFFFFF"),
    ];

    public static string NomeTorneioDoAno(int ano) =>
        ano % 2 == 0 ? $"Copa do Mundo {ano}" : $"Copa América {ano}";

    public static ResultadoTorneioSelecao DisputarTorneio(Mundo mundo, int ano, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(mundo);

        var ehCopaMundo = ano % 2 == 0;
        var nomeTorneio = NomeTorneioDoAno(ano);
        var (brasil, convocados) = MontarSelecao(mundo);
        var escalacaoBrasil = Escalador.Escalar(brasil);

        var pool = (ehCopaMundo ? RivaisCopaMundo : RivaisCopaAmerica).ToList();
        var rng = new GeradorAleatorio(seed ^ GeradorDeMundo.HashEstavel($"selecao/{ano}"));
        // Embaralha rivais determinísticamente para Quartas, Semifinal e Final
        for (var i = pool.Count - 1; i > 0; i--)
        {
            var j = rng.Proximo(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        string[] fases = ["Quartas de Final", "Semifinal", "Final"];
        var jogos = new List<JogoSelecao>();
        var campeao = false;
        var resumoFinal = "";

        for (var f = 0; f < fases.Length; f++)
        {
            var rivalMeta = pool[f];
            var rivalClube = CatalogoContinental.CriarClubeTemporario(rivalMeta, ano, seed ^ (ulong)(f + 77));
            var escalacaoRival = Escalador.Escalar(rivalClube);

            var rngJogo = new GeradorAleatorio(seed ^ GeradorDeMundo.HashEstavel($"selecao-jogo/{ano}/{f}/{rivalMeta.Id}"));
            var resultado = MotorDePartida.SimularRapido(
                escalacaoBrasil,
                escalacaoRival,
                rngJogo,
                new CondicoesPartida(CampoNeutro: true));

            var gb = resultado.GolsMandante;
            var gr = resultado.GolsVisitante;
            int? pb = null;
            int? pr = null;
            bool venceu;
            if (gb != gr)
            {
                venceu = gb > gr;
            }
            else
            {
                var pen = Penaltis.Disputar(
                    escalacaoBrasil.Titulares, escalacaoBrasil.CobradorId,
                    escalacaoRival.Titulares, escalacaoRival.CobradorId,
                    new GeradorAleatorio(seed ^ GeradorDeMundo.HashEstavel($"selecao-pen/{ano}/{f}")));
                pb = pen.Mandante;
                pr = pen.Visitante;
                venceu = pb > pr;
            }

            jogos.Add(new JogoSelecao(fases[f], rivalMeta.Nome, rivalMeta.Sigla, gb, gr, pb, pr, venceu));

            if (!venceu)
            {
                resumoFinal = $"Brasil eliminado na {fases[f]} por {rivalMeta.Nome}.";
                break;
            }

            if (f == fases.Length - 1)
            {
                campeao = true;
                resumoFinal = $"Brasil CAMPEÃO da {nomeTorneio} vencendo {rivalMeta.Nome} na final!";
            }
        }

        return new ResultadoTorneioSelecao(nomeTorneio, ano, convocados, jogos, campeao, resumoFinal);
    }

    private static (Clube Brasil, IReadOnlyList<ConvocadoSelecao> Convocados) MontarSelecao(Mundo mundo)
    {
        var candidatos = mundo.Clubes
            .Where(c => !c.Id.StartsWith("ext-", StringComparison.Ordinal))
            .SelectMany(c => c.Elenco.Select(j => (Clube: c, Jogador: j, Forca: j.ForcaNaPosicao(j.PosicaoPrincipal))))
            .ToList();

        var escolhidos = new List<(Clube Clube, Jogador Jogador, int Forca)>();
        void Pegar(Setor setor, int qtd)
        {
            escolhidos.AddRange(
                candidatos
                    .Where(x => x.Jogador.PosicaoPrincipal.Setor() == setor)
                    .OrderByDescending(x => x.Forca)
                    .ThenBy(x => x.Jogador.Idade)
                    .ThenBy(x => x.Jogador.Id)
                    .Take(qtd));
        }

        Pegar(Setor.Gol, 2);
        Pegar(Setor.Defesa, 6);
        Pegar(Setor.Meio, 6);
        Pegar(Setor.Ataque, 4);

        var brasil = new Clube(
            "sel-brasil",
            "Brasil",
            "BRA",
            "Rio de Janeiro",
            "RJ",
            new Cores("#009739", "#FEDD00"),
            new Estadio("Maracanã", 78838),
            100,
            96,
            0m);

        foreach (var item in escolhidos)
        {
            brasil.AdicionarAoElenco(item.Jogador);
        }

        var resumoConvocados = escolhidos
            .Select(x => new ConvocadoSelecao(x.Jogador.Nome, x.Jogador.PosicaoPrincipal, x.Clube.Nome, x.Forca))
            .ToList();

        return (brasil, resumoConvocados);
    }
}
