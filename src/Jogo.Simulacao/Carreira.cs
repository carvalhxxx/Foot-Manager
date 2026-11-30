using Jogo.Dominio;
using Jogo.Dominio.Clubes;
using Jogo.Dominio.Jogadores;
using Jogo.Motor;
using Jogo.Simulacao.Geracao;
using Jogo.Simulacao.Ia;
using Jogo.Simulacao.Temporadas;

namespace Jogo.Simulacao;

/// <summary>A tática que o jogador escolheu: formação, mentalidade, titulares (na ordem das posições) e reservas.</summary>
/// <remarks>Capitão e cobrador nulos = escolha automática. Se não forem titulares, viram automáticos.</remarks>
public sealed record TaticaDoJogador(
    Formacao Formacao,
    Mentalidade Mentalidade,
    IReadOnlyList<int> Titulares,
    IReadOnlyList<int> Reservas,
    Marcacao Marcacao = Marcacao.Normal,
    Concentracao Concentracao = Concentracao.Variado,
    int? CapitaoId = null,
    int? CobradorId = null)
{
    /// <summary>A mesma tática, sem capitão/cobrador que não estejam entre os titulares.</summary>
    public TaticaDoJogador Normalizada() => this with
    {
        CapitaoId = CapitaoId is { } c && Titulares.Contains(c) ? c : null,
        CobradorId = CobradorId is { } f && Titulares.Contains(f) ? f : null,
    };
}

/// <summary>Escalação que vai a campo nesta rodada e o que o auxiliar teve de mudar.</summary>
public sealed record EscalacaoDaRodada(TimeEscalado Escalacao, IReadOnlyList<string> Ajustes);

/// <summary>
/// A carreira do jogador: o mundo, o clube que ele treina, a temporada em andamento e a tática escolhida.
/// Os outros clubes seguem com a IA.
/// </summary>
public sealed class Carreira
{
    /// <summary>Começa uma carreira nova (cria os agentes livres iniciais se o mundo não tiver nenhum).</summary>
    public Carreira(Mundo mundo, string clubeId, ulong seed)
        : this(mundo, clubeId, seed, novaCarreira: true)
    {
    }

    private Carreira(Mundo mundo, string clubeId, ulong seed, bool novaCarreira)
    {
        ArgumentNullException.ThrowIfNull(mundo);
        Mundo = mundo;
        Clube = mundo.Clube(clubeId);
        Seed = seed;
        if (novaCarreira && mundo.AgentesLivres.Count == 0)
        {
            Mercado.AgentesLivresIniciais.Gerar(mundo, seed);
        }

        Temporada = NovaTemporada();
        Confianca = Diretoria.ConfiancaInicial;
        AtualizarMeta();
        GerarBaseAtual();
        if (novaCarreira)
        {
            PrepararTorneiosEspeciais2026();
        }

        UsarEscalacaoAutomatica();
    }

    /// <summary>
    /// Retoma uma carreira salva: o mundo já restaurado, a temporada recriada pela seed com as rodadas
    /// disputadas (via <paramref name="restaurarTemporada"/>) e a tática do jogador.
    /// </summary>
    public static Carreira Restaurar(
        Mundo mundo,
        string clubeId,
        ulong seed,
        Action<Temporada> restaurarTemporada,
        TaticaDoJogador tatica,
        int? confianca = null,
        bool demitido = false,
        IReadOnlyList<string>? propostas = null,
        IReadOnlyList<RegistroDeCarreira>? historico = null)
    {
        ArgumentNullException.ThrowIfNull(restaurarTemporada);
        var carreira = new Carreira(mundo, clubeId, seed, novaCarreira: false);
        restaurarTemporada(carreira.Temporada);
        var t = carreira.Temporada;
        carreira.UltimaRodada = t.RodadaAtual > 0 ? t.RelatorioDaRodada(t.RodadaAtual) : t.RelatorioDaDataEstadual(t.DataEstadualAtual);
        carreira.DefinirTatica(tatica);
        if (confianca is { } cf)
        {
            carreira.Confianca = Math.Clamp(cf, 0, 100);
        }

        carreira.Demitido = demitido;
        carreira._propostas = propostas is null ? [] : [.. propostas];
        if (historico is not null)
        {
            carreira._historico.AddRange(historico);
        }

        return carreira;
    }

    public Mundo Mundo { get; }
    public Clube Clube { get; private set; }
    public ulong Seed { get; }
    public Temporada Temporada { get; private set; }
    public TaticaDoJogador Tatica { get; private set; } = null!;

    /// <summary>Confiança da diretoria (0 a 100).</summary>
    public int Confianca { get; private set; }

    /// <summary>Posição alvo definida pela diretoria para a temporada atual.</summary>
    public int MetaPosicao { get; private set; }

    /// <summary>Descrição curta da meta da diretoria.</summary>
    public string MetaDescricao { get; private set; } = "";

    /// <summary>Verdadeiro quando a diretoria demitiu o treinador e ele precisa aceitar uma proposta.</summary>
    public bool Demitido { get; private set; }

    private List<string> _propostas = [];
    public IReadOnlyList<string> Propostas => _propostas;

    private readonly List<RegistroDeCarreira> _historico = [];
    public IReadOnlyList<RegistroDeCarreira> Historico => _historico;

    private void AtualizarMeta() =>
        (MetaPosicao, MetaDescricao) = Diretoria.DefinirMeta(Mundo, Clube, MinhaCompeticao.Divisao);

    /// <summary>Amplia o estádio do clube do jogador em 5.000 lugares.</summary>
    public void AmpliarEstadio()
    {
        ExigirForaDoAoVivo();
        ExigirEmpregado();
        Financas.Infraestrutura.AmpliarEstadio(Clube);
    }

    /// <summary>Sobe o nível do CT/base do clube do jogador.</summary>
    public void MelhorarCt()
    {
        ExigirForaDoAoVivo();
        ExigirEmpregado();
        Financas.Infraestrutura.MelhorarCt(Clube);
    }

    /// <summary>Altera o foco de treino do elenco.</summary>
    public void DefinirFocoDeTreino(FocoDeTreino foco)
    {
        ExigirForaDoAoVivo();
        Clube.DefinirFocoDeTreino(foco);
    }

