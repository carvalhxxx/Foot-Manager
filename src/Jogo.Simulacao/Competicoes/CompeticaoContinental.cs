using Jogo.Dominio;
using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Clubes;
using Jogo.Dominio.Jogadores;
using Jogo.Motor;
using Jogo.Simulacao.Copas;
using Jogo.Simulacao.Geracao;

namespace Jogo.Simulacao.Competicoes;

public enum TipoContinental
{
    Libertadores,
    SulAmericana,
}

public enum FaseContinental
{
    Oitavas,
    Quartas,
    Semifinal,
    Final,
}

/// <summary>Um jogo de competição continental (Libertadores ou Sul-Americana).</summary>
public sealed record JogoContinental(
    FaseContinental Fase, int Confronto, int Perna, int Rodada,
    string MandanteId, string VisitanteId,
    int GolsMandante, int GolsVisitante,
    int? PenaltisMandante = null, int? PenaltisVisitante = null);

/// <summary>Confronto de mata-mata continental: A manda a ida (ou jogo único em campo neutro na final).</summary>
public sealed class ConfrontoContinental
{
    internal ConfrontoContinental(FaseContinental fase, int indice, string clubeA, string clubeB)
    {
        Fase = fase;
        Indice = indice;
        ClubeA = clubeA;
        ClubeB = clubeB;
    }

    public FaseContinental Fase { get; }
    public int Indice { get; }
    public string ClubeA { get; }
    public string ClubeB { get; }
    public JogoContinental? Ida { get; internal set; }
    public JogoContinental? Volta { get; internal set; }

    public bool JogoUnico => Fase == FaseContinental.Final;

    public (int A, int B) Agregado =>
        ((Ida?.GolsMandante ?? 0) + (Volta?.GolsVisitante ?? 0), (Ida?.GolsVisitante ?? 0) + (Volta?.GolsMandante ?? 0));

    public string? Vencedor
    {
        get
        {
            var decisivo = JogoUnico ? Ida : Volta;
            if (decisivo is null)
            {
                return null;
            }

            var (a, b) = Agregado;
            if (a != b)
            {
                return a > b ? ClubeA : ClubeB;
            }

            var mandanteVenceu = (decisivo.PenaltisMandante ?? 0) > (decisivo.PenaltisVisitante ?? 0);
            return mandanteVenceu ? decisivo.MandanteId : decisivo.VisitanteId;
        }
    }
}

/// <summary>
/// Clubes sul-americanos convidados para completar as chaves de 16 da Libertadores e da Sul-Americana.
/// Gerados deterministicamente pela seed (não poluem dados/definicoes nem o save).
/// </summary>
public static class CatalogoContinental
{
    public sealed record ClubeEstrangeiro(string Id, string Nome, string Sigla, string Pais, int Reputacao, int ForcaMedia);

    public static IReadOnlyList<ClubeEstrangeiro> Todos { get; } =
    [
        // 9 primeiros completam a Libertadores (junto com ~7 brasileiros = 16)
        new("ext-river", "River Plate", "RIV", "ARG", 84, 75),
        new("ext-boca", "Boca Juniors", "BOC", "ARG", 83, 74),
        new("ext-racing", "Racing", "RAC", "ARG", 78, 72),
        new("ext-penarol", "Peñarol", "PEN", "URU", 78, 71),
        new("ext-nacional-uru", "Nacional", "NAC", "URU", 77, 71),
        new("ext-ldu", "LDU Quito", "LDU", "EQU", 76, 70),
        new("ext-idv", "Independiente del Valle", "IDV", "EQU", 76, 71),
        new("ext-atletico-nac", "Atlético Nacional", "ATN", "COL", 77, 71),
        new("ext-olimpia", "Olimpia", "OLI", "PAR", 75, 70),
        // 10 seguintes completam a Sul-Americana (junto com 6 brasileiros = 16)
        new("ext-estudiantes", "Estudiantes", "EST", "ARG", 75, 70),
        new("ext-velez", "Vélez Sarsfield", "VEL", "ARG", 74, 69),
        new("ext-independiente", "Independiente", "IND", "ARG", 75, 69),
        new("ext-cerro", "Cerro Porteño", "CER", "PAR", 73, 69),
        new("ext-libertad", "Libertad", "LIB", "PAR", 73, 69),
        new("ext-colo-colo", "Colo-Colo", "COL", "CHI", 74, 69),
        new("ext-u-chile", "Universidad de Chile", "UCH", "CHI", 72, 68),
        new("ext-millonarios", "Millonarios", "MIL", "COL", 72, 68),
        new("ext-barcelona-equ", "Barcelona SC", "BSC", "EQU", 73, 68),
        new("ext-bolivar", "Bolívar", "BOL", "BOL", 71, 67),
    ];

