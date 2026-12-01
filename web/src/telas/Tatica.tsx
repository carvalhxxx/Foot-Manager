import { type DragEvent, type PointerEvent, useEffect, useRef, useState } from 'react'
import type { DefinicaoTatica, Jogador, Tatica as TaticaDto } from '../nucleo/contrato'
import { textos } from '../textos'
import { escreverAlvo, lerAlvo, type Local, mesmoLocal, posicoesNoCampo, trocar } from './campoTatico'

interface Props {
  tatica: TaticaDto
  jogadores: Jogador[]
  erros: string[]
  corPrimaria?: string
  corSecundaria?: string
  /** Envia a tática nova; o núcleo valida e devolve as forças na posição. */
  aoMudar: (definicao: DefinicaoTatica) => void
  aoUsarAutomatica: () => void
  /** Quando aberta antes da partida, permite iniciar o jogo ao vivo direto daqui. */
  aoIniciarPartida?: () => void
  aoVoltar?: () => void
  /** Quando renderizada dentro do modal pré-jogo, oculta o cabeçalho duplicado. */
  emModal?: boolean
}

function corContraste(hex: string): string {
  if (!hex.startsWith('#') || hex.length < 7) return '#ffffff'
  const r = Number.parseInt(hex.slice(1, 3), 16)
  const g = Number.parseInt(hex.slice(3, 5), 16)
  const b = Number.parseInt(hex.slice(5, 7), 16)
  return 0.299 * r + 0.587 * g + 0.114 * b > 165 ? '#111111' : '#ffffff'
}

function IconeCamisa({
  corFundo,
  corDetalhe,
  forca,
}: {
  corFundo: string
  corDetalhe: string
  forca: number
}) {
  const corTexto = corContraste(corFundo)
  return (
    <svg className="camisa-svg" viewBox="0 0 48 44" aria-hidden="true">
      <path
        d="M15 4 L20 2 C22 5 26 5 28 2 L33 4 L45 13 L40 22 L35 19 L35 41 L13 41 L13 19 L8 22 L3 13 Z"
        fill={corFundo}
        stroke={corDetalhe}
        strokeWidth="2.4"
        strokeLinejoin="round"
      />
      <path d="M19 3 C21 8 27 8 29 3" fill="none" stroke={corDetalhe} strokeWidth="2.2" />
      <text
        x="24"
        y="28"
        textAnchor="middle"
        fill={corTexto}
        fontSize="14"
        fontWeight="800"
        fontFamily="system-ui, sans-serif"
      >
        {forca}
      </text>
    </svg>
  )
}

const MAXIMO_RESERVAS = 12

interface Arrasto {
  nome: string
  x: number
  y: number
}

interface InicioArrasto {
  local: Local
  x: number
  y: number
  nome: string
  moveu: boolean
}

/** Nome curto para caber embaixo da camisa: o último sobrenome (ou o nome único). */
function apelido(nome: string): string {
  const partes = nome.split(' ')
  return partes.length > 1 ? partes[partes.length - 1] : nome
}

