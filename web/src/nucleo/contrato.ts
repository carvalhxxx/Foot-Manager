// Contrato de dados com o núcleo C#. Espelha src/Jogo.Aplicacao/Contrato.cs:
// qualquer mudança lá precisa ser refletida aqui.

export interface ErroNucleo {
  arquivo: string
  local: string
  mensagem: string
}

export type Resposta<T> = { ok: true; dados: T } | { ok: false; erros: ErroNucleo[] }

export interface ClubeResumo {
  id: string
  nome: string
  sigla: string
  cidade: string
  uf: string
  corPrimaria: string
  corSecundaria: string
  forcaTop11: number
  jogadores: number
  torcida: number
}

export interface DivisaoResumo {
  id: string
  nome: string
  clubes: ClubeResumo[]
}

export interface ResumoMundo {
  nome: string
  temporada: number
  totalJogadores: number
  divisoes: DivisaoResumo[]
}

// ---------------------------------------------------------------- carreira

export interface ProximoJogo {
  rodada: number
  adversario: ClubeResumo
  emCasa: boolean
  dicaAnalista?: string
}

export interface ResultadoRecente {
  rodada: number
  adversarioSigla: string
  emCasa: boolean
  golsPro: number
  golsContra: number
}

export interface Diretoria {
  confianca: number
  metaPosicao: number
  metaDescricao: string
  demitido: boolean
  propostas: ClubeResumo[]
}

export interface RegistroDeCarreira {
  ano: number
  clubeNome: string
  divisaoNome: string
  posicao: number
  titulos: string[]
}

export interface PropostaRecebida {
  jogadorId: number
  jogadorNome: string
  jogadorPosicao: string
  jogadorForca: number
  compradorNome: string
  valor: number
  contrapropostaFeita: boolean
}

export interface ContinentalEstado {
  nome: string
  fase: string
  perna: number
  adversarioNome: string
  emCasa: boolean
}

export interface Estado {
  ano: number
  rodadaAtual: number
  totalRodadas: number
  temporadaEncerrada: boolean
  clube: ClubeResumo
  divisaoId: string
  divisaoNome: string
  posicao: number
  pontos: number
  proximoJogo?: ProximoJogo
  ultimosResultados: ResultadoRecente[]
  ajustesNaEscalacao: string[]
  rodadaAoVivo: boolean
  janelaAberta: boolean
  contratosAcabando: number
  /** Ausente quando a temporada não tem Copa do Brasil. */
  copa?: CopaEstado
  /** Ausente quando o mundo não tem estaduais. */
  estaduais?: EstaduaisEstado
  /** Meta, confiança e propostas da diretoria (D-049). */
  diretoria?: Diretoria
  /** Etapa continental (Libertadores/Sul-Americana) pendente agora (D-051). */
  continental?: ContinentalEstado
  /** Propostas recebidas por jogadores do seu elenco na janela (D-052). */
  propostasRecebidas?: PropostaRecebida[]
  /** Manchetes curtas geradas na última rodada (2A). */
  noticias?: Noticia[]
  /** Supercopa Rei, Recopa Sul-Americana ou Mundial disponíveis (D-060). */
  torneiosEspeciais?: TorneioEspecial[]
  ultimoTorneioEspecial?: ResultadoTorneioEspecial
  /** Convite ou comando da Seleção Brasileira (Copa América / Copa do Mundo). */
  selecao?: SelecaoEstado
}

export interface SelecaoEstado {
  convitePendente: boolean
  treinador: boolean
  torneioDisponivel: boolean
  nomeTorneioAtual: string
  ultimoResultado?: ResultadoSelecao
}

export interface ConvocadoSelecao {
  nome: string
  posicao: string
  clubeNome: string
  forca: number
}

export interface JogoSelecao {
  fase: string
  adversarioNome: string
  adversarioSigla: string
  golsBrasil: number
  golsAdversario: number
  penaltisBrasil?: number
  penaltisAdversario?: number
  brasilVenceu: boolean
}

export interface ResultadoSelecao {
  nomeTorneio: string
  ano: number
  convocados: ConvocadoSelecao[]
  jogos: JogoSelecao[]
  campeao: boolean
  resumoFinal: string
}

export interface TorneioEspecial {
  tipo: string
  nome: string
  adversarioNome: string
  adversarioSigla: string
  premioCampeao: number
}

