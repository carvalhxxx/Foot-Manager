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
/// Clubes reais de todos os 9 países sul-americanos da CONMEBOL (fora o Brasil),
/// incluindo todos os participantes dos grupos oficiais da Libertadores e Sul-Americana 2026,
/// com cores oficiais e altitude real.
/// </summary>
public static class CatalogoContinental
{
    public sealed record ClubeEstrangeiro(
        string Id, string Nome, string Sigla, string Pais,
        int Reputacao, int ForcaMedia,
        string CorPrimaria, string CorSecundaria,
        int AltitudeMetros = 0);

    public static IReadOnlyList<ClubeEstrangeiro> Todos { get; } =
    [
        // Argentina (15)
        new("ext-river", "River Plate", "RIV", "ARG", 85, 75, "#FFFFFF", "#D50000"),
        new("ext-boca", "Boca Juniors", "BOC", "ARG", 84, 74, "#0033A0", "#F5C400"),
        new("ext-racing", "Racing", "RAC", "ARG", 79, 73, "#64B5F6", "#FFFFFF"),
        new("ext-estudiantes", "Estudiantes", "EST", "ARG", 77, 71, "#D50000", "#FFFFFF"),
        new("ext-velez", "Vélez Sarsfield", "VEL", "ARG", 76, 71, "#FFFFFF", "#0033A0"),
        new("ext-independiente", "Independiente", "IND", "ARG", 77, 70, "#C62828", "#FFFFFF"),
        new("ext-san-lorenzo", "San Lorenzo", "SLO", "ARG", 75, 69, "#0D47A1", "#C62828"),
        new("ext-rosario", "Rosario Central", "ROS", "ARG", 75, 70, "#0033A0", "#F5C400"),
        new("ext-talleres", "Talleres", "TAL", "ARG", 74, 70, "#0D47A1", "#FFFFFF"),
        new("ext-lanus", "Lanús", "LAN", "ARG", 74, 70, "#7A1E3A", "#FFFFFF"),
        new("ext-platense", "Platense", "PLA", "ARG", 70, 67, "#FFFFFF", "#5D4037"),
        new("ext-ind-rivadavia", "Independiente Rivadavia", "IRV", "ARG", 69, 66, "#0D47A1", "#FFFFFF"),
        new("ext-tigre", "Tigre", "TIG", "ARG", 71, 67, "#0D47A1", "#D50000"),
        new("ext-riestra", "Deportivo Riestra", "RIE", "ARG", 67, 65, "#111111", "#FFFFFF"),
        new("ext-barracas", "Barracas Central", "BAR", "ARG", 67, 65, "#C62828", "#FFFFFF"),

        // Uruguai (9)
        new("ext-penarol", "Peñarol", "PEN", "URU", 79, 71, "#F5C400", "#111111"),
        new("ext-nacional-uru", "Nacional", "NAC", "URU", 78, 71, "#FFFFFF", "#0033A0"),
        new("ext-defensor", "Defensor Sporting", "DEF", "URU", 70, 66, "#6A1B9A", "#FFFFFF"),
        new("ext-liverpool-uru", "Liverpool-URU", "LIV", "URU", 70, 67, "#1565C0", "#111111"),
        new("ext-danubio", "Danubio", "DAN", "URU", 68, 65, "#FFFFFF", "#111111"),
        new("ext-cerro-largo", "Cerro Largo", "CLG", "URU", 66, 64, "#1E88E5", "#FFFFFF"),
        new("ext-juventud-uru", "Juventud de Las Piedras", "JLP", "URU", 65, 64, "#1565C0", "#FFFFFF"),
        new("ext-boston-river", "Boston River", "BOS", "URU", 67, 65, "#C62828", "#006437"),
        new("ext-mc-torque", "Montevideo City Torque", "MCT", "URU", 67, 65, "#4FC3F7", "#FFFFFF"),

        // Paraguai (7)
        new("ext-olimpia", "Olimpia", "OLI", "PAR", 77, 70, "#FFFFFF", "#111111"),
        new("ext-cerro", "Cerro Porteño", "CER", "PAR", 76, 70, "#C62828", "#0D47A1"),
        new("ext-libertad", "Libertad", "LIB", "PAR", 75, 70, "#111111", "#FFFFFF"),
        new("ext-guarani-par", "Guaraní-PAR", "GUA", "PAR", 71, 67, "#F5C400", "#111111"),
        new("ext-nacional-par", "Nacional-PAR", "NPA", "PAR", 69, 66, "#FFFFFF", "#C62828"),
        new("ext-luqueno", "Sportivo Luqueño", "LUQ", "PAR", 68, 65, "#0057B8", "#F5C400"),
        new("ext-recoleta", "Recoleta", "REC", "PAR", 64, 63, "#F5C400", "#111111"),

        // Chile (9)
        new("ext-colo-colo", "Colo-Colo", "COL", "CHI", 76, 70, "#FFFFFF", "#111111"),
        new("ext-u-chile", "Universidad de Chile", "UCH", "CHI", 74, 69, "#0D47A1", "#D50000"),
        new("ext-u-catolica-chi", "Universidad Católica", "UCA", "CHI", 74, 69, "#FFFFFF", "#1565C0"),
        new("ext-palestino", "Palestino", "PAL", "CHI", 70, 67, "#006437", "#D50000"),
        new("ext-huachipato", "Huachipato", "HUA", "CHI", 69, 66, "#0D47A1", "#111111"),
        new("ext-cobresal", "Cobresal", "COB", "CHI", 68, 65, "#F28C00", "#FFFFFF", 2300),
        new("ext-coquimbo", "Coquimbo Unido", "COQ", "CHI", 69, 66, "#F5C400", "#111111"),
        new("ext-ohiggins", "O'Higgins", "OHI", "CHI", 69, 66, "#4FC3F7", "#FFFFFF"),
        new("ext-audax", "Audax Italiano", "AUD", "CHI", 68, 65, "#00843D", "#FFFFFF"),

        // Colômbia (8)
        new("ext-atletico-nac", "Atlético Nacional", "ATN", "COL", 78, 71, "#00843D", "#FFFFFF"),
        new("ext-millonarios", "Millonarios", "MIL", "COL", 75, 69, "#0033A0", "#FFFFFF", 2640),
        new("ext-santa-fe", "Independiente Santa Fe", "SFE", "COL", 74, 69, "#D50000", "#FFFFFF", 2640),
        new("ext-junior", "Junior Barranquilla", "JUN", "COL", 74, 69, "#D50000", "#FFFFFF"),
        new("ext-america-cali", "América de Cali", "ACA", "COL", 73, 68, "#C62828", "#FFFFFF"),
        new("ext-deportivo-cali", "Deportivo Cali", "DCA", "COL", 71, 67, "#006437", "#FFFFFF"),
        new("ext-tolima", "Deportes Tolima", "TOL", "COL", 71, 68, "#7A1E3A", "#F5C400"),
        new("ext-ind-medellin", "Independiente Medellín", "DIM", "COL", 73, 68, "#C62828", "#0D47A1"),

        // Equador (8)
        new("ext-ldu", "LDU Quito", "LDU", "EQU", 77, 71, "#FFFFFF", "#0D47A1", 2850),
        new("ext-idv", "Independiente del Valle", "IDV", "EQU", 77, 72, "#111111", "#1565C0", 2850),
        new("ext-barcelona-equ", "Barcelona SC", "BSC", "EQU", 75, 69, "#F5C400", "#111111"),
        new("ext-emelec", "Emelec", "EME", "EQU", 72, 67, "#0057B8", "#FFFFFF"),
        new("ext-u-catolica-equ", "U. Católica-EQU", "UCE", "EQU", 70, 67, "#4FC3F7", "#FFFFFF", 2850),
        new("ext-el-nacional", "El Nacional", "ELN", "EQU", 69, 66, "#D50000", "#0D47A1", 2850),
        new("ext-macara", "Macará", "MAC", "EQU", 66, 64, "#29B6F6", "#FFFFFF", 2577),
        new("ext-dep-cuenca", "Deportivo Cuenca", "DCU", "EQU", 67, 65, "#C62828", "#111111", 2560),

        // Peru (7)
        new("ext-universitario", "Universitario", "UNI", "PER", 73, 68, "#F5F0D6", "#7A1E3A"),
        new("ext-alianza-lima", "Alianza Lima", "ALI", "PER", 73, 68, "#002F6C", "#FFFFFF"),
        new("ext-sporting-cristal", "Sporting Cristal", "CRI", "PER", 72, 68, "#29B6F6", "#FFFFFF"),
        new("ext-melgar", "Melgar", "MEL", "PER", 70, 67, "#C62828", "#111111", 2335),
        new("ext-cienciano", "Cienciano", "CIE", "PER", 68, 65, "#C62828", "#FFFFFF", 3399),
        new("ext-cusco", "Cusco FC", "CUS", "PER", 68, 65, "#F5C400", "#111111", 3399),
        new("ext-alianza-atletico", "Alianza Atlético", "AAT", "PER", 65, 64, "#FFFFFF", "#1565C0"),

        // Bolívia (6)
        new("ext-bolivar", "Bolívar", "BOL", "BOL", 73, 68, "#29B6F6", "#FFFFFF", 3640),
        new("ext-the-strongest", "The Strongest", "STR", "BOL", 72, 67, "#F5C400", "#111111", 3640),
        new("ext-always-ready", "Always Ready", "ALW", "BOL", 69, 66, "#FFFFFF", "#D50000", 4090),
        new("ext-blooming", "Blooming", "BLO", "BOL", 67, 64, "#4FC3F7", "#FFFFFF"),
        new("ext-wilstermann", "Jorge Wilstermann", "WIL", "BOL", 68, 65, "#C62828", "#0D47A1", 2570),
        new("ext-ind-petrolero", "Independiente Petrolero", "IPE", "BOL", 66, 64, "#C62828", "#FFFFFF", 2810),

        // Venezuela (7)
        new("ext-tachira", "Deportivo Táchira", "TAC", "VEN", 70, 66, "#F5C400", "#111111"),
        new("ext-caracas", "Caracas", "CAR", "VEN", 70, 66, "#C62828", "#111111"),
        new("ext-carabobo", "Carabobo", "CAB", "VEN", 68, 65, "#7A1E3A", "#FFFFFF"),
        new("ext-monagas", "Monagas", "MON", "VEN", 67, 64, "#0D47A1", "#C62828"),
        new("ext-puerto-cabello", "Academia Puerto Cabello", "PCA", "VEN", 67, 64, "#0057B8", "#F28C00"),
        new("ext-la-guaira", "Deportivo La Guaira", "DLG", "VEN", 67, 65, "#F28C00", "#FFFFFF"),
        new("ext-ucv", "Universidad Central", "UCV", "VEN", 66, 64, "#0D47A1", "#C62828"),
    ];

