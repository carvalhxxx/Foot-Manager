using System.Text.Json.Serialization;

namespace Jogo.Aplicacao;

// Contrato de dados com a interface web (JSON em camelCase).
// Qualquer mudança aqui precisa ser espelhada em web/src/nucleo/contrato.ts.

public sealed record ErroDto(string Arquivo, string Local, string Mensagem);

/// <summary>Envelope de toda resposta: { ok: true, dados } ou { ok: false, erros }.</summary>
public sealed record Resposta<T>(bool Ok, T? Dados, IReadOnlyList<ErroDto>? Erros)
{
    public static Resposta<T> Sucesso(T dados) => new(true, dados, null);

    public static Resposta<T> Falha(params ErroDto[] erros) => new(false, default, erros);

    public static Resposta<T> Falha(string mensagem) => Falha(new ErroDto("", "", mensagem));
}

public sealed record ClubeResumoDto(
    string Id, string Nome, string Sigla, string Cidade, string Uf,
    string CorPrimaria, string CorSecundaria, double ForcaTop11, int Jogadores, int Torcida);

public sealed record DivisaoResumoDto(string Id, string Nome, IReadOnlyList<ClubeResumoDto> Clubes);

public sealed record ResumoMundoDto(string Nome, int Temporada, int TotalJogadores, IReadOnlyList<DivisaoResumoDto> Divisoes);

// ------------------------------------------------------------------ carreira

public sealed record ProximoJogoDto(int Rodada, ClubeResumoDto Adversario, bool EmCasa, string? DicaAnalista = null);

public sealed record ResultadoRecenteDto(int Rodada, string AdversarioSigla, bool EmCasa, int GolsPro, int GolsContra);

public sealed record DiretoriaDto(int Confianca, int MetaPosicao, string MetaDescricao, bool Demitido, IReadOnlyList<ClubeResumoDto> Propostas);

public sealed record RegistroDeCarreiraDto(int Ano, string ClubeNome, string DivisaoNome, int Posicao, IReadOnlyList<string> Titulos);

public sealed record PropostaRecebidaDto(
    int JogadorId, string JogadorNome, string JogadorPosicao, int JogadorForca,
    string CompradorNome, decimal Valor, bool ContrapropostaFeita);

public sealed record ContinentalEstadoDto(string Nome, string Fase, int Perna, string AdversarioNome, bool EmCasa);

public sealed record EstadoDto(
    int Ano,
    int RodadaAtual,
    int TotalRodadas,
    bool TemporadaEncerrada,
    ClubeResumoDto Clube,
    string DivisaoId,
    string DivisaoNome,
    int Posicao,
    int Pontos,
    ProximoJogoDto? ProximoJogo,
    IReadOnlyList<ResultadoRecenteDto> UltimosResultados,
    IReadOnlyList<string> AjustesNaEscalacao,
    bool RodadaAoVivo,
    bool JanelaAberta,
    int ContratosAcabando,
    CopaEstadoDto? Copa = null,
    EstaduaisEstadoDto? Estaduais = null,
    DiretoriaDto? Diretoria = null,
    ContinentalEstadoDto? Continental = null,
    IReadOnlyList<PropostaRecebidaDto>? PropostasRecebidas = null,
    IReadOnlyList<NoticiaDto>? Noticias = null,
    IReadOnlyList<TorneioEspecialDto>? TorneiosEspeciais = null,
    ResultadoTorneioEspecialDto? UltimoTorneioEspecial = null,
    SelecaoDto? Selecao = null);

public sealed record SelecaoDto(
    bool ConvitePendente,
    bool Treinador,
    bool TorneioDisponivel,
    string NomeTorneioAtual,
    ResultadoSelecaoDto? UltimoResultado);

public sealed record ConvocadoSelecaoDto(string Nome, string Posicao, string ClubeNome, int Forca);

public sealed record JogoSelecaoDto(
    string Fase,
    string AdversarioNome,
    string AdversarioSigla,
    int GolsBrasil,
    int GolsAdversario,
    int? PenaltisBrasil,
    int? PenaltisAdversario,
    bool BrasilVenceu);

public sealed record ResultadoSelecaoDto(
    string NomeTorneio,
    int Ano,
    IReadOnlyList<ConvocadoSelecaoDto> Convocados,
    IReadOnlyList<JogoSelecaoDto> Jogos,
    bool Campeao,
    string ResumoFinal);