    /// <summary>Aceita a proposta de outro clube (após demissão ou na virada de temporada).</summary>
    public void AceitarProposta(string clubeId)
    {
        ExigirForaDoAoVivo();
        if (!_propostas.Contains(clubeId, StringComparer.Ordinal))
        {
            throw new InvalidOperationException("Não há proposta desse clube agora.");
        }

        Clube = Mundo.Clube(clubeId);
        Demitido = false;
        _propostas = [];
        Confianca = Diretoria.ConfiancaNovoClube;
        AtualizarMeta();
        UsarEscalacaoAutomatica();
    }

    /// <summary>Relatório da última rodada jogada (nulo no começo da temporada).</summary>
    public RelatorioRodada? UltimaRodada { get; private set; }

    /// <summary>Divisão em que o clube do jogador está nesta temporada.</summary>
    public CompeticaoDaTemporada MinhaCompeticao =>
        Temporada.Competicoes.First(c => c.Divisao.ClubeIds.Contains(Clube.Id));

    /// <summary>Próximo jogo do clube do jogador, ou nulo se a temporada acabou.</summary>
    public JogoAgendado? ProximoJogo
    {
        get
        {
            var calendario = MinhaCompeticao.Calendario;
            return Temporada.RodadaAtual < calendario.Count
                ? calendario[Temporada.RodadaAtual].FirstOrDefault(j => j.MandanteId == Clube.Id || j.VisitanteId == Clube.Id)
                : null;
        }
    }

    /// <summary>Estadual do clube do jogador nesta temporada (nulo se ele não joga estadual).</summary>
    public Estaduais.EstadualDaTemporada? MeuEstadual =>
        Temporada.Estaduais.FirstOrDefault(e => e.Definicao.ClubeIds.Contains(Clube.Id, StringComparer.Ordinal));

    /// <summary>Próximo jogo do estadual (data e jogo), ou nulo se o clube não joga mais nele.</summary>
    public (int Data, Estaduais.JogoEstadualMarcado Jogo)? ProximoJogoEstadual
    {
        get
        {
            if (MeuEstadual is not { } estadual)
            {
                return null;
            }

            for (var data = Temporada.DataEstadualAtual + 1; data <= estadual.TotalDatas; data++)
            {
                if (estadual.Jogos(data).FirstOrDefault(j => j.MandanteId == Clube.Id || j.VisitanteId == Clube.Id) is { } jogo)
                {
                    return (data, jogo);
                }
            }

            return null;
        }
    }

    /// <summary>Problemas estruturais da tática (posições, jogadores repetidos ou de fora do elenco).</summary>
    public IReadOnlyList<string> ValidarTatica(TaticaDoJogador tatica)
    {
        ArgumentNullException.ThrowIfNull(tatica);
        var erros = new List<string>();
        var elenco = Clube.Elenco.Select(j => j.Id).ToHashSet();

        if (tatica.Titulares.Count != Formacao.JogadoresDeLinha + 1)
        {
            erros.Add("Escale exatamente 11 titulares.");
        }

        if (tatica.Reservas.Count > Escalador.Reservas)
        {
            erros.Add($"No máximo {Escalador.Reservas} reservas.");
        }

        var todos = tatica.Titulares.Concat(tatica.Reservas).ToArray();
        if (todos.Distinct().Count() != todos.Length)
        {
            erros.Add("Um jogador não pode aparecer duas vezes.");
        }

        if (todos.Any(id => !elenco.Contains(id)))
        {
            erros.Add("Há jogadores que não são do elenco.");
        }

        return erros;
    }

    public void DefinirTatica(TaticaDoJogador tatica)
    {
        var erros = ValidarTatica(tatica);
        if (erros.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", erros), nameof(tatica));
        }

        Tatica = tatica.Normalizada();
    }

    /// <summary>Renova o contrato de um jogador do elenco pelo salário que ele pede.</summary>
    public void RenovarContrato(int jogadorId, int anos)
    {
        ExigirForaDoAoVivo();
        Mercado.Contratos.Renovar(Clube, JogadorDoElenco(jogadorId), Mundo.TemporadaAtual, anos);
    }

    /// <summary>Dispensa um jogador (paga a rescisão) e refaz a escalação se ele estava nela.</summary>
    public void Dispensar(int jogadorId)
    {
        ExigirForaDoAoVivo();
        Mercado.Contratos.Dispensar(Mundo, Clube, JogadorDoElenco(jogadorId));
        if (Tatica.Titulares.Contains(jogadorId) || Tatica.Reservas.Contains(jogadorId))
        {
            UsarEscalacaoAutomatica();
        }
    }

    private Jogador JogadorDoElenco(int jogadorId) =>
        Clube.Elenco.FirstOrDefault(j => j.Id == jogadorId)
            ?? throw new KeyNotFoundException("Esse jogador não é do seu elenco.");

    private void ExigirForaDoAoVivo()
    {
        if (AoVivo is not null)
        {
            throw new InvalidOperationException("Espere a rodada ao vivo terminar.");
        }
    }

    /// <summary>Deixa a IA escolher formação e jogadores (o "auxiliar técnico").</summary>
    public void UsarEscalacaoAutomatica()
    {
        var sugestao = Temporada.Escalar(Clube);
        Tatica = new TaticaDoJogador(sugestao.Formacao, Tatica?.Mentalidade ?? Mentalidade.Equilibrada,
            [.. sugestao.Titulares.Select(j => j.Id)], [.. sugestao.Reservas.Select(j => j.Id)],
            Tatica?.Marcacao ?? Marcacao.Normal, Tatica?.Concentracao ?? Concentracao.Variado,
            Tatica?.CapitaoId, Tatica?.CobradorId).Normalizada();
    }

