using Jogo.Dominio;
using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Clubes;
using Jogo.Dominio.Competicoes;
using Jogo.Dominio.Jogadores;
using Jogo.Motor;
using Jogo.Simulacao.Financas;
using Jogo.Simulacao.Geracao;
using Jogo.Simulacao.Ia;

namespace Jogo.Simulacao.Temporadas;

/// <summary>Um jogo disputado: placar (para a tabela) e o resultado completo do motor (eventos, estatísticas).</summary>
public sealed record JogoDisputado(PlacarJogo Placar, ResultadoPartida Resultado);

/// <summary>Um jogo de estadual já disputado, com o estadual a que pertence.</summary>
public sealed record JogoEstadualDisputado(string EstadualId, Estaduais.JogoEstadual Jogo);

/// <summary>
/// Os jogos de uma rodada, por divisão, e os da Copa do Brasil que vieram logo depois (meio de semana).
/// Numa data de estaduais (antes do Brasileirão), DataEstadual vem preenchida, a rodada é 0
/// e os jogos estão em JogosEstaduais.
/// </summary>
public sealed record RelatorioRodada(
    int Rodada,
    IReadOnlyDictionary<string, IReadOnlyList<JogoDisputado>> JogosPorDivisao,
    IReadOnlyList<Copas.JogoCopa>? JogosDaCopa = null,
    int? DataEstadual = null,
    IReadOnlyList<JogoEstadualDisputado>? JogosEstaduais = null)
{
    public IReadOnlyList<Copas.JogoCopa> JogosDaCopa { get; } = JogosDaCopa ?? [];
    public IReadOnlyList<JogoEstadualDisputado> JogosEstaduais { get; } = JogosEstaduais ?? [];
}

/// <summary>
/// Um confronto do playoff de acesso (ida e volta). Gols somados nos dois jogos; empate no agregado
/// classifica o melhor colocado na fase de pontos corridos (D-035). Vencedor nulo enquanto não acabou.
/// </summary>
public sealed record ConfrontoPlayoff(
    string MelhorId, int MelhorPosicao, string PiorId, int PiorPosicao,
    PlacarJogo? Ida, PlacarJogo? Volta, string? VencedorId)
{
    public int GolsMelhor => (Ida?.GolsVisitante ?? 0) + (Volta?.GolsMandante ?? 0);
    public int GolsPior => (Ida?.GolsMandante ?? 0) + (Volta?.GolsVisitante ?? 0);
}

/// <summary>Um goleador da competição.</summary>
public sealed record Artilheiro(int JogadorId, string ClubeId, int Gols, int Jogos);

/// <summary>Uma divisão dentro da temporada: calendário e jogos já disputados.</summary>
public sealed class CompeticaoDaTemporada
{
    private readonly List<JogoDisputado> _disputados = [];
    private readonly List<IReadOnlyList<JogoAgendado>> _calendario;

    internal CompeticaoDaTemporada(Divisao divisao, IReadOnlyList<IReadOnlyList<JogoAgendado>> calendario)
    {
        Divisao = divisao;
        _calendario = [.. calendario];
        RodadasRegulares = calendario.Count;
    }

    public Divisao Divisao { get; }

    /// <summary>Rodadas de pontos corridos e, depois de terminadas, as do playoff (se houver).</summary>
    public IReadOnlyList<IReadOnlyList<JogoAgendado>> Calendario => _calendario;

    /// <summary>Rodadas da fase de pontos corridos (as que contam para a tabela).</summary>
    public int RodadasRegulares { get; }

    /// <summary>Rodadas extras de playoff (2 na B), quadrangulares + final (8 na C) ou mata-mata (6 na D).</summary>
    public int RodadasDePlayoff => Divisao.FormatoQuadrangular ? 8 : Divisao.FormatoGruposMataMata ? 6 : Divisao.TemPlayoff ? 2 : 0;

    public IReadOnlyList<JogoDisputado> Disputados => _disputados;

    /// <summary>Os confrontos do playoff já foram definidos (a fase de pontos corridos acabou).</summary>
    public bool PlayoffDefinido => _calendario.Count > RodadasRegulares;

    internal void Registrar(JogoDisputado jogo) => _disputados.Add(jogo);

    internal void AdicionarRodada(IReadOnlyList<JogoAgendado> jogos) => _calendario.Add(jogos);
}

/// <summary>
/// Uma temporada de pontos corridos em todas as divisões do mundo, rodada a rodada.
/// Determinística: mesmo mundo + mesma seed = mesma temporada.
/// </summary>
public sealed class Temporada
{
    private readonly Mundo _mundo;
    private readonly ulong _seed;

    public Temporada(
        Mundo mundo,
        ulong seed,
        RegrasTemporada? regras = null,
        ConfiguracaoMotor? configuracao = null,
        RegrasFinanceiras? financas = null,
        IReadOnlyList<Competicoes.VagaContinental>? vagasContinentais = null)
    {
        ArgumentNullException.ThrowIfNull(mundo);

        _mundo = mundo;
        _seed = seed;
        Regras = regras ?? RegrasTemporada.Padrao;
        RegrasFinanceiras = financas ?? RegrasFinanceiras.Padrao;
        Configuracao = configuracao ?? ConfiguracaoMotor.Padrao;
        Ano = mundo.TemporadaAtual;

        Competicoes = [.. mundo.Divisoes.Select(d =>
        {
            if (d.FormatoGruposMataMata)
            {
                var metade = d.ClubeIds.Count / 2;
                var calA = Temporadas.Calendario.PontosCorridos([.. d.ClubeIds.Take(metade)], new GeradorAleatorio(Semente(d.Id, 0, 1)));
                var calB = Temporadas.Calendario.PontosCorridos([.. d.ClubeIds.Skip(metade)], new GeradorAleatorio(Semente(d.Id, 0, 2)));
                IReadOnlyList<IReadOnlyList<JogoAgendado>> rodadasGrupos = [.. Enumerable.Range(0, calA.Count)
                    .Select(k => (IReadOnlyList<JogoAgendado>)[.. calA[k].Concat(calB[k])])];
                return new CompeticaoDaTemporada(d, rodadasGrupos);
            }

            var completo = Temporadas.Calendario.PontosCorridos(d.ClubeIds, new GeradorAleatorio(Semente(d.Id, 0, 0)));
            IReadOnlyList<IReadOnlyList<JogoAgendado>> rodadas = d.FormatoQuadrangular
                ? [.. completo.Take(d.ClubeIds.Count - 1)]
                : completo;
            return new CompeticaoDaTemporada(d, rodadas);
        })];
        TotalRodadas = Competicoes.Max(c => c.RodadasRegulares + c.RodadasDePlayoff);
        Copa = Copas.CopaDoBrasil.Cabe(mundo.ClubesNacionais.Count())
            ? new Copas.CopaDoBrasil(mundo, _seed ^ GeradorDeMundo.HashEstavel($"{Ano}/copa"))
            : null;
        if (mundo.Divisoes.Count > 0 && mundo.Divisoes[0].ClubeIds.Count >= 16)
        {
            var usarGruposReais2026 = vagasContinentais is null
                && Ano == 2026
                && Simulacao.Competicoes.CatalogoContinental.GruposLibertadores2026
                    .Concat(Simulacao.Competicoes.CatalogoContinental.GruposSulAmericana2026)
                    .SelectMany(g => g)
                    .Where(id => !id.StartsWith("ext-", StringComparison.Ordinal))
                    .All(id => mundo.Clubes.Any(c => c.Id == id));

            if (usarGruposReais2026)
            {
                var gruposLib = Simulacao.Competicoes.CatalogoContinental.GruposLibertadores2026;
                var gruposSula = Simulacao.Competicoes.CatalogoContinental.GruposSulAmericana2026;
                Libertadores = new Simulacao.Competicoes.CompeticaoContinental(
                    Simulacao.Competicoes.TipoContinental.Libertadores, Ano,
                    [.. gruposLib.SelectMany(g => g)],
                    _seed ^ GeradorDeMundo.HashEstavel($"{Ano}/libertadores"),
                    gruposFixos: gruposLib);
                SulAmericana = new Simulacao.Competicoes.CompeticaoContinental(
                    Simulacao.Competicoes.TipoContinental.SulAmericana, Ano,
                    [.. gruposSula.SelectMany(g => g)],
                    _seed ^ GeradorDeMundo.HashEstavel($"{Ano}/sulamericana"),
                    gruposFixos: gruposSula);
            }
            else
            {
                IReadOnlyList<string> brLibGrupos;
                IReadOnlyList<string> brLibPre;
                IReadOnlyList<string> brSula;
                if (vagasContinentais is { Count: > 0 })
                {
                    brLibGrupos = [.. vagasContinentais
                        .Where(v => v.Destino == Simulacao.Competicoes.DestinoContinental.LibertadoresGrupos)
                        .Select(v => v.ClubeId)];
                    brLibPre = [.. vagasContinentais
                        .Where(v => v.Destino == Simulacao.Competicoes.DestinoContinental.LibertadoresPreliminar)
                        .Select(v => v.ClubeId)];
                    brSula = [.. vagasContinentais
                        .Where(v => v.Destino == Simulacao.Competicoes.DestinoContinental.SulAmericana)
                        .Select(v => v.ClubeId)];
                }
                else
                {
                    var serieA = mundo.Divisoes[0].ClubeIds
                        .Select(mundo.Clube)
                        .OrderByDescending(c => c.Reputacao)
                        .ThenBy(c => c.Id, StringComparer.Ordinal)
                        .Select(c => c.Id)
                        .ToArray();
                    brLibGrupos = serieA[..5];
                    brLibPre = serieA[5..7];
                    brSula = serieA[7..13];
                }

                var diretosLib = Simulacao.Competicoes.CompeticaoContinental.MontarParticipantes(
                    Simulacao.Competicoes.TipoContinental.Libertadores, brLibGrupos, total: 28);
                var preLib = Simulacao.Competicoes.CompeticaoContinental.MontarParticipantes(
                    Simulacao.Competicoes.TipoContinental.Libertadores, brLibPre, total: 8, excluir: diretosLib);
                var diretosSula = Simulacao.Competicoes.CompeticaoContinental.MontarParticipantes(
                    Simulacao.Competicoes.TipoContinental.SulAmericana, brSula, total: 28, excluir: diretosLib.Concat(preLib));

                Libertadores = new Simulacao.Competicoes.CompeticaoContinental(
                    Simulacao.Competicoes.TipoContinental.Libertadores, Ano,
                    diretosLib,
                    _seed ^ GeradorDeMundo.HashEstavel($"{Ano}/libertadores"),
                    participantesPre: preLib);
                SulAmericana = new Simulacao.Competicoes.CompeticaoContinental(
                    Simulacao.Competicoes.TipoContinental.SulAmericana, Ano,
                    diretosSula,
                    _seed ^ GeradorDeMundo.HashEstavel($"{Ano}/sulamericana"));
            }
        }
        Estaduais = [.. mundo.Estaduais.Select(e =>
            new Estaduais.EstadualDaTemporada(e, _seed ^ GeradorDeMundo.HashEstavel($"{Ano}/estadual/{e.Id}")))];
        DatasEstaduais = Estaduais.Count == 0 ? 0 : Estaduais.Max(e => e.TotalDatas);
    }