    public static ClubeEstrangeiro? Buscar(string id) => Todos.FirstOrDefault(c => c.Id == id);

    /// <summary>Cria um clube temporário em memória com elenco compatível para o motor de partida.</summary>
    public static Clube CriarClubeTemporario(ClubeEstrangeiro info, int ano, ulong seed)
    {
        var aleatorio = new GeradorAleatorio(seed ^ GeradorDeMundo.HashEstavel($"ext/{ano}/{info.Id}"));
        var gerador = new GeradorDeJogadores(aleatorio);
        var clube = new Clube(
            info.Id, info.Nome, info.Sigla, info.Pais, "SP",
            new Cores("#224488", "#FFFFFF"),
            new Estadio($"Estádio {info.Nome}", 40_000),
            torcida: 65, reputacao: info.Reputacao, caixa: 0m);
        var idBase = 900_000 + (Math.Abs((int)(GeradorDeMundo.HashEstavel(info.Id) % 50_000)) * 20);
        Posicao[] posicoes =
        [
            Posicao.Goleiro, Posicao.Goleiro,
            Posicao.LateralDireito, Posicao.Zagueiro, Posicao.Zagueiro, Posicao.Zagueiro, Posicao.LateralEsquerdo,
            Posicao.Volante, Posicao.Volante, Posicao.MeiaCentral, Posicao.MeiaCentral, Posicao.MeiaOfensivo,
            Posicao.PontaDireita, Posicao.PontaEsquerda, Posicao.Centroavante, Posicao.Centroavante,
            Posicao.LateralDireito, Posicao.MeiaOfensivo,
        ];

        for (var i = 0; i < posicoes.Length; i++)
        {
            var forca = Math.Clamp(info.ForcaMedia + aleatorio.Proximo(-4, 5), 55, 86);
            clube.AdicionarAoElenco(gerador.Gerar(idBase + i, $"{info.Sigla} #{i + 1}", posicoes[i], forca, info.Id, ano));
        }

        return clube;
    }
}

/// <summary>
/// Competição continental simplificada (D-048): chave de 16 clubes (Oitavas, Quartas, Semifinal em ida e volta;
/// Final em jogo único e campo neutro). Empate no agregado vai para os pênaltis (sem gol fora).
/// Datas no meio de semana livres da Copa do Brasil: rodadas 10, 12, 16, 18, 22, 24 e 35.
/// </summary>
public sealed class CompeticaoContinental
{
    public const int TotalClubes = 16;

    public static IReadOnlyList<(int Rodada, FaseContinental Fase, int Perna)> Calendario { get; } =
    [
        (10, FaseContinental.Oitavas, 1), (12, FaseContinental.Oitavas, 2),
        (16, FaseContinental.Quartas, 1), (18, FaseContinental.Quartas, 2),
        (22, FaseContinental.Semifinal, 1), (24, FaseContinental.Semifinal, 2),
        (35, FaseContinental.Final, 1),
    ];

    public static (FaseContinental Fase, int Perna)? EtapaDepoisDa(int rodada) =>
        Calendario.FirstOrDefault(c => c.Rodada == rodada) is { Rodada: > 0 } e ? (e.Fase, e.Perna) : null;

    public static int RodadaDaEtapa(FaseContinental fase, int perna) =>
        Calendario.First(c => c.Fase == fase && c.Perna == perna).Rodada;

    public decimal PremioPorAvancar(FaseContinental fase) => Tipo == TipoContinental.Libertadores
        ? fase switch
        {
            FaseContinental.Oitavas => 6_000_000m,
            FaseContinental.Quartas => 10_000_000m,
            FaseContinental.Semifinal => 18_000_000m,
            _ => 120_000_000m,
        }
        : fase switch
        {
            FaseContinental.Oitavas => 3_000_000m,
            FaseContinental.Quartas => 4_000_000m,
            FaseContinental.Semifinal => 6_000_000m,
            _ => 35_000_000m,
        };

    private readonly ulong _seed;
    private readonly int _ano;
    private readonly Dictionary<FaseContinental, List<ConfrontoContinental>> _fases = [];

