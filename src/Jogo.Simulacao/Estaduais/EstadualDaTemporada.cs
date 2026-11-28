using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Competicoes;
using Jogo.Motor;
using Jogo.Simulacao.Temporadas;

namespace Jogo.Simulacao.Estaduais;

/// <summary>
/// Um jogo do estadual já disputado. Etapa 0 é a fase de liga; 1, 2... as etapas do mata-mata.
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
/// Um estadual dentro da temporada: fase de liga data a data e, quando ela acaba, o mata-mata montado pela campanha
/// (D-042). Determinístico: o calendário e o sorteio dos potes saem da seed.
/// </summary>
public sealed class EstadualDaTemporada
{
    private readonly List<JogoEstadual> _disputados = [];
    private readonly List<List<ConfrontoEstadual>> _etapas = [];
    private readonly ulong _seed;

    public EstadualDaTemporada(Estadual definicao, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(definicao);
        Definicao = definicao;
        _seed = seed;
        CalendarioLiga = CalendarioEstadual.Liga(definicao.Liga, new GeradorAleatorio(seed));
    }

    public Estadual Definicao { get; }
    public IReadOnlyList<IReadOnlyList<JogoAgendado>> CalendarioLiga { get; }
    public int DatasDaLiga => CalendarioLiga.Count;

    /// <summary>Datas da fase de liga mais as do mata-mata (uma por jogo único, duas por ida e volta).</summary>
    public int TotalDatas => DatasDaLiga + (Definicao.MataMata?.Etapas.Sum(e => e.IdaEVolta ? 2 : 1) ?? 0);

    public IReadOnlyList<JogoEstadual> Disputados => _disputados;

    /// <summary>Etapas do mata-mata já definidas (a 1ª surge quando a fase de liga acaba).</summary>
    public IReadOnlyList<IReadOnlyList<ConfrontoEstadual>> Etapas => _etapas;

    public bool LigaEncerrada => _disputados.Count(j => j.Etapa == 0) == CalendarioLiga.Sum(d => d.Count);

    public bool Encerrado => LigaEncerrada && (Definicao.MataMata is null || Campeao is not null);

    /// <summary>Campeão: o da final ou, sem mata-mata, o líder da fase de liga.</summary>
    public string? Campeao =>
        Definicao.MataMata is null
            ? (LigaEncerrada ? TabelaGeral()[0].ClubeId : null)
            : _etapas.Count == Definicao.MataMata.Etapas.Count ? _etapas[^1][0].Vencedor : null;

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