export interface ResultadoTorneioEspecial {
  tipo: string
  nome: string
  meuNome: string
  adversarioNome: string
  golsMeu: number
  golsAdversario: number
  penaltisMeu?: number
  penaltisAdversario?: number
  venci: boolean
  premioRecebido: number
}

export interface Noticia {
  categoria: string
  manchete: string
}

export interface PremioJogador {
  jogadorNome: string
  clubeSigla: string
  detalhe: string
}

export interface PremiosDivisao {
  divisaoNome: string
  craque?: PremioJogador
  artilheiro?: PremioJogador
  melhorGoleiro?: PremioJogador
  revelacao?: PremioJogador
}

/** Estaduais: jogados em datas antes da 1ª rodada do Brasileirão (D-042). */
export interface EstaduaisEstado {
  emAndamento: boolean
  dataAtual: number
  totalDatas: number
  /** Ausente quando o meu clube não disputa estadual. */
  meu?: EstadualEstado
}

export interface EstadualEstado {
  id: string
  nome: string
  situacao: 'vivo' | 'eliminado' | 'nao-classificado' | 'campeao' | 'campeao-copa' | 'grupo-rebaixamento' | 'rebaixado' | 'encerrado'
  proximoJogo?: ProximoJogoEstadual
}

export interface ProximoJogoEstadual {
  data: number
  etapa: string
  perna: number
  adversario: ClubeResumo
  emCasa: boolean
}

export type FaseCopa = 'PrimeiraFase' | 'SegundaFase' | 'Oitavas' | 'Quartas' | 'Semifinal' | 'Final'

export interface ProximoJogoCopa {
  fase: FaseCopa
  perna: number
  /** O jogo é no meio de semana, logo depois desta rodada do Brasileirão. */
  depoisDaRodada: number
  adversario: ClubeResumo
  emCasa: boolean
}

export interface CopaEstado {
  situacao: 'vivo' | 'eliminado' | 'campeao'
  faseEliminado?: FaseCopa
  proximoJogo?: ProximoJogoCopa
  /** Verdadeiro quando a próxima rodada a jogar é a etapa pendente da Copa do Brasil. */
  emAndamento?: boolean
}

export interface Atributos {
  finalizacao: number
  passe: number
  desarme: number
  drible: number
  velocidade: number
  resistencia: number
  decisao: number
  determinacao: number
  reflexos: number
  posicionamento: number
}

export interface Jogador {
  id: number
  nome: string
  idade: number
  posicao: string
  posicoesSecundarias: string[]
  forca: number
  estrela: boolean
  condicao: number
  moral: number
  disponivel: boolean
  rodadasLesionado: number
  rodadasSuspenso: number
  amarelos: number
  salario: number
  contratoAte: number
  jogos: number
  gols: number
  atributos: Atributos
  valorDeMercado: number
  podeRenovar: boolean
  salarioPedido: number
  custoDaDispensa: number
}

export interface Formacao {
  nome: string
  posicoes: string[]
}

export interface Titular {
  posicao: string
  jogadorId: number
  forcaNaPosicao: number
  improvisado: boolean
}

export interface Tatica {
  formacao: string
  mentalidade: string
  titulares: Titular[]
  reservas: number[]
  formacoes: Formacao[]
  mentalidades: string[]
  marcacao: string
  concentracao: string
  marcacoes: string[]
  concentracoes: string[]
  /** Capitão escolhido (ausente = automático). */
  capitaoId?: number
  /** Cobrador de faltas escolhido (ausente = sem cobrador fixo). */
  cobradorId?: number
  /** Quem vai ser o capitão (o escolhido ou o automático). */
  capitaoEfetivo?: number
  /** Os 3 titulares melhores em Finalização + Passe. */
  sugestaoDeCobradores: number[]
}

export interface DefinicaoTatica {
  formacao: string
  mentalidade: string
  titulares: number[]
  reservas: number[]
  marcacao?: string
  concentracao?: string
  capitaoId?: number
  cobradorId?: number
}

// ---------------------------------------------------------------- partidas

export interface Estatisticas {
  finalizacoes: number
  noAlvo: number
  escanteios: number
  faltas: number
  amarelos: number
  vermelhos: number
}