    /// <summary>Grupos oficiais da Copa Libertadores 2026 (sorteio CONMEBOL).</summary>
    public static IReadOnlyList<IReadOnlyList<string>> GruposLibertadores2026 { get; } =
    [
        ["flamengo", "ext-estudiantes", "ext-cusco", "ext-ind-medellin"],
        ["ext-nacional-uru", "ext-universitario", "ext-coquimbo", "ext-tolima"],
        ["fluminense", "ext-bolivar", "ext-la-guaira", "ext-ind-rivadavia"],
        ["ext-boca", "cruzeiro", "ext-u-catolica-chi", "ext-barcelona-equ"],
        ["ext-penarol", "corinthians", "ext-santa-fe", "ext-platense"],
        ["palmeiras", "ext-cerro", "ext-junior", "ext-sporting-cristal"],
        ["ext-ldu", "ext-lanus", "ext-always-ready", "mirassol"],
        ["ext-idv", "ext-libertad", "ext-rosario", "ext-ucv"],
    ];

    /// <summary>Grupos oficiais da Copa Sul-Americana 2026 (sorteio CONMEBOL).</summary>
    public static IReadOnlyList<IReadOnlyList<string>> GruposSulAmericana2026 { get; } =
    [
        ["ext-america-cali", "ext-tigre", "ext-macara", "ext-alianza-atletico"],
        ["atletico-mg", "ext-cienciano", "ext-puerto-cabello", "ext-juventud-uru"],
        ["sao-paulo", "ext-millonarios", "ext-boston-river", "ext-ohiggins"],
        ["santos", "ext-san-lorenzo", "ext-dep-cuenca", "ext-recoleta"],
        ["ext-racing", "ext-caracas", "ext-ind-petrolero", "botafogo"],
        ["gremio", "ext-palestino", "ext-mc-torque", "ext-riestra"],
        ["ext-olimpia", "vasco", "ext-audax", "ext-barracas"],
        ["ext-river", "bragantino", "ext-blooming", "ext-carabobo"],
    ];

