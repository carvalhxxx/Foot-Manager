using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Competicoes;
using Jogo.Motor;
using Jogo.Simulacao.Geracao;
using Jogo.Simulacao.Temporadas;

namespace Jogo.Simulacao.Estaduais;

/// <summary>
/// Um jogo do estadual já disputado. Etapa: ver <see cref="EtapaEstadual"/> (0 liga, 1.. mata-mata, 11.. copa, -1 rebaixamento).
/// Perna: 0 na liga, 1 no jogo único ou na ida, 2 na volta. O resultado completo do motor só existe em memória.
/// </summary>
public sealed record JogoEstadual(
    int Etapa, int Confronto, int Perna, int Data, string MandanteId, string VisitanteId,
    int GolsMandante, int GolsVisitante,
    int AmarelosMandante = 0, int AmarelosVisitante = 0, int VermelhosMandante = 0, int VermelhosVisitante = 0,
    int? PenaltisMandante = null, int? PenaltisVisitante = null,
    ResultadoPartida? Resultado = null)
{
    internal PlacarJogo Placar => new(new JogoAgendado(Data, MandanteId, VisitanteId), GolsMandante, GolsVisitante,
        AmarelosMandante, AmarelosVisitante, VermelhosMandante, VermelhosVisitante);
}

/// <summary>Um jogo a disputar numa data do estadual.</summary>
public sealed record JogoEstadualMarcado(int Etapa, int Confronto, int Perna, string MandanteId, string VisitanteId);

/// <summary>
/// Confronto do mata-mata: o de melhor campanha manda o jogo único (ou a volta) e, se a etapa der
/// vantagem, passa com o empate.
/// </summary>
public sealed class ConfrontoEstadual
{
    internal ConfrontoEstadual(int etapa, int indice, string melhor, string pior, EtapaMataMata regra)
    {
        Etapa = etapa;
        Indice = indice;
        MelhorId = melhor;
        PiorId = pior;
        Regra = regra;
    }

    public int Etapa { get; }
    public int Indice { get; }
    public string MelhorId { get; }
    public string PiorId { get; }
    public EtapaMataMata Regra { get; }

    /// <summary>Jogo único (mando do melhor) ou ida (mando do pior).</summary>
    public JogoEstadual? Primeiro { get; internal set; }

    /// <summary>Volta, no mando do melhor (nula no jogo único).</summary>
    public JogoEstadual? Volta { get; internal set; }

    /// <summary>Gols do melhor e do pior somados.</summary>
    public (int Melhor, int Pior) Agregado
    {
        get
        {
            static int Do(JogoEstadual? j, string id) => j is null ? 0 : j.MandanteId == id ? j.GolsMandante : j.GolsVisitante;
            return (Do(Primeiro, MelhorId) + Do(Volta, MelhorId), Do(Primeiro, PiorId) + Do(Volta, PiorId));
        }
    }

    public JogoEstadual? Decisivo => Regra.IdaEVolta ? Volta : Primeiro;

    /// <summary>Quem passou (nulo enquanto o confronto não terminou).</summary>
    public string? Vencedor
    {
        get
        {
            if (Decisivo is not { } decisivo)
            {
                return null;
            }

            var (melhor, pior) = Agregado;
            if (melhor != pior)
            {
                return melhor > pior ? MelhorId : PiorId;
            }

            if (Regra.Desempate == DesempateMataMata.MelhorCampanha)
            {
                return MelhorId;
            }

            var mandanteVenceu = (decisivo.PenaltisMandante ?? 0) > (decisivo.PenaltisVisitante ?? 0);
            return mandanteVenceu ? decisivo.MandanteId : decisivo.VisitanteId;
        }
    }

    /// <summary>Mandante e visitante de cada perna.</summary>
    public (string Mandante, string Visitante) Mando(int perna) =>
        Regra.IdaEVolta && perna == 1 ? (PiorId, MelhorId) : (MelhorId, PiorId);
}



/// <summary>
/// Números de etapa dos jogos do estadual: 0 é a fase de liga, 1 a 9 o mata-mata principal, 11 em diante a copa
/// paralela (11 = 1ª etapa), -1 o grupo do rebaixamento, -2 o rebaixamento em mata-mata e -3 a segunda fase de grupos. Saves antigos só têm 0 e o
/// mata-mata, e continuam valendo.
/// </summary>
public static class EtapaEstadual
{
    public const int Liga = 0;
    public const int Rebaixamento = -1;
    public const int RebaixamentoMataMata = -2;
    public const int SegundaFase = -3;
    public const int Copa = 10;

    public static bool EhMataMata(int etapa) => etapa is > Liga and < Copa;

    public static bool EhCopa(int etapa) => etapa > Copa;
}