    public int Ano { get; }

    /// <summary>Estaduais da temporada, jogados em datas antes da 1ª rodada do Brasileirão.</summary>
    public IReadOnlyList<Estaduais.EstadualDaTemporada> Estaduais { get; }

    /// <summary>Datas de estaduais (as do estadual mais longo).</summary>
    public int DatasEstaduais { get; }

    /// <summary>Última data de estaduais jogada (0 = nenhuma).</summary>
    public int DataEstadualAtual { get; private set; }

    /// <summary>Ainda há datas de estaduais antes do Brasileirão.</summary>
    public bool EmEstaduais => DataEstadualAtual < DatasEstaduais;

    public Estaduais.EstadualDaTemporada Estadual(string id) =>
        Estaduais.FirstOrDefault(e => e.Definicao.Id == id)
        ?? throw new KeyNotFoundException($"Estadual \"{id}\" não está nesta temporada.");

    /// <summary>Recoloca as datas de estaduais já jogadas (vindas de um save, sem reaplicar pós-jogo nem dinheiro).</summary>
    public void RestaurarEstaduais(int dataAtual, IEnumerable<JogoEstadualDisputado> jogos)
    {
        ArgumentNullException.ThrowIfNull(jogos);
        if (DataEstadualAtual != 0 || Estaduais.Any(e => e.Disputados.Count > 0))
        {
            throw new InvalidOperationException("Só dá para restaurar estaduais recém-criados.");
        }

        if (dataAtual < 0 || dataAtual > DatasEstaduais)
        {
            throw new ArgumentOutOfRangeException(nameof(dataAtual), dataAtual, "Data fora do calendário dos estaduais.");
        }

        foreach (var j in jogos.OrderBy(j => j.Jogo.Data).ThenBy(j => j.EstadualId, StringComparer.Ordinal).ThenBy(j => j.Jogo.Etapa).ThenBy(j => j.Jogo.Confronto))
        {
            if (j.Jogo.Data > dataAtual)
            {
                throw new InvalidOperationException("Há jogo de estadual depois da data salva.");
            }

            Estadual(j.EstadualId).Registrar(j.Jogo);
        }

        foreach (var estadual in Estaduais)
        {
            // Jogos(d) só lista o que falta jogar: até a data salva, nada pode faltar.
            if (Enumerable.Range(1, Math.Min(dataAtual, estadual.TotalDatas)).Any(d => estadual.Jogos(d).Count > 0))
            {
                throw new InvalidOperationException($"Faltam jogos do {estadual.Definicao.Nome} no save.");
            }
        }

        DataEstadualAtual = dataAtual;
    }

    /// <summary>Relatório de uma data de estaduais já jogada.</summary>
    public RelatorioRodada? RelatorioDaDataEstadual(int data)
    {
        var jogos = Estaduais
            .SelectMany(e => e.Disputados.Where(j => j.Data == data).Select(j => new JogoEstadualDisputado(e.Definicao.Id, j)))
            .ToArray();
        return jogos.Length == 0 ? null : new RelatorioRodada(0, new Dictionary<string, IReadOnlyList<JogoDisputado>>(), null, data, jogos);
    }
    public RegrasTemporada Regras { get; }
    public RegrasFinanceiras RegrasFinanceiras { get; }
    public ConfiguracaoMotor Configuracao { get; }
    public IReadOnlyList<CompeticaoDaTemporada> Competicoes { get; }

    /// <summary>Última rodada jogada (0 = nenhuma).</summary>
    public int RodadaAtual { get; private set; }

    public int TotalRodadas { get; }

    /// <summary>Copa do Brasil da temporada (nula em mundos pequenos demais, como alguns de teste).</summary>
    public Copas.CopaDoBrasil? Copa { get; }

    /// <summary>Copa Libertadores da temporada (nula em mundos pequenos demais).</summary>
    public Competicoes.CompeticaoContinental? Libertadores { get; }

    /// <summary>Copa Sul-Americana da temporada (nula em mundos pequenos demais).</summary>
    public Competicoes.CompeticaoContinental? SulAmericana { get; }

    /// <summary>Etapa da Copa do Brasil pendente depois da rodada atual do Brasileirão (nula se não houver).</summary>
    public (Copas.FaseCopa Fase, int Perna)? CopaPendente =>
        Copa is not null && !EmEstaduais && RodadaAtual > 0
        && Copas.CopaDoBrasil.EtapaDepoisDa(RodadaAtual) is { } etapa
        && Copa.Jogos(etapa.Fase, etapa.Perna).Count > 0
            ? etapa
            : null;

