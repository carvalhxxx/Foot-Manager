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
/// paralela (11 = 1ª etapa) e -1 o grupo do rebaixamento. Saves antigos só têm 0 e o mata-mata, e continuam valendo.
/// </summary>
public static class EtapaEstadual
{
    public const int Liga = 0;
    public const int Rebaixamento = -1;
    public const int Copa = 10;

    public static bool EhMataMata(int etapa) => etapa is > Liga and < Copa;

    public static bool EhCopa(int etapa) => etapa > Copa;
}

/// <summary>
/// Um estadual dentro da temporada: fase de liga data a data e, quando ela acaba, o mata-mata, a copa paralela e o
/// grupo do rebaixamento, que correm em paralelo (D-042, D-043). Determinístico: calendário, potes e sorteios saem da seed.
/// </summary>
public sealed class EstadualDaTemporada
{
    private readonly List<JogoEstadual> _disputados = [];
    private readonly Chave _principal;
    private readonly Chave? _copa;
    private readonly ulong _seed;
    private List<string>? _clubesDoRebaixamento;
    private IReadOnlyList<IReadOnlyList<JogoAgendado>> _calendarioRebaixamento = [];

    public EstadualDaTemporada(Estadual definicao, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(definicao);
        Definicao = definicao;
        _seed = seed;
        CalendarioLiga = CalendarioEstadual.Liga(definicao.Liga, new GeradorAleatorio(seed));

        var mataMata = definicao.MataMata?.Etapas ?? [];
        _principal = new Chave(0, mataMata, DatasDaLiga + 1);
        if (definicao.Copa is { } copa)
        {
            var inicio = copa.DaEtapa == 0 ? DatasDaLiga + 1 : DatasDaLiga + 1 + mataMata.Take(copa.DaEtapa).Sum(Pernas);
            _copa = new Chave(EtapaEstadual.Copa, copa.Etapas, inicio);
        }
    }

    public Estadual Definicao { get; }
    public IReadOnlyList<IReadOnlyList<JogoAgendado>> CalendarioLiga { get; }
    public int DatasDaLiga => CalendarioLiga.Count;

    /// <summary>Datas do grupo do rebaixamento (começa logo depois da fase de liga).</summary>
    public int DatasDoRebaixamento
    {
        get
        {
            if (Definicao.GrupoDoRebaixamento is not { } g)
            {
                return 0;
            }

            var n = g.PorGrupo * (Definicao.Liga.TabelaUnica ? 1 : Definicao.Liga.Grupos.Count);
            return (n % 2 == 0 ? n - 1 : n) * g.Turnos;
        }
    }

    /// <summary>Até a última data de qualquer trilha: mata-mata, copa paralela ou grupo do rebaixamento.</summary>
    public int TotalDatas => new[] { DatasDaLiga, _principal.Fim, _copa?.Fim ?? 0, DatasDaLiga + DatasDoRebaixamento }.Max();

    public IReadOnlyList<JogoEstadual> Disputados => _disputados;

    /// <summary>Etapas do mata-mata principal já definidas (a 1ª surge quando a fase de liga acaba).</summary>
    public IReadOnlyList<IReadOnlyList<ConfrontoEstadual>> Etapas => _principal.Etapas;

    /// <summary>Etapas da copa paralela já definidas.</summary>
    public IReadOnlyList<IReadOnlyList<ConfrontoEstadual>> EtapasDaCopa => _copa?.Etapas ?? [];

    /// <summary>Clubes do grupo do rebaixamento (vazio até a fase de liga acabar).</summary>
    public IReadOnlyList<string> ClubesDoRebaixamento => _clubesDoRebaixamento ?? [];

    public bool LigaEncerrada => _disputados.Count(j => j.Etapa == EtapaEstadual.Liga) == CalendarioLiga.Sum(d => d.Count);

    public bool RebaixamentoEncerrado =>
        Definicao.GrupoDoRebaixamento is null
        || (_clubesDoRebaixamento is not null
            && _disputados.Count(j => j.Etapa == EtapaEstadual.Rebaixamento) == _calendarioRebaixamento.Sum(d => d.Count));

