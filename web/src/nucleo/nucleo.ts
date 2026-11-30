import type {
  AoVivo,
  Classificacao,
  Continentais,
  Copa,
  Estaduais,
  Decisao,
  DefinicaoTatica,
  Estado,
  FimDeTemporada,
  Financas,
  BuscaMercado,
  Mercado,
  Oferta,
  Jogador,
  JogadorBase,
  Olheiro,
  Resposta,
  ResumoMundo,
  Rodada,
  SaveExportado,
  Tatica,
} from './contrato'

/**
 * Tudo o que a interface pode pedir ao núcleo C#. As telas recebem esta interface por parâmetro,
 * então os testes usam uma versão falsa, sem WebAssembly.
 */
export interface Nucleo {
  versao(): string
  /** Aceita um mapa de arquivos ou o JSON já serializado (evita reserializar o pacote da base). */
  carregarDefinicoes(arquivos: Record<string, string> | string): Resposta<ResumoMundo>
  novaCarreira(clubeId: string, seed: string): Resposta<Estado>
  estado(): Resposta<Estado>
  aceitarProposta(clubeId: string): Resposta<Estado>
  disputarTorneioEspecial(tipo: string): Resposta<Estado>
  responderConviteSelecao(aceitar: boolean): Resposta<Estado>
  disputarTorneioSelecao(): Resposta<Estado>
  responderPropostaRecebida(jogadorId: number, acao: 'aceitar' | 'recusar' | 'contraproposta'): Resposta<Estado>
  base(): Resposta<JogadorBase[]>
  promoverDaBase(jogadorId: number): Resposta<JogadorBase[]>
  olheiro(): Resposta<Olheiro>
  enviarOlheiro(regiao: string, perfil: string): Resposta<Olheiro>
  contratarDescoberta(jogadorId: number): Resposta<Olheiro>
  descartarDescoberta(jogadorId: number): Resposta<Olheiro>
  elenco(): Resposta<Jogador[]>
  renovarContrato(jogadorId: number, anos: number): Resposta<Jogador[]>
  dispensar(jogadorId: number): Resposta<Jogador[]>
  mercado(busca: BuscaMercado): Resposta<Mercado>
  comprar(jogadorId: number): Resposta<Jogador[]>
  ofertaPor(jogadorId: number): Resposta<Oferta>
  vender(jogadorId: number): Resposta<Jogador[]>
  tatica(): Resposta<Tatica>
  definirTatica(definicao: DefinicaoTatica): Resposta<Tatica>
  escalacaoAutomatica(): Resposta<Tatica>
  avancarRodada(): Resposta<Rodada>
  ultimaRodada(): Resposta<Rodada>
  classificacao(divisaoId: string): Resposta<Classificacao>
  encerrarTemporada(): Resposta<FimDeTemporada>
  copa(): Resposta<Copa>
  continentais(): Resposta<Continentais>
  estaduais(): Resposta<Estaduais>
  iniciarAoVivo(): Resposta<AoVivo>
  aoVivo(): Resposta<AoVivo>
  avancarAoVivo(minutos: number): Resposta<AoVivo>
  decidirAoVivo(decisao: Decisao): Resposta<AoVivo>
  concluirAoVivo(): Resposta<Rodada>
  financas(): Resposta<Financas>
  calendario(): Resposta<import('./contrato').Calendario>
  /** Preço do ingresso; undefined volta ao preço sugerido. */
  definirPrecoIngresso(preco: number | undefined): Resposta<Financas>
  ampliarEstadio(): Resposta<Financas>
  melhorarCt(): Resposta<Financas>
  definirFocoDeTreino(foco: string): Resposta<Financas>
  pegarEmprestimo(valor: number): Resposta<Financas>
  quitarEmprestimo(): Resposta<Financas>
  emprestarJogador(jogadorId: number): Resposta<Estado>
  exportarSave(): Resposta<SaveExportado>
  carregarSave(conteudo: string): Resposta<Estado>
}

// Formato bruto exportado por src/Jogo.Wasm/NucleoJs.cs ([JSExport]): só strings.
interface ApiBruta {
  Versao(): string
  CarregarDefinicoes(arquivosJson: string): string
  NovaCarreira(clubeId: string, seed: string): string
  Estado(): string
  AceitarProposta(clubeId: string): string
  DisputarTorneioEspecial(tipo: string): string
  ResponderConviteSelecao(aceitar: boolean): string
  DisputarTorneioSelecao(): string
  ResponderPropostaRecebida(jogadorId: number, acao: string): string
  Base(): string
  PromoverDaBase(jogadorId: number): string
  Olheiro(): string
  EnviarOlheiro(regiao: string, perfil: string): string
  ContratarDescoberta(jogadorId: number): string
  DescartarDescoberta(jogadorId: number): string
  Elenco(): string
  Tatica(): string
  DefinirTatica(definicaoJson: string): string
  EscalacaoAutomatica(): string
  AvancarRodada(): string
  UltimaRodada(): string
  Classificacao(divisaoId: string): string
  EncerrarTemporada(): string
  Copa(): string
  Continentais(): string
  Estaduais(): string
  IniciarAoVivo(): string
  AoVivo(): string
  AvancarAoVivo(minutos: number): string
  DecidirAoVivo(decisaoJson: string): string
  ConcluirAoVivo(): string
  Financas(): string
  Calendario(): string
  RenovarContrato(jogadorId: number, anos: number): string
  Dispensar(jogadorId: number): string
  Mercado(buscaJson: string): string
  Comprar(jogadorId: number): string
  OfertaPor(jogadorId: number): string
  Vender(jogadorId: number): string
  DefinirPrecoIngresso(preco: string): string
  AmpliarEstadio(): string
  MelhorarCt(): string
  DefinirFocoDeTreino(foco: string): string
  PegarEmprestimo(valor: string): string
  QuitarEmprestimo(): string
  EmprestarJogador(jogadorId: number): string
  ExportarSave(): string
  CarregarSave(conteudo: string): string
}