    /// <summary>Etapa continental (Libertadores/Sul-Americana) pendente depois da rodada atual do Brasileirão.</summary>
    public (Competicoes.FaseContinental Fase, int Perna)? ContinentalPendente =>
        !EmEstaduais && CopaPendente is null && RodadaAtual > 0
        && Simulacao.Competicoes.CompeticaoContinental.EtapaDepoisDa(RodadaAtual) is { } etapa
        && ((Libertadores?.Jogos(etapa.Fase, etapa.Perna).Count ?? 0) > 0
            || (SulAmericana?.Jogos(etapa.Fase, etapa.Perna).Count ?? 0) > 0)
            ? etapa
            : null;

    /// <summary>Recoloca os jogos da Copa vindos de um save (sem reaplicar pós-jogo nem dinheiro).</summary>
    public void RestaurarCopa(IEnumerable<Copas.JogoCopa> jogos)
    {
        ArgumentNullException.ThrowIfNull(jogos);
        foreach (var jogo in jogos.OrderBy(j => j.Rodada).ThenBy(j => j.Confronto))
        {
            (Copa ?? throw new InvalidOperationException("Esta temporada não tem Copa do Brasil.")).Registrar(jogo);
        }
    }

    /// <summary>Recoloca os jogos das competições continentais vindos de um save.</summary>
    public void RestaurarContinentais(
        IEnumerable<Competicoes.JogoContinental> libertadores,
        IEnumerable<Competicoes.JogoContinental> sulAmericana)
    {
        ArgumentNullException.ThrowIfNull(libertadores);
        ArgumentNullException.ThrowIfNull(sulAmericana);
        foreach (var j in libertadores.OrderBy(j => j.Rodada).ThenBy(j => j.Confronto))
        {
            Libertadores?.Registrar(j);
            SincronizarContinentais();
        }

        foreach (var j in sulAmericana.OrderBy(j => j.Rodada).ThenBy(j => j.Confronto))
        {
            SulAmericana?.Registrar(j);
            SincronizarContinentais();
        }
    }

    private void SincronizarContinentais()
    {
        if (Libertadores is null || SulAmericana is null)
        {
            return;
        }

        if (Libertadores.PerdedoresPre.Count > 0)
        {
            SulAmericana.ReceberDaPreLibertadores(Libertadores.PerdedoresPre);
        }

        if (Libertadores.GruposEncerrados && SulAmericana.GruposEncerrados)
        {
            SulAmericana.DefinirPlayoffSula(Libertadores.TerceirosDosGrupos);
        }
    }
    public bool Encerrada => !EmEstaduais && CopaPendente is null && ContinentalPendente is null && RodadaAtual >= TotalRodadas;

    /// <summary>
    /// Recoloca as rodadas já disputadas (vindas de um save). O calendário é recalculado pela seed,
    /// então cada jogo precisa existir nele; se não bater, o save é de outro mundo ou foi corrompido.
    /// </summary>
    public void Restaurar(int rodadaAtual, IEnumerable<(string DivisaoId, JogoDisputado Jogo)> disputados)
    {
        ArgumentNullException.ThrowIfNull(disputados);
        if (RodadaAtual != 0 || EmAndamento is not null || Competicoes.Any(c => c.Disputados.Count > 0))
        {
            throw new InvalidOperationException("Só dá para restaurar uma temporada recém-criada.");
        }

        if (rodadaAtual < 0 || rodadaAtual > TotalRodadas)
        {
            throw new ArgumentOutOfRangeException(nameof(rodadaAtual), rodadaAtual, "Rodada fora do calendário.");
        }

        var ordenados = disputados.OrderBy(d => d.Jogo.Placar.Jogo.Rodada).ToArray();
        foreach (var (divisaoId, jogo) in ordenados)
        {
            var competicao = Competicao(divisaoId);
            if (jogo.Placar.Jogo.Rodada > competicao.RodadasRegulares)
            {
                DefinirPlayoffSePronto(competicao);
            }

            var agendado = jogo.Placar.Jogo;
            if (agendado.Rodada > rodadaAtual || agendado.Rodada > competicao.Calendario.Count
                || !competicao.Calendario[agendado.Rodada - 1].Contains(agendado))
            {
                throw new InvalidOperationException(
                    $"O jogo {agendado.MandanteId} x {agendado.VisitanteId} (rodada {agendado.Rodada}) não bate com o calendário.");
            }

            competicao.Registrar(jogo);
        }

        foreach (var competicao in Competicoes)
        {
            if (rodadaAtual >= competicao.RodadasRegulares)
            {
                DefinirPlayoffSePronto(competicao);
            }

            var esperados = competicao.Calendario.Take(rodadaAtual).Sum(r => r.Count);
            if (competicao.Disputados.Count != esperados)
            {
                throw new InvalidOperationException($"Faltam jogos de {competicao.Divisao.Nome} no save.");
            }
        }

        RodadaAtual = rodadaAtual;
    }

    /// <summary>Fração dos pontos do clube nos últimos 5 jogos antes da rodada (0,5 se ainda não jogou).</summary>
    private static double AproveitamentoRecente(CompeticaoDaTemporada competicao, string clubeId, int rodada)
    {
        var ultimos = competicao.Disputados
            .Where(d => d.Placar.Jogo.Rodada < rodada && (d.Placar.Jogo.MandanteId == clubeId || d.Placar.Jogo.VisitanteId == clubeId))
            .TakeLast(5)
            .ToArray();
        if (ultimos.Length == 0)
        {
            return 0.5;
        }

        var pontos = ultimos.Sum(d =>
        {
            var (pro, contra) = d.Placar.Jogo.MandanteId == clubeId
                ? (d.Placar.GolsMandante, d.Placar.GolsVisitante)
                : (d.Placar.GolsVisitante, d.Placar.GolsMandante);
            return pro > contra ? 3 : pro == contra ? 1 : 0;
        });
        return pontos / (3.0 * ultimos.Length);
    }

    /// <summary>Relatório de uma rodada já disputada, montado a partir dos jogos registrados.</summary>
    public RelatorioRodada? RelatorioDaRodada(int rodada)
    {
        var jogos = Competicoes
            .Select(c => (c.Divisao.Id, Jogos: c.Disputados.Where(j => j.Placar.Jogo.Rodada == rodada).ToArray()))
            .Where(x => x.Jogos.Length > 0)
            .ToDictionary(x => x.Id, x => (IReadOnlyList<JogoDisputado>)x.Jogos, StringComparer.Ordinal);
        var daCopa = Copa?.Disputados.Where(j => j.Rodada == rodada).ToArray() ?? [];
        return jogos.Count == 0 && daCopa.Length == 0 ? null : new RelatorioRodada(rodada, jogos, daCopa);
    }

    public CompeticaoDaTemporada Competicao(string divisaoId) =>
        Competicoes.FirstOrDefault(c => c.Divisao.Id == divisaoId)
        ?? throw new KeyNotFoundException($"Divisão \"{divisaoId}\" não está nesta temporada.");

    public IReadOnlyList<LinhaTabela> Tabela(string divisaoId)
    {
        var competicao = Competicao(divisaoId);
        return Classificacao.Calcular(competicao.Divisao.ClubeIds,
            competicao.Disputados.Where(j => j.Placar.Jogo.Rodada <= competicao.RodadasRegulares).Select(j => j.Placar), _seed);
    }

    /// <summary>
    /// Confrontos do playoff de acesso da divisão (vazio se ela não tem playoff ou a fase de pontos
    /// corridos ainda não acabou).
    /// </summary>
    public IReadOnlyList<ConfrontoPlayoff> Playoff(string divisaoId)
    {
        var competicao = Competicao(divisaoId);
        if (!competicao.PlayoffDefinido)
        {
            return [];
        }

        var tabela = Tabela(divisaoId);
        var ida = competicao.RodadasRegulares + 1;
        return [.. competicao.Divisao.ConfrontosDoPlayoff.Select(c =>
        {
            var melhor = tabela[c.MelhorPosicao - 1].ClubeId;
            var pior = tabela[c.PiorPosicao - 1].ClubeId;
            PlacarJogo? Jogo(int rodada) => competicao.Disputados
                .Select(d => d.Placar)
                .FirstOrDefault(p => p.Jogo.Rodada == rodada && (p.Jogo.MandanteId == melhor || p.Jogo.VisitanteId == melhor));

            var (jogoIda, jogoVolta) = (Jogo(ida), Jogo(ida + 1));
            string? vencedor = null;
            if (jogoIda is not null && jogoVolta is not null)
            {
                var golsMelhor = jogoIda.GolsVisitante + jogoVolta.GolsMandante;
                var golsPior = jogoIda.GolsMandante + jogoVolta.GolsVisitante;
                vencedor = golsPior > golsMelhor ? pior : melhor;
            }

            return new ConfrontoPlayoff(melhor, c.MelhorPosicao, pior, c.PiorPosicao, jogoIda, jogoVolta, vencedor);
        })];
    }