    /// <summary>
    /// Monta a escalação da rodada a partir da tática. Quem estiver lesionado, suspenso ou fora do elenco
    /// é trocado pelo melhor disponível para a posição, e o banco é completado.
    /// </summary>
    public EscalacaoDaRodada MontarEscalacao()
    {
        var ajustes = new List<string>();
        var porId = Clube.Elenco.ToDictionary(j => j.Id);
        var usados = new HashSet<int>();
        var posicoes = Tatica.Formacao.PosicoesComGoleiro;
        var titulares = new Jogador[posicoes.Count];

        // Primeiro mantém quem pode jogar; depois preenche as vagas.
        for (var i = 0; i < posicoes.Count; i++)
        {
            if (i < Tatica.Titulares.Count && porId.TryGetValue(Tatica.Titulares[i], out var jogador) && jogador.Disponivel && usados.Add(jogador.Id))
            {
                titulares[i] = jogador;
            }
        }

        for (var i = 0; i < posicoes.Count; i++)
        {
            if (titulares[i] is not null)
            {
                continue;
            }

            var candidatos = Clube.Elenco.Where(j => j.Disponivel && !usados.Contains(j.Id)).ToArray();
            var substituto = TreinadorAutomatico.MelhorReserva(candidatos, posicoes[i])
                             ?? candidatos.OrderByDescending(j => j.ForcaNaPosicao(posicoes[i])).ThenBy(j => j.Id).FirstOrDefault()
                             ?? Clube.Elenco.First(j => !usados.Contains(j.Id));
            titulares[i] = substituto;
            usados.Add(substituto.Id);

            var saiu = i < Tatica.Titulares.Count && porId.TryGetValue(Tatica.Titulares[i], out var original) ? original : null;
            ajustes.Add(saiu is null
                ? $"{substituto.Nome} entra como {posicoes[i].Sigla()}."
                : $"{substituto.Nome} entra no lugar de {saiu.Nome} ({Motivo(saiu)}).");
        }

        var reservas = Tatica.Reservas
            .Where(id => porId.TryGetValue(id, out var r) && r.Disponivel && !usados.Contains(id))
            .Select(id => porId[id])
            .ToList();
        reservas.ForEach(r => usados.Add(r.Id));

        // Completa o banco (com um goleiro, se possível).
        var sobra = Clube.Elenco.Where(j => j.Disponivel && !usados.Contains(j.Id)).ToList();
        if (!reservas.Exists(r => r.PosicaoPrincipal == Posicao.Goleiro)
            && sobra.Where(j => j.PosicaoPrincipal == Posicao.Goleiro).OrderByDescending(j => j.ForcaGeral).FirstOrDefault() is { } goleiro
            && reservas.Count < Escalador.Reservas)
        {
            reservas.Add(goleiro);
            sobra.Remove(goleiro);
        }

        reservas.AddRange(sobra.OrderByDescending(j => j.ForcaGeral).ThenBy(j => j.Id).Take(Escalador.Reservas - reservas.Count));

        // Capitão ou cobrador que ficou fora (lesão, suspensão) volta para a escolha automática.
        int? NoTime(int? id) => id is { } x && titulares.Any(j => j.Id == x) ? x : null;
        var escalacao = new TimeEscalado(Clube.Id, Tatica.Formacao, titulares, reservas, Tatica.Mentalidade, 0,
            Tatica.Marcacao, Tatica.Concentracao, NoTime(Tatica.CapitaoId), NoTime(Tatica.CobradorId));
        return new EscalacaoDaRodada(escalacao, ajustes);
    }

    /// <summary>O clube do jogador disputa a etapa da Copa do Brasil pendente agora?</summary>
    public bool MeuClubeNaCopaPendente =>
        Temporada.CopaPendente is { } etapa
        && Temporada.Copa!.Jogos(etapa.Fase, etapa.Perna).Any(j => j.Mandante == Clube.Id || j.Visitante == Clube.Id);

    /// <summary>O clube do jogador disputa a etapa continental (Libertadores ou Sul-Americana) pendente agora?</summary>
    public bool MeuClubeNaContinentalPendente =>
        Temporada.ContinentalPendente is { } etapa
        && ((Temporada.Libertadores?.Jogos(etapa.Fase, etapa.Perna).Any(j => j.Mandante == Clube.Id || j.Visitante == Clube.Id) ?? false)
            || (Temporada.SulAmericana?.Jogos(etapa.Fase, etapa.Perna).Any(j => j.Mandante == Clube.Id || j.Visitante == Clube.Id) ?? false));

    /// <summary>Joga a próxima rodada de uma vez (modo rápido) com a escalação do jogador (ajustada se preciso).</summary>
    public RelatorioRodada AvancarRodada()
    {
        ExigirEmpregado();
        var (escalacao, _) = MontarEscalacao();
        var relatorio = Temporada.JogarRodada(new Dictionary<string, TimeEscalado>(StringComparer.Ordinal) { [Clube.Id] = escalacao });
        UltimaRodada = SimularCopaSeSemMeuClube(relatorio);
        FixarEscalacaoQueJogou(escalacao);
        AvaliarDiretoria(relatorio);
        MercadoDaIa(relatorio.JogosPorDivisao.Count > 0);
        return UltimaRodada;
    }

    private void ExigirEmpregado()
    {
        if (Demitido)
        {
            throw new InvalidOperationException("Você foi demitido: aceite uma proposta para continuar.");
        }
    }

    private void AvaliarDiretoria(RelatorioRodada relatorio)
    {
        if (relatorio.JogosPorDivisao.Count == 0 || !relatorio.JogosPorDivisao.TryGetValue(MinhaCompeticao.Divisao.Id, out var jogos))
        {
            return;
        }

        var meu = jogos.FirstOrDefault(j => j.Placar.Jogo.MandanteId == Clube.Id || j.Placar.Jogo.VisitanteId == Clube.Id);
        if (meu is null)
        {
            return;
        }

        var emCasa = meu.Placar.Jogo.MandanteId == Clube.Id;
        var pro = emCasa ? meu.Placar.GolsMandante : meu.Placar.GolsVisitante;
        var contra = emCasa ? meu.Placar.GolsVisitante : meu.Placar.GolsMandante;
        var posicao = Temporada.Tabela(MinhaCompeticao.Divisao.Id).First(l => l.ClubeId == Clube.Id).Posicao;

        Confianca = Diretoria.AtualizarConfianca(Confianca, pro, contra, posicao, MetaPosicao, Temporada.RodadaAtual);
        if (!Temporada.Encerrada && Diretoria.DeveDemitir(Confianca, Temporada.RodadaAtual))
        {
            Demitido = true;
            var aleatorio = new Dominio.Aleatoriedade.GeradorAleatorio(
                SementeDoAno(Temporada.Ano) ^ GeradorDeMundo.HashEstavel($"demissao/{Temporada.RodadaAtual}"));
            _propostas = [.. Diretoria.GerarPropostas(Mundo, Clube, porDemissao: true, aleatorio)];
        }
    }