export interface EventoPartida {
  minuto: number
  acrescimo: number
  tipo: string
  equipe?: 'Mandante' | 'Visitante'
  jogador?: string
  outroJogador?: string
  origem?: string
  detalhe?: string
}

export interface Partida {
  rodada: number
  mandante: ClubeResumo
  visitante: ClubeResumo
  golsMandante: number
  golsVisitante: number
  posseMandante: number
  estatisticasMandante: Estatisticas
  estatisticasVisitante: Estatisticas
  eventos: EventoPartida[]
}

export interface Placar {
  mandanteId: string
  mandanteSigla: string
  mandanteNome: string
  golsMandante: number
  visitanteId: string
  visitanteSigla: string
  visitanteNome: string
  golsVisitante: number
}

export interface RodadaDivisao {
  divisaoId: string
  divisaoNome: string
  jogos: Placar[]
}

export interface Rodada {
  rodada: number
  minhaPartida?: Partida
  divisoes: RodadaDivisao[]
  transferencias: Transferencia[]
  minhaCopa?: JogoCopa
  jogosDaCopa?: Placar[]
  /** Preenchida numa data de estadual (aí a rodada é 0). */
  dataEstadual?: number
  minhaEstadual?: JogoEstadual
  jogosEstaduais?: RodadaDivisao[]
}

export interface JogoEstadual {
  estadualNome: string
  etapa: string
  perna: number
  partida: Partida
  penaltisMandante?: number
  penaltisVisitante?: number
}

export interface GrupoEstadual {
  nome: string
  linhas: LinhaTabela[]
}

export interface EtapaEstadual {
  nome: string
  idaEVolta: boolean
  confrontos: ConfrontoCopa[]
}

export interface Estadual {
  id: string
  nome: string
  uf: string
  faseDeLiga: string
  classificadosPorGrupo: number
  rebaixados: number
  grupos: GrupoEstadual[]
  etapas: EtapaEstadual[]
  campeaoNome?: string
  viceNome?: string
  rebaixadosNomes: string[]
  meu: boolean
  /** Quantos últimos de cada tabela da fase de liga ficam na faixa do rebaixamento (ou vão ao grupo do rebaixamento). */
  zonaDoRebaixamento: number
  grupoDoRebaixamento?: GrupoEstadual
  repescagemNomes?: string[]
  /** Copa paralela (Taça Rio, Taça Farroupilha, Troféu Inconfidência). */
  copaNome?: string
  etapasDaCopa?: EtapaEstadual[]
  campeaoDaCopaNome?: string
  /** Rebaixamento em mata-mata (Torneio da Morte): quem perde cai. */
  rebaixamentoMataMata?: EtapaEstadual
  /** Segunda fase de grupos (Cearense): tabelas novas, e quantos de cada uma vão ao mata-mata. */
  gruposDaSegunda?: GrupoEstadual[]
  classificadosDaSegunda: number
}

export interface Estaduais {
  estaduais: Estadual[]
}

export interface JogoCopa {
  fase: FaseCopa
  perna: number
  partida: Partida
  penaltisMandante?: number
  penaltisVisitante?: number
  classificado: boolean
  confrontoEncerrado: boolean
}

export interface ConfrontoCopa {
  aNome: string
  aSigla: string
  bNome: string
  bSigla: string
  idaGolsA?: number
  idaGolsB?: number
  voltaGolsA?: number
  voltaGolsB?: number
  penaltisA?: number
  penaltisB?: number
  vencedorSigla?: string
  meu: boolean
}

export interface FaseCopaDto {
  fase: FaseCopa
  jogoUnico: boolean
  rodadaIda: number
  rodadaVolta?: number
  confrontos: ConfrontoCopa[]
}

export interface Copa {
  fases: FaseCopaDto[]
  cabecas: string[]
  campeaoNome?: string
}

export interface CompeticaoContinental {
  tipo: 'Libertadores' | 'SulAmericana'
  nome: string
  fases: FaseCopaDto[]
  campeaoNome?: string
  grupos?: GrupoEstadual[]
}

export interface Continentais {
  libertadores?: CompeticaoContinental
  sulAmericana?: CompeticaoContinental
}

export interface Transferencia {
  jogador: string
  deSigla?: string
  paraSigla: string
  paraNome: string
  valor: number
}

// ---------------------------------------------------------------- ao vivo