public sealed record TorneioEspecialDto(string Tipo, string Nome, string AdversarioNome, string AdversarioSigla, decimal PremioCampeao);

public sealed record ResultadoTorneioEspecialDto(
    string Tipo, string Nome, string MeuNome, string AdversarioNome,
    int GolsMeu, int GolsAdversario, int? PenaltisMeu, int? PenaltisAdversario,
    bool Venci, decimal PremioRecebido);

public sealed record NoticiaDto(string Categoria, string Manchete);

public sealed record PremioJogadorDto(string JogadorNome, string ClubeSigla, string Detalhe);

public sealed record PremiosDivisaoDto(
    string DivisaoNome,
    PremioJogadorDto? Craque,
    PremioJogadorDto? Artilheiro,
    PremioJogadorDto? MelhorGoleiro,
    PremioJogadorDto? Revelacao);

/// <summary>
/// Situação do clube na Copa do Brasil: "vivo" (com próximo jogo), "eliminado" (fase em que caiu) ou "campeao".
/// O jogo acontece no meio de semana, logo depois da rodada <see cref="ProximoJogoCopaDto.DepoisDaRodada"/>.
/// </summary>
/// <summary>
/// Estaduais da temporada (jogados antes da 1ª rodada). Situação do meu clube: "vivo", "eliminado",
/// "nao-classificado", "campeao" ou "encerrado" (o estadual acabou sem título).
/// </summary>
public sealed record EstaduaisEstadoDto(bool EmAndamento, int DataAtual, int TotalDatas, EstadualEstadoDto? Meu);

public sealed record EstadualEstadoDto(string Id, string Nome, string Situacao, ProximoJogoEstadualDto? ProximoJogo);

public sealed record ProximoJogoEstadualDto(int Data, string Etapa, int Perna, ClubeResumoDto Adversario, bool EmCasa);

public sealed record CopaEstadoDto(string Situacao, string? FaseEliminado, ProximoJogoCopaDto? ProximoJogo, bool EmAndamento = false);

public sealed record ProximoJogoCopaDto(string Fase, int Perna, int DepoisDaRodada, ClubeResumoDto Adversario, bool EmCasa);

public sealed record AtributosDto(
    int Finalizacao, int Passe, int Desarme, int Drible, int Velocidade,
    int Resistencia, int Decisao, int Determinacao, int Reflexos, int Posicionamento);

public sealed record JogadorDto(
    int Id,
    string Nome,
    int Idade,
    string Posicao,
    IReadOnlyList<string> PosicoesSecundarias,
    int Forca,
    bool Estrela,
    int Condicao,
    int Moral,
    bool Disponivel,
    int RodadasLesionado,
    int RodadasSuspenso,
    int Amarelos,
    decimal Salario,
    int ContratoAte,
    int Jogos,
    int Gols,
    AtributosDto Atributos,
    decimal ValorDeMercado,
    bool PodeRenovar,
    decimal SalarioPedido,
    decimal CustoDaDispensa);

public sealed record FormacaoDto(string Nome, IReadOnlyList<string> Posicoes);

public sealed record TitularDto(string Posicao, int JogadorId, int ForcaNaPosicao, bool Improvisado);

public sealed record TaticaDto(
    string Formacao,
    string Mentalidade,
    IReadOnlyList<TitularDto> Titulares,
    IReadOnlyList<int> Reservas,
    IReadOnlyList<FormacaoDto> Formacoes,
    IReadOnlyList<string> Mentalidades,
    string Marcacao,
    string Concentracao,
    IReadOnlyList<string> Marcacoes,
    IReadOnlyList<string> Concentracoes,
    int? CapitaoId,
    int? CobradorId,
    int? CapitaoEfetivo,
    IReadOnlyList<int> SugestaoDeCobradores);

/// <summary>
/// O que a interface envia para mudar a tática. Marcação e concentração nulas mantêm as atuais;
/// capitão e cobrador nulos = escolha automática.
/// </summary>
public sealed record DefinicaoTaticaDto(
    string Formacao,
    string Mentalidade,
    IReadOnlyList<int> Titulares,
    IReadOnlyList<int> Reservas,
    string? Marcacao = null,
    string? Concentracao = null,
    int? CapitaoId = null,
    int? CobradorId = null);