/// <summary>
/// Um estadual dentro da temporada: fase de liga data a data e, quando ela acaba, o mata-mata, a copa paralela e o
/// rebaixamento, que correm em paralelo (D-042, D-043, D-044). Determinístico: calendário, potes e sorteios saem da seed.
/// </summary>
public sealed class EstadualDaTemporada
{
    private readonly List<JogoEstadual> _disputados = [];
    private readonly Chave _principal;
    private readonly Chave? _copa;
    private readonly Chave? _rebaixamentoMataMata;
    private readonly ulong _seed;
    private List<string>? _clubesDoRebaixamento;
    private string? _bonus;
    private IReadOnlyList<IReadOnlyList<JogoAgendado>> _calendarioRebaixamento = [];
    private IReadOnlyList<IReadOnlyList<string>>? _gruposDaSegunda;
    private IReadOnlyList<IReadOnlyList<JogoAgendado>> _calendarioSegunda = [];

    public EstadualDaTemporada(Estadual definicao, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(definicao);
        Definicao = definicao;
        _seed = seed;
        CalendarioLiga = CalendarioEstadual.Liga(definicao.Liga, new GeradorAleatorio(seed));

        if (definicao.SegundaFase is { } segunda)
        {
            // Grupos de mesmo tamanho jogando cruzado: uma data por adversário (vezes os turnos).
            DatasDaSegunda = segunda.PorGrupo * segunda.Turnos;
        }

        var mataMata = definicao.MataMata?.Etapas ?? [];
        _principal = new Chave(0, mataMata, Inicios(mataMata, DatasDaLiga + DatasDaSegunda + 1, _ => 0));
        if (definicao.Copa is { } copa)
        {
            var primeira = copa.DaEtapa == 0 ? DatasDaLiga + 1 : _principal.FimDaEtapa(copa.DaEtapa - 1) + 1;
            var reforco = copa.ReforcoDaEtapa > 0 ? _principal.FimDaEtapa(copa.ReforcoDaEtapa - 1) + 1 : 0;
            _copa = new Chave(EtapaEstadual.Copa, copa.Etapas, Inicios(copa.Etapas, primeira, k => k == 1 ? reforco : 0));
        }

        if (definicao.GrupoDoRebaixamento is { MataMata: true } grupo)
        {
            IReadOnlyList<EtapaMataMata> regras = [new(grupo.Nome, grupo.Turnos == 2, DesempateMataMata.Penaltis)];
            _rebaixamentoMataMata = new Chave(EtapaEstadual.RebaixamentoMataMata - 1, regras, [DatasDaLiga + 1]);
        }
    }

    public Estadual Definicao { get; }
    public IReadOnlyList<IReadOnlyList<JogoAgendado>> CalendarioLiga { get; }
    public int DatasDaLiga => CalendarioLiga.Count;

    /// <summary>Datas da segunda fase de grupos (0 se não houver).</summary>
    public int DatasDaSegunda { get; }

    /// <summary>Grupos da segunda fase (vazio até a 1ª fase acabar).</summary>
    public IReadOnlyList<IReadOnlyList<string>> GruposDaSegunda => _gruposDaSegunda ?? [];

    public bool SegundaEncerrada =>
        Definicao.SegundaFase is null
        || (_gruposDaSegunda is not null
            && _disputados.Count(j => j.Etapa == EtapaEstadual.SegundaFase) == _calendarioSegunda.Sum(d => d.Count));

    /// <summary>Datas do rebaixamento (começa logo depois da fase de liga).</summary>
    public int DatasDoRebaixamento
    {
        get
        {
            if (Definicao.GrupoDoRebaixamento is not { } g)
            {
                return 0;
            }

            if (g.MataMata)
            {
                return g.Turnos;
            }

            var n = g.PorGrupo * (Definicao.Liga.TabelaUnica ? 1 : Definicao.Liga.Grupos.Count);
            return (n % 2 == 0 ? n - 1 : n) * g.Turnos;
        }
    }

    /// <summary>Até a última data de qualquer trilha: mata-mata, copa paralela ou rebaixamento.</summary>
    public int TotalDatas => new[] { DatasDaLiga, _principal.Fim, _copa?.Fim ?? 0, DatasDaLiga + DatasDoRebaixamento }.Max();

    public IReadOnlyList<JogoEstadual> Disputados => _disputados;

    /// <summary>Etapas do mata-mata principal já definidas (a 1ª surge quando a fase de liga acaba).</summary>
    public IReadOnlyList<IReadOnlyList<ConfrontoEstadual>> Etapas => _principal.Etapas;

    /// <summary>Etapas da copa paralela já definidas.</summary>
    public IReadOnlyList<IReadOnlyList<ConfrontoEstadual>> EtapasDaCopa => _copa?.Etapas ?? [];