export interface JogadorEmCampo {
  id: number
  nome: string
  posicao: string
  forca: number
  condicao: number
  amarelos: number
  gols: number
  finalizacao?: number
}

export interface Reserva {
  id: number
  nome: string
  posicao: string
  forca: number
  condicao: number
}

export interface Vaga {
  jogadorId: number
  nome: string
  posicao: string
}

export interface CobrancaPenalti {
  equipe: 'Mandante' | 'Visitante'
  jogador: string
  gol: boolean
}

export interface PenaltisAoVivo {
  aguardandoOrdem: boolean
  encerrada: boolean
  golsMandante: number
  golsVisitante: number
  ordemMeusBatedores: number[]
  cobrancas: CobrancaPenalti[]
}

export interface MinhaPartidaAoVivo {
  mandante: ClubeResumo
  visitante: ClubeResumo
  souMandante: boolean
  golsMandante: number
  golsVisitante: number
  tempo: number
  minuto: number
  acrescimo: number
  encerrada: boolean
  posseMandante: number
  estatisticasMandante: Estatisticas
  estatisticasVisitante: Estatisticas
  formacao: string
  mentalidade: string
  marcacao: string
  concentracao: string
  substituicoesRestantes: number
  emCampo: JogadorEmCampo[]
  reservas: Reserva[]
  vagasAbertas: Vaga[]
  eventos: EventoPartida[]
  competicao?: string
  agregadoMandante?: number
  agregadoVisitante?: number
  penaltis?: PenaltisAoVivo
  condicoes?: string
}

export interface PlacarAoVivo {
  mandanteId: string
  mandanteSigla: string
  golsMandante: number
  visitanteId: string
  visitanteSigla: string
  golsVisitante: number
  minuto: number
  acrescimo: number
  encerrado: boolean
  mandanteNome?: string
  mandanteCor?: string
  visitanteNome?: string
  visitanteCor?: string
  ultimoGol?: string
}

export interface RodadaDivisaoAoVivo {
  divisaoId: string
  divisaoNome: string
  jogos: PlacarAoVivo[]
}

export type MotivoPausa = 'intervalo' | 'lesao' | 'expulsao' | 'penaltis' | 'fim'

export interface AoVivo {
  rodada: number
  rodadaEncerrada: boolean
  pausa?: MotivoPausa
  minhaPartida?: MinhaPartidaAoVivo
  placares: RodadaDivisaoAoVivo[]
}

export type Decisao =
  | { tipo: 'substituicao'; saiId: number; entraId: number }
  | { tipo: 'mentalidade'; mentalidade: string }
  | { tipo: 'formacao'; formacao: string }
  | { tipo: 'estilo'; marcacao: string; concentracao: string }
  | { tipo: 'ordemPenaltis'; batedores: number[] }

// ---------------------------------------------------------------- finanças

export interface Lancamento {
  categoria: string
  valor: number
}

export interface Financas {
  caixa: number
  resultadoDaTemporada: number
  extrato: Lancamento[]
  folhaMensal: number
  cotaTvAnual: number
  patrocinioAnual: number
  precoIngresso: number
  precoSugerido: number
  precoPersonalizado: boolean
  capacidade: number
  ultimoPublico?: number
  ultimaRenda?: number
  nivelCt?: number
  focoTreino?: 'Equilibrado' | 'Fisico' | 'Ataque' | 'Defesa'
  custoAmpliacaoEstadio?: number
  custoMelhoriaCt?: number
  dividaBancaria?: number
  parcelaEmprestimo?: number
}

// ---------------------------------------------------------------- saves

/** Save pronto para guardar: o conteúdo é texto opaco (só o C# lê) + um resumo para a lista. */
export interface SaveExportado {
  conteudo: string
  clubeId: string
  clubeNome: string
  corPrimaria: string
  corSecundaria: string
  ano: number
  rodada: number
  divisao: string
}

// ---------------------------------------------------------------- tabelas

export interface LinhaTabela {
  posicao: number
  clubeId: string
  nome: string
  sigla: string
  corPrimaria: string
  corSecundaria: string
  jogos: number
  vitorias: number
  empates: number
  derrotas: number
  golsPro: number
  golsContra: number
  saldo: number
  pontos: number
}

export interface Artilheiro {
  jogador: string
  clubeSigla: string
  gols: number
  jogos: number
}