// ------------------------------------------------------------------ partidas

public sealed record EstatisticasDto(int Finalizacoes, int NoAlvo, int Escanteios, int Faltas, int Amarelos, int Vermelhos);

public sealed record EventoDto(int Minuto, int Acrescimo, string Tipo, string? Equipe, string? Jogador, string? OutroJogador, string? Origem, string? Detalhe);

public sealed record PartidaDto(
    int Rodada,
    ClubeResumoDto Mandante,
    ClubeResumoDto Visitante,
    int GolsMandante,
    int GolsVisitante,
    int PosseMandante,
    EstatisticasDto EstatisticasMandante,
    EstatisticasDto EstatisticasVisitante,
    IReadOnlyList<EventoDto> Eventos);

public sealed record PlacarDto(string MandanteId, string MandanteSigla, string MandanteNome, int GolsMandante,
    string VisitanteId, string VisitanteSigla, string VisitanteNome, int GolsVisitante);

public sealed record RodadaDivisaoDto(string DivisaoId, string DivisaoNome, IReadOnlyList<PlacarDto> Jogos);

/// <summary>Negócio da IA depois da rodada (origem nula = agente livre).</summary>
public sealed record TransferenciaDto(string Jogador, string? DeSigla, string ParaSigla, string ParaNome, decimal Valor);

public sealed record RodadaDto(int Rodada, PartidaDto? MinhaPartida, IReadOnlyList<RodadaDivisaoDto> Divisoes, IReadOnlyList<TransferenciaDto> Transferencias,
    JogoCopaDto? MinhaCopa = null, IReadOnlyList<PlacarDto>? JogosDaCopa = null,
    int? DataEstadual = null, JogoEstadualDto? MinhaEstadual = null, IReadOnlyList<RodadaDivisaoDto>? JogosEstaduais = null);

/// <summary>Meu jogo numa data de estadual (pênaltis nulos se não houve disputa).</summary>
public sealed record JogoEstadualDto(string EstadualNome, string Etapa, int Perna, PartidaDto Partida, int? PenaltisMandante, int? PenaltisVisitante);

/// <summary>Meu jogo da Copa no meio de semana (pênaltis nulos se não houve disputa).</summary>
public sealed record JogoCopaDto(string Fase, int Perna, PartidaDto Partida, int? PenaltisMandante, int? PenaltisVisitante, bool Classificado, bool ConfrontoEncerrado);

// ------------------------------------------------------------------ copa do brasil

/// <summary>Confronto do chaveamento: A manda a ida (ou o jogo único). Gols nulos = jogo não disputado.</summary>
public sealed record ConfrontoCopaDto(
    string ANome, string ASigla, string BNome, string BSigla,
    int? IdaGolsA, int? IdaGolsB, int? VoltaGolsA, int? VoltaGolsB,
    int? PenaltisA, int? PenaltisB, string? VencedorSigla, bool Meu);

public sealed record FaseCopaDto(string Fase, bool JogoUnico, int RodadaIda, int? RodadaVolta, IReadOnlyList<ConfrontoCopaDto> Confrontos);

public sealed record CopaDto(IReadOnlyList<FaseCopaDto> Fases, IReadOnlyList<string> Cabecas, string? CampeaoNome);

public sealed record CompeticaoContinentalDto(
    string Tipo,
    string Nome,
    IReadOnlyList<FaseCopaDto> Fases,
    string? CampeaoNome,
    IReadOnlyList<GrupoEstadualDto>? Grupos = null);

public sealed record ContinentaisDto(CompeticaoContinentalDto? Libertadores, CompeticaoContinentalDto? SulAmericana);

// ------------------------------------------------------------------ estaduais

public sealed record GrupoEstadualDto(string Nome, IReadOnlyList<LinhaTabelaDto> Linhas);

/// <summary>Etapa do mata-mata; nos confrontos, A manda a ida (ou o jogo único).</summary>
public sealed record EtapaEstadualDto(string Nome, bool IdaEVolta, IReadOnlyList<ConfrontoCopaDto> Confrontos);