interface RuntimeDotnet {
  getConfig(): { mainAssemblyName?: string }
  getAssemblyExports(assembly: string): Promise<{ Jogo: { Wasm: { NucleoJs: ApiBruta } } }>
}

interface ModuloDotnet {
  dotnet: { create(): Promise<RuntimeDotnet> }
}

let carregamento: Promise<Nucleo> | undefined

/**
 * Carrega o runtime do .NET e o núcleo do jogo (uma vez só; chamadas seguintes reaproveitam).
 * Os arquivos vêm de web/public/nucleo, gerados por `npm run nucleo`.
 */
export function carregarNucleo(): Promise<Nucleo> {
  carregamento ??= (async () => {
    const url = `${import.meta.env.BASE_URL}nucleo/_framework/dotnet.js`
    const { dotnet } = (await import(/* @vite-ignore */ url)) as ModuloDotnet
    const runtime = await dotnet.create()
    const assembly = runtime.getConfig().mainAssemblyName ?? 'Jogo.Wasm'
    const api = (await runtime.getAssemblyExports(assembly)).Jogo.Wasm.NucleoJs
    return embrulhar(api)
  })()

  // Se falhar, permite tentar de novo depois.
  carregamento.catch(() => {
    carregamento = undefined
  })

  return carregamento
}

function ler<T>(json: string): Resposta<T> {
  return JSON.parse(json) as Resposta<T>
}

function embrulhar(api: ApiBruta): Nucleo {
  return {
    versao: () => api.Versao(),
    carregarDefinicoes: (arquivos) =>
      ler(api.CarregarDefinicoes(typeof arquivos === 'string' ? arquivos : JSON.stringify(arquivos))),
    novaCarreira: (clubeId, seed) => ler(api.NovaCarreira(clubeId, seed)),
    estado: () => ler(api.Estado()),
    aceitarProposta: (clubeId) => ler(api.AceitarProposta(clubeId)),
    disputarTorneioEspecial: (tipo) => ler(api.DisputarTorneioEspecial(tipo)),
    responderConviteSelecao: (aceitar) => ler(api.ResponderConviteSelecao(aceitar)),
    disputarTorneioSelecao: () => ler(api.DisputarTorneioSelecao()),
    responderPropostaRecebida: (jogadorId, acao) => ler(api.ResponderPropostaRecebida(jogadorId, acao)),
    base: () => ler(api.Base()),
    promoverDaBase: (jogadorId) => ler(api.PromoverDaBase(jogadorId)),
    olheiro: () => ler(api.Olheiro()),
    enviarOlheiro: (regiao, perfil) => ler(api.EnviarOlheiro(regiao, perfil)),
    contratarDescoberta: (jogadorId) => ler(api.ContratarDescoberta(jogadorId)),
    descartarDescoberta: (jogadorId) => ler(api.DescartarDescoberta(jogadorId)),
    elenco: () => ler(api.Elenco()),
    renovarContrato: (jogadorId, anos) => ler(api.RenovarContrato(jogadorId, anos)),
    dispensar: (jogadorId) => ler(api.Dispensar(jogadorId)),
    mercado: (busca) => ler(api.Mercado(JSON.stringify(busca))),
    comprar: (jogadorId) => ler(api.Comprar(jogadorId)),
    ofertaPor: (jogadorId) => ler(api.OfertaPor(jogadorId)),
    vender: (jogadorId) => ler(api.Vender(jogadorId)),
    tatica: () => ler(api.Tatica()),
    definirTatica: (definicao) => ler(api.DefinirTatica(JSON.stringify(definicao))),
    escalacaoAutomatica: () => ler(api.EscalacaoAutomatica()),
    avancarRodada: () => ler(api.AvancarRodada()),
    ultimaRodada: () => ler(api.UltimaRodada()),
    classificacao: (divisaoId) => ler(api.Classificacao(divisaoId)),
    encerrarTemporada: () => ler(api.EncerrarTemporada()),
    copa: () => ler(api.Copa()),
    continentais: () => ler(api.Continentais()),
    estaduais: () => ler(api.Estaduais()),
    iniciarAoVivo: () => ler(api.IniciarAoVivo()),
    aoVivo: () => ler(api.AoVivo()),
    avancarAoVivo: (minutos) => ler(api.AvancarAoVivo(minutos)),
    decidirAoVivo: (decisao) => ler(api.DecidirAoVivo(JSON.stringify(decisao))),
    concluirAoVivo: () => ler(api.ConcluirAoVivo()),
    financas: () => ler(api.Financas()),
    calendario: () => ler(api.Calendario()),
    definirPrecoIngresso: (preco) => ler(api.DefinirPrecoIngresso(preco === undefined ? '' : String(preco))),
    ampliarEstadio: () => ler(api.AmpliarEstadio()),
    melhorarCt: () => ler(api.MelhorarCt()),
    definirFocoDeTreino: (foco) => ler(api.DefinirFocoDeTreino(foco)),
    pegarEmprestimo: (valor) => ler(api.PegarEmprestimo(String(valor))),
    quitarEmprestimo: () => ler(api.QuitarEmprestimo()),
    emprestarJogador: (jogadorId) => ler(api.EmprestarJogador(jogadorId)),
    exportarSave: () => ler(api.ExportarSave()),
    carregarSave: (conteudo) => ler(api.CarregarSave(conteudo)),
  }
}