    /// <summary>Confrontos do rebaixamento em mata-mata (vazio se o rebaixamento for em grupo ou ainda não começou).</summary>
    public IReadOnlyList<ConfrontoEstadual> ConfrontosDoRebaixamento =>
        _rebaixamentoMataMata is { Etapas.Count: > 0 } chave ? chave.Etapas[0] : [];

    /// <summary>Quem foi direto à 2ª etapa do mata-mata (folga na 1ª).</summary>
    public IReadOnlyList<string> Folgados => [.. _principal.Folgas.OfType<string>()];

    /// <summary>Clubes do rebaixamento (vazio até a fase de liga acabar).</summary>
    public IReadOnlyList<string> ClubesDoRebaixamento => _clubesDoRebaixamento ?? [];

    public bool LigaEncerrada => _disputados.Count(j => j.Etapa == EtapaEstadual.Liga) == CalendarioLiga.Sum(d => d.Count);

    public bool RebaixamentoEncerrado =>
        Definicao.GrupoDoRebaixamento is null
        || (_clubesDoRebaixamento is not null
            && (_rebaixamentoMataMata is { } chave
                ? chave.Completa
                : _disputados.Count(j => j.Etapa == EtapaEstadual.Rebaixamento) == _calendarioRebaixamento.Sum(d => d.Count)));

    public bool Encerrado =>
        LigaEncerrada && SegundaEncerrada && (Definicao.MataMata is null || Campeao is not null) && (_copa is null || CampeaoDaCopa is not null)
        && RebaixamentoEncerrado;

    /// <summary>Campeão: o da final ou, sem mata-mata, o líder da fase de liga.</summary>
    public string? Campeao =>
        Definicao.MataMata is null ? (LigaEncerrada ? TabelaGeral()[0].ClubeId : null) : _principal.Campeao;

    public string? Vice
    {
        get
        {
            if (Campeao is not { } campeao)
            {
                return null;
            }

            if (Definicao.MataMata is null)
            {
                return TabelaGeral()[1].ClubeId;
            }

            var final = _principal.Etapas[^1][0];
            return final.MelhorId == campeao ? final.PiorId : final.MelhorId;
        }
    }

    /// <summary>Campeão da copa paralela (nulo enquanto ela não acaba ou se não houver).</summary>
    public string? CampeaoDaCopa => _copa?.Campeao;

    /// <summary>
    /// Os que caem: os perdedores do rebaixamento em mata-mata, os últimos do grupo do rebaixamento ou, sem ele,
    /// os últimos da campanha na fase de liga. Só depois que a fase que decide acaba.
    /// </summary>
    public IReadOnlyList<string> Rebaixados
    {
        get
        {
            if (Definicao.GrupoDoRebaixamento is null)
            {
                return LigaEncerrada ? [.. TabelaGeral().TakeLast(Definicao.Rebaixados).Select(l => l.ClubeId)] : [];
            }

            if (!LigaEncerrada || !RebaixamentoEncerrado)
            {
                return [];
            }

            return _rebaixamentoMataMata is { } chave
                ? [.. chave.Etapas[0].Select(c => c.Vencedor == c.MelhorId ? c.PiorId : c.MelhorId)]
                : [.. TabelaDoRebaixamento().TakeLast(Definicao.Rebaixados).Select(l => l.ClubeId)];
        }
    }

    /// <summary>Os que vão à repescagem contra a divisão de baixo (informativo).</summary>
    public IReadOnlyList<string> Repescagem
    {
        get
        {
            if (Definicao.GrupoDoRebaixamento is not { Repescagem: > 0 } g || !LigaEncerrada || !RebaixamentoEncerrado)
            {
                return [];
            }

            var tabela = TabelaDoRebaixamento();
            return [.. tabela.Skip(tabela.Count - g.Rebaixados - g.Repescagem).Take(g.Repescagem).Select(l => l.ClubeId)];
        }
    }

    /// <summary>Campanha de todos os clubes na fase de liga, numa tabela só (serve para mando e vantagem).</summary>
    public IReadOnlyList<LinhaTabela> TabelaGeral() =>
        Classificacao.Calcular(Definicao.ClubeIds, _disputados.Where(j => j.Etapa == EtapaEstadual.Liga).Select(j => j.Placar), _seed);

    /// <summary>
    /// Tabela do grupo do rebaixamento: só os jogos dele, sem os pontos da fase de liga, mais o bônus de saída
    /// de quem tiver direito. Vazia no rebaixamento em mata-mata.
    /// </summary>
    public IReadOnlyList<LinhaTabela> TabelaDoRebaixamento()
    {
        if (_clubesDoRebaixamento is null || _rebaixamentoMataMata is not null)
        {
            return [];
        }

        var tabela = Classificacao.Calcular(_clubesDoRebaixamento,
            _disputados.Where(j => j.Etapa == EtapaEstadual.Rebaixamento).Select(j => j.Placar), _seed);
        if (_bonus is null)
        {
            return tabela;
        }

        var bonus = Definicao.GrupoDoRebaixamento!.BonusAoMelhor;
        return [.. tabela
            .Select(l => l.ClubeId == _bonus ? l with { Bonus = bonus } : l)
            .OrderByDescending(l => l.Pontos)
            .Select((l, i) => l with { Posicao = i + 1 })];
    }