    /// <summary>
    /// Ao fim dos pontos corridos, cria as duas rodadas do playoff pela tabela final:
    /// ida na casa do pior colocado, volta na casa do melhor.
    /// </summary>
    /// <summary>
    /// Quadrangulares do acesso e final da Série C (D-057). Nulo enquanto a 1ª fase não terminou
    /// ou para divisões que não usam o formato quadrangular.
    /// </summary>
    public (IReadOnlyList<LinhaTabela> GrupoA, IReadOnlyList<LinhaTabela> GrupoB, ConfrontoPlayoff? Final)? Quadrangular(string divisaoId)
    {
        var competicao = Competicao(divisaoId);
        if (!competicao.Divisao.FormatoQuadrangular || !competicao.PlayoffDefinido)
        {
            return null;
        }

        var tabela1 = Tabela(divisaoId);
        string[] grupoAIds = [tabela1[0].ClubeId, tabela1[3].ClubeId, tabela1[4].ClubeId, tabela1[7].ClubeId];
        string[] grupoBIds = [tabela1[1].ClubeId, tabela1[2].ClubeId, tabela1[5].ClubeId, tabela1[6].ClubeId];

        var inicioQuad = competicao.RodadasRegulares + 1;
        var fimQuad = competicao.RodadasRegulares + 6;
        var jogosQuad = competicao.Disputados
            .Where(d => d.Placar.Jogo.Rodada >= inicioQuad && d.Placar.Jogo.Rodada <= fimQuad)
            .Select(d => d.Placar)
            .ToArray();

        var setA = grupoAIds.ToHashSet(StringComparer.Ordinal);
        var setB = grupoBIds.ToHashSet(StringComparer.Ordinal);
        var tabA = Classificacao.Calcular(grupoAIds, [.. jogosQuad.Where(p => setA.Contains(p.Jogo.MandanteId))], Semente(divisaoId, 901, 0));
        var tabB = Classificacao.Calcular(grupoBIds, [.. jogosQuad.Where(p => setB.Contains(p.Jogo.MandanteId))], Semente(divisaoId, 902, 0));

        ConfrontoPlayoff? final = null;
        if (competicao.Calendario.Count > competicao.RodadasRegulares + 6)
        {
            var rIda = competicao.RodadasRegulares + 7;
            var rVolta = competicao.RodadasRegulares + 8;
            var a = tabA[0].ClubeId;
            var b = tabB[0].ClubeId;
            var ida = competicao.Disputados.FirstOrDefault(d => d.Placar.Jogo.Rodada == rIda)?.Placar;
            var volta = competicao.Disputados.FirstOrDefault(d => d.Placar.Jogo.Rodada == rVolta)?.Placar;
            string? vencedor = null;
            if (ida is not null && volta is not null)
            {
                var golsA = ida.GolsVisitante + volta.GolsMandante;
                var golsB = ida.GolsMandante + volta.GolsVisitante;
                vencedor = golsB > golsA ? b : a;
            }

            final = new ConfrontoPlayoff(a, 1, b, 2, ida, volta, vencedor);
        }

        return (tabA, tabB, final);
    }

    /// <summary>
    /// Grupos e mata-mata do acesso da Série D (D-058): 2 grupos na 1ª fase, Quartas (4 vencedores sobem),
    /// Semifinal e Final em ida e volta.
    /// </summary>
    public (IReadOnlyList<LinhaTabela> GrupoA, IReadOnlyList<LinhaTabela> GrupoB, IReadOnlyList<ConfrontoPlayoff> Quartas, IReadOnlyList<ConfrontoPlayoff> Semis, ConfrontoPlayoff? Final)? GruposMataMata(string divisaoId)
    {
        var competicao = Competicao(divisaoId);
        if (!competicao.Divisao.FormatoGruposMataMata)
        {
            return null;
        }

        var metade = competicao.Divisao.ClubeIds.Count / 2;
        var idsA = competicao.Divisao.ClubeIds.Take(metade).ToArray();
        var idsB = competicao.Divisao.ClubeIds.Skip(metade).ToArray();
        var setA = idsA.ToHashSet(StringComparer.Ordinal);
        var setB = idsB.ToHashSet(StringComparer.Ordinal);

        var regulares = competicao.RodadasRegulares;
        var jogosFase1 = competicao.Disputados
            .Where(d => d.Placar.Jogo.Rodada <= regulares)
            .Select(d => d.Placar)
            .ToArray();
        var tabA = Classificacao.Calcular(idsA, [.. jogosFase1.Where(p => setA.Contains(p.Jogo.MandanteId))], Semente(divisaoId, 801, 0));
        var tabB = Classificacao.Calcular(idsB, [.. jogosFase1.Where(p => setB.Contains(p.Jogo.MandanteId))], Semente(divisaoId, 802, 0));

        ConfrontoPlayoff MontarConfronto(string melhorId, int posMelhor, string piorId, int posPior, int rIda, int rVolta)
        {
            var ida = competicao.Disputados.FirstOrDefault(d => d.Placar.Jogo.Rodada == rIda && d.Placar.Jogo.MandanteId == piorId && d.Placar.Jogo.VisitanteId == melhorId)?.Placar;
            var volta = competicao.Disputados.FirstOrDefault(d => d.Placar.Jogo.Rodada == rVolta && d.Placar.Jogo.MandanteId == melhorId && d.Placar.Jogo.VisitanteId == piorId)?.Placar;
            string? vencedor = null;
            if (ida is not null && volta is not null)
            {
                var gMelhor = ida.GolsVisitante + volta.GolsMandante;
                var gPior = ida.GolsMandante + volta.GolsVisitante;
                vencedor = gPior > gMelhor ? piorId : melhorId;
            }

            return new ConfrontoPlayoff(melhorId, posMelhor, piorId, posPior, ida, volta, vencedor);
        }

        var quartas = new List<ConfrontoPlayoff>();
        if (competicao.Calendario.Count > regulares)
        {
            quartas.Add(MontarConfronto(tabA[0].ClubeId, 1, tabB[3].ClubeId, 4, regulares + 1, regulares + 2));
            quartas.Add(MontarConfronto(tabA[1].ClubeId, 2, tabB[2].ClubeId, 3, regulares + 1, regulares + 2));
            quartas.Add(MontarConfronto(tabB[0].ClubeId, 1, tabA[3].ClubeId, 4, regulares + 1, regulares + 2));
            quartas.Add(MontarConfronto(tabB[1].ClubeId, 2, tabA[2].ClubeId, 3, regulares + 1, regulares + 2));
        }

        var semis = new List<ConfrontoPlayoff>();
        if (competicao.Calendario.Count > regulares + 2 && quartas.All(q => q.VencedorId is not null))
        {
            semis.Add(MontarConfronto(quartas[0].VencedorId!, 1, quartas[3].VencedorId!, 2, regulares + 3, regulares + 4));
            semis.Add(MontarConfronto(quartas[2].VencedorId!, 1, quartas[1].VencedorId!, 2, regulares + 3, regulares + 4));
        }

        ConfrontoPlayoff? final = null;
        if (competicao.Calendario.Count > regulares + 4 && semis.All(s => s.VencedorId is not null))
        {
            final = MontarConfronto(semis[0].VencedorId!, 1, semis[1].VencedorId!, 2, regulares + 5, regulares + 6);
        }

        return (tabA, tabB, quartas, semis, final);
    }