    public CompeticaoContinental(TipoContinental tipo, int ano, IReadOnlyList<string> participantes, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(participantes);
        if (participantes.Count != TotalClubes)
        {
            throw new ArgumentException($"A competição continental precisa de {TotalClubes} clubes.", nameof(participantes));
        }

        Tipo = tipo;
        _ano = ano;
        _seed = seed;
        Participantes = [.. participantes];

        var sorteados = Sortear([.. participantes.Order(StringComparer.Ordinal)], FaseContinental.Oitavas);
        _fases[FaseContinental.Oitavas] = [.. Enumerable.Range(0, TotalClubes / 2)
            .Select(i => new ConfrontoContinental(FaseContinental.Oitavas, i, sorteados[2 * i], sorteados[(2 * i) + 1]))];
    }

    public TipoContinental Tipo { get; }
    public string Nome => Tipo == TipoContinental.Libertadores ? "Libertadores" : "Sul-Americana";
    public IReadOnlyList<string> Participantes { get; }
    public IEnumerable<FaseContinental> FasesDefinidas => _fases.Keys.Order();
    public IReadOnlyList<ConfrontoContinental> Confrontos(FaseContinental fase) => _fases.GetValueOrDefault(fase) ?? [];
    public string? Campeao => Confrontos(FaseContinental.Final).FirstOrDefault()?.Vencedor;
    public string? Vice => Confrontos(FaseContinental.Final).FirstOrDefault() is { Vencedor: { } v } f ? (v == f.ClubeA ? f.ClubeB : f.ClubeA) : null;

    public IReadOnlyList<(ConfrontoContinental Confronto, string Mandante, string Visitante)> Jogos(FaseContinental fase, int perna) =>
        [.. Confrontos(fase).Where(c => perna == 1 ? c.Ida is null : !c.JogoUnico && c.Volta is null)
            .Select(c => perna == 1 ? (c, c.ClubeA, c.ClubeB) : (c, c.ClubeB, c.ClubeA))];

    public void Registrar(JogoContinental jogo)
    {
        ArgumentNullException.ThrowIfNull(jogo);
        var confronto = Confrontos(jogo.Fase).ElementAtOrDefault(jogo.Confronto)
            ?? throw new InvalidOperationException($"Confronto {jogo.Confronto} da fase {jogo.Fase} não existe.");
        if (jogo.Perna == 1)
        {
            confronto.Ida = jogo;
        }
        else
        {
            confronto.Volta = jogo;
        }

        SortearProximaFaseSePronta(jogo.Fase);
    }

    public IEnumerable<JogoContinental> Disputados =>
        FasesDefinidas.SelectMany(f => Confrontos(f).SelectMany(c => new[] { c.Ida, c.Volta }))
            .Where(j => j is not null).Select(j => j!).OrderBy(j => j.Rodada).ThenBy(j => j.Confronto);

    private void SortearProximaFaseSePronta(FaseContinental fase)
    {
        if (fase == FaseContinental.Final || _fases.ContainsKey(fase + 1) || Confrontos(fase).Any(c => c.Vencedor is null))
        {
            return;
        }

        var classificados = Confrontos(fase).Select(c => c.Vencedor!).ToList();
        var sorteados = Sortear([.. classificados.Order(StringComparer.Ordinal)], fase + 1);
        _fases[fase + 1] = [.. Enumerable.Range(0, sorteados.Count / 2)
            .Select(i => new ConfrontoContinental(fase + 1, i, sorteados[2 * i], sorteados[(2 * i) + 1]))];
    }

    private List<string> Sortear(List<string> clubes, FaseContinental fase)
    {
        var aleatorio = new GeradorAleatorio(_seed ^ GeradorDeMundo.HashEstavel($"{_ano}/continental/{Tipo}/{fase}"));
        var lista = clubes.ToList();
        for (var i = lista.Count - 1; i > 0; i--)
        {
            var j = aleatorio.Proximo(0, i + 1);
            (lista[i], lista[j]) = (lista[j], lista[i]);
        }

        return lista;
    }

    /// <summary>Monta a lista de 16 participantes completando os brasileiros classificados com clubes sul-americanos.</summary>
    public static IReadOnlyList<string> MontarParticipantes(TipoContinental tipo, IReadOnlyList<string> brasileiros)
    {
        var br = brasileiros.Distinct(StringComparer.Ordinal).Take(TotalClubes).ToList();
        var estrangeiros = tipo == TipoContinental.Libertadores
            ? CatalogoContinental.Todos.Select(c => c.Id)
            : CatalogoContinental.Todos.Skip(9).Concat(CatalogoContinental.Todos.Take(9)).Select(c => c.Id);
        br.AddRange(estrangeiros.Take(TotalClubes - br.Count));
        return br;
    }
}