/// <summary>
/// Um estadual: tabelas da fase de liga (com as faixas de classificação e rebaixamento), o mata-mata e, se houver,
/// a copa paralela e o grupo do rebaixamento. ZonaDoRebaixamento: quantos últimos de cada tabela ficam na faixa.
/// </summary>
public sealed record EstadualDto(
    string Id, string Nome, string Uf, string FaseDeLiga, int ClassificadosPorGrupo, int Rebaixados,
    IReadOnlyList<GrupoEstadualDto> Grupos, IReadOnlyList<EtapaEstadualDto> Etapas,
    string? CampeaoNome, string? ViceNome, IReadOnlyList<string> RebaixadosNomes, bool Meu,
    int ZonaDoRebaixamento = 0, GrupoEstadualDto? GrupoDoRebaixamento = null, IReadOnlyList<string>? RepescagemNomes = null,
    string? CopaNome = null, IReadOnlyList<EtapaEstadualDto>? EtapasDaCopa = null, string? CampeaoDaCopaNome = null,
    EtapaEstadualDto? RebaixamentoMataMata = null, IReadOnlyList<GrupoEstadualDto>? GruposDaSegunda = null,
    int ClassificadosDaSegunda = 0);

public sealed record EstaduaisDto(IReadOnlyList<EstadualDto> Estaduais);

// ------------------------------------------------------------------ ao vivo

public sealed record JogadorEmCampoDto(int Id, string Nome, string Posicao, int Forca, int Condicao, int Amarelos, int Gols, int Finalizacao = 0);

public sealed record ReservaDto(int Id, string Nome, string Posicao, int Forca, int Condicao);

/// <summary>Posição deixada por um lesionado, à espera de substituição.</summary>
public sealed record VagaDto(int JogadorId, string Nome, string Posicao);

public sealed record CobrancaPenaltiDto(string Equipe, string Jogador, bool Gol);

public sealed record PenaltisAoVivoDto(
    bool AguardandoOrdem,
    bool Encerrada,
    int GolsMandante,
    int GolsVisitante,
    IReadOnlyList<int> OrdemMeusBatedores,
    IReadOnlyList<CobrancaPenaltiDto> Cobrancas);

public sealed record MinhaPartidaAoVivoDto(
    ClubeResumoDto Mandante,
    ClubeResumoDto Visitante,
    bool SouMandante,
    int GolsMandante,
    int GolsVisitante,
    int Tempo,
    int Minuto,
    int Acrescimo,
    bool Encerrada,
    int PosseMandante,
    EstatisticasDto EstatisticasMandante,
    EstatisticasDto EstatisticasVisitante,
    string Formacao,
    string Mentalidade,
    string Marcacao,
    string Concentracao,
    int SubstituicoesRestantes,
    IReadOnlyList<JogadorEmCampoDto> EmCampo,
    IReadOnlyList<ReservaDto> Reservas,
    IReadOnlyList<VagaDto> VagasAbertas,
    IReadOnlyList<EventoDto> Eventos,
    string? Competicao = null,
    int? AgregadoMandante = null,
    int? AgregadoVisitante = null,
    PenaltisAoVivoDto? Penaltis = null,
    string? Condicoes = null);

public sealed record PlacarAoVivoDto(
    string MandanteId, string MandanteSigla, int GolsMandante,
    string VisitanteId, string VisitanteSigla, int GolsVisitante,
    int Minuto, int Acrescimo, bool Encerrado,
    string? MandanteNome = null, string? MandanteCor = null,
    string? VisitanteNome = null, string? VisitanteCor = null,
    string? UltimoGol = null);

public sealed record RodadaDivisaoAoVivoDto(string DivisaoId, string DivisaoNome, IReadOnlyList<PlacarAoVivoDto> Jogos);

/// <summary>
/// Foto da rodada ao vivo. <see cref="Pausa"/> diz por que a simulação parou sozinha
/// ("intervalo", "lesao", "expulsao" ou "fim"); nula se parou só porque os minutos pedidos acabaram.
/// </summary>
public sealed record AoVivoDto(
    int Rodada,
    bool RodadaEncerrada,
    string? Pausa,
    MinhaPartidaAoVivoDto? MinhaPartida,
    IReadOnlyList<RodadaDivisaoAoVivoDto> Placares);