    private void DefinirPlayoffSePronto(CompeticaoDaTemporada competicao)
    {
        if (competicao.Divisao.FormatoQuadrangular)
        {
            DefinirQuadrangularSePronto(competicao);
            return;
        }

        if (competicao.Divisao.FormatoGruposMataMata)
        {
            DefinirGruposMataMataSePronto(competicao);
            return;
        }

        if (!competicao.Divisao.TemPlayoff || competicao.PlayoffDefinido)
        {
            return;
        }

        var jogosRegulares = competicao.Calendario.Take(competicao.RodadasRegulares).Sum(r => r.Count);
        if (competicao.Disputados.Count(d => d.Placar.Jogo.Rodada <= competicao.RodadasRegulares) < jogosRegulares)
        {
            return;
        }

        var tabela = Tabela(competicao.Divisao.Id);
        var confrontos = competicao.Divisao.ConfrontosDoPlayoff
            .Select(c => (Melhor: tabela[c.MelhorPosicao - 1].ClubeId, Pior: tabela[c.PiorPosicao - 1].ClubeId))
            .ToArray();
        var ida = competicao.RodadasRegulares + 1;
        competicao.AdicionarRodada([.. confrontos.Select(c => new JogoAgendado(ida, c.Pior, c.Melhor))]);
        competicao.AdicionarRodada([.. confrontos.Select(c => new JogoAgendado(ida + 1, c.Melhor, c.Pior))]);
    }

    private void DefinirQuadrangularSePronto(CompeticaoDaTemporada competicao)
    {
        var regulares = competicao.RodadasRegulares;
        if (competicao.Calendario.Count == regulares)
        {
            var jogosRegulares = competicao.Calendario.Take(regulares).Sum(r => r.Count);
            if (competicao.Disputados.Count(d => d.Placar.Jogo.Rodada <= regulares) < jogosRegulares)
            {
                return;
            }

            var t = Tabela(competicao.Divisao.Id);
            string[] grupoA = [t[0].ClubeId, t[3].ClubeId, t[4].ClubeId, t[7].ClubeId];
            string[] grupoB = [t[1].ClubeId, t[2].ClubeId, t[5].ClubeId, t[6].ClubeId];
            var calA = Temporadas.Calendario.PontosCorridos(grupoA, new GeradorAleatorio(Semente(competicao.Divisao.Id, 901, 0)));
            var calB = Temporadas.Calendario.PontosCorridos(grupoB, new GeradorAleatorio(Semente(competicao.Divisao.Id, 902, 0)));
            for (var k = 0; k < 6; k++)
            {
                var rodada = regulares + 1 + k;
                var jogos = calA[k].Concat(calB[k]).Select(j => new JogoAgendado(rodada, j.MandanteId, j.VisitanteId)).ToArray();
                competicao.AdicionarRodada(jogos);
            }
        }

        if (competicao.Calendario.Count == regulares + 6)
        {
            var jogosAteQuad = competicao.Calendario.Take(regulares + 6).Sum(r => r.Count);
            if (competicao.Disputados.Count(d => d.Placar.Jogo.Rodada <= regulares + 6) < jogosAteQuad)
            {
                return;
            }

            var quad = Quadrangular(competicao.Divisao.Id)!.Value;
            var a = quad.GrupoA[0].ClubeId;
            var b = quad.GrupoB[0].ClubeId;
            competicao.AdicionarRodada([new JogoAgendado(regulares + 7, b, a)]);
            competicao.AdicionarRodada([new JogoAgendado(regulares + 8, a, b)]);
        }
    }

    private void DefinirGruposMataMataSePronto(CompeticaoDaTemporada competicao)
    {
        var regulares = competicao.RodadasRegulares;
        if (competicao.Calendario.Count == regulares)
        {
            var jogosReg = competicao.Calendario.Take(regulares).Sum(r => r.Count);
            if (competicao.Disputados.Count(d => d.Placar.Jogo.Rodada <= regulares) < jogosReg)
            {
                return;
            }

            var gm = GruposMataMata(competicao.Divisao.Id)!.Value;
            (string Melhor, string Pior)[] chaves =
            [
                (gm.GrupoA[0].ClubeId, gm.GrupoB[3].ClubeId),
                (gm.GrupoA[1].ClubeId, gm.GrupoB[2].ClubeId),
                (gm.GrupoB[0].ClubeId, gm.GrupoA[3].ClubeId),
                (gm.GrupoB[1].ClubeId, gm.GrupoA[2].ClubeId),
            ];
            competicao.AdicionarRodada([.. chaves.Select(c => new JogoAgendado(regulares + 1, c.Pior, c.Melhor))]);
            competicao.AdicionarRodada([.. chaves.Select(c => new JogoAgendado(regulares + 2, c.Melhor, c.Pior))]);
        }

        if (competicao.Calendario.Count == regulares + 2)
        {
            var jogosQ = competicao.Calendario.Take(regulares + 2).Sum(r => r.Count);
            if (competicao.Disputados.Count(d => d.Placar.Jogo.Rodada <= regulares + 2) < jogosQ)
            {
                return;
            }

            var gm = GruposMataMata(competicao.Divisao.Id)!.Value;
            (string Melhor, string Pior)[] chaves =
            [
                (gm.Quartas[0].VencedorId!, gm.Quartas[3].VencedorId!),
                (gm.Quartas[2].VencedorId!, gm.Quartas[1].VencedorId!),
            ];
            competicao.AdicionarRodada([.. chaves.Select(c => new JogoAgendado(regulares + 3, c.Pior, c.Melhor))]);
            competicao.AdicionarRodada([.. chaves.Select(c => new JogoAgendado(regulares + 4, c.Melhor, c.Pior))]);
        }

        if (competicao.Calendario.Count == regulares + 4)
        {
            var jogosS = competicao.Calendario.Take(regulares + 4).Sum(r => r.Count);
            if (competicao.Disputados.Count(d => d.Placar.Jogo.Rodada <= regulares + 4) < jogosS)
            {
                return;
            }

            var gm = GruposMataMata(competicao.Divisao.Id)!.Value;
            var a = gm.Semis[0].VencedorId!;
            var b = gm.Semis[1].VencedorId!;
            competicao.AdicionarRodada([new JogoAgendado(regulares + 5, b, a)]);
            competicao.AdicionarRodada([new JogoAgendado(regulares + 6, a, b)]);
        }
    }

    public IReadOnlyList<Artilheiro> Artilharia(string divisaoId, int quantidade = 10)
    {
        var competicao = Competicao(divisaoId);
        return [.. competicao.Disputados
            .SelectMany(j => j.Resultado.Participacoes.Select(p => (
                p,
                ClubeId: p.Equipe == Equipe.Mandante ? j.Resultado.MandanteId : j.Resultado.VisitanteId)))
            .GroupBy(x => x.p.JogadorId)
            .Select(g => new Artilheiro(g.Key, g.Last().ClubeId, g.Sum(x => x.p.Gols), g.Count()))
            .Where(a => a.Gols > 0)
            .OrderByDescending(a => a.Gols)
            .ThenBy(a => a.Jogos)
            .ThenBy(a => a.JogadorId)
            .Take(quantidade)];
    }

    /// <summary>Rodada que está sendo jogada ao vivo (nula fora da rodada).</summary>
    public RodadaEmAndamento? EmAndamento { get; private set; }

    /// <summary>Joga a próxima rodada inteira de uma vez (modo rápido) e aplica o pós-jogo aos elencos.</summary>
    /// <param name="escalacoesFixas">
    /// Escalações escolhidas fora da IA (o clube do jogador), por id de clube. O bônus de entrosamento é recalculado aqui.
    /// </param>
    public RelatorioRodada JogarRodada(IReadOnlyDictionary<string, TimeEscalado>? escalacoesFixas = null)
    {
        var rodada = IniciarRodada(escalacoesFixas);
        rodada.AvancarAteOFim();
        return ConcluirRodada();
    }