    /// <summary>Tabelas dos grupos da segunda fase: só os jogos dela (vazio até ela começar).</summary>
    public IReadOnlyList<IReadOnlyList<LinhaTabela>> TabelasDaSegunda()
    {
        if (_gruposDaSegunda is null)
        {
            return [];
        }

        var placares = _disputados.Where(j => j.Etapa == EtapaEstadual.SegundaFase).Select(j => j.Placar).ToList();
        var geral = Classificacao.Calcular(_gruposDaSegunda.SelectMany(g => g), placares, _seed);
        return [.. _gruposDaSegunda.Select(g => (IReadOnlyList<LinhaTabela>)[.. geral
            .Where(l => g.Contains(l.ClubeId, StringComparer.Ordinal))
            .Select((l, i) => l with { Posicao = i + 1 })])];
    }

    /// <summary>Tabela de cada grupo (uma só quando a tabela é única), com a posição dentro do grupo.</summary>
    public IReadOnlyList<IReadOnlyList<LinhaTabela>> Tabelas()
    {
        var geral = TabelaGeral();
        if (Definicao.Liga.TabelaUnica)
        {
            return [geral];
        }

        return [.. Definicao.Liga.Grupos.Select(g => (IReadOnlyList<LinhaTabela>)[.. geral
            .Where(l => g.Contains(l.ClubeId, StringComparer.Ordinal))
            .Select((l, i) => l with { Posicao = i + 1 })])];
    }

    /// <summary>Nome da etapa de um jogo.</summary>
    public string NomeDaEtapa(int etapa) => etapa switch
    {
        EtapaEstadual.Liga => Definicao.Liga.Nome,
        EtapaEstadual.SegundaFase => Definicao.SegundaFase!.Nome,
        EtapaEstadual.Rebaixamento or EtapaEstadual.RebaixamentoMataMata => Definicao.GrupoDoRebaixamento!.Nome,
        _ when EtapaEstadual.EhCopa(etapa) => $"{Definicao.Copa!.Nome}: {Definicao.Copa.Etapas[etapa - EtapaEstadual.Copa - 1].Nome}",
        _ => Definicao.MataMata!.Etapas[etapa - 1].Nome,
    };

    /// <summary>A etapa é em campo neutro (sem mando nem bilheteria)?</summary>
    public bool CampoNeutro(int etapa) => ChaveDa(etapa) is { } chave && chave.Regras[etapa - chave.Deslocamento - 1].CampoNeutro;

    /// <summary>
    /// Jogos a disputar numa data (1 = primeira), na ordem: liga, mata-mata, copa paralela, rebaixamento.
    /// Vazio se o estadual não joga nessa data.
    /// </summary>
    public IReadOnlyList<JogoEstadualMarcado> Jogos(int data)
    {
        if (data <= DatasDaLiga)
        {
            return [.. CalendarioLiga[data - 1]
                .Select((j, i) => new JogoEstadualMarcado(EtapaEstadual.Liga, i, 0, j.MandanteId, j.VisitanteId))
                .Where(j => !Disputado(EtapaEstadual.Liga, data, j.Confronto))];
        }

        var jogos = new List<JogoEstadualMarcado>();
        var d2 = data - DatasDaLiga - 1;
        if (d2 < _calendarioSegunda.Count)
        {
            jogos.AddRange(_calendarioSegunda[d2]
                .Select((j, i) => new JogoEstadualMarcado(EtapaEstadual.SegundaFase, i, 0, j.MandanteId, j.VisitanteId))
                .Where(j => !Disputado(EtapaEstadual.SegundaFase, data, j.Confronto)));
        }

        jogos.AddRange(_principal.Jogos(data));
        if (_copa is not null)
        {
            jogos.AddRange(_copa.Jogos(data));
        }

        var r = data - DatasDaLiga - 1;
        if (r < _calendarioRebaixamento.Count)
        {
            jogos.AddRange(_calendarioRebaixamento[r]
                .Select((j, i) => new JogoEstadualMarcado(EtapaEstadual.Rebaixamento, i, 0, j.MandanteId, j.VisitanteId))
                .Where(j => !Disputado(EtapaEstadual.Rebaixamento, data, j.Confronto)));
        }

        if (_rebaixamentoMataMata is not null)
        {
            jogos.AddRange(_rebaixamentoMataMata.Jogos(data));
        }

        return jogos;
    }