            var final = _etapas[^1][0];
            return final.MelhorId == campeao ? final.PiorId : final.MelhorId;
        }
    }

    /// <summary>Os últimos da campanha na fase de liga (só depois que ela acaba).</summary>
    public IReadOnlyList<string> Rebaixados =>
        LigaEncerrada ? [.. TabelaGeral().TakeLast(Definicao.Rebaixados).Select(l => l.ClubeId)] : [];

    /// <summary>Campanha de todos os clubes na fase de liga, numa tabela só (serve para mando e vantagem).</summary>
    public IReadOnlyList<LinhaTabela> TabelaGeral() =>
        Classificacao.Calcular(Definicao.ClubeIds, _disputados.Where(j => j.Etapa == 0).Select(j => j.Placar), _seed);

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

    /// <summary>Jogos a disputar numa data (1 = primeira). Vazio se o estadual não joga nessa data.</summary>
    public IReadOnlyList<JogoEstadualMarcado> Jogos(int data)
    {
        if (data <= DatasDaLiga)
        {
            return [.. CalendarioLiga[data - 1]
                .Select((j, i) => new JogoEstadualMarcado(0, i, 0, j.MandanteId, j.VisitanteId))
                .Where(j => !_disputados.Exists(d => d.Etapa == 0 && d.Data == data && d.Confronto == j.Confronto))];
        }

        if (EtapaDaData(data) is not { } etapaPerna || etapaPerna.Etapa > _etapas.Count)
        {
            return [];
        }

        var (etapa, perna) = etapaPerna;
        return [.. _etapas[etapa - 1]
            .Where(c => perna == 1 ? c.Primeiro is null : c.Volta is null)
            .Select(c =>
            {
                var (m, v) = c.Mando(perna);
                return new JogoEstadualMarcado(etapa, c.Indice, perna, m, v);
            })];
    }

    /// <summary>Etapa e perna de uma data do mata-mata.</summary>
    public (int Etapa, int Perna)? EtapaDaData(int data)
    {
        var resto = data - DatasDaLiga;
        var etapas = Definicao.MataMata?.Etapas ?? [];
        for (var e = 0; e < etapas.Count && resto > 0; e++)
        {
            var pernas = etapas[e].IdaEVolta ? 2 : 1;
            if (resto <= pernas)
            {
                return (e + 1, resto);
            }

            resto -= pernas;
        }

        return null;
    }

    /// <summary>O jogo marcado, se terminar com este placar, vai para os pênaltis?</summary>
    public bool VaiParaOsPenaltis(JogoEstadualMarcado jogo, int golsMandante, int golsVisitante)
    {
        if (jogo.Etapa == 0)
        {
            return false;
        }

        var confronto = _etapas[jogo.Etapa - 1][jogo.Confronto];
        if (confronto.Regra.Desempate != DesempateMataMata.Penaltis || (confronto.Regra.IdaEVolta && jogo.Perna == 1))
        {
            return false;
        }

        var (melhor, pior) = confronto.Agregado;
        melhor += jogo.MandanteId == confronto.MelhorId ? golsMandante : golsVisitante;
        pior += jogo.MandanteId == confronto.PiorId ? golsMandante : golsVisitante;
        return melhor == pior;
    }

    /// <summary>Registra um jogo; fecha a fase de liga ou a etapa e monta a seguinte quando for a hora.</summary>
    public void Registrar(JogoEstadual jogo)
    {
        ArgumentNullException.ThrowIfNull(jogo);
        var esperado = Jogos(jogo.Data).FirstOrDefault(j => j.Etapa == jogo.Etapa && j.Confronto == jogo.Confronto && j.Perna == jogo.Perna);
        if (esperado is null || esperado.MandanteId != jogo.MandanteId || esperado.VisitanteId != jogo.VisitanteId)
        {
            throw new InvalidOperationException($"O jogo do estadual {Definicao.Id} não bate com o calendário.");
        }

        _disputados.Add(jogo);
        if (jogo.Etapa > 0)
        {
            var confronto = _etapas[jogo.Etapa - 1][jogo.Confronto];
            if (jogo.Perna == 1)
            {
                confronto.Primeiro = jogo;
            }
            else
            {
                confronto.Volta = jogo;
            }
        }

        MontarProximaEtapa();
    }

    private void MontarProximaEtapa()
    {
        var mataMata = Definicao.MataMata;
        if (mataMata is null || !LigaEncerrada || _etapas.Count == mataMata.Etapas.Count)
        {
            return;
        }

        var campanha = TabelaGeral().Select((l, i) => (l.ClubeId, i)).ToDictionary(x => x.ClubeId, x => x.i, StringComparer.Ordinal);
        List<(string, string)> pares;
        if (_etapas.Count == 0)
        {
            pares = PrimeirosConfrontos(mataMata);
        }
        else
        {
            var anteriores = _etapas[^1];
            if (anteriores.Any(c => c.Vencedor is null))
            {
                return;
            }

            pares = [.. anteriores.Chunk(2).Select(p => (p[0].Vencedor!, p[1].Vencedor!))];
        }

        var etapa = _etapas.Count + 1;
        var regra = mataMata.Etapas[etapa - 1];
        _etapas.Add([.. pares.Select((p, i) =>
        {
            var (melhor, pior) = campanha[p.Item1] <= campanha[p.Item2] ? (p.Item1, p.Item2) : (p.Item2, p.Item1);
            return new ConfrontoEstadual(etapa, i, melhor, pior, regra);
        })]);
    }

    /// <summary>Confrontos da 1ª etapa, na ordem da chave (vencedores de pares vizinhos se enfrentam depois).</summary>
    private List<(string, string)> PrimeirosConfrontos(FaseMataMata mataMata)
    {
        if (mataMata.Chaveamento == ChaveamentoMataMata.CruzadoPorGrupo)
        {
            var tabelas = Tabelas();
            var pares = new List<(string, string)>();
            for (var g = 0; g < tabelas.Count; g += 2)
            {
                pares.Add((tabelas[g][0].ClubeId, tabelas[g + 1][1].ClubeId));
                pares.Add((tabelas[g + 1][0].ClubeId, tabelas[g][1].ClubeId));
            }

            return pares;
        }

        var geral = TabelaGeral();
        var ordem = OrdemDaChave(mataMata.Classificados);
        return [.. ordem.Chunk(2).Select(p => (geral[p[0] - 1].ClubeId, geral[p[1] - 1].ClubeId))];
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
}