    /// <summary>
    /// Começa a próxima rodada para ser jogada minuto a minuto (todos os jogos juntos).
    /// </summary>
    /// <param name="clubesManuais">Clubes cujas decisões no jogo vêm de fora (o jogador); os demais usam o treinador automático.</param>
    public RodadaEmAndamento IniciarRodada(
        IReadOnlyDictionary<string, TimeEscalado>? escalacoesFixas = null,
        IReadOnlySet<string>? clubesManuais = null)
    {
        if (Encerrada)
        {
            throw new InvalidOperationException("A temporada já terminou.");
        }

        if (EmAndamento is not null)
        {
            throw new InvalidOperationException("Já há uma rodada em andamento.");
        }

        if (EmEstaduais)
        {
            return IniciarDataEstadual(escalacoesFixas, clubesManuais);
        }

        if (CopaPendente is { } etapaCopa)
        {
            return IniciarEtapaCopa(etapaCopa, escalacoesFixas, clubesManuais);
        }

        if (ContinentalPendente is { } etapaCont)
        {
            return IniciarEtapaContinental(etapaCont, escalacoesFixas, clubesManuais);
        }

        var rodada = RodadaAtual + 1;
        var jogos = new List<JogoEmAndamento>();

        foreach (var competicao in Competicoes.Where(c => rodada <= c.Calendario.Count))
        {
            var agenda = competicao.Calendario[rodada - 1];
            for (var i = 0; i < agenda.Count; i++)
            {
                var jogo = agenda[i];
                var mandante = _mundo.Clube(jogo.MandanteId);
                var visitante = _mundo.Clube(jogo.VisitanteId);
                var escalacaoMandante = EscalacaoDaRodada(mandante, escalacoesFixas);
                var escalacaoVisitante = EscalacaoDaRodada(visitante, escalacoesFixas);

                var partida = MotorDePartida.Iniciar(escalacaoMandante, escalacaoVisitante,
                    new GeradorAleatorio(Semente(competicao.Divisao.Id, rodada, i + 1)),
                    condicoes: ClimaEAltitude.ParaPartida(_seed, Ano, rodada, mandante.Id, mandante),
                    configuracao: Configuracao,
                    mandanteAutomatico: clubesManuais?.Contains(mandante.Id) != true,
                    visitanteAutomatico: clubesManuais?.Contains(visitante.Id) != true);

                jogos.Add(new JogoEmAndamento(competicao, jogo, mandante, visitante, escalacaoMandante, escalacaoVisitante, partida));
            }
        }

        EmAndamento = new RodadaEmAndamento(rodada, jogos);
        return EmAndamento;
    }

    /// <summary>Fecha a rodada em andamento (todos os jogos precisam ter terminado) e aplica o pós-jogo.</summary>
    public RelatorioRodada ConcluirRodada()
    {
        var emAndamento = EmAndamento ?? throw new InvalidOperationException("Não há rodada em andamento.");
        if (!emAndamento.Encerrada)
        {
            throw new InvalidOperationException("Ainda há jogos em andamento nesta rodada.");
        }

        if (emAndamento.DataEstadual is { } data)
        {
            return ConcluirDataEstadual(emAndamento, data);
        }

        if (emAndamento.EtapaCopa is { } etapaCopa)
        {
            return ConcluirEtapaCopa(emAndamento, etapaCopa);
        }

        if (emAndamento.EtapaContinental is { } etapaCont)
        {
            return ConcluirEtapaContinental(emAndamento, etapaCont);
        }

        var jogosPorDivisao = new Dictionary<string, IReadOnlyList<JogoDisputado>>(StringComparer.Ordinal);
        var partidas = new List<(Clube Clube, TimeEscalado Escalacao, ResultadoPartida Resultado, Equipe Equipe)>();

        foreach (var grupo in emAndamento.Jogos.GroupBy(j => j.Competicao!))
        {
            var jogos = new List<JogoDisputado>();
            foreach (var j in grupo)
            {
                var resultado = ResultadoPartida.De(j.Partida);
                var disputado = new JogoDisputado(
                    new PlacarJogo(j.Jogo, resultado.GolsMandante, resultado.GolsVisitante,
                        resultado.EstatisticasMandante.Amarelos, resultado.EstatisticasVisitante.Amarelos,
                        resultado.EstatisticasMandante.Vermelhos, resultado.EstatisticasVisitante.Vermelhos),
                    resultado);
                grupo.Key.Registrar(disputado);
                jogos.Add(disputado);
                partidas.Add((j.Mandante, j.EscalacaoMandante, resultado, Equipe.Mandante));
                partidas.Add((j.Visitante, j.EscalacaoVisitante, resultado, Equipe.Visitante));
            }

            jogosPorDivisao[grupo.Key.Divisao.Id] = jogos;
        }

        // 1. Quem estava fora cumpre a rodada (antes de aplicar as novas lesões e suspensões).
        foreach (var jogador in _mundo.Clubes.SelectMany(c => c.Elenco))
        {
            jogador.CumprirRodada();
        }

        // 2. Pós-jogo de cada clube que jogou.
        foreach (var (clube, escalacao, resultado, equipe) in partidas)
        {
            PosJogo.Aplicar(clube, escalacao, resultado, equipe, Regras);
        }

        // 3. Dinheiro: bilheteria de quem jogou em casa; TV, patrocínio e salários de todos.
        foreach (var j in emAndamento.Jogos)
        {
            Financas.Financas.ProcessarJogoEmCasa(j.Mandante, j.Visitante,
                AproveitamentoRecente(j.Competicao!, j.Mandante.Id, emAndamento.Rodada), RegrasFinanceiras);
            Financas.Financas.ProcessarRodada(j.Mandante, j.Competicao!.Divisao, j.Competicao.RodadasRegulares, RegrasFinanceiras);
            Financas.Financas.ProcessarRodada(j.Visitante, j.Competicao.Divisao, j.Competicao.RodadasRegulares, RegrasFinanceiras);
        }

        // 4. Recuperação física até a próxima rodada (com bônus do CT e do foco físico).
        foreach (var clube in _mundo.Clubes)
        {
            var bonus = Financas.Infraestrutura.BonusRecuperacao(clube);
            foreach (var jogador in clube.Elenco)
            {
                jogador.AjustarCondicao(Regras.RecuperacaoBase + (jogador.Atributos.Resistencia / 2) + bonus);
            }
        }

        RodadaAtual = emAndamento.Rodada;
        EmAndamento = null;
        foreach (var competicao in Competicoes.Where(c =>
            c.RodadasRegulares == RodadaAtual
            || (c.Divisao.FormatoQuadrangular && c.RodadasRegulares + 6 == RodadaAtual)
            || (c.Divisao.FormatoGruposMataMata && (c.RodadasRegulares + 2 == RodadaAtual || c.RodadasRegulares + 4 == RodadaAtual))))
        {
            DefinirPlayoffSePronto(competicao);
        }

        return new RelatorioRodada(emAndamento.Rodada, jogosPorDivisao);
    }