    /// <summary>Etapa e perna de uma data do mata-mata principal.</summary>
    public (int Etapa, int Perna)? EtapaDaData(int data) => _principal.EtapaDaData(data);

    /// <summary>O jogo marcado, se terminar com este placar, vai para os pênaltis?</summary>
    public bool VaiParaOsPenaltis(JogoEstadualMarcado jogo, int golsMandante, int golsVisitante)
    {
        ArgumentNullException.ThrowIfNull(jogo);
        if (ChaveDa(jogo.Etapa) is not { } chave)
        {
            return false;
        }

        var confronto = chave.Etapas[jogo.Etapa - chave.Deslocamento - 1][jogo.Confronto];
        if (confronto.Regra.Desempate != DesempateMataMata.Penaltis || (confronto.Regra.IdaEVolta && jogo.Perna == 1))
        {
            return false;
        }

        var (melhor, pior) = confronto.Agregado;
        melhor += jogo.MandanteId == confronto.MelhorId ? golsMandante : golsVisitante;
        pior += jogo.MandanteId == confronto.PiorId ? golsMandante : golsVisitante;
        return melhor == pior;
    }

    /// <summary>Registra um jogo; fecha fases e etapas e monta as seguintes quando for a hora.</summary>
    public void Registrar(JogoEstadual jogo)
    {
        ArgumentNullException.ThrowIfNull(jogo);
        var esperado = Jogos(jogo.Data).FirstOrDefault(j => j.Etapa == jogo.Etapa && j.Confronto == jogo.Confronto && j.Perna == jogo.Perna);
        if (esperado is null || esperado.MandanteId != jogo.MandanteId || esperado.VisitanteId != jogo.VisitanteId)
        {
            throw new InvalidOperationException($"O jogo do estadual {Definicao.Id} não bate com o calendário.");
        }

        _disputados.Add(jogo);
        if (ChaveDa(jogo.Etapa) is { } chave)
        {
            var confronto = chave.Etapas[jogo.Etapa - chave.Deslocamento - 1][jogo.Confronto];
            if (jogo.Perna == 1)
            {
                confronto.Primeiro = jogo;
            }
            else
            {
                confronto.Volta = jogo;
            }
        }

        Avancar();
    }

    private bool Disputado(int etapa, int data, int confronto) =>
        _disputados.Exists(d => d.Etapa == etapa && d.Data == data && d.Confronto == confronto);

    private Chave? ChaveDa(int etapa) =>
        EtapaEstadual.EhMataMata(etapa) ? _principal
        : EtapaEstadual.EhCopa(etapa) ? _copa
        : etapa == EtapaEstadual.RebaixamentoMataMata ? _rebaixamentoMataMata
        : null;

    private static int Pernas(EtapaMataMata etapa) => etapa.IdaEVolta ? 2 : 1;

    /// <summary>Data de início de cada etapa: logo depois da anterior, ou mais tarde se a etapa esperar outra coisa.</summary>
    private static List<int> Inicios(IReadOnlyList<EtapaMataMata> regras, int primeira, Func<int, int> minimo)
    {
        var inicios = new List<int>();
        var data = primeira;
        for (var k = 0; k < regras.Count; k++)
        {
            data = Math.Max(data, minimo(k));
            inicios.Add(data);
            data += Pernas(regras[k]);
        }

        return inicios;
    }

    private void Avancar()
    {
        if (!LigaEncerrada)
        {
            return;
        }

        if (Definicao.GrupoDoRebaixamento is { } grupo && _clubesDoRebaixamento is null)
        {
            MontarRebaixamento(grupo);
        }

        if (Definicao.SegundaFase is { } segunda && _gruposDaSegunda is null)
        {
            MontarSegunda(segunda);
        }

        var campanha = TabelaGeral().Select((l, i) => (l.ClubeId, i)).ToDictionary(x => x.ClubeId, x => x.i, StringComparer.Ordinal);
        if (Definicao.MataMata is { } mataMata && SegundaEncerrada)
        {
            // Com segunda fase, a campanha que vale para mando e vantagem é a dela.
            var campanhaDoMataMata = _gruposDaSegunda is null ? campanha : CampanhaDaSegunda(campanha);
            Montar(_principal, campanhaDoMataMata, k => k == 0 ? PrimeirosConfrontos(mataMata) : Seguintes(_principal, k));
        }

        if (_copa is not null)
        {
            var copa = Definicao.Copa!;
            Montar(_copa, campanha, k => k == 0 ? PrimeirosDaCopa(copa)
                : k == 1 && copa.ReforcoDaEtapa > 0 ? ComReforco(copa, campanha)
                : Seguintes(_copa, k));
        }
    }