export interface ConfrontoPlayoff {
  melhorPosicao: number
  melhorNome: string
  melhorSigla: string
  piorPosicao: number
  piorNome: string
  piorSigla: string
  idaGolsMelhor?: number
  idaGolsPior?: number
  voltaGolsMelhor?: number
  voltaGolsPior?: number
  vencedorNome?: string
}

export interface Quadrangular {
  grupoA: LinhaTabela[]
  grupoB: LinhaTabela[]
  final?: ConfrontoPlayoff
}

export interface GruposMataMata {
  grupoA: LinhaTabela[]
  grupoB: LinhaTabela[]
  quartas: ConfrontoPlayoff[]
  semis: ConfrontoPlayoff[]
  final?: ConfrontoPlayoff
}

export interface Classificacao {
  divisaoId: string
  nome: string
  vagasAcesso: number
  vagasRebaixamento: number
  linhas: LinhaTabela[]
  artilharia: Artilheiro[]
  /** Vagas de acesso diretas; as demais saem do playoff. */
  vagasDiretas: number
  playoff: ConfrontoPlayoff[]
  /** Faixas da tabela por posição (Libertadores, SulAmericana, Acesso, Playoff, Rebaixamento...). */
  zonas: Zona[]
  /** Chaves dos critérios de desempate, na ordem (o texto está em textos.ts). */
  criteriosDeDesempate: string[]
  quadrangular?: Quadrangular
  gruposMataMata?: GruposMataMata
}

export interface Zona {
  tipo: string
  de: number
  ate: number
}

export interface ResumoDivisao {
  nome: string
  campeao: string
  promovidos: string[]
  rebaixados: string[]
  artilheiro?: Artilheiro
}

export interface VagaContinental {
  clubeNome: string
  destino: 'LibertadoresGrupos' | 'LibertadoresPreliminar' | 'SulAmericana'
  origem: string
}

export interface FimDeTemporada {
  ano: number
  divisoes: ResumoDivisao[]
  minhaPosicao: number
  minhaDivisao: string
  movimento?: 'acesso' | 'rebaixamento' | 'titulo'
  aposentados: number
  revelacoes: number
  proximoAno: number
  meuResultadoFinanceiro: number
  campeaoCopa?: string
  viceCopa?: string
  campeaoLibertadores?: string
  campeaoSulAmericana?: string
  vagasContinentais?: VagaContinental[]
  metaCumprida?: boolean
  propostas?: ClubeResumo[]
  historico?: RegistroDeCarreira[]
  premios?: PremiosDivisao
}

export interface BuscaMercado {
  posicao?: string
  forcaMinima: number
  precoMaximo?: number
  apenasLivres: boolean
}

export interface JogadorMercado {
  id: number
  nome: string
  idade: number
  posicao: string
  forca: number
  estrela: boolean
  clubeNome?: string
  clubeSigla?: string
  livre: boolean
  preco: number
  salarioPedido: number
  valorDeMercado: number
  anosDeContrato: number
  impedimento?: string
}

export interface Mercado {
  janelaAberta: boolean
  caixa: number
  elencoAtual: number
  posicoes: string[]
  jogadores: JogadorMercado[]
}

export interface Oferta {
  jogadorId: number
  clubeNome?: string
  valor: number
  janelaAberta: boolean
}

export interface JogadorBase {
  id: number
  nome: string
  idade: number
  posicao: string
  forca: number
  estrelasPotencial: number
}

export interface JogadorDescoberto {
  id: number
  nome: string
  idade: number
  posicao: string
  forca: number
  estrelasPotencial: number
  preco: number
}

export interface MissaoOlheiro {
  regiao: 'BrasilInterior' | 'AmericaDoSul' | 'Africa' | 'Europa'
  perfil: 'Jovem' | 'Pronto'
  rodadasRestantes: number
}

export interface Olheiro {
  missao?: MissaoOlheiro
  descobertas: JogadorDescoberto[]
}

export interface JogoCalendario {
  competicao: string
  etapa: string
  emCasa: boolean
  adversarioNome: string
  adversarioSigla: string
  corPrimaria: string
  corSecundaria: string
  disputado: boolean
  golsPro?: number
  golsContra?: number
  proximo: boolean
}

export interface Calendario {
  ano: number
  clubeNome: string
  jogos: JogoCalendario[]
}