/// <summary>Decisão do jogador durante o jogo: "substituicao", "mentalidade", "formacao", "estilo" ou "ordemPenaltis".</summary>
public sealed record DecisaoDto(
    string Tipo, int? SaiId = null, int? EntraId = null, string? Mentalidade = null, string? Formacao = null,
    string? Marcacao = null, string? Concentracao = null, IReadOnlyList<int>? Batedores = null);

// ------------------------------------------------------------------ finanças

public sealed record LancamentoDto(string Categoria, decimal Valor);

public sealed record FinancasDto(
    decimal Caixa,
    decimal ResultadoDaTemporada,
    IReadOnlyList<LancamentoDto> Extrato,
    decimal FolhaMensal,
    decimal CotaTvAnual,
    decimal PatrocinioAnual,
    decimal PrecoIngresso,
    decimal PrecoSugerido,
    bool PrecoPersonalizado,
    int Capacidade,
    int? UltimoPublico,
    decimal? UltimaRenda,
    int NivelCt = 1,
    string FocoTreino = "Equilibrado",
    decimal? CustoAmpliacaoEstadio = null,
    decimal? CustoMelhoriaCt = null,
    decimal DividaBancaria = 0m,
    decimal ParcelaEmprestimo = 0m);

// ------------------------------------------------------------------ saves

/// <summary>Save pronto para guardar: o conteúdo (texto opaco) e um resumo para a lista de saves.</summary>
public sealed record SaveDto(
    string Conteudo, string ClubeId, string ClubeNome, string CorPrimaria, string CorSecundaria,
    int Ano, int Rodada, string Divisao);

// ------------------------------------------------------------------ tabelas

public sealed record LinhaTabelaDto(
    int Posicao, string ClubeId, string Nome, string Sigla, string CorPrimaria, string CorSecundaria,
    int Jogos, int Vitorias, int Empates, int Derrotas, int GolsPro, int GolsContra, int Saldo, int Pontos);

public sealed record ArtilheiroDto(string Jogador, string ClubeSigla, int Gols, int Jogos);

/// <summary>
/// Confronto do playoff de acesso: o melhor colocado manda a volta. Gols nulos = jogo ainda não disputado.
/// </summary>
public sealed record ConfrontoPlayoffDto(
    int MelhorPosicao, string MelhorNome, string MelhorSigla, int PiorPosicao, string PiorNome, string PiorSigla,
    int? IdaGolsMelhor, int? IdaGolsPior, int? VoltaGolsMelhor, int? VoltaGolsPior, string? VencedorNome);

public sealed record QuadrangularDto(
    IReadOnlyList<LinhaTabelaDto> GrupoA,
    IReadOnlyList<LinhaTabelaDto> GrupoB,
    ConfrontoPlayoffDto? Final);

public sealed record GruposMataMataDto(
    IReadOnlyList<LinhaTabelaDto> GrupoA,
    IReadOnlyList<LinhaTabelaDto> GrupoB,
    IReadOnlyList<ConfrontoPlayoffDto> Quartas,
    IReadOnlyList<ConfrontoPlayoffDto> Semis,
    ConfrontoPlayoffDto? Final);

public sealed record ClassificacaoDto(
    string DivisaoId, string Nome, int VagasAcesso, int VagasRebaixamento,
    IReadOnlyList<LinhaTabelaDto> Linhas, IReadOnlyList<ArtilheiroDto> Artilharia,
    int VagasDiretas, IReadOnlyList<ConfrontoPlayoffDto> Playoff,
    IReadOnlyList<ZonaDto> Zonas, IReadOnlyList<string> CriteriosDeDesempate,
    QuadrangularDto? Quadrangular = null,
    GruposMataMataDto? GruposMataMata = null);

/// <summary>Faixa da tabela (Libertadores, Sul-Americana, acesso, playoff, rebaixamento), por posição.</summary>
public sealed record ZonaDto(string Tipo, int De, int Ate);

public sealed record ResumoDivisaoDto(string Nome, string Campeao, IReadOnlyList<string> Promovidos, IReadOnlyList<string> Rebaixados, ArtilheiroDto? Artilheiro);

public sealed record VagaContinentalDto(string ClubeNome, string Destino, string Origem);