    public static ClubeEstrangeiro? Buscar(string id) => Todos.FirstOrDefault(c => c.Id == id);

    public static string PaisDe(string clubeId) => Buscar(clubeId)?.Pais ?? "BRA";

    public static int ReputacaoDe(string clubeId, Mundo? mundo = null) =>
        Buscar(clubeId)?.Reputacao ?? (mundo?.Clubes.FirstOrDefault(c => c.Id == clubeId)?.Reputacao ?? 70);

    /// <summary>Cria um clube temporário em memória com elenco compatível para o motor de partida.</summary>
    public static Clube CriarClubeTemporario(ClubeEstrangeiro info, int ano, ulong seed)
    {
        var aleatorio = new GeradorAleatorio(seed ^ GeradorDeMundo.HashEstavel($"ext/{ano}/{info.Id}"));
        var gerador = new GeradorDeJogadores(aleatorio);
        var clube = new Clube(
            info.Id, info.Nome, info.Sigla, info.Pais, "SP",
            new Cores(info.CorPrimaria, info.CorSecundaria),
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
/// Competições continentais no formato oficial CONMEBOL completo (D-059):
/// - Na 1ª temporada (2026): grupos oficiais reais da CONMEBOL (A a H).
/// - Nas temporadas seguintes (2027+): Pré-Libertadores + sorteio por 4 potes (reputação) com trava de país
///   (clubes do mesmo país não caem no mesmo grupo, exceto vindos da Pré-Libertadores).
/// - Fase de Grupos (32 clubes em 8 grupos de 4: A a H; rodadas 4, 5, 6, 8, 10 e 11):
///   - Libertadores: 1º e 2º vão às Oitavas; 3º cai para o Playoff da Sul-Americana.
///   - Sul-Americana: 1º vai direto às Oitavas; 2º enfrenta o 3º da Libertadores no Playoff (rodadas 12 e 14).
/// - Oitavas (16 e 18), Quartas (20 e 22), Semifinal (24 e 26) em ida e volta; Final (35) em jogo único campo neutro.
/// </summary>
public sealed class CompeticaoContinental
{
    public const int TotalClubes = 32;
    public const int TotalGrupos = 8;
    public const int TotalJogosGrupos = TotalGrupos * 12;

    public static IReadOnlyList<(int Rodada, FaseContinental Fase, int Perna)> Calendario { get; } =
    [
        (1, FaseContinental.PreLibertadores, 1), (2, FaseContinental.PreLibertadores, 2),
        (4, FaseContinental.Grupos, 1), (5, FaseContinental.Grupos, 2), (6, FaseContinental.Grupos, 3),
        (8, FaseContinental.Grupos, 4), (10, FaseContinental.Grupos, 5), (11, FaseContinental.Grupos, 6),
        (12, FaseContinental.PlayoffSula, 1), (14, FaseContinental.PlayoffSula, 2),
        (16, FaseContinental.Oitavas, 1), (18, FaseContinental.Oitavas, 2),
        (20, FaseContinental.Quartas, 1), (22, FaseContinental.Quartas, 2),
        (24, FaseContinental.Semifinal, 1), (26, FaseContinental.Semifinal, 2),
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
            FaseContinental.Oitavas => 6_500_000m,
            FaseContinental.Quartas => 10_000_000m,
            FaseContinental.Semifinal => 18_000_000m,
            _ => 120_000_000m,
        }
        : fase switch
        {
            FaseContinental.PlayoffSula => 2_500_000m,
            FaseContinental.Oitavas => 3_000_000m,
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
        IReadOnlyList<string>? participantesPre = null,
        IReadOnlyList<IReadOnlyList<string>>? gruposFixos = null)
    {
        ArgumentNullException.ThrowIfNull(participantesGrupos);
        Tipo = tipo;
        _ano = ano;
        _seed = seed;
        _diretosGrupos = [.. participantesGrupos];

        if (gruposFixos is { Count: TotalGrupos })
        {
            MontarGruposFixos(gruposFixos);
        }
        else if (tipo == TipoContinental.Libertadores && participantesPre is { Count: >= 2 })
        {
            var pre = participantesPre.Take(8).ToList();
            if (pre.Count % 2 != 0)
            {
                pre.RemoveAt(pre.Count - 1);
            }

            _fases[FaseContinental.PreLibertadores] = [.. Enumerable.Range(0, pre.Count / 2)
                .Select(i => new ConfrontoContinental(FaseContinental.PreLibertadores, i, pre[2 * i], pre[(2 * i) + 1]))];
        }
        else if (participantesGrupos.Count == TotalClubes)
        {
            MontarGruposPorPotes(participantesGrupos, []);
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

    /// <summary>3º colocados de cada um dos 8 grupos da Libertadores (caem para o Playoff da Sul-Americana).</summary>
    public IReadOnlyList<string> TerceirosDosGrupos =>
        GruposEncerrados ? [.. Enumerable.Range(0, _grupos.Count).Select(i => TabelaGrupo(i)[2].ClubeId)] : [];

    public bool GruposEncerrados => _grupos.Count == TotalGrupos && _jogosGrupos.Count >= TotalJogosGrupos;

    /// <summary>Recebe os eliminados da Pré-Libertadores e sorteia os 8 grupos da Sul-Americana por potes + trava de país.</summary>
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

        MontarGruposPorPotes(todos, eliminadosPre);
    }

    /// <summary>Recebe os 8 terceiros colocados da Libertadores para o Playoff contra os 2ºs da Sul-Americana.</summary>
    public void DefinirPlayoffSula(IReadOnlyList<string> terceirosLiberta)
    {
        if (Tipo != TipoContinental.SulAmericana || _fases.ContainsKey(FaseContinental.PlayoffSula) || !GruposEncerrados || terceirosLiberta.Count < TotalGrupos)
        {
            return;
        }

        var segundosSula = Enumerable.Range(0, TotalGrupos).Select(i => TabelaGrupo(i)[1].ClubeId).ToArray();
        _fases[FaseContinental.PlayoffSula] = [.. Enumerable.Range(0, TotalGrupos)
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
            if (GruposEncerrados && Tipo == TipoContinental.Libertadores && !_fases.ContainsKey(FaseContinental.Oitavas))
            {
                MontarOitavasLibertadores();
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
            MontarGruposPorPotes(todos, vencedores);
            return;
        }

        if (fase == FaseContinental.PlayoffSula && !_fases.ContainsKey(FaseContinental.Oitavas))
        {
            var primeiros = Enumerable.Range(0, TotalGrupos).Select(i => TabelaGrupo(i)[0].ClubeId).ToArray();
            var vencedoresPlayoff = Confrontos(fase).Select(c => c.Vencedor!).ToArray();
            _fases[FaseContinental.Oitavas] = [.. Enumerable.Range(0, TotalGrupos)
                .Select(i => new ConfrontoContinental(FaseContinental.Oitavas, i, vencedoresPlayoff[i], primeiros[i]))];
            return;
        }

        if (fase is FaseContinental.Oitavas or FaseContinental.Quartas or FaseContinental.Semifinal)
        {
            var proxima = fase switch
            {
                FaseContinental.Oitavas => FaseContinental.Quartas,
                FaseContinental.Quartas => FaseContinental.Semifinal,
                _ => FaseContinental.Final,
            };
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

    private void MontarGruposFixos(IReadOnlyList<IReadOnlyList<string>> gruposFixos)
    {
        _grupos.Clear();
        _rodadasGrupos.Clear();
        var cals = new List<IReadOnlyList<IReadOnlyList<JogoAgendado>>>();
        for (var g = 0; g < TotalGrupos; g++)
        {
            var grupo = gruposFixos[g].ToList();
            _grupos.Add(grupo);
            cals.Add(Temporadas.Calendario.PontosCorridos(grupo, new GeradorAleatorio(_seed ^ GeradorDeMundo.HashEstavel($"{_ano}/{Tipo}/cal/{g}"))));
        }

        for (var r = 0; r < 6; r++)
        {
            _rodadasGrupos.Add([.. cals.SelectMany(c => c[r])]);
        }
    }

    /// <summary>
    /// Regra oficial da CONMEBOL: 4 potes de 8 por reputação (vindos da Pré vão para o Pote 4).
    /// Clubes do mesmo país não podem cair no mesmo grupo, exceto os vindos da Pré-Libertadores.
    /// </summary>
    private void MontarGruposPorPotes(IReadOnlyList<string> clubes, IReadOnlyList<string> vindosDaPre)
    {
        var setPre = vindosDaPre.ToHashSet(StringComparer.Ordinal);
        var diretos = clubes.Where(id => !setPre.Contains(id))
            .OrderByDescending(id => CatalogoContinental.ReputacaoDe(id))
            .ThenBy(id => id, StringComparer.Ordinal)
            .ToList();
        var ordenados = diretos.Concat(clubes.Where(setPre.Contains)).ToList();

        var grupos = Enumerable.Range(0, TotalGrupos).Select(_ => new List<string>(4)).ToArray();

        for (var poteIdx = 0; poteIdx < 4; poteIdx++)
        {
            var pote = Sortear([.. ordenados.Skip(poteIdx * TotalGrupos).Take(TotalGrupos)], (FaseContinental)(10 + poteIdx));
            var livres = Enumerable.Range(0, TotalGrupos).ToList();

            foreach (var clubeId in pote)
            {
                var pais = CatalogoContinental.PaisDe(clubeId);
                var ignoraPais = setPre.Contains(clubeId);
                var escolhido = livres.FirstOrDefault(g =>
                    ignoraPais || grupos[g].All(existente => CatalogoContinental.PaisDe(existente) != pais));
                if (!livres.Contains(escolhido))
                {
                    escolhido = livres[0];
                }

                grupos[escolhido].Add(clubeId);
                livres.Remove(escolhido);
            }
        }

        MontarGruposFixos(grupos);
    }

    private void MontarOitavasLibertadores()
    {
        var tabs = Enumerable.Range(0, TotalGrupos).Select(TabelaGrupo).ToArray();
        var primeiros = Sortear([.. tabs.Select(t => t[0].ClubeId)], FaseContinental.Oitavas);
        var segundos = Sortear([.. tabs.Select(t => t[1].ClubeId)], FaseContinental.Quartas);
        _fases[FaseContinental.Oitavas] = [.. Enumerable.Range(0, TotalGrupos)
            .Select(i => new ConfrontoContinental(FaseContinental.Oitavas, i, segundos[i], primeiros[i]))];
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

    /// <summary>Monta a lista de clubes completando os brasileiros com clubes de toda a América do Sul.</summary>
    public static IReadOnlyList<string> MontarParticipantes(TipoContinental tipo, IReadOnlyList<string> brasileiros, int total = TotalClubes, IEnumerable<string>? excluir = null)
    {
        var excl = (excluir ?? []).ToHashSet(StringComparer.Ordinal);
        var br = brasileiros.Where(id => !excl.Contains(id)).Distinct(StringComparer.Ordinal).Take(total).ToList();
        var estrangeiros = tipo == TipoContinental.Libertadores
            ? CatalogoContinental.Todos.OrderByDescending(c => c.Reputacao).ThenBy(c => c.Id, StringComparer.Ordinal).Select(c => c.Id)
            : CatalogoContinental.Todos.OrderBy(c => c.Reputacao).ThenBy(c => c.Id, StringComparer.Ordinal).Select(c => c.Id);
        br.AddRange(estrangeiros.Where(id => !excl.Contains(id) && !br.Contains(id)).Take(total - br.Count));
        return br;
    }
}
