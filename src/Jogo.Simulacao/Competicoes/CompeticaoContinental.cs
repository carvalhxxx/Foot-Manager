using Jogo.Dominio;
using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Clubes;
using Jogo.Dominio.Jogadores;
using Jogo.Simulacao.Geracao;
using Jogo.Simulacao.Temporadas;

namespace Jogo.Simulacao.Competicoes;

public enum TipoContinental
{
    Libertadores,
    SulAmericana,
}

public enum FaseContinental
{
    PreLibertadores,
    Grupos,
    PlayoffSula,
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

/// <summary>Confronto de mata-mata continental: A manda a ida (ou jogo único na fase de grupos / final).</summary>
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

    public bool JogoUnico => Fase is FaseContinental.Final or FaseContinental.Grupos;

    public (int A, int B) Agregado =>
        ((Ida?.GolsMandante ?? 0) + (Volta?.GolsVisitante ?? 0), (Ida?.GolsVisitante ?? 0) + (Volta?.GolsMandante ?? 0));

    public string? Vencedor
    {
        get
        {
            if (Fase == FaseContinental.Grupos)
            {
                return null;
            }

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

    public string? Perdedor => Vencedor is null ? null : (Vencedor == ClubeA ? ClubeB : ClubeA);
}

/// <summary>
/// Clubes sul-americanos convidados para completar a Libertadores e a Sul-Americana.
/// Gerados deterministicamente pela seed (não poluem dados/definicoes nem o save).
/// </summary>
public static class CatalogoContinental
{
    public sealed record ClubeEstrangeiro(string Id, string Nome, string Sigla, string Pais, int Reputacao, int ForcaMedia);

    public static IReadOnlyList<ClubeEstrangeiro> Todos { get; } =
    [
        new("ext-river", "River Plate", "RIV", "ARG", 84, 75),
        new("ext-boca", "Boca Juniors", "BOC", "ARG", 83, 74),
        new("ext-racing", "Racing", "RAC", "ARG", 78, 72),
        new("ext-penarol", "Peñarol", "PEN", "URU", 78, 71),
        new("ext-nacional-uru", "Nacional", "NAC", "URU", 77, 71),
        new("ext-ldu", "LDU Quito", "LDU", "EQU", 76, 70),
        new("ext-idv", "Independiente del Valle", "IDV", "EQU", 76, 71),
        new("ext-atletico-nac", "Atlético Nacional", "ATN", "COL", 77, 71),
        new("ext-olimpia", "Olimpia", "OLI", "PAR", 75, 70),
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
        new("ext-the-strongest", "The Strongest", "STR", "BOL", 71, 67),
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
/// Competições continentais no formato oficial CONMEBOL (D-059):
/// - Pré-Libertadores (rodadas 1 e 2): vencedores entram nos grupos da Libertadores; perdedores caem para os grupos da Sul-Americana.
/// - Fase de Grupos (4 grupos de 4, rodadas 4, 5, 6, 8, 10 e 11):
///   - Libertadores: 1º e 2º vão às Quartas; 3º cai para o Playoff da Sul-Americana.
///   - Sul-Americana: 1º vai direto às Quartas; 2º enfrenta o 3º da Libertadores no Playoff (rodadas 14 e 16).
/// - Quartas (18 e 20), Semifinal (22 e 24) em ida e volta; Final (35) em jogo único campo neutro.
/// </summary>
public sealed class CompeticaoContinental
{
    public const int TotalClubes = 16;

    public static IReadOnlyList<(int Rodada, FaseContinental Fase, int Perna)> Calendario { get; } =
    [
        (1, FaseContinental.PreLibertadores, 1), (2, FaseContinental.PreLibertadores, 2),
        (4, FaseContinental.Grupos, 1), (5, FaseContinental.Grupos, 2), (6, FaseContinental.Grupos, 3),
        (8, FaseContinental.Grupos, 4), (10, FaseContinental.Grupos, 5), (11, FaseContinental.Grupos, 6),
        (14, FaseContinental.PlayoffSula, 1), (16, FaseContinental.PlayoffSula, 2),
        (18, FaseContinental.Quartas, 1), (20, FaseContinental.Quartas, 2),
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
            FaseContinental.PreLibertadores => 3_000_000m,
            FaseContinental.Grupos => 6_000_000m,
            FaseContinental.Quartas => 10_000_000m,
            FaseContinental.Semifinal => 18_000_000m,
            _ => 120_000_000m,
        }
        : fase switch
        {
            FaseContinental.PlayoffSula => 2_500_000m,
            FaseContinental.Quartas => 4_000_000m,
            FaseContinental.Semifinal => 6_000_000m,
            _ => 35_000_000m,
        };

    private readonly ulong _seed;
    private readonly int _ano;
    private readonly List<string> _diretosGrupos;
    private readonly Dictionary<FaseContinental, List<ConfrontoContinental>> _fases = [];
    private readonly List<List<string>> _grupos = [];
    private readonly List<List<JogoAgendado>> _rodadasGrupos = [];
    private readonly List<JogoContinental> _jogosGrupos = [];

    public CompeticaoContinental(
        TipoContinental tipo,
        int ano,
        IReadOnlyList<string> participantesGrupos,
        ulong seed,
        IReadOnlyList<string>? participantesPre = null)
    {
        ArgumentNullException.ThrowIfNull(participantesGrupos);
        Tipo = tipo;
        _ano = ano;
        _seed = seed;
        _diretosGrupos = [.. participantesGrupos];

        if (tipo == TipoContinental.Libertadores && participantesPre is { Count: >= 2 })
        {
            var pre = participantesPre.Take(4).ToList();
            if (pre.Count % 2 != 0)
            {
                pre.RemoveAt(pre.Count - 1);
            }

            _fases[FaseContinental.PreLibertadores] = [.. Enumerable.Range(0, pre.Count / 2)
                .Select(i => new ConfrontoContinental(FaseContinental.PreLibertadores, i, pre[2 * i], pre[(2 * i) + 1]))];
        }
        else if (participantesGrupos.Count == TotalClubes)
        {
            MontarGrupos(participantesGrupos);
        }
    }

    public TipoContinental Tipo { get; }
    public string Nome => Tipo == TipoContinental.Libertadores ? "Libertadores" : "Sul-Americana";
    public IReadOnlyList<string> Participantes => _grupos.Count > 0
        ? [.. _grupos.SelectMany(g => g)]
        : [.. _diretosGrupos.Concat(Confrontos(FaseContinental.PreLibertadores).SelectMany(c => new[] { c.ClubeA, c.ClubeB })).Distinct(StringComparer.Ordinal)];

    public IReadOnlyList<IReadOnlyList<string>> Grupos => _grupos;
    public IEnumerable<FaseContinental> FasesDefinidas => _fases.Keys.Order();
    public IReadOnlyList<ConfrontoContinental> Confrontos(FaseContinental fase) => _fases.GetValueOrDefault(fase) ?? [];
    public string? Campeao => Confrontos(FaseContinental.Final).FirstOrDefault()?.Vencedor;
    public string? Vice => Confrontos(FaseContinental.Final).FirstOrDefault() is { Vencedor: { } v } f ? (v == f.ClubeA ? f.ClubeB : f.ClubeA) : null;

    /// <summary>Clubes eliminados na Pré-Libertadores (caem para os grupos da Sul-Americana).</summary>
    public IReadOnlyList<string> PerdedoresPre =>
        Confrontos(FaseContinental.PreLibertadores) is { Count: > 0 } pre && pre.All(c => c.Perdedor is not null)
            ? [.. pre.Select(c => c.Perdedor!)]
            : [];

    /// <summary>3º colocados de cada grupo da Libertadores (caem para o Playoff da Sul-Americana).</summary>
    public IReadOnlyList<string> TerceirosDosGrupos =>
        GruposEncerrados ? [.. Enumerable.Range(0, _grupos.Count).Select(i => TabelaGrupo(i)[2].ClubeId)] : [];

    public bool GruposEncerrados => _grupos.Count == 4 && _jogosGrupos.Count >= 48;

    /// <summary>Recebe os eliminados da Pré-Libertadores e sorteia os 4 grupos da Sul-Americana.</summary>
    public void ReceberDaPreLibertadores(IReadOnlyList<string> eliminadosPre)
    {
        if (_grupos.Count > 0)
        {
            return;
        }

        var todos = _diretosGrupos.Concat(eliminadosPre).Distinct(StringComparer.Ordinal).Take(TotalClubes).ToList();
        if (todos.Count < TotalClubes)
        {
            todos.AddRange(CatalogoContinental.Todos.Select(c => c.Id).Where(id => !todos.Contains(id)).Take(TotalClubes - todos.Count));
        }

        MontarGrupos(todos);
    }

    /// <summary>Recebe os 4 terceiros colocados da Libertadores para o Playoff contra os 2ºs da Sul-Americana.</summary>
    public void DefinirPlayoffSula(IReadOnlyList<string> terceirosLiberta)
    {
        if (Tipo != TipoContinental.SulAmericana || _fases.ContainsKey(FaseContinental.PlayoffSula) || !GruposEncerrados || terceirosLiberta.Count < 4)
        {
            return;
        }

        var segundosSula = Enumerable.Range(0, 4).Select(i => TabelaGrupo(i)[1].ClubeId).ToArray();
        _fases[FaseContinental.PlayoffSula] = [.. Enumerable.Range(0, 4)
            .Select(i => new ConfrontoContinental(FaseContinental.PlayoffSula, i, terceirosLiberta[i], segundosSula[i]))];
    }

    public IReadOnlyList<LinhaTabela> TabelaGrupo(int indiceGrupo)
    {
        var ids = _grupos[indiceGrupo];
        var set = ids.ToHashSet(StringComparer.Ordinal);
        var placares = _jogosGrupos
            .Where(j => set.Contains(j.MandanteId))
            .Select(j => new PlacarJogo(new JogoAgendado(j.Perna, j.MandanteId, j.VisitanteId), j.GolsMandante, j.GolsVisitante))
            .ToArray();
        return Classificacao.Calcular(ids, placares, _seed ^ GeradorDeMundo.HashEstavel($"{_ano}/{Tipo}/g/{indiceGrupo}"));
    }

    public IReadOnlyList<(ConfrontoContinental Confronto, string Mandante, string Visitante)> Jogos(FaseContinental fase, int perna)
    {
        if (fase == FaseContinental.Grupos)
        {
            if (_rodadasGrupos.Count < perna)
            {
                return [];
            }

            var rodadaJogos = _rodadasGrupos[perna - 1];
            var lista = new List<(ConfrontoContinental, string, string)>();
            for (var i = 0; i < rodadaJogos.Count; i++)
            {
                var j = rodadaJogos[i];
                if (_jogosGrupos.Any(x => x.Perna == perna && x.Confronto == i))
                {
                    continue;
                }

                lista.Add((new ConfrontoContinental(FaseContinental.Grupos, i, j.MandanteId, j.VisitanteId), j.MandanteId, j.VisitanteId));
            }

            return lista;
        }

        return [.. Confrontos(fase).Where(c => perna == 1 ? c.Ida is null : !c.JogoUnico && c.Volta is null)
            .Select(c => perna == 1 ? (c, c.ClubeA, c.ClubeB) : (c, c.ClubeB, c.ClubeA))];
    }

    public void Registrar(JogoContinental jogo)
    {
        ArgumentNullException.ThrowIfNull(jogo);
        if (jogo.Fase == FaseContinental.Grupos)
        {
            _jogosGrupos.Add(jogo);
            if (GruposEncerrados && Tipo == TipoContinental.Libertadores && !_fases.ContainsKey(FaseContinental.Quartas))
            {
                MontarQuartasLibertadores();
            }

            return;
        }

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

        AvancarFaseSePronta(jogo.Fase);
    }

    public IEnumerable<JogoContinental> Disputados =>
        _jogosGrupos
            .Concat(FasesDefinidas.SelectMany(f => Confrontos(f).SelectMany(c => new[] { c.Ida, c.Volta })).Where(j => j is not null).Select(j => j!))
            .OrderBy(j => j.Rodada).ThenBy(j => j.Confronto);

    private void AvancarFaseSePronta(FaseContinental fase)
    {
        if (Confrontos(fase).Any(c => c.Vencedor is null))
        {
            return;
        }

        if (fase == FaseContinental.PreLibertadores && _grupos.Count == 0)
        {
            var vencedores = Confrontos(fase).Select(c => c.Vencedor!).ToList();
            var todos = _diretosGrupos.Concat(vencedores).Distinct(StringComparer.Ordinal).Take(TotalClubes).ToList();
            MontarGrupos(todos);
            return;
        }

        if (fase == FaseContinental.PlayoffSula && !_fases.ContainsKey(FaseContinental.Quartas))
        {
            var primeiros = Enumerable.Range(0, 4).Select(i => TabelaGrupo(i)[0].ClubeId).ToArray();
            var vencedoresPlayoff = Confrontos(fase).Select(c => c.Vencedor!).ToArray();
            _fases[FaseContinental.Quartas] = [.. Enumerable.Range(0, 4)
                .Select(i => new ConfrontoContinental(FaseContinental.Quartas, i, vencedoresPlayoff[i], primeiros[i]))];
            return;
        }

        if (fase is FaseContinental.Quartas or FaseContinental.Semifinal)
        {
            var proxima = fase == FaseContinental.Quartas ? FaseContinental.Semifinal : FaseContinental.Final;
            if (_fases.ContainsKey(proxima))
            {
                return;
            }

            var classificados = Confrontos(fase).Select(c => c.Vencedor!).ToList();
            var sorteados = Sortear([.. classificados.Order(StringComparer.Ordinal)], proxima);
            _fases[proxima] = [.. Enumerable.Range(0, sorteados.Count / 2)
                .Select(i => new ConfrontoContinental(proxima, i, sorteados[2 * i], sorteados[(2 * i) + 1]))];
        }
    }

    private void MontarGrupos(IReadOnlyList<string> clubes)
    {
        var sorteados = Sortear([.. clubes.Order(StringComparer.Ordinal)], FaseContinental.Grupos);
        _grupos.Clear();
        _rodadasGrupos.Clear();
        var cals = new List<IReadOnlyList<IReadOnlyList<JogoAgendado>>>();
        for (var g = 0; g < 4; g++)
        {
            var grupo = sorteados.Skip(g * 4).Take(4).ToList();
            _grupos.Add(grupo);
            cals.Add(Temporadas.Calendario.PontosCorridos(grupo, new GeradorAleatorio(_seed ^ GeradorDeMundo.HashEstavel($"{_ano}/{Tipo}/cal/{g}"))));
        }

        for (var r = 0; r < 6; r++)
        {
            _rodadasGrupos.Add([.. cals.SelectMany(c => c[r])]);
        }
    }

    private void MontarQuartasLibertadores()
    {
        var tabs = Enumerable.Range(0, 4).Select(TabelaGrupo).ToArray();
        _fases[FaseContinental.Quartas] =
        [
            new(FaseContinental.Quartas, 0, tabs[1][1].ClubeId, tabs[0][0].ClubeId),
            new(FaseContinental.Quartas, 1, tabs[0][1].ClubeId, tabs[1][0].ClubeId),
            new(FaseContinental.Quartas, 2, tabs[3][1].ClubeId, tabs[2][0].ClubeId),
            new(FaseContinental.Quartas, 3, tabs[2][1].ClubeId, tabs[3][0].ClubeId),
        ];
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

    /// <summary>Monta a lista de clubes completando os brasileiros com clubes sul-americanos.</summary>
    public static IReadOnlyList<string> MontarParticipantes(TipoContinental tipo, IReadOnlyList<string> brasileiros, int total = TotalClubes, IEnumerable<string>? excluir = null)
    {
        var excl = (excluir ?? []).ToHashSet(StringComparer.Ordinal);
        var br = brasileiros.Where(id => !excl.Contains(id)).Distinct(StringComparer.Ordinal).Take(total).ToList();
        var estrangeiros = tipo == TipoContinental.Libertadores
            ? CatalogoContinental.Todos.Select(c => c.Id)
            : CatalogoContinental.Todos.Skip(9).Concat(CatalogoContinental.Todos.Take(9)).Select(c => c.Id);
        br.AddRange(estrangeiros.Where(id => !excl.Contains(id) && !br.Contains(id)).Take(total - br.Count));
        return br;
    }
}