export function Tatica({
  tatica,
  jogadores,
  erros,
  corPrimaria = '#166534',
  corSecundaria = '#ffffff',
  aoMudar,
  aoUsarAutomatica,
  aoIniciarPartida,
  aoVoltar,
  emModal = false,
}: Props) {
  const t = textos.tatica
  const porId = new Map(jogadores.map((j) => [j.id, j]))
  const titulares = tatica.titulares.map((x) => x.jogadorId)
  const [selecionado, setSelecionado] = useState<Local>()
  const [arrasto, setArrasto] = useState<Arrasto>()
  const inicioArrasto = useRef<InicioArrasto | undefined>(undefined)
  const acabouDeArrastar = useRef(false)

  const enviar = (mudanca: Partial<DefinicaoTatica>) =>
    aoMudar({
      formacao: tatica.formacao,
      mentalidade: tatica.mentalidade,
      titulares,
      reservas: tatica.reservas,
      marcacao: tatica.marcacao,
      concentracao: tatica.concentracao,
      capitaoId: tatica.capitaoId,
      cobradorId: tatica.cobradorId,
      ...mudanca,
    })

  const nomeDe = (id: number | undefined) => (id === undefined ? '' : (porId.get(id)?.nome ?? ''))
  const titularSelecionado = selecionado?.tipo === 'titular' ? titulares[selecionado.indice] : undefined

  const aplicar = (origem: Local, destino: Local) => {
    setSelecionado(undefined)
    const nova = trocar({ titulares, reservas: tatica.reservas }, origem, destino, MAXIMO_RESERVAS)
    if (nova) {
      enviar(nova)
    }
  }

  // O arrasto termina num listener da janela: ele precisa da versão mais nova de "aplicar".
  const aplicarRef = useRef(aplicar)
  useEffect(() => {
    aplicarRef.current = aplicar
  })

  // Tocar/clicar: o primeiro toque escolhe, o segundo troca.
  const tocar = (local: Local) => {
    if (acabouDeArrastar.current) return
    if (!selecionado) {
      if (local.tipo === 'reserva' && tatica.reservas[local.indice] === undefined) return
      setSelecionado(local)
    } else if (mesmoLocal(selecionado, local)) {
      setSelecionado(undefined)
    } else {
      aplicar(selecionado, local)
    }
  }

  // Arrastar (mouse e toque) com pointer events; ao soltar, procura a vaga debaixo do ponteiro.
  useEffect(() => {
    const mover = (e: globalThis.PointerEvent) => {
      const inicio = inicioArrasto.current
      if (!inicio) return
      if (!inicio.moveu && Math.hypot(e.clientX - inicio.x, e.clientY - inicio.y) < 8) return
      inicio.moveu = true
      setArrasto({ nome: inicio.nome, x: e.clientX, y: e.clientY })
    }
    const soltar = (e: globalThis.PointerEvent) => {
      const inicio = inicioArrasto.current
      // Termina o arrasto já: um "pointermove" que chegue depois não pode redesenhar o nome flutuando.
      inicioArrasto.current = undefined
      setArrasto(undefined)
      if (!inicio?.moveu) return

      const alvo = document.elementFromPoint?.(e.clientX, e.clientY)?.closest<HTMLElement>('[data-alvo]')
      const destino = lerAlvo(alvo?.dataset.alvo)
      if (destino) {
        aplicarRef.current(inicio.local, destino)
      }
      // O clique que o navegador dispara logo depois do arrasto não deve selecionar nada.
      acabouDeArrastar.current = true
      setTimeout(() => {
        acabouDeArrastar.current = false
      }, 0)
    }
    // O navegador cancelou o gesto (ex.: virou rolagem): some com o nome e não troca nada.
    const cancelar = () => {
      inicioArrasto.current = undefined
      setArrasto(undefined)
    }
    window.addEventListener('pointermove', mover)
    window.addEventListener('pointerup', soltar)
    window.addEventListener('pointercancel', cancelar)
    window.addEventListener('blur', cancelar)
    return () => {
      window.removeEventListener('pointermove', mover)
      window.removeEventListener('pointerup', soltar)
      window.removeEventListener('pointercancel', cancelar)
      window.removeEventListener('blur', cancelar)
    }
  }, [])

  const propsDe = (local: Local, nome: string | undefined) => ({
    'data-alvo': escreverAlvo(local),
    'aria-pressed': selecionado !== undefined && mesmoLocal(selecionado, local),
    onClick: () => tocar(local),
    // Sem o arrastar nativo do navegador (ele engoliria o pointerup).
    onDragStart: (e: DragEvent<HTMLElement>) => e.preventDefault(),
    onPointerDown: (e: PointerEvent<HTMLElement>) => {
      if (nome !== undefined) {
        inicioArrasto.current = { local, x: e.clientX, y: e.clientY, nome, moveu: false }
      }
    },
  })

  const posicoes = posicoesNoCampo(tatica.titulares.map((x) => x.posicao))
  const foraDoTime = jogadores.filter((j) => !titulares.includes(j.id) && !tatica.reservas.includes(j.id))
  const vagasNoBanco = Array.from({ length: MAXIMO_RESERVAS }, (_, i) => tatica.reservas[i])

  return (
    <>
      {emModal ? (
        <div className="acoes-rodada" style={{ justifyContent: 'flex-end' }}>
          <button type="button" className="botao botao-secundario" onClick={aoUsarAutomatica}>
            {t.automatica}
          </button>
        </div>
      ) : (
        <header className="cabecalho cabecalho-acoes">
          <h1>{aoIniciarPartida ? 'Escalação e Tática · Pré-jogo' : t.titulo}</h1>
          <div className="acoes-rodada">
            {aoVoltar && (
              <button type="button" className="botao botao-secundario" onClick={aoVoltar}>
                Voltar
              </button>
            )}
            <button type="button" className="botao botao-secundario" onClick={aoUsarAutomatica}>
              {t.automatica}
            </button>
            {aoIniciarPartida && (
              <button type="button" className="botao botao-grande" onClick={aoIniciarPartida}>
                ▶ Iniciar partida
              </button>
            )}
          </div>
        </header>
      )}

      {erros.length > 0 && (
        <ul className="erro-lista" role="alert">
          {erros.map((e) => (
            <li key={e}>{e}</li>
          ))}
        </ul>
      )}

      <div className="controles-tatica">
        <label>
          {t.formacao}
          <select value={tatica.formacao} onChange={(e) => enviar({ formacao: e.target.value })}>
            {tatica.formacoes.map((f) => (
              <option key={f.nome} value={f.nome}>
                {f.nome}
              </option>
            ))}
          </select>
        </label>

        <fieldset className="mentalidades">
          <legend>{t.mentalidade}</legend>
          {tatica.mentalidades.map((m) => (
            <button
              key={m}
              type="button"
              className={`pilula ${m === tatica.mentalidade ? 'pilula-ativa' : ''}`}
              aria-pressed={m === tatica.mentalidade}
              onClick={() => enviar({ mentalidade: m })}
            >
              {t.mentalidades[m] ?? m}
            </button>
          ))}
        </fieldset>
      </div>

      <div className="controles-tatica">
        <fieldset className="mentalidades">
          <legend>{t.marcacao}</legend>
          {tatica.marcacoes.map((m) => (
            <button
              key={m}
              type="button"
              className={`pilula ${m === tatica.marcacao ? 'pilula-ativa' : ''}`}
              aria-pressed={m === tatica.marcacao}
              onClick={() => enviar({ marcacao: m })}
            >
              {t.marcacoes[m] ?? m}
            </button>
          ))}
        </fieldset>

        <fieldset className="mentalidades">
          <legend>{t.concentracao}</legend>
          {tatica.concentracoes.map((c) => (
            <button
              key={c}
              type="button"
              className={`pilula ${c === tatica.concentracao ? 'pilula-ativa' : ''}`}
              aria-pressed={c === tatica.concentracao}
              onClick={() => enviar({ concentracao: c })}
            >
              {t.concentracoes[c] ?? c}
            </button>
          ))}
        </fieldset>
      </div>

      <p className="secundario dica">
        {t.dicaMarcacao} {t.dicaConcentracao}
      </p>

      <p className="secundario dica" aria-live="polite">
        {selecionado ? t.escolhaDestino : t.dicaArrastar}
      </p>

      {titularSelecionado !== undefined && (
        <div className="acoes acoes-funcao">
          <button
            type="button"
            className="botao botao-secundario"
            onClick={() => {
              setSelecionado(undefined)
              enviar({ capitaoId: titularSelecionado })
            }}
          >
            {t.fazerCapitao(nomeDe(titularSelecionado))}
          </button>
          <button
            type="button"
            className="botao botao-secundario"
            onClick={() => {
              setSelecionado(undefined)
              enviar({ cobradorId: titularSelecionado })
            }}
          >
            {t.fazerCobrador(nomeDe(titularSelecionado))}
          </button>
        </div>
      )}

      <div className="grade-tatica">
        <section className="campo" aria-label={t.titulares}>
          <div className="campo-linhas" aria-hidden="true">
            <span className="campo-meio" />
            <span className="campo-circulo" />
            <span className="campo-area campo-area-cima" />
            <span className="campo-area campo-area-baixo" />
          </div>
          {tatica.titulares.map((titular, i) => {
            const jogador = porId.get(titular.jogadorId)
            const nome = jogador?.nome ?? '?'
            const condicao = jogador?.condicao ?? 100
            const indisponivel = Boolean(jogador && !jogador.disponivel)
            const ehGoleiro = titular.posicao === 'GOL'
            const fundoCamisa = indisponivel
              ? '#c0392b'
              : ehGoleiro
                ? '#f5c400'
                : corPrimaria
            const detalheCamisa = indisponivel
              ? '#ffffff'
              : titular.improvisado
                ? '#ffd84d'
                : ehGoleiro
                  ? '#111111'
                  : corSecundaria
            const corEnergia = condicao >= 75 ? '#22c55e' : condicao >= 55 ? '#f59e0b' : '#ef4444'
            const classes = ['peca', titular.improvisado ? 'peca-improvisada' : '', indisponivel ? 'peca-fora' : '']
            return (
              <button
                key={`${titular.posicao}-${i}`}
                type="button"
                className={classes.join(' ')}
                style={{ left: `${posicoes[i].x}%`, top: `${posicoes[i].y}%` }}
                aria-label={t.titularNaPosicao(nome, titular.posicao)}
                {...propsDe({ tipo: 'titular', indice: i }, nome)}
              >
                <span className="peca-camisa" title={t.forcaNaPosicao}>
                  <IconeCamisa corFundo={fundoCamisa} corDetalhe={detalheCamisa} forca={titular.forcaNaPosicao} />
                  {titular.jogadorId === tatica.capitaoEfetivo && (
                    <span className="selo-peca selo-capitao" title={t.seloCapitao}>
                      C
                    </span>
                  )}
                  {titular.jogadorId === tatica.cobradorId && (
                    <span className="selo-peca selo-cobrador" title={t.seloCobrador}>
                      F
                    </span>
                  )}
                </span>
                <span className="peca-nome">{apelido(nome)}</span>
                <span className="peca-posicao">
                  {titular.posicao}
                  {titular.improvisado && ` · ${t.improvisado}`}
                  {indisponivel && ' ✖'}
                </span>
                <span className="peca-energia" title={`Energia: ${condicao}%`}>
                  <span className="peca-energia-barra" style={{ width: `${condicao}%`, backgroundColor: corEnergia }} />
                </span>
              </button>
            )
          })}
        </section>

        <div className="lado-tatica">
          <section className="cartao">
            <h2>{t.funcoes}</h2>
            <dl className="resumo-fim">
              <dt>{t.capitao}</dt>
              <dd>
                {tatica.capitaoId !== undefined ? nomeDe(tatica.capitaoId) : t.capitaoAutomatico(nomeDe(tatica.capitaoEfetivo))}
              </dd>
              <dt>{t.cobrador}</dt>
              <dd>{tatica.cobradorId !== undefined ? nomeDe(tatica.cobradorId) : t.semCobrador}</dd>
            </dl>
            {tatica.cobradorId === undefined && tatica.sugestaoDeCobradores.length > 0 && (
              <p className="secundario dica">{t.sugestao(tatica.sugestaoDeCobradores.map(nomeDe).join(', '))}</p>
            )}
            <div className="acoes">
              {tatica.capitaoId !== undefined && (
                <button type="button" className="botao botao-secundario" onClick={() => enviar({ capitaoId: undefined })}>
                  {t.capitaoAuto}
                </button>
              )}
              {tatica.cobradorId !== undefined && (
                <button type="button" className="botao botao-secundario" onClick={() => enviar({ cobradorId: undefined })}>
                  {t.tirarCobrador}
                </button>
              )}
            </div>
          </section>

          <section className="cartao">
            <h2>{t.reservas}</h2>
            <ul className="lista-banco grade-camisas">
              {vagasNoBanco.map((id, i) => {
                const jogador = id === undefined ? undefined : porId.get(id)
                const local: Local = { tipo: 'reserva', indice: i }
                if (!jogador) {
                  return (
                    <li key={i}>
                      <button
                        type="button"
                        className="peca-cartao vaga-vazia"
                        aria-label={t.vagaNoBanco(i + 1)}
                        {...propsDe(local, undefined)}
                      >
                        <span className="peca-vaga-texto">{t.vagaNoBanco(i + 1)}</span>
                      </button>
                    </li>
                  )
                }
                const ehGoleiro = jogador.posicao === 'GOL'
                const fundo = !jogador.disponivel ? '#c0392b' : ehGoleiro ? '#f5c400' : corPrimaria
                const detalhe = !jogador.disponivel ? '#ffffff' : ehGoleiro ? '#111111' : corSecundaria
                const corEnergia = jogador.condicao >= 75 ? '#22c55e' : jogador.condicao >= 55 ? '#f59e0b' : '#ef4444'
                return (
                  <li key={i}>
                    <button
                      type="button"
                      className={`peca-cartao ${jogador.disponivel ? '' : 'linha-indisponivel'}`}
                      aria-label={t.noBanco(jogador.nome)}
                      {...propsDe(local, jogador.nome)}
                    >
                      <span className="peca-camisa">
                        <IconeCamisa corFundo={fundo} corDetalhe={detalhe} forca={jogador.forca} />
                      </span>
                      <span className="peca-cartao-nome" title={jogador.nome}>
                        {apelido(jogador.nome)}
                      </span>
                      <span className="peca-cartao-posicao">
                        {jogador.posicao}
                        {!jogador.disponivel && ' ✖'}
                      </span>
                      <span className="peca-energia" title={`Energia: ${jogador.condicao}%`}>
                        <span className="peca-energia-barra" style={{ width: `${jogador.condicao}%`, backgroundColor: corEnergia }} />
                      </span>
                    </button>
                  </li>
                )
              })}
            </ul>
          </section>

          <section className="cartao" data-alvo="fora">
            <h2>{t.foraDoTime}</h2>
            <ul className="lista-banco grade-camisas">
              {foraDoTime.map((j) => {
                const ehGoleiro = j.posicao === 'GOL'
                const fundo = !j.disponivel ? '#c0392b' : ehGoleiro ? '#f5c400' : corPrimaria
                const detalhe = !j.disponivel ? '#ffffff' : ehGoleiro ? '#111111' : corSecundaria
                const corEnergia = j.condicao >= 75 ? '#22c55e' : j.condicao >= 55 ? '#f59e0b' : '#ef4444'
                return (
                  <li key={j.id}>
                    <button
                      type="button"
                      className={`peca-cartao ${j.disponivel ? '' : 'linha-indisponivel'}`}
                      aria-label={t.foraDoTimeJogador(j.nome)}
                      {...propsDe({ tipo: 'fora', id: j.id }, j.nome)}
                    >
                      <span className="peca-camisa">
                        <IconeCamisa corFundo={fundo} corDetalhe={detalhe} forca={j.forca} />
                      </span>
                      <span className="peca-cartao-nome" title={j.nome}>
                        {apelido(j.nome)}
                      </span>
                      <span className="peca-cartao-posicao">
                        {j.posicao}
                        {!j.disponivel && ' ✖'}
                      </span>
                      <span className="peca-energia" title={`Energia: ${j.condicao}%`}>
                        <span className="peca-energia-barra" style={{ width: `${j.condicao}%`, backgroundColor: corEnergia }} />
                      </span>
                    </button>
                  </li>
                )
              })}
            </ul>
          </section>
        </div>
      </div>

      {arrasto && (
        <div className="peca-arrastada" style={{ left: arrasto.x, top: arrasto.y }} aria-hidden="true">
          {arrasto.nome}
        </div>
      )}
    </>
  )
}