    /// <summary>Monta os jogos da etapa continental (Libertadores e Sul-Americana) para jogar ao vivo ou simular.</summary>
    private RodadaEmAndamento IniciarEtapaContinental(
        (Competicoes.FaseContinental Fase, int Perna) etapa,
        IReadOnlyDictionary<string, TimeEscalado>? escalacoesFixas,
        IReadOnlySet<string>? clubesManuais)
    {
        var rodada = RodadaAtual;
        var jogos = new List<JogoEmAndamento>();

        foreach (var cont in new[] { Libertadores, SulAmericana })
        {
            if (cont is null)
            {
                continue;
            }

            var marcados = cont.Jogos(etapa.Fase, etapa.Perna);
            for (var i = 0; i < marcados.Count; i++)
            {
                var (confronto, mandanteId, visitanteId) = marcados[i];
                var mandante = ObterClubeContinental(mandanteId);
                var visitante = ObterClubeContinental(visitanteId);
                var em = EscalacaoDaRodada(mandante, escalacoesFixas);
                var ev = EscalacaoDaRodada(visitante, escalacoesFixas);
                var ehManual = clubesManuais?.Contains(mandante.Id) == true || clubesManuais?.Contains(visitante.Id) == true;
                var sementePenaltis = Semente($"cont-pen-{cont.Tipo}", rodada, i + 1);
                var decide = confronto.Fase != Simulacao.Competicoes.FaseContinental.Grupos && (confronto.JogoUnico || etapa.Perna == 2);

                var partida = MotorDePartida.Iniciar(em, ev,
                    new GeradorAleatorio(Semente($"cont-{cont.Tipo}", rodada, i + 1)),
                    condicoes: ClimaEAltitude.ParaPartida(_seed, Ano, rodada, mandante.Id, mandante, confronto.JogoUnico),
                    configuracao: Configuracao,
                    mandanteAutomatico: clubesManuais?.Contains(mandante.Id) != true,
                    visitanteAutomatico: clubesManuais?.Contains(visitante.Id) != true);

                jogos.Add(new JogoEmAndamento(null, new JogoAgendado(rodada, mandante.Id, visitante.Id), mandante, visitante, em, ev,
                    partida,
                    CriarPenaltis: !decide ? null : p =>
                    {
                        var gm = p.Mandante.Estatisticas.Gols;
                        var gv = p.Visitante.Estatisticas.Gols;
                        var empatado = etapa.Perna == 1
                            ? gm == gv
                            : confronto.Ida!.GolsMandante + gv == confronto.Ida.GolsVisitante + gm;
                        return empatado
                            ? new Copas.DisputaPenaltisEmAndamento(
                                [.. p.Mandante.EmCampo.Select(x => x.Jogador)], em.CobradorId,
                                [.. p.Visitante.EmCampo.Select(x => x.Jogador)], ev.CobradorId,
                                new GeradorAleatorio(sementePenaltis),
                                aguardarOrdem: ehManual)
                            : null;
                    },
                    Continental: cont, ConfrontoContinental: confronto, FaseContinental: etapa.Fase, PernaContinental: etapa.Perna));
            }
        }

        EmAndamento = new RodadaEmAndamento(rodada, jogos, etapaContinental: etapa);
        return EmAndamento;
    }

    private RelatorioRodada ConcluirEtapaContinental(RodadaEmAndamento emAndamento, (Competicoes.FaseContinental Fase, int Perna) etapa)
    {
        foreach (var j in emAndamento.Jogos)
        {
            var cont = j.Continental!;
            var confronto = j.ConfrontoContinental!;
            var resultado = ResultadoPartida.De(j.Partida);
            (int, int)? penaltis = j.Penaltis is { } disputa ? (disputa.GolsMandante, disputa.GolsVisitante) : null;

            cont.Registrar(new Simulacao.Competicoes.JogoContinental(etapa.Fase, confronto.Indice, etapa.Perna, emAndamento.Rodada,
                j.Mandante.Id, j.Visitante.Id, resultado.GolsMandante, resultado.GolsVisitante,
                penaltis?.Item1, penaltis?.Item2));

            if (confronto.Vencedor is { } vencedor && _mundo.Clubes.Any(c => c.Id == vencedor))
            {
                _mundo.Clube(vencedor).Lancar(CategoriaFinanceira.Premiacao, cont.PremioPorAvancar(etapa.Fase));
            }
        }

        SincronizarContinentais();
        EmAndamento = null;
        return new RelatorioRodada(emAndamento.Rodada, new Dictionary<string, IReadOnlyList<JogoDisputado>>());
    }

    private Clube ObterClubeContinental(string id) =>
        Simulacao.Competicoes.CatalogoContinental.Buscar(id) is { } ext
            ? Simulacao.Competicoes.CatalogoContinental.CriarClubeTemporario(ext, Ano, _seed)
            : _mundo.Clube(id);

    /// <summary>Monta a próxima data de estaduais: todos os estaduais que ainda têm jogo nela.</summary>
    private RodadaEmAndamento IniciarDataEstadual(
        IReadOnlyDictionary<string, TimeEscalado>? escalacoesFixas, IReadOnlySet<string>? clubesManuais)
    {
        var data = DataEstadualAtual + 1;
        var jogos = new List<JogoEmAndamento>();
        foreach (var estadual in Estaduais.Where(e => data <= e.TotalDatas))
        {
            var marcados = estadual.Jogos(data);
            for (var i = 0; i < marcados.Count; i++)
            {
                var marcado = marcados[i];
                var mandante = _mundo.Clube(marcado.MandanteId);
                var visitante = _mundo.Clube(marcado.VisitanteId);
                var em = EscalacaoDaRodada(mandante, escalacoesFixas);
                var ev = EscalacaoDaRodada(visitante, escalacoesFixas);
                var ehManual = clubesManuais?.Contains(mandante.Id) == true || clubesManuais?.Contains(visitante.Id) == true;
                var sementePenaltis = Semente($"estadual-penaltis-{estadual.Definicao.Id}", data,
                    marcado.Etapa < 0 ? 2000 + marcado.Confronto
                    : Jogo.Simulacao.Estaduais.EtapaEstadual.EhCopa(marcado.Etapa) ? 1000 + marcado.Confronto
                    : marcado.Confronto + 1);
                var partida = MotorDePartida.Iniciar(em, ev,
                    new GeradorAleatorio(Semente($"estadual-{estadual.Definicao.Id}", data, i + 1)), configuracao: Configuracao,
                    condicoes: ClimaEAltitude.ParaPartida(_seed, Ano, data, mandante.Id, mandante, estadual.CampoNeutro(marcado.Etapa)),
                    mandanteAutomatico: clubesManuais?.Contains(mandante.Id) != true,
                    visitanteAutomatico: clubesManuais?.Contains(visitante.Id) != true);
                jogos.Add(new JogoEmAndamento(null, new JogoAgendado(data, mandante.Id, visitante.Id), mandante, visitante, em, ev,
                    partida, estadual, marcado,
                    CriarPenaltis: p => estadual.VaiParaOsPenaltis(marcado, p.Mandante.Estatisticas.Gols, p.Visitante.Estatisticas.Gols)
                        ? new Copas.DisputaPenaltisEmAndamento(
                            [.. p.Mandante.EmCampo.Select(x => x.Jogador)], em.CobradorId,
                            [.. p.Visitante.EmCampo.Select(x => x.Jogador)], ev.CobradorId,
                            new GeradorAleatorio(sementePenaltis),
                            aguardarOrdem: ehManual)
                        : null));
            }
        }

        EmAndamento = new RodadaEmAndamento(0, jogos, data);
        return EmAndamento;
    }

    /// <summary>
    /// Fecha uma data de estaduais: registra os jogos (pênaltis quando o confronto pede), aplica o pós-jogo,
    /// a bilheteria e a recuperação. Sem TV, patrocínio nem salários: as rodadas do Brasileirão já os cobrem (D-042).
    /// </summary>
    private RelatorioRodada ConcluirDataEstadual(RodadaEmAndamento emAndamento, int data)
    {
        var disputados = new List<JogoEstadualDisputado>();
        var partidas = new List<(Clube Clube, TimeEscalado Escalacao, ResultadoPartida Resultado, Equipe Equipe)>();
        foreach (var j in emAndamento.Jogos)
        {
            var estadual = j.Estadual!;
            var marcado = j.JogoEstadual!;
            var r = ResultadoPartida.De(j.Partida);
            (int, int)? penaltis = j.Penaltis is { } disputa ? (disputa.GolsMandante, disputa.GolsVisitante) : null;

            var jogo = new Estaduais.JogoEstadual(marcado.Etapa, marcado.Confronto, marcado.Perna, data,
                marcado.MandanteId, marcado.VisitanteId, r.GolsMandante, r.GolsVisitante,
                r.EstatisticasMandante.Amarelos, r.EstatisticasVisitante.Amarelos,
                r.EstatisticasMandante.Vermelhos, r.EstatisticasVisitante.Vermelhos,
                penaltis?.Item1, penaltis?.Item2, r);
            estadual.Registrar(jogo);
            disputados.Add(new JogoEstadualDisputado(estadual.Definicao.Id, jogo));
            partidas.Add((j.Mandante, j.EscalacaoMandante, r, Equipe.Mandante));
            partidas.Add((j.Visitante, j.EscalacaoVisitante, r, Equipe.Visitante));
        }

        foreach (var jogador in _mundo.Clubes.SelectMany(c => c.Elenco))
        {
            jogador.CumprirRodada();
        }

        foreach (var (clube, escalacao, resultado, equipe) in partidas)
        {
            PosJogo.Aplicar(clube, escalacao, resultado, equipe, Regras);
        }

        foreach (var j in emAndamento.Jogos.Where(x => !x.Estadual!.CampoNeutro(x.JogoEstadual!.Etapa)))
        {
            Financas.Financas.ProcessarJogoEmCasa(j.Mandante, j.Visitante, 0.5, RegrasFinanceiras);
        }

        foreach (var jogador in _mundo.Clubes.SelectMany(c => c.Elenco))
        {
            jogador.AjustarCondicao(Regras.RecuperacaoBase + (jogador.Atributos.Resistencia / 2));
        }

        DataEstadualAtual = data;
        EmAndamento = null;
        return new RelatorioRodada(0, new Dictionary<string, IReadOnlyList<JogoDisputado>>(), null, data, disputados);
    }