    public bool Encerrado =>
        LigaEncerrada && (Definicao.MataMata is null || Campeao is not null) && (_copa is null || CampeaoDaCopa is not null)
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
    /// Os que caem: os últimos do grupo do rebaixamento ou, sem ele, os últimos da campanha na fase de liga.
    /// Só depois que a fase que decide acaba.
    /// </summary>
    public IReadOnlyList<string> Rebaixados
    {
        get
        {
            if (Definicao.GrupoDoRebaixamento is null)
            {
                return LigaEncerrada ? [.. TabelaGeral().TakeLast(Definicao.Rebaixados).Select(l => l.ClubeId)] : [];
            }

            return LigaEncerrada && RebaixamentoEncerrado
                ? [.. TabelaDoRebaixamento().TakeLast(Definicao.Rebaixados).Select(l => l.ClubeId)]
                : [];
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

    /// <summary>Tabela do grupo do rebaixamento: só os jogos dele, sem os pontos da fase de liga.</summary>
    public IReadOnlyList<LinhaTabela> TabelaDoRebaixamento() =>
        _clubesDoRebaixamento is null
            ? []
            : Classificacao.Calcular(_clubesDoRebaixamento,
                _disputados.Where(j => j.Etapa == EtapaEstadual.Rebaixamento).Select(j => j.Placar), _seed);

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
        EtapaEstadual.Rebaixamento => Definicao.GrupoDoRebaixamento!.Nome,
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
        EtapaEstadual.EhMataMata(etapa) ? _principal : EtapaEstadual.EhCopa(etapa) ? _copa : null;

    private static int Pernas(EtapaMataMata etapa) => etapa.IdaEVolta ? 2 : 1;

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

        var campanha = TabelaGeral().Select((l, i) => (l.ClubeId, i)).ToDictionary(x => x.ClubeId, x => x.i, StringComparer.Ordinal);
        if (Definicao.MataMata is { } mataMata)
        {
            Montar(_principal, campanha, () => PrimeirosConfrontos(mataMata));
        }

        if (_copa is not null)
        {
            Montar(_copa, campanha, () => PrimeirosDaCopa(Definicao.Copa!));
        }
    }

    private void MontarRebaixamento(GrupoDeRebaixamento grupo)
    {
        var clubes = Tabelas().SelectMany(t => t.TakeLast(grupo.PorGrupo)).Select(l => l.ClubeId).ToList();
        var datas = CalendarioEstadual.TodosContraTodos(clubes, new GeradorAleatorio(_seed ^ GeradorDeMundo.HashEstavel("rebaixamento")));
        if (grupo.Turnos == 2)
        {
            datas = [.. datas, .. datas.Select(d => d.Select(j => (j.V, j.M)).ToList())];
        }

        _clubesDoRebaixamento = clubes;
        _calendarioRebaixamento = [.. datas.Select((d, i) =>
            (IReadOnlyList<JogoAgendado>)[.. d.Select(j => new JogoAgendado(DatasDaLiga + 1 + i, j.M, j.V))])];
    }

    /// <summary>Monta as próximas etapas de uma chave quando a anterior termina (ou a 1ª, quando seus clubes já são conhecidos).</summary>
    private void Montar(Chave chave, Dictionary<string, int> campanha, Func<List<(string, string)>?> primeiros)
    {
        while (chave.Etapas.Count < chave.Regras.Count)
        {
            List<(string, string)> pares;
            if (chave.Etapas.Count == 0)
            {
                if (primeiros() is not { } p)
                {
                    return;
                }

                pares = p;
            }
            else
            {
                var anteriores = chave.Etapas[^1];
                if (anteriores.Any(c => c.Vencedor is null))
                {
                    return;
                }

                pares = [.. anteriores.Chunk(2).Select(p => (p[0].Vencedor!, p[1].Vencedor!))];
            }

            var etapa = chave.Deslocamento + chave.Etapas.Count + 1;
            var regra = chave.Regras[chave.Etapas.Count];
            if (regra.Sorteio)
            {
                var sorteados = CalendarioEstadual.Embaralhar(pares.SelectMany(p => new[] { p.Item1, p.Item2 }),
                    new GeradorAleatorio(_seed ^ GeradorDeMundo.HashEstavel($"sorteio/{etapa}")));
                pares = [.. sorteados.Chunk(2).Select(p => (p[0], p[1]))];
            }

            chave.Etapas.Add([.. pares.Select((p, i) =>
            {
                var (melhor, pior) = campanha[p.Item1] <= campanha[p.Item2] ? (p.Item1, p.Item2) : (p.Item2, p.Item1);
                return new ConfrontoEstadual(etapa, i, melhor, pior, regra);
            })]);
        }
    }

    /// <summary>Confrontos da 1ª etapa, na ordem da chave (vencedores de pares vizinhos se enfrentam depois).</summary>
    private List<(string, string)> PrimeirosConfrontos(FaseMataMata mataMata)
    {
        var tabelas = Tabelas();
        if (mataMata.Chaveamento == ChaveamentoMataMata.CruzadoPorGrupo)
        {
            var pares = new List<(string, string)>();
            for (var g = 0; g < tabelas.Count; g += 2)
            {
                pares.Add((tabelas[g][0].ClubeId, tabelas[g + 1][1].ClubeId));
                pares.Add((tabelas[g + 1][0].ClubeId, tabelas[g][1].ClubeId));
            }

            return pares;
        }

        if (mataMata.Chaveamento == ChaveamentoMataMata.DentroDoGrupo)
        {
            var (a, b) = (tabelas[0], tabelas[1]);
            return [(a[0].ClubeId, a[3].ClubeId), (b[1].ClubeId, b[2].ClubeId), (b[0].ClubeId, b[3].ClubeId), (a[1].ClubeId, a[2].ClubeId)];
        }

        var classificados = Classificados(mataMata, tabelas);
        var ordem = OrdemDaChave(mataMata.Classificados);
        return [.. ordem.Chunk(2).Select(p => (classificados[p[0] - 1], classificados[p[1] - 1]))];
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
    private List<(string, string)>? PrimeirosDaCopa(CopaParalela copa)
    {
        if (copa.DaEtapa > 0)
        {
            if (_principal.Etapas.Count < copa.DaEtapa || _principal.Etapas[copa.DaEtapa - 1].Any(c => c.Vencedor is null))
            {
                return null;
            }

            var eliminados = _principal.Etapas[copa.DaEtapa - 1].Select(c => c.Vencedor == c.MelhorId ? c.PiorId : c.MelhorId).ToList();
            return [.. eliminados.Chunk(2).Select(p => (p[0], p[1]))];
        }

        var fora = new HashSet<string>(ClubesDoRebaixamento, StringComparer.Ordinal);
        if (Definicao.MataMata is { } mataMata)
        {
            fora.UnionWith(Classificados(mataMata, Tabelas()));
        }

        var clubes = TabelaGeral().Select(l => l.ClubeId).Where(id => !fora.Contains(id)).Take(copa.Clubes).ToList();
        return [.. OrdemDaChave(copa.Clubes).Chunk(2).Select(p => (clubes[p[0] - 1], clubes[p[1] - 1]))];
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

    /// <summary>Um mata-mata (o principal ou a copa paralela): etapas em datas seguidas a partir de <see cref="Inicio"/>.</summary>
    private sealed class Chave(int deslocamento, IReadOnlyList<EtapaMataMata> regras, int inicio)
    {
        public int Deslocamento { get; } = deslocamento;
        public IReadOnlyList<EtapaMataMata> Regras { get; } = regras;
        public int Inicio { get; } = inicio;
        public List<IReadOnlyList<ConfrontoEstadual>> Etapas { get; } = [];

        /// <summary>Última data (ou a anterior ao início, sem etapas).</summary>
        public int Fim => Inicio - 1 + Regras.Sum(Pernas);

        public string? Campeao => Regras.Count > 0 && Etapas.Count == Regras.Count ? Etapas[^1][0].Vencedor : null;

        public (int Etapa, int Perna)? EtapaDaData(int data)
        {
            var resto = data - Inicio + 1;
            for (var e = 0; e < Regras.Count && resto > 0; e++)
            {
                var pernas = Pernas(Regras[e]);
                if (resto <= pernas)
                {
                    return (Deslocamento + e + 1, resto);
                }

                resto -= pernas;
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