    private RelatorioRodada SimularCopaSeSemMeuClube(RelatorioRodada relatorio)
    {
        while (Temporada.DataEstadualAtual < Temporada.DatasEstaduais
               && (ProximoJogoEstadual is null || ProximoJogoEstadual.Value.Data > Temporada.DataEstadualAtual + 1))
        {
            Temporada.JogarRodada();
        }

        if (Temporada.CopaPendente is not null && !MeuClubeNaCopaPendente)
        {
            var copa = Temporada.JogarRodada();
            relatorio = new RelatorioRodada(relatorio.Rodada, relatorio.JogosPorDivisao, copa.JogosDaCopa, relatorio.DataEstadual, relatorio.JogosEstaduais);
        }

        if (Temporada.ContinentalPendente is not null && !MeuClubeNaContinentalPendente)
        {
            Temporada.JogarRodada();
        }

        // Quando o campeonato do meu clube já acabou (ex.: Série C na rodada 27, Série D na 24 ou Série A na 38
        // enquanto a Série B joga o playoff), avança automaticamente até o próximo jogo do meu clube ou o fim da temporada.
        while (Temporada.DataEstadualAtual >= Temporada.DatasEstaduais && !Temporada.Encerrada && ProximoJogo is null)
        {
            if (Temporada.CopaPendente is not null && MeuClubeNaCopaPendente)
            {
                break;
            }

            if (Temporada.ContinentalPendente is not null && MeuClubeNaContinentalPendente)
            {
                break;
            }

            Temporada.JogarRodada();
        }

        return relatorio;
    }

    // ------------------------------------------------------------------ mercado

    /// <summary>A janela de transferências está aberta agora (antes da próxima rodada)?</summary>
    public bool JanelaAberta => !Temporada.Encerrada && Mercado.Transferencias.JanelaAberta(Temporada.RodadaAtual);

    /// <summary>Compra um jogador de outro clube (janela aberta) ou contrata um agente livre.</summary>
    public void Comprar(int jogadorId)
    {
        ExigirForaDoAoVivo();
        var jogador = Mundo.Clubes.SelectMany(c => c.Elenco).Concat(Mundo.AgentesLivres).FirstOrDefault(j => j.Id == jogadorId)
            ?? throw new KeyNotFoundException("Jogador não encontrado.");
        if (Temporada.Encerrada)
        {
            throw new InvalidOperationException("A temporada acabou: comece a próxima para negociar.");
        }

        Mercado.Transferencias.Comprar(Mundo, Clube, jogador, Temporada.RodadaAtual);
    }

    /// <summary>Vende um jogador do elenco para a melhor oferta.</summary>
    public Mercado.Oferta Vender(int jogadorId)
    {
        ExigirForaDoAoVivo();
        if (Temporada.Encerrada)
        {
            throw new InvalidOperationException("A temporada acabou: comece a próxima para negociar.");
        }

        var oferta = Mercado.Transferencias.Vender(Mundo, Clube, JogadorDoElenco(jogadorId), Temporada.RodadaAtual);
        if (Tatica.Titulares.Contains(jogadorId) || Tatica.Reservas.Contains(jogadorId))
        {
            UsarEscalacaoAutomatica();
        }

        return oferta;
    }

    /// <summary>Negócios da IA logo depois da última rodada (só para exibir; não vai para o save).</summary>
    public IReadOnlyList<Mercado.Transferencia> UltimasTransferencias { get; private set; } = [];

    private readonly List<Mercado.PropostaRecebida> _propostasRecebidas = [];

    /// <summary>Propostas recebidas da IA ou do exterior por jogadores do seu elenco na janela atual (D-052).</summary>
    public IReadOnlyList<Mercado.PropostaRecebida> PropostasRecebidas => _propostasRecebidas;

    private List<Jogador> _base = [];
    public IReadOnlyList<Jogador> Base => _base;

    public Mercado.MissaoOlheiro? MissaoOlheiro { get; private set; }

    private List<Jogador> _descobertas = [];
    public IReadOnlyList<Jogador> DescobertasOlheiro => _descobertas;

    private int _proximoIdExtra;

    private void GerarBaseAtual()
    {
        _proximoIdExtra = Math.Max(_proximoIdExtra, Mundo.MaiorIdDeJogador + 1000);
        var aleatorio = new Dominio.Aleatoriedade.GeradorAleatorio(
            SementeDoAno(Temporada.Ano) ^ GeradorDeMundo.HashEstavel($"base/{Clube.Id}"));
        _base = Mercado.BaseEOlheiros.GerarBase(Clube, Temporada.Ano, ref _proximoIdExtra, aleatorio);
    }

    /// <summary>Promove um garoto da base opcional para o elenco profissional (contrato de 4 anos, salário de base).</summary>
    public void PromoverDaBase(int jogadorId)
    {
        ExigirForaDoAoVivo();
        ExigirEmpregado();
        if (Clube.Elenco.Count >= Mercado.Transferencias.ElencoMaximo)
        {
            throw new InvalidOperationException($"O elenco já tem {Mercado.Transferencias.ElencoMaximo} jogadores.");
        }

        var idx = _base.FindIndex(j => j.Id == jogadorId);
        if (idx < 0)
        {
            throw new KeyNotFoundException("Jogador não encontrado na base.");
        }

        var jovem = _base[idx];
        _base.RemoveAt(idx);
        var salario = Math.Max(3_000m, Math.Round(Mercado.Valores.SalarioPedido(jovem) * 0.6m / 1_000m) * 1_000m);
        jovem.AssinarContrato(new Contrato(Clube.Id, salario, Mundo.TemporadaAtual + 3));
        Clube.AdicionarAoElenco(jovem);
    }

    /// <summary>Envia um olheiro para uma região do mundo (volta em 3 rodadas com 3 descobertas).</summary>
    public void EnviarOlheiro(Mercado.RegiaoOlheiro regiao, Mercado.PerfilOlheiro perfil)
    {
        ExigirForaDoAoVivo();
        ExigirEmpregado();
        if (MissaoOlheiro is not null)
        {
            throw new InvalidOperationException("Já existe uma missão de olheiro em andamento.");
        }

        var custo = Mercado.BaseEOlheiros.CustoMissao(regiao);
        if (Clube.Caixa < custo)
        {
            throw new InvalidOperationException("Caixa insuficiente para enviar o olheiro.");
        }

        Clube.Lancar(CategoriaFinanceira.Infraestrutura, -custo);
        MissaoOlheiro = new Mercado.MissaoOlheiro(regiao, perfil, Mercado.BaseEOlheiros.DuracaoMissao);
    }

