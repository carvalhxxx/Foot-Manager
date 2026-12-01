import { type CSSProperties, type ReactNode, useCallback, useEffect, useMemo, useState } from 'react'
import { Escudo } from './componentes/Escudo'
import type { DefinicaoTatica, FimDeTemporada as FimDto, Resposta, ResumoMundo, Rodada } from './nucleo/contrato'
import { descreverErros } from './nucleo/iniciar'
import type { Nucleo } from './nucleo/nucleo'
import type { ArmazenamentoSaves } from './saves/armazenamento'
import { baixarSave, formatoHora, salvarCarreira } from './saves/salvar'
import { AoVivo } from './telas/AoVivo'
import { Calendario } from './telas/Calendario'
import { ABA_CONTINENTAIS, ABA_COPA, ABA_ESTADUAIS, Classificacao } from './telas/Classificacao'
import { Elenco } from './telas/Elenco'
import { Financas } from './telas/Financas'
import { FimDeTemporada } from './telas/FimDeTemporada'
import { Mercado } from './telas/Mercado'
import { PainelPartida } from './telas/PainelPartida'
import { Partida } from './telas/Partida'
import { Tatica } from './telas/Tatica'
import { textos } from './textos'

type Tela = 'inicio' | 'elenco' | 'tatica' | 'partida' | 'classificacao' | 'calendario' | 'mercado' | 'financas' | 'aoVivo' | 'fim'

const MENU: { tela: Tela; rotulo: string }[] = [
  { tela: 'inicio', rotulo: 'Início' },
  { tela: 'elenco', rotulo: textos.menu.elenco },
  { tela: 'partida', rotulo: textos.menu.partida },
  { tela: 'classificacao', rotulo: textos.menu.classificacao },
  { tela: 'calendario', rotulo: textos.menu.calendario },
  { tela: 'mercado', rotulo: textos.menu.mercado },
  { tela: 'financas', rotulo: textos.menu.financas },
]

interface Props {
  nucleo: Nucleo
  mundo: ResumoMundo
  botaoTema: ReactNode
  /** Onde esta carreira é salva automaticamente. */
  slotId: string
  armazenamento: ArmazenamentoSaves
  aoSairParaOMenu: () => void
}

/** Lança um erro com as mensagens do núcleo (só para respostas que nunca deveriam falhar). */
function dados<T>(r: Resposta<T>): T {
  if (!r.ok) {
    throw new Error(descreverErros(r.erros).join('\n'))
  }
  return r.dados
}

function elementoEditavel(alvo: EventTarget | null): boolean {
  return alvo instanceof HTMLElement && ['INPUT', 'SELECT', 'TEXTAREA', 'BUTTON'].includes(alvo.tagName)
}

type SituacaoSave = { tipo: 'salvo'; em: Date } | { tipo: 'erro'; mensagem: string }