    private void MontarSegunda(SegundaFase segunda)
    {
        var grupos = Tabelas().Select(t => (IReadOnlyList<string>)[.. t.Take(segunda.PorGrupo).Select(l => l.ClubeId)]).ToList();
        var fase = new FaseDeLiga(segunda.Nome, segunda.Turnos, grupos, ModoDeLiga.Cruzado);
        var calendario = CalendarioEstadual.Liga(fase, new GeradorAleatorio(_seed ^ GeradorDeMundo.HashEstavel("segunda-fase")));
        _gruposDaSegunda = grupos;
        _calendarioSegunda = [.. calendario.Select((d, i) =>
            (IReadOnlyList<JogoAgendado>)[.. d.Select(j => new JogoAgendado(DatasDaLiga + 1 + i, j.MandanteId, j.VisitanteId))])];
        if (_calendarioSegunda.Count != DatasDaSegunda)
        {
            throw new InvalidOperationException($"Segunda fase do estadual {Definicao.Id} fora das datas previstas.");
        }
    }

    /// <summary>Ordem de campanha para o mata-mata: primeiro a tabela da segunda fase, depois o resto pela 1ª fase.</summary>
    private Dictionary<string, int> CampanhaDaSegunda(Dictionary<string, int> primeira)
    {
        var placares = _disputados.Where(j => j.Etapa == EtapaEstadual.SegundaFase).Select(j => j.Placar).ToList();
        var segunda = Classificacao.Calcular(_gruposDaSegunda!.SelectMany(g => g), placares, _seed).Select(l => l.ClubeId).ToList();
        var ordem = segunda.Concat(primeira.OrderBy(x => x.Value).Select(x => x.Key).Where(id => !segunda.Contains(id)));
        return ordem.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i, StringComparer.Ordinal);
    }

    private void MontarRebaixamento(GrupoDeRebaixamento grupo)
    {
        var tabelas = Tabelas();
        var clubes = tabelas.SelectMany(t => t.TakeLast(grupo.PorGrupo)).Select(l => l.ClubeId).ToList();
        _clubesDoRebaixamento = clubes;

        if (_rebaixamentoMataMata is { } chave)
        {
            // Torneio da Morte: o melhor da faixa de um grupo pega o pior da faixa do outro (5º do A × 6º do B...).
            var (a, b) = (tabelas[0].TakeLast(grupo.PorGrupo).ToList(), tabelas[1].TakeLast(grupo.PorGrupo).ToList());
            var pares = Enumerable.Range(0, grupo.PorGrupo)
                .Select(i => (a[i].ClubeId, (string?)b[grupo.PorGrupo - 1 - i].ClubeId)).ToList();
            var campanha = TabelaGeral().Select((l, i) => (l.ClubeId, i)).ToDictionary(x => x.ClubeId, x => x.i, StringComparer.Ordinal);
            Montar(chave, campanha, k => k == 0 ? pares : null);
            return;
        }

        if (grupo.BonusAoMelhor > 0)
        {
            var geral = TabelaGeral().Select(l => l.ClubeId).ToList();
            _bonus = tabelas.Select(t => t[t.Count - grupo.PorGrupo].ClubeId).OrderBy(geral.IndexOf).First();
        }

        var datas = CalendarioEstadual.TodosContraTodos(clubes, new GeradorAleatorio(_seed ^ GeradorDeMundo.HashEstavel("rebaixamento")));
        if (grupo.Turnos == 2)
        {
            datas = [.. datas, .. datas.Select(d => d.Select(j => (j.V, j.M)).ToList())];
        }

        _calendarioRebaixamento = [.. datas.Select((d, i) =>
            (IReadOnlyList<JogoAgendado>)[.. d.Select(j => new JogoAgendado(DatasDaLiga + 1 + i, j.M, j.V))])];
    }

    /// <summary>
    /// Monta as próximas etapas de uma chave. <paramref name="paresDa"/> dá os pares da etapa k (nulo se ainda não
    /// dá para saber); um par sem o segundo clube é folga, e o primeiro passa direto.
    /// </summary>
    private void Montar(Chave chave, Dictionary<string, int> campanha, Func<int, List<(string, string?)>?> paresDa)
    {
        while (chave.Etapas.Count < chave.Regras.Count)
        {
            var k = chave.Etapas.Count;
            if (paresDa(k) is not { } pares)
            {
                return;
            }

            var etapa = chave.Deslocamento + k + 1;
            var regra = chave.Regras[k];
            if (regra.Sorteio)
            {
                var sorteados = CalendarioEstadual.Embaralhar(pares.SelectMany(p => new[] { p.Item1, p.Item2! }),
                    new GeradorAleatorio(_seed ^ GeradorDeMundo.HashEstavel($"sorteio/{etapa}")));
                pares = [.. sorteados.Chunk(2).Select(p => (p[0], (string?)p[1]))];
            }

            if (k == 0)
            {
                chave.Folgas.AddRange(pares.Select(p => p.Item2 is null ? p.Item1 : null));
            }

            chave.Etapas.Add([.. pares.Where(p => p.Item2 is not null).Select((p, i) =>
            {
                var (melhor, pior) = campanha[p.Item1] <= campanha[p.Item2!] ? (p.Item1, p.Item2!) : (p.Item2!, p.Item1);
                return new ConfrontoEstadual(etapa, i, melhor, pior, regra);
            })]);
        }
    }

    /// <summary>Pares da etapa k (k ≥ 1): vencedores de pares vizinhos da etapa anterior, com as folgas no lugar delas.</summary>
    private static List<(string, string?)>? Seguintes(Chave chave, int k)
    {
        var anteriores = chave.Etapas[k - 1];
        if (anteriores.Any(c => c.Vencedor is null))
        {
            return null;
        }

        var vencedores = new List<string>();
        if (k == 1 && chave.Folgas.Count > 0)
        {
            var proximo = 0;
            vencedores.AddRange(chave.Folgas.Select(f => f ?? anteriores[proximo++].Vencedor!));
        }
        else
        {
            vencedores.AddRange(anteriores.Select(c => c.Vencedor!));
        }

        return [.. vencedores.Chunk(2).Select(p => (p[0], (string?)p[1]))];
    }

    /// <summary>
    /// 2ª etapa da copa com reforço: os eliminados da etapa indicada do principal entram contra os vencedores da
    /// 1ª etapa da copa, o de melhor campanha de um lado contra o de pior campanha do outro.
    /// </summary>
    private List<(string, string?)>? ComReforco(CopaParalela copa, Dictionary<string, int> campanha)
    {
        if (_copa!.Etapas[0].Any(c => c.Vencedor is null) || _principal.Etapas.Count < copa.ReforcoDaEtapa
            || _principal.Etapas[copa.ReforcoDaEtapa - 1].Any(c => c.Vencedor is null))
        {
            return null;
        }

        var reforco = _principal.Etapas[copa.ReforcoDaEtapa - 1]
            .Select(c => c.Vencedor == c.MelhorId ? c.PiorId : c.MelhorId).OrderBy(id => campanha[id]).ToList();
        var vencedores = _copa.Etapas[0].Select(c => c.Vencedor!).OrderByDescending(id => campanha[id]).ToList();
        return [.. reforco.Zip(vencedores, (a, b) => (a, (string?)b))];
    }

    /// <summary>Confrontos da 1ª etapa, na ordem da chave (vencedores de pares vizinhos se enfrentam depois).</summary>
    private List<(string, string?)> PrimeirosConfrontos(FaseMataMata mataMata)
    {
        var tabelas = _gruposDaSegunda is null ? Tabelas() : TabelasDaSegunda();
        if (mataMata.Chaveamento == ChaveamentoMataMata.CruzadoPorGrupo)
        {
            var pares = new List<(string, string?)>();
            for (var g = 0; g < tabelas.Count; g += 2)
            {
                pares.Add((tabelas[g][0].ClubeId, tabelas[g + 1][1].ClubeId));
                pares.Add((tabelas[g + 1][0].ClubeId, tabelas[g][1].ClubeId));
            }

            return pares;
        }

        if (mataMata.Chaveamento is ChaveamentoMataMata.DentroDoGrupo or ChaveamentoMataMata.DentroDoGrupoAteASemi)
        {
            var (a, b) = (tabelas[0], tabelas[1]);
            if (mataMata.Chaveamento == ChaveamentoMataMata.DentroDoGrupo)
            {
                return [(a[0].ClubeId, a[3].ClubeId), (b[1].ClubeId, b[2].ClubeId), (b[0].ClubeId, b[3].ClubeId), (a[1].ClubeId, a[2].ClubeId)];
            }

            // Só no grupo: 1º × último classificado, 2º × penúltimo... em cada grupo, um grupo depois do outro.
            var porGrupo = mataMata.Classificados / 2;
            return [.. tabelas.SelectMany(t => Enumerable.Range(0, porGrupo / 2)
                .Select(i => (t[i].ClubeId, (string?)t[porGrupo - 1 - i].ClubeId)))];
        }

        // Com folgas, as posições além dos classificados ficam vazias e o adversário delas passa direto.
        var classificados = Classificados(mataMata, tabelas);
        return [.. OrdemDaChave(mataMata.Chave).Chunk(2)
            .Select(p => (classificados[p[0] - 1], p[1] <= classificados.Count ? classificados[p[1] - 1] : null))];
    }

    /// <summary>Os classificados ao mata-mata, do melhor para o pior na campanha geral.</summary>
    private List<string> Classificados(FaseMataMata mataMata, IReadOnlyList<IReadOnlyList<LinhaTabela>> tabelas)
    {
        var geral = TabelaGeral().Select(l => l.ClubeId).ToList();
        HashSet<string> escolhidos;
        if (mataMata.Selecao == SelecaoDoMataMata.LideresEMelhoresSegundos)
        {
            var lideres = tabelas.Select(t => t[0].ClubeId).ToList();
            var segundos = tabelas.Select(t => t[1].ClubeId).OrderBy(geral.IndexOf).Take(mataMata.Classificados - lideres.Count);
            escolhidos = [.. lideres, .. segundos];
        }
        else
        {
            var porGrupo = mataMata.Classificados / tabelas.Count;
            escolhidos = [.. tabelas.SelectMany(t => t.Take(porGrupo)).Select(l => l.ClubeId)];
        }

        return [.. geral.Where(escolhidos.Contains)];
    }

    /// <summary>1ª etapa da copa paralela: eliminados de uma etapa do mata-mata, ou os melhores fora dele.</summary>
    private List<(string, string?)>? PrimeirosDaCopa(CopaParalela copa)
    {
        if (copa.DaEtapa > 0)
        {
            if (_principal.Etapas.Count < copa.DaEtapa || _principal.Etapas[copa.DaEtapa - 1].Any(c => c.Vencedor is null))
            {
                return null;
            }

            var eliminados = _principal.Etapas[copa.DaEtapa - 1].Select(c => c.Vencedor == c.MelhorId ? c.PiorId : c.MelhorId).ToList();
            return [.. eliminados.Chunk(2).Select(p => (p[0], (string?)p[1]))];
        }

        var fora = new HashSet<string>(ClubesDoRebaixamento, StringComparer.Ordinal);
        if (Definicao.MataMata is { } mataMata)
        {
            fora.UnionWith(Classificados(mataMata, Tabelas()));
        }

        var clubes = TabelaGeral().Select(l => l.ClubeId).Where(id => !fora.Contains(id)).Take(copa.Clubes).ToList();
        return [.. OrdemDaChave(copa.Clubes).Chunk(2).Select(p => (clubes[p[0] - 1], (string?)clubes[p[1] - 1]))];
    }

    /// <summary>Ordem clássica da chave: 1, 8, 4, 5, 2, 7, 3, 6 (para 8), com 1 e 2 só se cruzando na final.</summary>
    public static IReadOnlyList<int> OrdemDaChave(int classificados)
    {
        var ordem = new List<int> { 1, 2 };
        while (ordem.Count < classificados)
        {
            var n = ordem.Count * 2;
            ordem = [.. ordem.SelectMany(s => new[] { s, n + 1 - s })];
        }

        return ordem;
    }

    /// <summary>Um mata-mata (o principal, a copa paralela ou o do rebaixamento), cada etapa a partir da sua data.</summary>
    private sealed class Chave(int deslocamento, IReadOnlyList<EtapaMataMata> regras, IReadOnlyList<int> inicios)
    {
        public int Deslocamento { get; } = deslocamento;
        public IReadOnlyList<EtapaMataMata> Regras { get; } = regras;
        public IReadOnlyList<int> Inicios { get; } = inicios;
        public List<IReadOnlyList<ConfrontoEstadual>> Etapas { get; } = [];

        /// <summary>Folgas da 1ª etapa, por par da chave: o clube que passou direto, ou nulo onde houve jogo.</summary>
        public List<string?> Folgas { get; } = [];

        /// <summary>Última data (0 sem etapas).</summary>
        public int Fim => Regras.Count == 0 ? 0 : FimDaEtapa(Regras.Count - 1);

        public bool Completa => Regras.Count > 0 && Etapas.Count == Regras.Count && Etapas[^1].All(c => c.Vencedor is not null);

        public string? Campeao => Regras.Count > 0 && Etapas.Count == Regras.Count && Etapas[^1].Count == 1 ? Etapas[^1][0].Vencedor : null;

        public int FimDaEtapa(int k) => Inicios[k] + Pernas(Regras[k]) - 1;

        public (int Etapa, int Perna)? EtapaDaData(int data)
        {
            for (var e = 0; e < Regras.Count; e++)
            {
                if (data >= Inicios[e] && data <= FimDaEtapa(e))
                {
                    return (Deslocamento + e + 1, data - Inicios[e] + 1);
                }
            }

            return null;
        }

        public List<JogoEstadualMarcado> Jogos(int data)
        {
            if (EtapaDaData(data) is not { } etapaPerna || etapaPerna.Etapa - Deslocamento > Etapas.Count)
            {
                return [];
            }

            var (etapa, perna) = etapaPerna;
            return [.. Etapas[etapa - Deslocamento - 1]
                .Where(c => perna == 1 ? c.Primeiro is null : c.Volta is null)
                .Select(c =>
                {
                    var (m, v) = c.Mando(perna);
                    return new JogoEstadualMarcado(etapa, c.Indice, perna, m, v);
                })];
        }
    }
}