    /// <summary>Contrata um jogador descoberto pelo olheiro pelo valor de mercado.</summary>
    public void ContratarDescoberta(int jogadorId)
    {
        ExigirForaDoAoVivo();
        ExigirEmpregado();
        if (Clube.Elenco.Count >= Mercado.Transferencias.ElencoMaximo)
        {
            throw new InvalidOperationException($"O elenco já tem {Mercado.Transferencias.ElencoMaximo} jogadores.");
        }

        var idx = _descobertas.FindIndex(j => j.Id == jogadorId);
        if (idx < 0)
        {
            throw new KeyNotFoundException("Jogador não encontrado no relatório do olheiro.");
        }

        var jogador = _descobertas[idx];
        var preco = Mercado.Valores.ValorDeMercado(jogador, Mundo.TemporadaAtual);
        if (Clube.Caixa < preco)
        {
            throw new InvalidOperationException("Caixa insuficiente para contratar este jogador.");
        }

        _descobertas.RemoveAt(idx);
        Clube.Lancar(CategoriaFinanceira.CompraDeJogadores, -preco);
        var salario = Mercado.Valores.SalarioPedido(jogador);
        var anos = Mercado.Transferencias.AnosDeContrato(jogador);
        jogador.AssinarContrato(new Contrato(Clube.Id, salario, Mundo.TemporadaAtual + anos - 1));
        Clube.AdicionarAoElenco(jogador);
    }

    /// <summary>Contrata um empréstimo bancário (15% de juros, pago em 20 parcelas por rodada).</summary>
    public void PegarEmprestimo(decimal valor)
    {
        ExigirForaDoAoVivo();
        ExigirEmpregado();
        if (Clube.DividaBancaria > 0m)
        {
            throw new InvalidOperationException("Você já possui um empréstimo ativo. Quite-o antes de pegar outro.");
        }

        if (valor is < 1_000_000m or > 50_000_000m)
        {
            throw new ArgumentOutOfRangeException(nameof(valor), "Valor do empréstimo deve ficar entre R$ 1 mi e R$ 50 mi.");
        }

        var totalComJuros = Math.Round(valor * 1.15m);
        var parcela = Math.Ceiling(totalComJuros / 20m);
        Clube.MovimentarCaixa(valor);
        Clube.DefinirEmprestimo(totalComJuros, parcela);
    }

    /// <summary>Quita antecipadamente todo o saldo devedor do empréstimo bancário.</summary>
    public void QuitarEmprestimo()
    {
        ExigirForaDoAoVivo();
        ExigirEmpregado();
        if (Clube.DividaBancaria <= 0m)
        {
            throw new InvalidOperationException("Não há empréstimo ativo.");
        }

        if (Clube.Caixa < Clube.DividaBancaria)
        {
            throw new InvalidOperationException("Caixa insuficiente para quitar o empréstimo.");
        }

        var valor = Clube.DividaBancaria;
        Clube.DefinirEmprestimo(0m, 0m);
        Clube.Lancar(CategoriaFinanceira.CustosOperacionais, -valor);
    }

    /// <summary>Traz um jogador jovem (≤ 23 anos) de outro clube por empréstimo de 1 temporada (50% do salário, sem custo de compra).</summary>
    public void EmprestarJogador(int jogadorId)
    {
        ExigirForaDoAoVivo();
        ExigirEmpregado();
        if (!JanelaAberta)
        {
            throw new InvalidOperationException("A janela de transferências está fechada.");
        }

        if (Clube.Elenco.Count >= Mercado.Transferencias.ElencoMaximo)
        {
            throw new InvalidOperationException($"O elenco já tem {Mercado.Transferencias.ElencoMaximo} jogadores.");
        }

        var origem = Mundo.Clubes.FirstOrDefault(c => c.Id != Clube.Id && c.Elenco.Any(j => j.Id == jogadorId))
            ?? throw new KeyNotFoundException("Jogador não disponível para empréstimo.");
        var jogador = origem.Elenco.First(j => j.Id == jogadorId);
        if (jogador.Idade > 23)
        {
            throw new InvalidOperationException("Apenas jogadores até 23 anos estão disponíveis para empréstimo.");
        }

        if (origem.Elenco.Count <= 18)
        {
            throw new InvalidOperationException($"{origem.Nome} não pode emprestar jogadores agora (elenco curto).");
        }

        origem.RemoverDoElenco(jogador.Id);
        var salario = Math.Max(3_000m, Math.Round(Mercado.Valores.SalarioPedido(jogador) * 0.5m / 1_000m) * 1_000m);
        jogador.AssinarContrato(new Contrato(Clube.Id, salario, Mundo.TemporadaAtual));
        Clube.AdicionarAoElenco(jogador);
    }

    public void DescartarDescoberta(int jogadorId)
    {
        ExigirForaDoAoVivo();
        _descobertas.RemoveAll(j => j.Id == jogadorId);
    }

    private void AvancarOlheiro()
    {
        if (MissaoOlheiro is not { } missao)
        {
            return;
        }

        var restantes = missao.RodadasRestantes - 1;
        if (restantes > 0)
        {
            MissaoOlheiro = missao with { RodadasRestantes = restantes };
            return;
        }

        MissaoOlheiro = null;
        _proximoIdExtra = Math.Max(_proximoIdExtra, Mundo.MaiorIdDeJogador + 1000);
        var aleatorio = new Dominio.Aleatoriedade.GeradorAleatorio(
            SementeDoAno(Temporada.Ano) ^ GeradorDeMundo.HashEstavel($"olheiro/{Temporada.RodadaAtual}/{missao.Regiao}/{missao.Perfil}"));
        _descobertas = Mercado.BaseEOlheiros.GerarDescobertas(Clube, missao.Regiao, missao.Perfil, Temporada.Ano, ref _proximoIdExtra, aleatorio);
    }

