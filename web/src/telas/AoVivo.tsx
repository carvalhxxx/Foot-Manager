import { useCallback, useEffect, useRef, useState } from 'react'
import { Escudo } from '../componentes/Escudo'
import type { AoVivo as AoVivoDto, Decisao, Resposta } from '../nucleo/contrato'
import { descreverErros } from '../nucleo/iniciar'
import { narrar } from '../narracao'
import { lerSomAtivo, salvarSomAtivo, tocarApito, tocarSomGol } from '../sons'
import { minutoDoEvento, textos } from '../textos'

type Velocidade = 'normal' | 'rapida' | 'turbo'

/** Milissegundos entre um minuto de jogo e o seguinte. */
const INTERVALO_POR_VELOCIDADE: Record<Velocidade, number> = { normal: 700, rapida: 250, turbo: 60 }

/** Ritmo dramático fixo para cobranças de pênalti lance a lance (não acelera com 3×/10×). */
const INTERVALO_PENALTI_MS = 1900

const DESCRICOES_PENALTI_GOL = [
  'bate firme no ângulo — GOLAÇO!',
  'desloca o goleiro com frieza e converte!',
  'manda no cantinho, sem chance pro goleiro!',
  'bate forte no meio do gol e estufa a rede!',
  'chuta rasteiro no canto — GOL!',
] as const

const DESCRICOES_PENALTI_ERRO = [
  'ISOLA por cima do travessão!',
  'BATE NA TRAVE e a bola sai!',
  'O GOLEIRO DEFENDE com uma ponte espetacular!',
  'manda para fora, raspando a trave!',
  'bate no canto e o goleiro espalma!',
] as const

function narrarCobrancaPenalti(jogador: string, gol: boolean, indice: number): string {
  const hash = Math.abs(indice * 31 + jogador.charCodeAt(0) + jogador.length * 7)
  if (gol) {
    return `⚽ ${jogador} ${DESCRICOES_PENALTI_GOL[hash % DESCRICOES_PENALTI_GOL.length]}`
  }
  return `✕ ${jogador} ${DESCRICOES_PENALTI_ERRO[hash % DESCRICOES_PENALTI_ERRO.length]}`
}

interface Props {
  inicial: AoVivoDto
  formacoes: string[]
  mentalidades: string[]
  marcacoes: string[]
  concentracoes: string[]
  avancar: (minutos: number) => Resposta<AoVivoDto>
  decidir: (decisao: Decisao) => Resposta<AoVivoDto>
  aoConcluir: () => void
}