public sealed record FimDeTemporadaDto(
    int Ano, IReadOnlyList<ResumoDivisaoDto> Divisoes, int MinhaPosicao, string MinhaDivisao,
    string? Movimento, int Aposentados, int Revelacoes, int ProximoAno, decimal MeuResultadoFinanceiro,
    string? CampeaoCopa = null, string? ViceCopa = null,
    string? CampeaoLibertadores = null, string? CampeaoSulAmericana = null,
    IReadOnlyList<VagaContinentalDto>? VagasContinentais = null,
    bool? MetaCumprida = null,
    IReadOnlyList<ClubeResumoDto>? Propostas = null,
    IReadOnlyList<RegistroDeCarreiraDto>? Historico = null,
    PremiosDivisaoDto? Premios = null);

/// <summary>Filtros da busca no mercado (todos opcionais).</summary>
public sealed record BuscaMercadoDto(string? Posicao, int ForcaMinima, decimal? PrecoMaximo, bool ApenasLivres);

public sealed record JogadorMercadoDto(
    int Id, string Nome, int Idade, string Posicao, int Forca, bool Estrela,
    string? ClubeNome, string? ClubeSigla, bool Livre,
    decimal Preco, decimal SalarioPedido, decimal ValorDeMercado, int AnosDeContrato, string? Impedimento);

public sealed record MercadoDto(bool JanelaAberta, decimal Caixa, int ElencoAtual, IReadOnlyList<string> Posicoes, IReadOnlyList<JogadorMercadoDto> Jogadores);

/// <summary>Proposta da IA por um jogador do elenco (nula quando ninguém quer).</summary>
public sealed record OfertaDto(int JogadorId, string? ClubeNome, decimal Valor, bool JanelaAberta);

public sealed record JogadorBaseDto(int Id, string Nome, int Idade, string Posicao, int Forca, int EstrelasPotencial);

public sealed record JogadorDescobertoDto(int Id, string Nome, int Idade, string Posicao, int Forca, int EstrelasPotencial, decimal Preco);

public sealed record MissaoOlheiroDto(string Regiao, string Perfil, int RodadasRestantes);

public sealed record OlheiroDto(MissaoOlheiroDto? Missao, IReadOnlyList<JogadorDescobertoDto> Descobertas);

public sealed record JogoCalendarioDto(
    string Competicao,
    string Etapa,
    bool EmCasa,
    string AdversarioNome,
    string AdversarioSigla,
    string CorPrimaria,
    string CorSecundaria,
    bool Disputado,
    int? GolsPro,
    int? GolsContra,
    bool Proximo);

public sealed record CalendarioDto(int Ano, string ClubeNome, IReadOnlyList<JogoCalendarioDto> Jogos);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(DefinicaoTaticaDto))]
[JsonSerializable(typeof(DecisaoDto))]
[JsonSerializable(typeof(BuscaMercadoDto))]
[JsonSerializable(typeof(Resposta<MercadoDto>))]
[JsonSerializable(typeof(Resposta<OfertaDto>))]
[JsonSerializable(typeof(Resposta<IReadOnlyList<JogadorBaseDto>>))]
[JsonSerializable(typeof(Resposta<OlheiroDto>))]
[JsonSerializable(typeof(Resposta<AoVivoDto>))]
[JsonSerializable(typeof(Resposta<SaveDto>))]
[JsonSerializable(typeof(Resposta<FinancasDto>))]
[JsonSerializable(typeof(Resposta<ResumoMundoDto>))]
[JsonSerializable(typeof(Resposta<EstadoDto>))]
[JsonSerializable(typeof(Resposta<IReadOnlyList<JogadorDto>>))]
[JsonSerializable(typeof(Resposta<TaticaDto>))]
[JsonSerializable(typeof(Resposta<RodadaDto>))]
[JsonSerializable(typeof(Resposta<ClassificacaoDto>))]
[JsonSerializable(typeof(Resposta<FimDeTemporadaDto>))]
[JsonSerializable(typeof(Resposta<CopaDto>))]
[JsonSerializable(typeof(Resposta<ContinentaisDto>))]
[JsonSerializable(typeof(Resposta<EstaduaisDto>))]
[JsonSerializable(typeof(Resposta<CalendarioDto>))]
internal sealed partial class ContratoJson : JsonSerializerContext;