    /// <summary>
    /// Responde a uma proposta recebida: "aceitar", "recusar" ou "contraproposta" (+20%).
    /// Devolve uma mensagem curta para exibir ao jogador (ou nulo).
    /// </summary>
    public string? ResponderPropostaRecebida(int jogadorId, string acao)
    {
        ExigirForaDoAoVivo();
        var indice = _propostasRecebidas.FindIndex(p => p.JogadorId == jogadorId);
        if (indice < 0)
        {
            throw new InvalidOperationException("Não há proposta pendente para esse jogador.");
        }

        var proposta = _propostasRecebidas[indice];
        switch (acao)
        {
            case "recusar":
                _propostasRecebidas.RemoveAt(indice);
                return null;
            case "aceitar":
            {
                var jogador = JogadorDoElenco(jogadorId);
                Mercado.Transferencias.ConcluirPropostaRecebida(Mundo, Clube, jogador, proposta);
                _propostasRecebidas.RemoveAt(indice);
                if (Tatica.Titulares.Contains(jogadorId) || Tatica.Reservas.Contains(jogadorId))
                {
                    UsarEscalacaoAutomatica();
                }

                return $"{jogador.Nome} vendido para {proposta.CompradorNome}.";
            }
            case "contraproposta":
            {
                if (proposta.ContrapropostaFeita)
                {
                    throw new InvalidOperationException("Você já fez uma contraproposta para essa oferta.");
                }

                var aleatorio = new Dominio.Aleatoriedade.GeradorAleatorio(
                    SementeDoAno(Temporada.Ano) ^ GeradorDeMundo.HashEstavel($"contra/{Temporada.RodadaAtual}/{jogadorId}"));
                if (aleatorio.Chance(0.55))
                {
                    var novoValor = Math.Round(proposta.Valor * 1.2m / 50_000m) * 50_000m;
                    _propostasRecebidas[indice] = proposta with { Valor = novoValor, ContrapropostaFeita = true };
                    return $"{proposta.CompradorNome} aceitou subir a proposta em 20%!";
                }

                _propostasRecebidas.RemoveAt(indice);
                return $"{proposta.CompradorNome} recusou a contraproposta e desistiu do negócio.";
            }
            default:
                throw new ArgumentException($"Ação \"{acao}\" desconhecida.", nameof(acao));
        }
    }

    /// <summary>Depois de cada rodada do Brasileirão, com a janela aberta, a IA compra e vende (sorteio pela seed da rodada).</summary>
    private void MercadoDaIa(bool rodadaDoBrasileirao)
    {
        UltimasTransferencias = [];
        if (!JanelaAberta)
        {
            _propostasRecebidas.Clear();
        }

        // Nas datas de estaduais e na Copa a IA não negocia: o ritmo do mercado segue o das rodadas do Brasileirão (D-042).
        if (!rodadaDoBrasileirao || Temporada.Encerrada || Temporada.RodadaAtual == 0)
        {
            return;
        }

        var aleatorio = new Dominio.Aleatoriedade.GeradorAleatorio(
            SementeDoAno(Temporada.Ano) ^ GeradorDeMundo.HashEstavel($"mercado/{Temporada.RodadaAtual}"));
        UltimasTransferencias = Mercado.Transferencias.MovimentarIa(Mundo, Clube.Id, Temporada.RodadaAtual, aleatorio);
        AvancarOlheiro();
        AvaliarConviteSelecaoDuranteTemporada();

        if (JanelaAberta && _propostasRecebidas.Count < 2)
        {
            var jaOfertados = _propostasRecebidas.Select(p => p.JogadorId).ToHashSet();
            var seedProposta = new Dominio.Aleatoriedade.GeradorAleatorio(
                SementeDoAno(Temporada.Ano) ^ GeradorDeMundo.HashEstavel($"proposta-recebida/{Temporada.RodadaAtual}"));
            if (Mercado.Transferencias.GerarPropostaRecebida(Mundo, Clube, Temporada.RodadaAtual, jaOfertados, seedProposta) is { } nova)
            {
                _propostasRecebidas.Add(nova);
            }
        }
    }

    // ------------------------------------------------------------------ ao vivo

    /// <summary>Rodada sendo jogada ao vivo (nula fora dela).</summary>
    public RodadaEmAndamento? AoVivo => Temporada.EmAndamento;

    /// <summary>O jogo do clube do jogador na rodada ao vivo.</summary>
    public JogoEmAndamento? MeuJogoAoVivo => AoVivo?.JogoDo(Clube.Id);

    /// <summary>Time do jogador dentro da partida ao vivo.</summary>
    public TimeEmJogo? MeuTimeAoVivo =>
        MeuJogoAoVivo is { } jogo ? (jogo.Mandante.Id == Clube.Id ? jogo.Partida.Mandante : jogo.Partida.Visitante) : null;

    private TimeEscalado? _escalacaoAoVivo;

    /// <summary>
    /// Começa a rodada ao vivo: o jogador decide pelo seu time (sem treinador automático); os outros clubes seguem com a IA.
    /// </summary>
    public RodadaEmAndamento IniciarRodadaAoVivo()
    {
        ExigirEmpregado();
        var (escalacao, _) = MontarEscalacao();
        _escalacaoAoVivo = escalacao;
        return Temporada.IniciarRodada(
            new Dictionary<string, TimeEscalado>(StringComparer.Ordinal) { [Clube.Id] = escalacao },
            new HashSet<string>(StringComparer.Ordinal) { Clube.Id });
    }

    /// <summary>Avança um minuto em todos os jogos da rodada ao vivo e devolve os eventos novos do jogo do jogador.</summary>
    public IReadOnlyList<EventoPartida> AvancarMinutoAoVivo()
    {
        var rodada = AoVivo ?? throw new InvalidOperationException("Não há rodada ao vivo.");
        var partida = MeuJogoAoVivo?.Partida;
        var antes = partida?.Eventos.Count ?? 0;
        rodada.AvancarMinuto();
        return partida is null ? [] : [.. partida.Eventos.Skip(antes)];
    }

    /// <summary>Aplica uma decisão do jogador no jogo dele.</summary>
    public EventoPartida DecidirAoVivo(Decisao decisao)
    {
        var jogo = MeuJogoAoVivo ?? throw new InvalidOperationException("Não há jogo ao vivo.");
        var equipe = jogo.Mandante.Id == Clube.Id ? Equipe.Mandante : Equipe.Visitante;
        return MotorDePartida.AplicarDecisao(jogo.Partida, equipe, decisao);
    }

    /// <summary>
    /// Troca a formação durante o jogo, reposicionando quem está em campo onde cada um rende mais.
    /// Com jogadores a menos, as últimas posições da formação (as de ataque) ficam vazias.
    /// </summary>
    public EventoPartida TrocarFormacaoAoVivo(Formacao formacao)
    {
        ArgumentNullException.ThrowIfNull(formacao);
        var time = MeuTimeAoVivo ?? throw new InvalidOperationException("Não há jogo ao vivo.");
        var deLinha = time.EmCampo.Where(j => j.Posicao != Posicao.Goleiro).Select(j => j.Jogador).ToArray();
        var posicoes = formacao.Posicoes.Take(deLinha.Length).ToArray();
        var ordem = Escalador.Distribuir(deLinha, posicoes);
        return DecidirAoVivo(new TrocaDeFormacao(formacao, [.. ordem.Select(j => j.Id)]));
    }