export function AoVivo({ inicial, formacoes, mentalidades, marcacoes, concentracoes, avancar, decidir, aoConcluir }: Props) {
  const t = textos.aoVivo
  const [dados, setDados] = useState(inicial)
  const [rodando, setRodando] = useState(!inicial.rodadaEncerrada)
  const [velocidade, setVelocidade] = useState<Velocidade>('normal')
  const [aviso, setAviso] = useState<string | undefined>()
  const [erros, setErros] = useState<string[]>([])
  const [sai, setSai] = useState<number | undefined>()
  const [entra, setEntra] = useState<number | undefined>()
  const [pranchetaAberta, setPranchetaAberta] = useState(false)
  const [somAtivo, setSomAtivo] = useState(lerSomAtivo)
  const meusGolsAnteriores = useRef(
    inicial.minhaPartida ? (inicial.minhaPartida.souMandante ? inicial.minhaPartida.golsMandante : inicial.minhaPartida.golsVisitante) : 0,
  )
  const golsAdvAnteriores = useRef(
    inicial.minhaPartida ? (inicial.minhaPartida.souMandante ? inicial.minhaPartida.golsVisitante : inicial.minhaPartida.golsMandante) : 0,
  )

  const partidaMeu = dados.minhaPartida
  const meusGols = partidaMeu ? (partidaMeu.souMandante ? partidaMeu.golsMandante : partidaMeu.golsVisitante) : 0
  const golsAdv = partidaMeu ? (partidaMeu.souMandante ? partidaMeu.golsVisitante : partidaMeu.golsMandante) : 0

  useEffect(() => {
    if (!partidaMeu) return
    if (meusGols > meusGolsAnteriores.current) {
      tocarSomGol('gol')
    } else if (golsAdv > golsAdvAnteriores.current) {
      tocarSomGol('contra')
    }
    meusGolsAnteriores.current = meusGols
    golsAdvAnteriores.current = golsAdv
  }, [partidaMeu, meusGols, golsAdv])

  const cobrancasAnteriores = useRef(inicial.minhaPartida?.penaltis?.cobrancas.length ?? 0)
  const cobrancasAtuais = partidaMeu?.penaltis?.cobrancas

  useEffect(() => {
    if (!partidaMeu || !cobrancasAtuais) return
    if (cobrancasAtuais.length > cobrancasAnteriores.current) {
      const ultima = cobrancasAtuais[cobrancasAtuais.length - 1]
      const minhaEquipe = partidaMeu.souMandante ? 'Mandante' : 'Visitante'
      const bomPraMim = ultima.equipe === minhaEquipe ? ultima.gol : !ultima.gol
      tocarSomGol(bomPraMim ? 'gol' : 'contra')
    }
    cobrancasAnteriores.current = cobrancasAtuais.length
  }, [partidaMeu, cobrancasAtuais])

  useEffect(() => {
    if (partidaMeu?.encerrada) {
      tocarApito()
    }
  }, [partidaMeu?.encerrada])
  const [ordemBatedores, setOrdemBatedores] = useState<number[] | undefined>()

  // Trava síncrona: depois de uma pausa nenhum minuto extra escapa, mesmo que o relógio dispare
  // de novo antes de a tela atualizar (na velocidade 10× isso acontece).
  const pausadoRef = useRef(inicial.rodadaEncerrada)

  const pausar = useCallback(() => {
    pausadoRef.current = true
    setRodando(false)
  }, [])

  const aplicar = useCallback((r: Resposta<AoVivoDto>, aoPausar: boolean) => {
    if (!r.ok) {
      setErros(descreverErros(r.erros))
      pausar()
      return
    }
    let atual: Resposta<AoVivoDto> = r
    // Quando a partida do seu time já terminou (inclusive pênaltis), finaliza os outros jogos da rodada na hora
    // para ir direto ao botão "Ver resumo da rodada", sem pedir "Continuar" de novo.
    while (atual.ok && atual.dados.minhaPartida?.encerrada && !atual.dados.rodadaEncerrada) {
      atual = avancar(300)
    }
    if (!atual.ok) {
      setErros(descreverErros(atual.erros))
      pausar()
      return
    }
    setErros([])
    setDados(atual.dados)
    const precisaIntervencao =
      atual.dados.pausa === 'intervalo' ||
      Boolean(atual.dados.minhaPartida && atual.dados.minhaPartida.vagasAbertas.length > 0) ||
      Boolean(atual.dados.minhaPartida?.penaltis?.aguardandoOrdem)
    if (aoPausar && precisaIntervencao) {
      pausar()
      if (atual.dados.pausa) {
        setAviso(t.pausas[atual.dados.pausa])
      }
    }
  }, [avancar, pausar, t.pausas])

  const emPenaltis = Boolean(
    dados.minhaPartida?.penaltis && !dados.minhaPartida.penaltis.aguardandoOrdem && !dados.minhaPartida.penaltis.encerrada,
  )

  // O relógio: um minuto de jogo (ou uma cobrança de pênalti no ritmo dramático fixo) a cada intervalo.
  useEffect(() => {
    if (!rodando || dados.rodadaEncerrada) {
      return
    }
    pausadoRef.current = false
    const intervalo = emPenaltis ? INTERVALO_PENALTI_MS : INTERVALO_POR_VELOCIDADE[velocidade]
    const id = setInterval(() => {
      if (!pausadoRef.current) {
        aplicar(avancar(1), true)
      }
    }, intervalo)
    return () => clearInterval(id)
  }, [rodando, velocidade, emPenaltis, dados.rodadaEncerrada, avancar, aplicar])

  const fecharPrancheta = useCallback(() => {
    setPranchetaAberta(false)
    setAviso(undefined)
    if (!dados.rodadaEncerrada) {
      setRodando(true)
    }
  }, [dados.rodadaEncerrada])

  // Escape fecha a prancheta e retoma o jogo.
  useEffect(() => {
    const aoTeclar = (e: KeyboardEvent) => {
      if (e.code === 'Escape' && pranchetaAberta) {
        fecharPrancheta()
      }
    }
    window.addEventListener('keydown', aoTeclar)
    return () => window.removeEventListener('keydown', aoTeclar)
  }, [fecharPrancheta, pranchetaAberta])

  const exigeSubstituicaoLesao = Boolean(
    dados.minhaPartida &&
      !dados.minhaPartida.encerrada &&
      dados.minhaPartida.vagasAbertas.length > 0 &&
      dados.minhaPartida.substituicoesRestantes > 0 &&
      dados.minhaPartida.reservas.length > 0,
  )

  const modalAberto =
    pranchetaAberta ||
    exigeSubstituicaoLesao ||
    Boolean(dados.minhaPartida?.penaltis?.aguardandoOrdem)

  // Trava a rolagem da tela de trás no celular enquanto o modal estiver aberto.
  useEffect(() => {
    if (!modalAberto) return
    const overflowBodyAnterior = document.body.style.overflow
    const overflowHtmlAnterior = document.documentElement.style.overflow
    document.body.style.overflow = 'hidden'
    document.documentElement.style.overflow = 'hidden'
    return () => {
      document.body.style.overflow = overflowBodyAnterior
      document.documentElement.style.overflow = overflowHtmlAnterior
    }
  }, [modalAberto])

  const pularParaOFim = () => {
    pausar()
    let r: Resposta<AoVivoDto> = { ok: true, dados }
    let seguranca = 0
    // Pular substitui lesionados automaticamente e confirma pênaltis para nunca travar o jogador.
    while (r.ok && !r.dados.rodadaEncerrada && seguranca < 40) {
      seguranca++
      const mp = r.dados.minhaPartida
      if (mp && !mp.encerrada && mp.vagasAbertas.length > 0 && mp.substituicoesRestantes > 0 && mp.reservas.length > 0) {
        const vaga = mp.vagasAbertas[0]
        const melhorReserva =
          [...mp.reservas].sort((a, b) => {
            const aMesma = a.posicao === vaga.posicao ? 1 : 0
            const bMesma = b.posicao === vaga.posicao ? 1 : 0
            return bMesma - aMesma || b.forca - a.forca
          })[0]
        r = decidir({ tipo: 'substituicao', saiId: vaga.jogadorId, entraId: melhorReserva.id })
        continue
      }
      if (mp?.penaltis?.aguardandoOrdem) {
        r = decidir({ tipo: 'ordemPenaltis', batedores: mp.penaltis.ordemMeusBatedores })
        continue
      }
      r = avancar(300)
    }
    setPranchetaAberta(false)
    aplicar(r, false)
    setAviso(undefined)
  }

  const enviar = (decisao: Decisao) => aplicar(decidir(decisao), false)

  const p = dados.minhaPartida
  const meuClubeId = p ? (p.souMandante ? p.mandante.id : p.visitante.id) : undefined

  const controles = (
        <div className="controles-ao-vivo">
          {dados.rodadaEncerrada ? (
            <button type="button" className="botao botao-grande" onClick={aoConcluir}>
              {t.verResumo}
            </button>
          ) : (
            <>
              {!rodando && dados.pausa === 'intervalo' && (
                <button
                  type="button"
                  className="botao botao-grande"
                  onClick={() => {
                    setAviso(undefined)
                    setRodando(true)
                  }}
                >
                  ▶ Começar 2º tempo
                </button>
              )}
              <div className="mentalidades" role="group" aria-label={t.velocidade}>
                {(Object.keys(INTERVALO_POR_VELOCIDADE) as Velocidade[]).map((v) => (
                  <button
                    key={v}
                    type="button"
                    className={`pilula ${v === velocidade ? 'pilula-ativa' : ''}`}
                    aria-pressed={v === velocidade}
                    onClick={() => setVelocidade(v)}
                  >
                    {t.velocidades[v]}
                  </button>
                ))}
              </div>
              {p && (
                <button
                  type="button"
                  className="botao"
                  onClick={() => {
                    pausar()
                    setPranchetaAberta(true)
                  }}
                >
                  Prancheta / Trocas
                </button>
              )}
              <button
                type="button"
                className="pilula"
                aria-pressed={somAtivo}
                title={somAtivo ? 'Desativar som' : 'Ativar som'}
                onClick={() => {
                  const proximo = !somAtivo
                  setSomAtivo(proximo)
                  salvarSomAtivo(proximo)
                }}
              >
                {somAtivo ? '🔊' : '🔇'}
              </button>
              <button type="button" className="botao botao-secundario" onClick={pularParaOFim}>
                {t.pularParaOFim}
              </button>
            </>
          )}
        </div>
  )

  const corTextoBarra = (hex?: string) => {
    if (!hex || !hex.startsWith('#') || hex.length < 7) return '#ffffff'
    const r = Number.parseInt(hex.slice(1, 3), 16)
    const g = Number.parseInt(hex.slice(3, 5), 16)
    const b = Number.parseInt(hex.slice(5, 7), 16)
    return 0.299 * r + 0.587 * g + 0.114 * b > 165 ? '#111111' : '#ffffff'
  }

  const placaresOrdenados = [...dados.placares].sort((a, b) => {
    const aTem = meuClubeId ? a.jogos.some((j) => j.mandanteId === meuClubeId || j.visitanteId === meuClubeId) : false
    const bTem = meuClubeId ? b.jogos.some((j) => j.mandanteId === meuClubeId || j.visitanteId === meuClubeId) : false
    return aTem === bTem ? 0 : aTem ? -1 : 1
  })

  const placarDaRodada = (
        <section className="mesa-jogos" aria-label={t.placarDaRodada}>
          {placaresOrdenados.map((d) => (
            <div key={d.divisaoId} className="mesa-divisao">
              <h2 className="mesa-divisao-titulo">
                <span>{d.divisaoNome}</span>
                {dados.rodada > 0 ? ` · ${textos.partida.rodada(dados.rodada)}` : ''}
              </h2>
              <ul className="mesa-lista">
                {d.jogos.map((j) => {
                  const ehMeu = Boolean(meuClubeId && (j.mandanteId === meuClubeId || j.visitanteId === meuClubeId))
                  const corM = j.mandanteCor ?? '#1e5631'
                  const corV = j.visitanteCor ?? '#1e5631'
                  return (
                    <li key={`${j.mandanteId}-${j.visitanteId}`} className={`mesa-linha ${ehMeu ? 'mesa-linha-meu' : ''}`}>
                      <span
                        className="mesa-time mesa-mandante"
                        style={{ backgroundColor: corM, color: corTextoBarra(corM) }}
                      >
                        {j.mandanteNome ?? j.mandanteSigla}
                      </span>
                      <span className="mesa-placar">
                        <span className="mesa-gol">{j.golsMandante}</span>
                        <span className="mesa-gol">{j.golsVisitante}</span>
                      </span>
                      <span
                        className="mesa-time mesa-visitante"
                        style={{ backgroundColor: corV, color: corTextoBarra(corV) }}
                      >
                        {j.visitanteNome ?? j.visitanteSigla}
                      </span>
                      {j.ultimoGol && <span className="mesa-ultimo-gol">⚽ {j.ultimoGol}</span>}
                    </li>
                  )
                })}
              </ul>
            </div>
          ))}
        </section>
  )

  // Rodada em que o meu clube não joga (ex.: playoff da Série B para quem está na A): só os outros jogos.
  if (!p) {
    return (
      <>
        <header className="cabecalho">
          <h1>{textos.partida.rodada(dados.rodada)}</h1>
          <p>{t.semJogoMeu}</p>
        </header>
        {controles}

      {placarDaRodada}
        {aviso && (
          <p className="aviso-destaque" role="status">
            {aviso}
          </p>
        )}
        {erros.length > 0 && (
          <ul className="erro-lista" role="alert">
            {erros.map((e) => (
              <li key={e}>{e}</li>
            ))}
          </ul>
        )}
      </>
    )
  }

  const nomes = { mandante: p.mandante.nome, visitante: p.visitante.nome }
  const relogio =
    p.encerrada ? t.encerrado
    : p.tempo === 2 && p.minuto === 45 && p.acrescimo === 0 ? t.intervalo
    : p.acrescimo > 0 ? `${p.minuto}+${p.acrescimo}'`
    : `${p.minuto}'`
  const opcoesSai = [
    ...p.vagasAbertas.map((v) => ({ id: v.jogadorId, rotulo: t.vaga(v.nome) })),
    ...p.emCampo.map((j) => ({ id: j.id, rotulo: `${j.posicao} · ${j.nome} (${j.condicao}%)` })),
  ]
  // Nada vem marcado (evita trocar alguém sem querer), exceto a vaga de um lesionado, que é a troca óbvia.
  const saiEscolhido = opcoesSai.some((o) => o.id === sai) ? sai : p.vagasAbertas[0]?.jogadorId
  const entraEscolhido = p.reservas.some((r) => r.id === entra) ? entra : undefined

  const penaltis = p.penaltis
  const ordemAtual =
    penaltis?.aguardandoOrdem
      ? ordemBatedores && ordemBatedores.length === penaltis.ordemMeusBatedores.length
        ? ordemBatedores
        : penaltis.ordemMeusBatedores
      : undefined
  const emCampoPorId = new Map(p.emCampo.map((j) => [j.id, j]))

  const moverBatedor = (indice: number, delta: number) => {
    if (!ordemAtual) return
    const alvo = indice + delta
    if (alvo < 0 || alvo >= ordemAtual.length) return
    const copia = [...ordemAtual]
    ;[copia[indice], copia[alvo]] = [copia[alvo], copia[indice]]
    setOrdemBatedores(copia)
  }

  const confirmarBatedores = () => {
    if (!ordemAtual) return
    setOrdemBatedores(undefined)
    setAviso(undefined)
    aplicar(decidir({ tipo: 'ordemPenaltis', batedores: ordemAtual }), false)
    setRodando(true)
  }

  return (
    <>
      <section className="cartao placar placar-ao-vivo" aria-live="polite">
        {p.competicao && <p className="secundario competicao-ao-vivo">{p.competicao}</p>}
        <div className="placar-linha">
          <span className="placar-time">
            <Escudo corPrimaria={p.mandante.corPrimaria} corSecundaria={p.mandante.corSecundaria} tamanho="grande" />
            {p.mandante.nome}
          </span>
          <span className="placar-gols">
            {p.golsMandante} <span aria-hidden="true">×</span> {p.golsVisitante}
          </span>
          <span className="placar-time placar-time-visitante">
            {p.visitante.nome}
            <Escudo corPrimaria={p.visitante.corPrimaria} corSecundaria={p.visitante.corSecundaria} tamanho="grande" />
          </span>
        </div>
        {p.agregadoMandante !== undefined && p.agregadoVisitante !== undefined && (
          <p className="secundario agregado-ao-vivo">{t.agregado(p.agregadoMandante, p.agregadoVisitante)}</p>
        )}
        {p.condicoes && <p className="secundario agregado-ao-vivo">{p.condicoes}</p>}
        <p className="relogio" data-testid="relogio">
          {penaltis && !penaltis.encerrada ? t.penaltis.titulo : relogio}
        </p>
        <div className="barra-tempo" aria-hidden="true">
          <span className="barra-tempo-progresso" style={{ width: `${Math.min(100, Math.round((p.minuto / 90) * 100))}%` }} />
        </div>
      </section>

      {penaltis && !penaltis.aguardandoOrdem && (
        <section className="cartao penaltis-painel" aria-live="polite">
          <h2>{t.penaltis.titulo}</h2>
          <div className="penaltis-placar">
            <div className="penaltis-time">
              <strong>
                {p.mandante.sigla} ({penaltis.golsMandante})
              </strong>
              <span className="penaltis-bolinhas">
                {penaltis.cobrancas
                  .filter((c) => c.equipe === 'Mandante')
                  .map((c, idx) => (
                    <span
                      key={idx}
                      className={`penalti-bolinha ${c.gol ? 'penalti-gol' : 'penalti-erro'}`}
                      title={c.gol ? t.penaltis.gol(c.jogador) : t.penaltis.errou(c.jogador)}
                    >
                      {c.gol ? '●' : '✕'}
                    </span>
                  ))}
              </span>
            </div>
            <div className="penaltis-time">
              <strong>
                {p.visitante.sigla} ({penaltis.golsVisitante})
              </strong>
              <span className="penaltis-bolinhas">
                {penaltis.cobrancas
                  .filter((c) => c.equipe === 'Visitante')
                  .map((c, idx) => (
                    <span
                      key={idx}
                      className={`penalti-bolinha ${c.gol ? 'penalti-gol' : 'penalti-erro'}`}
                      title={c.gol ? t.penaltis.gol(c.jogador) : t.penaltis.errou(c.jogador)}
                    >
                      {c.gol ? '●' : '✕'}
                    </span>
                  ))}
              </span>
            </div>
          </div>
          {!penaltis.encerrada && (
            <p className="secundario penaltis-suspense">
              {penaltis.cobrancas.length === 0
                ? 'Clima de tensão no estádio... preparando a primeira cobrança!'
                : `Batedor caminhando para a marca da cal (cobrança nº ${penaltis.cobrancas.length + 1})...`}
            </p>
          )}
          {penaltis.cobrancas.length > 0 && (
            <ol className="penaltis-lista" reversed>
              {[...penaltis.cobrancas].reverse().map((c, idx) => {
                const numero = penaltis.cobrancas.length - idx
                return (
                  <li key={numero} className={c.gol ? 'positivo' : 'negativo'}>
                    <strong>{c.equipe === 'Mandante' ? p.mandante.sigla : p.visitante.sigla}</strong>
                    <span>{narrarCobrancaPenalti(c.jogador, c.gol, numero)}</span>
                  </li>
                )
              })}
            </ol>
          )}
        </section>
      )}

      {ordemAtual && (
        <div className="modal-fundo" role="dialog" aria-modal="true" aria-labelledby="titulo-modal-penaltis">
          <div className="cartao modal-penaltis">
            <h2 id="titulo-modal-penaltis">{t.penaltis.modalTitulo}</h2>
            <p className="secundario">{t.penaltis.modalSubtitulo}</p>
            <div className="tabela-wrap">
              <table className="tabela tabela-compacta">
                <thead>
                  <tr>
                    <th>{t.penaltis.ordem}</th>
                    <th>{t.penaltis.pos}</th>
                    <th>{t.penaltis.jogador}</th>
                    <th>{t.penaltis.finalizacao}</th>
                    <th>{t.penaltis.condicao}</th>
                    <th aria-label="Mover" />
                  </tr>
                </thead>
                <tbody>
                  {ordemAtual.map((id, i) => {
                    const j = emCampoPorId.get(id)
                    if (!j) return null
                    return (
                      <tr key={id} className={i < 5 ? 'batedor-principal' : undefined}>
                        <td>{i + 1}º</td>
                        <td>
                          <span className="sigla-posicao">{j.posicao}</span>
                        </td>
                        <td>{j.nome}</td>
                        <td>{j.finalizacao ?? '–'}</td>
                        <td>{j.condicao}%</td>
                        <td className="mover-batedor">
                          <button
                            type="button"
                            className="botao-mini"
                            disabled={i === 0}
                            aria-label={t.penaltis.subir(j.nome)}
                            onClick={() => moverBatedor(i, -1)}
                          >
                            ↑
                          </button>
                          <button
                            type="button"
                            className="botao-mini"
                            disabled={i === ordemAtual.length - 1}
                            aria-label={t.penaltis.descer(j.nome)}
                            onClick={() => moverBatedor(i, 1)}
                          >
                            ↓
                          </button>
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
            <div className="acoes">
              <button type="button" className="botao botao-grande" onClick={confirmarBatedores}>
                {t.penaltis.bater}
              </button>
            </div>
          </div>
        </div>
      )}

      {controles}

      {placarDaRodada}

      {aviso && (
        <p className="aviso-destaque" role="status">
          {aviso}
        </p>
      )}
      {erros.length > 0 && (
        <ul className="erro-lista" role="alert">
          {erros.map((e) => (
            <li key={e}>{e}</li>
          ))}
        </ul>
      )}

      <div className="grade-partida">
        <section className="cartao">
          <h2>{t.narracao}</h2>
          <ol className="linha-do-tempo narracao" reversed>
            {[...p.eventos].reverse().map((e, i) => (
              <li
                key={`${e.minuto}-${e.acrescimo}-${p.eventos.length - i}`}
                className={`evento evento-${e.tipo} ${e.equipe ? `evento-${e.equipe.toLowerCase()}` : ''}`}
              >
                <span className="evento-minuto">{minutoDoEvento(e)}</span>
                <span>{narrar(e, nomes)}</span>
              </li>
            ))}
          </ol>
        </section>

        {(pranchetaAberta || exigeSubstituicaoLesao) && (
        <div
          className="modal-fundo modal-fundo-prancheta"
          role="dialog"
          aria-modal="true"
          aria-label={t.meuTime}
          onClick={(e) => {
            if (e.target === e.currentTarget && !exigeSubstituicaoLesao) {
              fecharPrancheta()
            }
          }}
        >
        <section className="cartao modal-cartao">
          <div className="modal-cabecalho-fixo">
            <h2 style={{ margin: 0 }}>{t.meuTime}</h2>
            <button
              type="button"
              className="botao"
              onClick={fecharPrancheta}
              disabled={exigeSubstituicaoLesao}
            >
              ✕ Voltar ao jogo
            </button>
          </div>
          <div className="modal-corpo-rolavel">
          {exigeSubstituicaoLesao && (
            <p className="aviso-destaque" role="status">
              Faça a substituição do jogador lesionado abaixo para voltar ao jogo.
            </p>
          )}

          <div className="controles-tatica">
            <label>
              {textos.tatica.formacao}
              <select value={p.formacao} onChange={(e) => enviar({ tipo: 'formacao', formacao: e.target.value })}>
                {formacoes.map((f) => (
                  <option key={f} value={f}>
                    {f}
                  </option>
                ))}
              </select>
            </label>
          </div>

          <fieldset className="mentalidades">
            <legend>{textos.tatica.mentalidade}</legend>
            {mentalidades.map((m) => (
              <button
                key={m}
                type="button"
                className={`pilula ${m === p.mentalidade ? 'pilula-ativa' : ''}`}
                aria-pressed={m === p.mentalidade}
                onClick={() => enviar({ tipo: 'mentalidade', mentalidade: m })}
              >
                {textos.tatica.mentalidades[m] ?? m}
              </button>
            ))}
          </fieldset>

          <fieldset className="mentalidades">
            <legend>{textos.tatica.marcacao}</legend>
            {marcacoes.map((m) => (
              <button
                key={m}
                type="button"
                className={`pilula ${m === p.marcacao ? 'pilula-ativa' : ''}`}
                aria-pressed={m === p.marcacao}
                onClick={() => enviar({ tipo: 'estilo', marcacao: m, concentracao: p.concentracao })}
              >
                {textos.tatica.marcacoes[m] ?? m}
              </button>
            ))}
          </fieldset>

          <fieldset className="mentalidades">
            <legend>{textos.tatica.concentracao}</legend>
            {concentracoes.map((c) => (
              <button
                key={c}
                type="button"
                className={`pilula ${c === p.concentracao ? 'pilula-ativa' : ''}`}
                aria-pressed={c === p.concentracao}
                onClick={() => enviar({ tipo: 'estilo', marcacao: p.marcacao, concentracao: c })}
              >
                {textos.tatica.concentracoes[c] ?? c}
              </button>
            ))}
          </fieldset>

          <ul className="em-campo">
            {p.emCampo.map((j) => (
              <li key={j.id}>
                <span className="sigla-posicao">{j.posicao}</span>
                <span className="em-campo-nome">
                  {j.nome}
                  {j.gols > 0 && ` ${'⚽'.repeat(j.gols)}`}
                  {j.amarelos > 0 && ' 🟨'}
                </span>
                <span className="barra" aria-label={`${j.condicao}%`}>
                  <span className={`barra-preenchida ${j.condicao < 65 ? 'barra-baixa' : ''}`} style={{ width: `${j.condicao}%` }} />
                </span>
              </li>
            ))}
          </ul>

          <h3>{t.substituicao}</h3>
          {p.substituicoesRestantes === 0 || p.reservas.length === 0 ? (
            <p className="secundario">{t.semSubstituicoes}</p>
          ) : (
            <div className="form-substituicao">
              <label>
                {t.sai}
                <select value={saiEscolhido ?? ''} onChange={(e) => setSai(Number(e.target.value))}>
                  <option value="" disabled>
                    {t.escolha}
                  </option>
                  {opcoesSai.map((o) => (
                    <option key={o.id} value={o.id}>
                      {o.rotulo}
                    </option>
                  ))}
                </select>
              </label>
              <label>
                {t.entra}
                <select value={entraEscolhido ?? ''} onChange={(e) => setEntra(Number(e.target.value))}>
                  <option value="" disabled>
                    {t.escolha}
                  </option>
                  {p.reservas.map((r) => (
                    <option key={r.id} value={r.id}>
                      {r.posicao} · {r.nome} · {r.forca}
                    </option>
                  ))}
                </select>
              </label>
              <button
                type="button"
                className="botao"
                disabled={saiEscolhido === undefined || entraEscolhido === undefined}
                onClick={() => {
                  const tinhaVaga = p.vagasAbertas.length > 0
                  enviar({ tipo: 'substituicao', saiId: saiEscolhido!, entraId: entraEscolhido! })
                  setSai(undefined)
                  setEntra(undefined)
                  if (tinhaVaga && !pranchetaAberta) {
                    setAviso(undefined)
                    setRodando(true)
                  }
                }}
              >
                {t.substituir}
              </button>
              <p className="secundario">{t.restantes(p.substituicoesRestantes)}</p>
            </div>
          )}

          {!exigeSubstituicaoLesao && (
            <div className="modal-rodape-acoes">
              <button type="button" className="botao botao-grande" onClick={fecharPrancheta}>
                Voltar ao jogo
              </button>
            </div>
          )}
          </div>
        </section>
        </div>
        )}
      </div>
    </>
  )
}