export function JogoEmAndamento({ nucleo, mundo, botaoTema, slotId, armazenamento, aoSairParaOMenu }: Props) {
  const [tela, setTela] = useState<Tela>('inicio')

  useEffect(() => {
    window.scrollTo({ top: 0 })
  }, [tela])
  // O estado mora no núcleo C#: cada mudança só incrementa a versão e invalida as leituras memoizadas.
  const [versao, setVersao] = useState(0)
  const [simulando, setSimulando] = useState(false)
  const [rodada, setRodada] = useState<Rodada | undefined>()
  const [fim, setFim] = useState<FimDto | undefined>()
  const [errosTatica, setErrosTatica] = useState<string[]>([])
  const [errosFinancas, setErrosFinancas] = useState<string[]>([])
  const [errosElenco, setErrosElenco] = useState<string[]>([])
  const [errosMercado, setErrosMercado] = useState<string[]>([])
  const [mensagemMercado, setMensagemMercado] = useState<string>()
  const [divisaoVista, setDivisaoVista] = useState<string | undefined>()
  const [save, setSave] = useState<SituacaoSave | undefined>()
  const [modalEscalacaoAberto, setModalEscalacaoAberto] = useState(false)

  useEffect(() => {
    if (!modalEscalacaoAberto) return
    const bodyAnterior = document.body.style.overflow
    const htmlAnterior = document.documentElement.style.overflow
    document.body.style.overflow = 'hidden'
    document.documentElement.style.overflow = 'hidden'
    const aoEsc = (e: KeyboardEvent) => {
      if (e.code === 'Escape') {
        setModalEscalacaoAberto(false)
      }
    }
    window.addEventListener('keydown', aoEsc)
    return () => {
      document.body.style.overflow = bodyAnterior
      document.documentElement.style.overflow = htmlAnterior
      window.removeEventListener('keydown', aoEsc)
    }
  }, [modalEscalacaoAberto])

  const estado = useMemo(() => {
    void versao
    return dados(nucleo.estado())
  }, [nucleo, versao])

  const financas = useMemo(() => {
    void versao
    return tela === 'inicio' || tela === 'financas' ? dados(nucleo.financas()) : undefined
  }, [nucleo, versao, tela])

  const divisoes = useMemo(() => mundo.divisoes.map((d) => ({ id: d.id, nome: d.nome })), [mundo.divisoes])

  const atualizar = () => setVersao((v) => v + 1)

  // O estado só muda quando o salvamento termina (assíncrono), nunca durante a renderização.
  const salvar = useCallback(() => {
    const agora = new Date()
    void salvarCarreira(nucleo, armazenamento, slotId, agora).then((erro) =>
      setSave(erro ? { tipo: 'erro', mensagem: erro } : { tipo: 'salvo', em: agora }),
    )
  }, [armazenamento, nucleo, slotId])

  // Salva sozinho ao entrar e sempre que uma rodada (ou temporada) termina. No meio do jogo ao vivo não dá.
  useEffect(() => {
    if (!estado.rodadaAoVivo) {
      salvar()
    }
  }, [estado.ano, estado.rodadaAtual, estado.rodadaAoVivo, salvar])

  const exportar = () => {
    const r = nucleo.exportarSave()
    if (r.ok) {
      baixarSave(r.dados)
    } else {
      setSave({ tipo: 'erro', mensagem: descreverErros(r.erros).join(' ') })
    }
  }

  const iniciarPartidaAoVivo = useCallback(() => {
    setModalEscalacaoAberto(false)
    dados(nucleo.iniciarAoVivo())
    setTela('aoVivo')
    setVersao((v) => v + 1)
  }, [nucleo])

  /** Ação principal: abre o modal de escalação pré-jogo (ou volta ao jogo em andamento), ou encerra a temporada. */
  const acaoPrincipal = useCallback(() => {
    if (simulando) {
      return
    }

    if (estado.temporadaEncerrada) {
      setFim(dados(nucleo.encerrarTemporada()))
      setTela('fim')
      setVersao((v) => v + 1)
      return
    }

    if (estado.rodadaAoVivo) {
      iniciarPartidaAoVivo()
      return
    }

    setModalEscalacaoAberto(true)
  }, [estado.rodadaAoVivo, estado.temporadaEncerrada, iniciarPartidaAoVivo, nucleo, simulando])

  const simularRapido = () => {
    // Deixa a tela mostrar "Simulando…" antes de o WebAssembly ocupar a thread.
    setSimulando(true)
    setTimeout(() => {
      const resultado = dados(nucleo.avancarRodada())
      setRodada(resultado)
      setSimulando(false)
      setTela('partida')
      setVersao((v) => v + 1)
    }, 0)
  }

  const concluirAoVivo = () => {
    setRodada(dados(nucleo.concluirAoVivo()))
    setTela('partida')
    atualizar()
  }

  // Atalho: Espaço abre a escalação pré-jogo (fora do ao vivo, fim e modal aberto).
  useEffect(() => {
    const aoTeclar = (e: KeyboardEvent) => {
      if (e.code === 'Space' && !elementoEditavel(e.target) && tela !== 'fim' && tela !== 'aoVivo' && !modalEscalacaoAberto) {
        e.preventDefault()
        acaoPrincipal()
      }
    }
    window.addEventListener('keydown', aoTeclar)
    return () => window.removeEventListener('keydown', aoTeclar)
  }, [acaoPrincipal, modalEscalacaoAberto, tela])

  const mudarTatica = (definicao: DefinicaoTatica) => {
    const r = nucleo.definirTatica(definicao)
    setErrosTatica(r.ok ? [] : descreverErros(r.erros))
    if (r.ok) {
      salvar()
    }
    atualizar()
  }

  const usarAutomatica = () => {
    dados(nucleo.escalacaoAutomatica())
    setErrosTatica([])
    salvar()
    atualizar()
  }

  const renderizarElenco = () => (
    <Elenco
      jogadores={dados(nucleo.elenco())}
      erros={errosElenco}
      aoRenovar={(id, anos) => {
        const r = nucleo.renovarContrato(id, anos)
        setErrosElenco(r.ok ? [] : descreverErros(r.erros))
        if (r.ok) {
          salvar()
        }
        atualizar()
      }}
      aoDispensar={(id) => {
        const r = nucleo.dispensar(id)
        setErrosElenco(r.ok ? [] : descreverErros(r.erros))
        if (r.ok) {
          salvar()
        }
        atualizar()
      }}
      consultarOferta={(id) => {
        const r = nucleo.ofertaPor(id)
        setErrosElenco(r.ok ? [] : descreverErros(r.erros))
        return r.ok ? r.dados : undefined
      }}
      aoVender={(id) => {
        const r = nucleo.vender(id)
        setErrosElenco(r.ok ? [] : descreverErros(r.erros))
        if (r.ok) {
          salvar()
        }
        atualizar()
      }}
      base={dados(nucleo.base())}
      aoPromover={(id) => {
        const r = nucleo.promoverDaBase(id)
        setErrosElenco(r.ok ? [] : descreverErros(r.erros))
        if (r.ok) {
          salvar()
        }
        atualizar()
      }}
    />
  )

  const conteudo = () => {
    switch (tela) {
      case 'inicio':
        return financas ? (
          <div className="tela-inicio-classica">
            <aside className="inicio-coluna-esquerda">
              <PainelPartida
                estado={estado}
                caixa={financas.caixa}
                acoes={acoesDaRodada}
                aoDisputarTorneioEspecial={(tipo) => {
                  dados(nucleo.disputarTorneioEspecial(tipo))
                  salvar()
                  atualizar()
                }}
                aoResponderSelecao={(aceitar) => {
                  dados(nucleo.responderConviteSelecao(aceitar))
                  salvar()
                  atualizar()
                }}
                aoDisputarSelecao={() => {
                  dados(nucleo.disputarTorneioSelecao())
                  salvar()
                  atualizar()
                }}
              />
            </aside>
            <div className="inicio-coluna-elenco">{renderizarElenco()}</div>
          </div>
        ) : null
      case 'elenco':
        return renderizarElenco()
      case 'mercado':
        return (
          <Mercado
            buscar={(busca) => dados(nucleo.mercado(busca))}
            erros={errosMercado}
            mensagem={mensagemMercado}
            aoEmprestar={(jogador) => {
              const r = nucleo.emprestarJogador(jogador.id)
              setErrosMercado(r.ok ? [] : descreverErros(r.erros))
              setMensagemMercado(r.ok ? `${jogador.nome} chegou por empréstimo de 1 temporada!` : undefined)
              if (r.ok) {
                salvar()
                atualizar()
              }
            }}
            aoComprar={(jogador) => {
              const r = nucleo.comprar(jogador.id)
              setErrosMercado(r.ok ? [] : descreverErros(r.erros))
              setMensagemMercado(r.ok ? textos.mercado.contratado(jogador.nome) : undefined)
              if (r.ok) {
                salvar()
              }
              atualizar()
            }}
            olheiro={dados(nucleo.olheiro())}
            aoEnviarOlheiro={(regiao, perfil) => {
              const r = nucleo.enviarOlheiro(regiao, perfil)
              setErrosMercado(r.ok ? [] : descreverErros(r.erros))
              if (r.ok) {
                salvar()
              }
              atualizar()
            }}
            aoContratarDescoberta={(id) => {
              const r = nucleo.contratarDescoberta(id)
              setErrosMercado(r.ok ? [] : descreverErros(r.erros))
              if (r.ok) {
                salvar()
              }
              atualizar()
            }}
            aoDescartarDescoberta={(id) => {
              nucleo.descartarDescoberta(id)
              atualizar()
            }}
            propostasRecebidas={estado.propostasRecebidas}
            aoResponderProposta={(jogadorId, acao) => {
              const r = nucleo.responderPropostaRecebida(jogadorId, acao)
              if (r.ok && acao === 'aceitar') {
                salvar()
              }
              atualizar()
            }}
          />
        )
      case 'tatica':
        return (
          <Tatica
            tatica={dados(nucleo.tatica())}
            jogadores={dados(nucleo.elenco())}
            erros={errosTatica}
            corPrimaria={estado.clube.corPrimaria}
            corSecundaria={estado.clube.corSecundaria}
            aoMudar={mudarTatica}
            aoUsarAutomatica={usarAutomatica}
            aoIniciarPartida={iniciarPartidaAoVivo}
            aoVoltar={() => setTela('inicio')}
          />
        )
      case 'partida':
        return (
          <Partida
            rodada={rodada ?? dados(nucleo.ultimaRodada())}
            meuClubeId={estado.clube.id}
            aoContinuar={() => setTela('inicio')}
            aoAbrirClassificacao={() => setTela('classificacao')}
          />
        )
      case 'calendario':
        return <Calendario calendario={dados(nucleo.calendario())} />
      case 'classificacao': {
        const selecionada = divisaoVista ?? estado.divisaoId
        return (
          <Classificacao
            divisoes={divisoes}
            selecionada={selecionada}
            aoSelecionar={setDivisaoVista}
            classificacao={
              selecionada === ABA_COPA || selecionada === ABA_ESTADUAIS || selecionada === ABA_CONTINENTAIS
                ? undefined
                : dados(nucleo.classificacao(selecionada))
            }
            copa={selecionada === ABA_COPA ? dados(nucleo.copa()) : undefined}
            temCopa={estado.copa !== undefined}
            continentais={selecionada === ABA_CONTINENTAIS ? dados(nucleo.continentais()) : undefined}
            temContinentais={estado.copa !== undefined}
            estaduais={selecionada === ABA_ESTADUAIS ? dados(nucleo.estaduais()) : undefined}
            temEstaduais={estado.estaduais !== undefined}
            meuClubeId={estado.clube.id}
          />
        )
      }
      case 'financas':
        return (
          <Financas
            financas={financas ?? dados(nucleo.financas())}
            erros={errosFinancas}
            aoDefinirPreco={(preco) => {
              const r = nucleo.definirPrecoIngresso(preco)
              setErrosFinancas(r.ok ? [] : descreverErros(r.erros))
              if (r.ok) {
                salvar()
              }
              atualizar()
            }}
            aoAmpliarEstadio={() => {
              const r = nucleo.ampliarEstadio()
              setErrosFinancas(r.ok ? [] : descreverErros(r.erros))
              if (r.ok) {
                salvar()
              }
              atualizar()
            }}
            aoMelhorarCt={() => {
              const r = nucleo.melhorarCt()
              setErrosFinancas(r.ok ? [] : descreverErros(r.erros))
              if (r.ok) {
                salvar()
              }
              atualizar()
            }}
            aoDefinirFocoTreino={(foco) => {
              const r = nucleo.definirFocoDeTreino(foco)
              setErrosFinancas(r.ok ? [] : descreverErros(r.erros))
              if (r.ok) {
                salvar()
              }
              atualizar()
            }}
            aoPegarEmprestimo={(valor) => {
              const r = nucleo.pegarEmprestimo(valor)
              setErrosFinancas(r.ok ? [] : descreverErros(r.erros))
              if (r.ok) {
                salvar()
              }
              atualizar()
            }}
            aoQuitarEmprestimo={() => {
              const r = nucleo.quitarEmprestimo()
              setErrosFinancas(r.ok ? [] : descreverErros(r.erros))
              if (r.ok) {
                salvar()
              }
              atualizar()
            }}
          />
        )
      case 'aoVivo': {
        const tatica = dados(nucleo.tatica())
        return (
          <AoVivo
            inicial={dados(nucleo.aoVivo())}
            formacoes={tatica.formacoes.map((f) => f.nome)}
            mentalidades={tatica.mentalidades}
            marcacoes={tatica.marcacoes}
            concentracoes={tatica.concentracoes}
            avancar={(minutos) => nucleo.avancarAoVivo(minutos)}
            decidir={(decisao) => nucleo.decidirAoVivo(decisao)}
            aoConcluir={concluirAoVivo}
          />
        )
      }
      case 'fim':
        return fim ? (
          <FimDeTemporada
            fim={fim}
            aoContinuar={() => {
              setFim(undefined)
              setRodada(undefined)
              setTela('inicio')
              atualizar()
            }}
            aoAceitarProposta={(clubeId) => {
              dados(nucleo.aceitarProposta(clubeId))
              setFim(undefined)
              setRodada(undefined)
              setTela('inicio')
              salvar()
              atualizar()
            }}
          />
        ) : null
    }
  }

  const rotuloPrincipal = simulando
    ? textos.simulando
    : estado.temporadaEncerrada
      ? textos.avancar.encerrarTemporada
      : estado.rodadaAoVivo
        ? textos.avancar.voltarAoJogo
        : textos.avancar.rodada

  const acoesDaRodada = (
    <>
      <button type="button" className="botao botao-grande" onClick={acaoPrincipal} disabled={simulando}>
        {rotuloPrincipal}
        {!simulando && <kbd>{textos.avancar.atalho}</kbd>}
      </button>
      {!estado.temporadaEncerrada && !estado.rodadaAoVivo && (
        <button type="button" className="botao botao-secundario" onClick={simularRapido} disabled={simulando}>
          {textos.avancar.simularRapido}
        </button>
      )}
    </>
  )

  return (
    <div
      className="casca casca-topo"
      style={
        {
          '--clube-primaria': estado.clube.corPrimaria,
          '--clube-secundaria': estado.clube.corSecundaria,
        } as CSSProperties
      }
    >
      {tela !== 'aoVivo' && (
      <header className="barra-menu">
        <div className="marca">
          <Escudo corPrimaria={estado.clube.corPrimaria} corSecundaria={estado.clube.corSecundaria} />
          <span>
            {estado.clube.nome}
            <span className="marca-detalhe">
              {estado.divisaoNome} · {textos.inicio.temporada(estado.ano)}
            </span>
          </span>
        </div>
        <nav aria-label={textos.menu.navegacao}>
          {MENU.map((item) => {
            const qtdPropostas = item.tela === 'mercado' ? (estado.propostasRecebidas?.length ?? 0) : 0
            return (
              <button
                key={item.tela}
                type="button"
                className={`menu-item ${tela === item.tela ? 'ativo' : ''}`}
                aria-current={tela === item.tela ? 'page' : undefined}
                onClick={() => setTela(item.tela)}
              >
                {item.rotulo}
                {qtdPropostas > 0 ? ` (${qtdPropostas})` : ''}
              </button>
            )
          })}
          {estado.rodadaAoVivo && (
            <button
              type="button"
              className="menu-item menu-ao-vivo"
              onClick={() => setTela('aoVivo')}
            >
              ● {textos.aoVivo.menu}
            </button>
          )}
        </nav>
        <div className="menu-rodape">
          <p className={`situacao-save ${save?.tipo === 'erro' ? 'situacao-save-erro' : ''}`} aria-live="polite">
            {save?.tipo === 'salvo' && textos.saves.salvoEm(formatoHora.format(save.em))}
            {save?.tipo === 'erro' && save.mensagem}
          </p>
          <button type="button" className="menu-tema" onClick={exportar} disabled={estado.rodadaAoVivo}>
            {textos.saves.exportar}
          </button>
          <button type="button" className="menu-tema" onClick={aoSairParaOMenu} disabled={estado.rodadaAoVivo}>
            {textos.saves.menuInicial}
          </button>
          {botaoTema}
        </div>
      </header>
      )}

      <div className="corpo-jogo corpo-sem-painel" data-tela={tela}>
        <main className="conteudo">
          {estado.diretoria?.demitido ? (
            <section className="cartao" role="alert">
              <h1>{textos.diretoria.demitidoTitulo}</h1>
              <p>{textos.diretoria.demitidoTexto(estado.clube.nome)}</p>
              <div className="lista-propostas">
                {estado.diretoria.propostas.map((c) => (
                  <div key={c.id} className="proposta-item">
                    <Escudo corPrimaria={c.corPrimaria} corSecundaria={c.corSecundaria} />
                    <span>
                      <strong>{c.nome}</strong> ({c.cidade}/{c.uf}) · {textos.escolher.forca}: {c.forcaTop11.toFixed(1)}
                    </span>
                    <button
                      type="button"
                      className="botao"
                      onClick={() => {
                        dados(nucleo.aceitarProposta(c.id))
                        setTela('elenco')
                        salvar()
                        atualizar()
                      }}
                    >
                      {textos.diretoria.assumir}
                    </button>
                  </div>
                ))}
              </div>
            </section>
          ) : (
            conteudo()
          )}
        </main>
      </div>

      {modalEscalacaoAberto && (
        <div
          className="modal-fundo modal-fundo-prancheta"
          role="dialog"
          aria-modal="true"
          aria-label="Escalação e Tática"
          onClick={(e) => {
            if (e.target === e.currentTarget) {
              setModalEscalacaoAberto(false)
            }
          }}
        >
          <section className="cartao modal-cartao modal-escalacao">
            <div className="modal-cabecalho-fixo">
              <h2 style={{ margin: 0 }}>Escalação e Tática · Pré-jogo</h2>
              <div className="acoes-rodada">
                <button
                  type="button"
                  className="botao botao-secundario"
                  onClick={() => setModalEscalacaoAberto(false)}
                >
                  ✕ Fechar
                </button>
                <button type="button" className="botao botao-grande" onClick={iniciarPartidaAoVivo}>
                  ▶ Iniciar partida
                </button>
              </div>
            </div>
            <div className="modal-corpo-rolavel">
              <Tatica
                tatica={dados(nucleo.tatica())}
                jogadores={dados(nucleo.elenco())}
                erros={errosTatica}
                corPrimaria={estado.clube.corPrimaria}
                corSecundaria={estado.clube.corSecundaria}
                aoMudar={mudarTatica}
                aoUsarAutomatica={usarAutomatica}
                emModal
              />
            </div>
          </section>
        </div>
      )}
    </div>
  )
}