    /// <summary>Define a ordem dos batedores do clube do jogador nos pênaltis e libera a disputa.</summary>
    public void DefinirOrdemPenaltis(IReadOnlyList<int> ordemIds)
    {
        var jogo = MeuJogoAoVivo ?? throw new InvalidOperationException("Não há jogo ao vivo.");
        var penaltis = jogo.Penaltis ?? throw new InvalidOperationException("Não há disputa de pênaltis em andamento.");
        var equipe = jogo.Mandante.Id == Clube.Id ? Equipe.Mandante : Equipe.Visitante;
        penaltis.DefinirOrdem(equipe, ordemIds);
    }

    /// <summary>Fecha a rodada ao vivo (todos os jogos precisam ter acabado) e aplica o pós-jogo.</summary>
    public RelatorioRodada ConcluirRodadaAoVivo()
    {
        var escalacao = _escalacaoAoVivo ?? throw new InvalidOperationException("Não há rodada ao vivo.");
        var mentalidadeFinal = MeuTimeAoVivo?.Mentalidade ?? Tatica.Mentalidade;
        var marcacaoFinal = MeuTimeAoVivo?.Marcacao ?? Tatica.Marcacao;
        var concentracaoFinal = MeuTimeAoVivo?.Concentracao ?? Tatica.Concentracao;
        var relatorio = Temporada.ConcluirRodada();
        UltimaRodada = SimularCopaSeSemMeuClube(relatorio);
        _escalacaoAoVivo = null;
        FixarEscalacaoQueJogou(escalacao);
        Tatica = Tatica with { Mentalidade = mentalidadeFinal, Marcacao = marcacaoFinal, Concentracao = concentracaoFinal };
        AvaliarDiretoria(relatorio);
        MercadoDaIa(relatorio.JogosPorDivisao.Count > 0);
        return UltimaRodada;
    }

    /// <summary>A tática passa a ser a escalação que de fato começou o jogo (sem lesionados/suspensos da rodada anterior).</summary>
    private void FixarEscalacaoQueJogou(TimeEscalado escalacao) =>
        Tatica = (Tatica with { Titulares = [.. escalacao.Titulares.Select(j => j.Id)], Reservas = [.. escalacao.Reservas.Select(j => j.Id)] }).Normalizada();

    private IReadOnlyList<Competicoes.VagaContinental>? _vagasProximoAno;
    private readonly List<Competicoes.TorneioEspecialPendente> _torneiosEspeciais = [];
    private readonly List<string> _titulosEspeciaisDoAno = [];

    public IReadOnlyList<Competicoes.TorneioEspecialPendente> TorneiosEspeciaisPendentes => _torneiosEspeciais;
    public Competicoes.ResultadoTorneioEspecial? UltimoTorneioEspecial { get; private set; }

    private bool _conviteSelecaoOferecidoNoAno;
    public bool ConviteSelecaoPendente { get; private set; }
    public bool TreinadorDaSelecao { get; private set; }
    public bool TorneioSelecaoDisponivel { get; private set; }
    public Competicoes.ResultadoTorneioSelecao? UltimoTorneioSelecao { get; private set; }

    private void AvaliarConviteSelecaoDuranteTemporada()
    {
        if (TreinadorDaSelecao || ConviteSelecaoPendente || _conviteSelecaoOferecidoNoAno || Temporada.RodadaAtual < 15)
        {
            return;
        }

        if (MinhaCompeticao.Divisao.Id != Mundo.Divisoes[0].Id)
        {
            return;
        }

        var pos = Temporada.Tabela(MinhaCompeticao.Divisao.Id).FirstOrDefault(l => l.ClubeId == Clube.Id)?.Posicao;
        if (pos is <= 3)
        {
            ConviteSelecaoPendente = true;
            _conviteSelecaoOferecidoNoAno = true;
        }
    }

    /// <summary>Aceita ou recusa o convite da CBF para comandar a Seleção Brasileira em paralelo ao clube.</summary>
    public void ResponderConviteSelecao(bool aceitar)
    {
        ExigirForaDoAoVivo();
        if (!ConviteSelecaoPendente)
        {
            throw new InvalidOperationException("Não há convite pendente da Seleção Brasileira.");
        }

        ConviteSelecaoPendente = false;
        if (aceitar)
        {
            TreinadorDaSelecao = true;
            TorneioSelecaoDisponivel = true;
            Confianca = Math.Clamp(Confianca + 10, 0, 100);
        }
    }

    /// <summary>Convoca os melhores atletas do futebol brasileiro e disputa a Copa América / Copa do Mundo do ano.</summary>
    public Competicoes.ResultadoTorneioSelecao DisputarTorneioSelecao()
    {
        ExigirForaDoAoVivo();
        ExigirEmpregado();
        if (!TreinadorDaSelecao || !TorneioSelecaoDisponivel)
        {
            throw new InvalidOperationException("O torneio da Seleção Brasileira não está disponível agora.");
        }

        var resultado = Competicoes.SelecaoBrasileira.DisputarTorneio(Mundo, Temporada.Ano, SementeDoAno(Temporada.Ano));
        TorneioSelecaoDisponivel = false;
        UltimoTorneioSelecao = resultado;
        if (resultado.Campeao)
        {
            _titulosEspeciaisDoAno.Add(resultado.NomeTorneio);
            Confianca = Math.Clamp(Confianca + 12, 0, 100);
        }

        return resultado;
    }

    /// <summary>Disputa uma final especial (Supercopa Rei, Recopa Sul-Americana ou Mundial de Clubes).</summary>
    public Competicoes.ResultadoTorneioEspecial DisputarTorneioEspecial(string tipo)
    {
        ExigirForaDoAoVivo();
        ExigirEmpregado();
        var idx = _torneiosEspeciais.FindIndex(t => t.Tipo == tipo);
        if (idx < 0)
        {
            throw new InvalidOperationException("Torneio especial não disponível no momento.");
        }

        var torneio = _torneiosEspeciais[idx];
        var (escalacao, _) = MontarEscalacao();
        var resultado = Competicoes.TorneiosEspeciais.Jogar(torneio, Clube, escalacao, Mundo, Temporada.Ano, SementeDoAno(Temporada.Ano));
        _torneiosEspeciais.RemoveAt(idx);
        UltimoTorneioEspecial = resultado;
        if (resultado.Venci)
        {
            _titulosEspeciaisDoAno.Add(resultado.Nome);
            Confianca = Math.Clamp(Confianca + 8, 0, 100);
        }

        return resultado;
    }