    public void JogarAteOFim()
    {
        while (!Encerrada)
        {
            JogarRodada();
        }
    }

    /// <summary>Monta os jogos da etapa pendente da Copa do Brasil para serem jogados ao vivo ou simulados.</summary>
    private RodadaEmAndamento IniciarEtapaCopa(
        (Copas.FaseCopa Fase, int Perna) etapa,
        IReadOnlyDictionary<string, TimeEscalado>? escalacoesFixas,
        IReadOnlySet<string>? clubesManuais)
    {
        var rodada = RodadaAtual;
        var jogosCopa = Copa!.Jogos(etapa.Fase, etapa.Perna);
        var jogos = new List<JogoEmAndamento>(jogosCopa.Count);

        for (var i = 0; i < jogosCopa.Count; i++)
        {
            var (confronto, mandanteId, visitanteId) = jogosCopa[i];
            var mandante = _mundo.Clube(mandanteId);
            var visitante = _mundo.Clube(visitanteId);
            var em = EscalacaoDaRodada(mandante, escalacoesFixas);
            var ev = EscalacaoDaRodada(visitante, escalacoesFixas);
            var ehManual = clubesManuais?.Contains(mandante.Id) == true || clubesManuais?.Contains(visitante.Id) == true;
            var sementePenaltis = Semente("copa-penaltis", rodada, i + 1);
            var decide = confronto.JogoUnico || etapa.Perna == 2;

            var partida = MotorDePartida.Iniciar(em, ev,
                new GeradorAleatorio(Semente("copa", rodada, i + 1)),
                condicoes: ClimaEAltitude.ParaPartida(_seed, Ano, rodada, mandante.Id, mandante),
                configuracao: Configuracao,
                mandanteAutomatico: clubesManuais?.Contains(mandante.Id) != true,
                visitanteAutomatico: clubesManuais?.Contains(visitante.Id) != true);

            jogos.Add(new JogoEmAndamento(null, new JogoAgendado(rodada, mandante.Id, visitante.Id), mandante, visitante, em, ev,
                partida, ConfrontoCopa: confronto, FaseCopa: etapa.Fase, PernaCopa: etapa.Perna,
                CriarPenaltis: !decide ? null : p =>
                {
                    var gm = p.Mandante.Estatisticas.Gols;
                    var gv = p.Visitante.Estatisticas.Gols;
                    var empatado = etapa.Perna == 1
                        ? gm == gv
                        : confronto.Ida!.GolsMandante + gv == confronto.Ida.GolsVisitante + gm;
                    return empatado
                        ? new Copas.DisputaPenaltisEmAndamento(
                            [.. p.Mandante.EmCampo.Select(x => x.Jogador)], em.CobradorId,
                            [.. p.Visitante.EmCampo.Select(x => x.Jogador)], ev.CobradorId,
                            new GeradorAleatorio(sementePenaltis),
                            aguardarOrdem: ehManual)
                        : null;
                }));
        }

        EmAndamento = new RodadaEmAndamento(rodada, jogos, etapaCopa: etapa);
        return EmAndamento;
    }

    /// <summary>Fecha uma etapa da Copa do Brasil: registra placares/pênaltis, pós-jogo, renda dividida e prêmio.</summary>
    private RelatorioRodada ConcluirEtapaCopa(RodadaEmAndamento emAndamento, (Copas.FaseCopa Fase, int Perna) etapa)
    {
        var jogados = new List<Copas.JogoCopa>(emAndamento.Jogos.Count);
        foreach (var j in emAndamento.Jogos)
        {
            var confronto = j.ConfrontoCopa!;
            var resultado = ResultadoPartida.De(j.Partida);
            (int, int)? penaltis = j.Penaltis is { } disputa ? (disputa.GolsMandante, disputa.GolsVisitante) : null;

            var jogo = new Copas.JogoCopa(etapa.Fase, confronto.Indice, etapa.Perna, emAndamento.Rodada,
                j.Mandante.Id, j.Visitante.Id, resultado.GolsMandante, resultado.GolsVisitante,
                penaltis?.Item1, penaltis?.Item2, resultado);
            Copa!.Registrar(jogo);
            jogados.Add(jogo);

            PosJogo.Aplicar(j.Mandante, j.EscalacaoMandante, resultado, Equipe.Mandante, Regras);
            PosJogo.Aplicar(j.Visitante, j.EscalacaoVisitante, resultado, Equipe.Visitante, Regras);
            Financas.Financas.ProcessarJogoEmCasa(j.Mandante, j.Visitante, 0.5, RegrasFinanceiras, parteDoMandante: 0.5m);

            if (confronto.Vencedor is { } vencedor)
            {
                _mundo.Clube(vencedor).Lancar(CategoriaFinanceira.Premiacao, Copas.CopaDoBrasil.PremioPorAvancar(etapa.Fase));
            }
        }

        EmAndamento = null;
        return new RelatorioRodada(emAndamento.Rodada, new Dictionary<string, IReadOnlyList<JogoDisputado>>(), jogados);
    }

    private TimeEscalado EscalacaoDaRodada(Clube clube, IReadOnlyDictionary<string, TimeEscalado>? fixas) =>
        fixas is not null && fixas.TryGetValue(clube.Id, out var fixa)
            ? fixa.ComEntrosamento(PosJogo.BonusEntrosamento(fixa.Titulares, Regras))
            : Escalar(clube);

    /// <summary>Escalação da IA: sem lesionados e suspensos, com o bônus de entrosamento dos titulares.</summary>
    public TimeEscalado Escalar(Clube clube)
    {
        ArgumentNullException.ThrowIfNull(clube);

        // Normalmente ficam fora lesionados e suspensos. Se sobrarem menos de 11 (caso extremo),
        // a IA usa lesionados e, por último, suspensos, para o jogo acontecer.
        var foraDeCombate = clube.Elenco.Where(j => !j.Disponivel).Select(j => j.Id).ToHashSet();
        var soSuspensos = clube.Elenco.Where(j => j.RodadasSuspenso > 0).Select(j => j.Id).ToHashSet();
        var indisponiveis = new[] { foraDeCombate, soSuspensos, new HashSet<int>() }
            .First(conjunto => clube.Elenco.Count - conjunto.Count >= Formacao.JogadoresDeLinha + 1);

        var escalacao = Escalador.Escalar(clube, indisponiveis: indisponiveis);
        return escalacao.ComEntrosamento(PosJogo.BonusEntrosamento(escalacao.Titulares, Regras));
    }

    /// <summary>Semente própria de cada jogo: mudar um jogo não altera os sorteios dos outros.</summary>
    private ulong Semente(string divisaoId, int rodada, int jogo) =>
        _seed ^ GeradorDeMundo.HashEstavel($"{Ano}/{divisaoId}/{rodada}/{jogo}");
}