    private void PrepararTorneiosEspeciais2026()
    {
        if (Mundo.TemporadaAtual != 2026)
        {
            return;
        }

        if (Clube.Id == "flamengo" && Mundo.Clubes.Any(c => c.Id == "corinthians"))
        {
            var cor = Mundo.Clube("corinthians");
            _torneiosEspeciais.Add(new Competicoes.TorneioEspecialPendente("supercopa", "Supercopa Rei", cor.Id, cor.Nome, cor.Sigla, Competicoes.TorneiosEspeciais.PremioSupercopa));
            _torneiosEspeciais.Add(new Competicoes.TorneioEspecialPendente("recopa", "Recopa Sul-Americana", "ext-lanus", "Lanús", "LAN", Competicoes.TorneiosEspeciais.PremioRecopa));
        }
        else if (Clube.Id == "corinthians" && Mundo.Clubes.Any(c => c.Id == "flamengo"))
        {
            var fla = Mundo.Clube("flamengo");
            _torneiosEspeciais.Add(new Competicoes.TorneioEspecialPendente("supercopa", "Supercopa Rei", fla.Id, fla.Nome, fla.Sigla, Competicoes.TorneiosEspeciais.PremioSupercopa));
        }
    }

    /// <summary>Fecha a temporada (acesso, evolução, base...) e começa a próxima.</summary>
    public ResultadoTemporada EncerrarTemporada()
    {
        var minhaDivisao = MinhaCompeticao.Divisao;
        var posicaoFinal = Temporada.Tabela(minhaDivisao.Id).First(l => l.ClubeId == Clube.Id).Posicao;
        var metaCumprida = posicaoFinal <= MetaPosicao;
        var titulos = new List<string>();
        if (posicaoFinal == 1)
        {
            titulos.Add(minhaDivisao.Nome);
        }

        if (Temporada.Copa?.Campeao == Clube.Id)
        {
            titulos.Add("Copa do Brasil");
        }

        if (Temporada.Libertadores?.Campeao == Clube.Id)
        {
            titulos.Add("Libertadores");
        }

        if (Temporada.SulAmericana?.Campeao == Clube.Id)
        {
            titulos.Add("Sul-Americana");
        }

        if (MeuEstadual?.Campeao == Clube.Id)
        {
            titulos.Add(MeuEstadual.Definicao.Nome);
        }

        titulos.AddRange(_titulosEspeciaisDoAno);
        _titulosEspeciaisDoAno.Clear();

        _historico.Add(new RegistroDeCarreira(Temporada.Ano, Clube.Id, Clube.Nome, minhaDivisao.Nome, posicaoFinal, titulos));

        var campSerieA = Temporada.Tabela(Mundo.Divisoes[0].Id)[0].ClubeId;
        var campCopa = Temporada.Copa?.Campeao;
        var campLib = Temporada.Libertadores?.Campeao;
        var campSula = Temporada.SulAmericana?.Campeao;

        var resultado = FimDeTemporada.Encerrar(Temporada, Mundo, SementeDoAno(Temporada.Ano), Clube.Id);
        _vagasProximoAno = resultado.VagasContinentais;

        _torneiosEspeciais.Clear();
        UltimoTorneioEspecial = null;
        _conviteSelecaoOferecidoNoAno = false;
        UltimoTorneioSelecao = null;
        if (TreinadorDaSelecao)
        {
            TorneioSelecaoDisponivel = true;
        }
        else if ((minhaDivisao.Id == Mundo.Divisoes[0].Id && posicaoFinal <= 4) || campCopa == Clube.Id || campLib == Clube.Id)
        {
            ConviteSelecaoPendente = true;
        }
        if (campCopa is not null && campSerieA != campCopa && (Clube.Id == campSerieA || Clube.Id == campCopa))
        {
            var adv = Mundo.Clube(Clube.Id == campSerieA ? campCopa : campSerieA);
            _torneiosEspeciais.Add(new Competicoes.TorneioEspecialPendente("supercopa", "Supercopa Rei", adv.Id, adv.Nome, adv.Sigla, Competicoes.TorneiosEspeciais.PremioSupercopa));
        }

        if (campLib is not null && campSula is not null && campLib != campSula && (Clube.Id == campLib || Clube.Id == campSula))
        {
            var advId = Clube.Id == campLib ? campSula : campLib;
            var (advNome, advSigla) = Competicoes.CatalogoContinental.Buscar(advId) is { } ext
                ? (ext.Nome, ext.Sigla)
                : (Mundo.Clube(advId).Nome, Mundo.Clube(advId).Sigla);
            _torneiosEspeciais.Add(new Competicoes.TorneioEspecialPendente("recopa", "Recopa Sul-Americana", advId, advNome, advSigla, Competicoes.TorneiosEspeciais.PremioRecopa));
        }

        if (campLib == Clube.Id)
        {
            var eur = Competicoes.TorneiosEspeciais.SortearEuropeu(Mundo.TemporadaAtual, SementeDoAno(Mundo.TemporadaAtual));
            _torneiosEspeciais.Add(new Competicoes.TorneioEspecialPendente("mundial", "Mundial de Clubes", eur.Id, eur.Nome, eur.Sigla, Competicoes.TorneiosEspeciais.PremioMundial));
        }

        if (metaCumprida || titulos.Count > 0)
        {
            var aleatorio = new Dominio.Aleatoriedade.GeradorAleatorio(
                SementeDoAno(resultado.Ano) ^ GeradorDeMundo.HashEstavel("propostas-fim"));
            _propostas = [.. Diretoria.GerarPropostas(Mundo, Clube, porDemissao: false, aleatorio)];
        }
        else
        {
            _propostas = [];
        }

        Confianca = Math.Clamp(Confianca + (titulos.Count > 0 ? 20 : metaCumprida ? 10 : -15), 35, 85);
        Temporada = NovaTemporada();
        UltimaRodada = null;
        AtualizarMeta();
        GerarBaseAtual();

        // Aposentados e novos jovens: refaz a escalação, mantendo a mentalidade.
        UsarEscalacaoAutomatica();
        return resultado;
    }

    private Temporada NovaTemporada() => new(Mundo, SementeDoAno(Mundo.TemporadaAtual), vagasContinentais: _vagasProximoAno);

    private ulong SementeDoAno(int ano) => Seed ^ GeradorDeMundo.HashEstavel($"temporada/{ano}");

    private static string Motivo(Jogador jogador) =>
        jogador.RodadasLesionado > 0 ? "lesionado"
        : jogador.RodadasSuspenso > 0 ? "suspenso"
        : "indisponível";
}
