import { type CSSProperties, type ReactNode, useCallback, useEffect, useMemo, useState } from 'react'
import { Escudo } from './componentes/Escudo'
import type { DefinicaoTatica, FimDeTemporada as FimDto, Resposta, ResumoMundo, Rodada } from './nucleo/contrato'
import { descreverErros } from './nucleo/iniciar'
import type { Nucleo } from './nucleo/nucleo'
import type { ArmazenamentoSaves } from './saves/armazenamento'
import { baixarSave, formatoHora, salvarCarreira } from './saves/salvar'
import { AoVivo } from './telas/AoVivo'
import { ABA_CONTINENTAIS, ABA_COPA, ABA_ESTADUAIS, Classificacao } from './telas/Classificacao'
import { Elenco } from './telas/Elenco'
import { Financas } from './telas/Financas'
import { FimDeTemporada } from './telas/FimDeTemporada'
import { Mercado } from './telas/Mercado'
import { PainelPartida } from './telas/PainelPartida'
import { Partida } from './telas/Partida'
import { Tatica } from './telas/Tatica'
import { formatoDinheiro, textos } from './textos'

type Tela = 'elenco' | 'tatica' | 'partida' | 'classificacao' | 'mercado' | 'financas' | 'aoVivo' | 'fim'

const MENU: { tela: Tela; rotulo: string }[] = [
  { tela: 'elenco', rotulo: textos.menu.elenco },
  { tela: 'tatica', rotulo: textos.menu.tatica },
  { tela: 'partida', rotulo: textos.menu.partida },
  { tela: 'classificacao', rotulo: textos.menu.classificacao },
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
  const [tela, setTela] = useState<Tela>('elenco')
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

  // Ao vivo e no resumo do fim da temporada, a tela ocupa a largura toda.
  const comPainel = tela !== 'fim' && tela !== 'aoVivo'

  const estado = useMemo(() => {
    void versao
    return dados(nucleo.estado())
  }, [nucleo, versao])

  const financas = useMemo(() => {
    void versao
    return comPainel ? dados(nucleo.financas()) : undefined
  }, [nucleo, versao, comPainel])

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

  /** Ação principal: jogar a rodada ao vivo (ou voltar a ela), ou encerrar a temporada. */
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

    dados(nucleo.iniciarAoVivo())
    setTela('aoVivo')
    setVersao((v) => v + 1)
  }, [estado.temporadaEncerrada, nucleo, simulando])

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

  // Atalho: Espaço joga a rodada (a tela ao vivo usa o Espaço para pausar).
  useEffect(() => {
    const aoTeclar = (e: KeyboardEvent) => {
      if (e.code === 'Space' && !elementoEditavel(e.target) && tela !== 'fim' && tela !== 'aoVivo') {
        e.preventDefault()
        acaoPrincipal()
      }
    }
    window.addEventListener('keydown', aoTeclar)
    return () => window.removeEventListener('keydown', aoTeclar)
  }, [acaoPrincipal, tela])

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

  const conteudo = () => {
    switch (tela) {
      case 'elenco':
        return (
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
      case 'mercado':
        return (
          <Mercado
            buscar={(busca) => dados(nucleo.mercado(busca))}
            erros={errosMercado}
            mensagem={mensagemMercado}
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
          />
        )
      case 'tatica':
        return (
          <Tatica
            tatica={dados(nucleo.tatica())}
            jogadores={dados(nucleo.elenco())}
            erros={errosTatica}
            aoMudar={mudarTatica}
            aoUsarAutomatica={usarAutomatica}
          />
        )
      case 'partida':
        return <Partida rodada={rodada ?? dados(nucleo.ultimaRodada())} meuClubeId={estado.clube.id} />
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
              setTela('elenco')
              atualizar()
            }}
            aoAceitarProposta={(clubeId) => {
              dados(nucleo.aceitarProposta(clubeId))
              setFim(undefined)
              setRodada(undefined)
              setTela('elenco')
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
          {MENU.map((item) => (
            <button
              key={item.tela}
              type="button"
              className={`menu-item ${tela === item.tela ? 'ativo' : ''}`}
              aria-current={tela === item.tela ? 'page' : undefined}
              onClick={() => setTela(item.tela)}
            >
              {item.rotulo}
            </button>
          ))}
          {estado.rodadaAoVivo && (
            <button
              type="button"
              className={`menu-item menu-ao-vivo ${tela === 'aoVivo' ? 'ativo' : ''}`}
              aria-current={tela === 'aoVivo' ? 'page' : undefined}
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

      <div className={comPainel ? 'corpo-jogo' : 'corpo-jogo corpo-sem-painel'}>
        {comPainel && financas && (
          <aside className="coluna-partida">
            <PainelPartida estado={estado} caixa={financas.caixa} acoes={acoesDaRodada} />
          </aside>
        )}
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
            <>
              {comPainel && estado.propostasRecebidas && estado.propostasRecebidas.length > 0 && (
                <section className="cartao" style={{ marginBottom: '1rem' }} aria-label={textos.diretoria.propostasRecebidas}>
                  <h2>{textos.diretoria.propostasRecebidas}</h2>
                  <div className="lista-propostas">
                    {estado.propostasRecebidas.map((p) => (
                      <div key={p.jogadorId} className="proposta-item">
                        <span>
                          <strong>
                            {p.jogadorPosicao} · {p.jogadorNome} ({p.jogadorForca})
                          </strong>{' '}
                          — {p.compradorNome} oferece <strong>{formatoDinheiro.format(p.valor)}</strong>
                        </span>
                        <div className="acoes">
                          <button
                            type="button"
                            className="botao"
                            onClick={() => {
                              const r = nucleo.responderPropostaRecebida(p.jogadorId, 'aceitar')
                              if (r.ok) salvar()
                              atualizar()
                            }}
                          >
                            {textos.diretoria.aceitarOferta}
                          </button>
                          {!p.contrapropostaFeita && (
                            <button
                              type="button"
                              className="botao botao-secundario"
                              onClick={() => {
                                nucleo.responderPropostaRecebida(p.jogadorId, 'contraproposta')
                                atualizar()
                              }}
                            >
                              {textos.diretoria.pedirMais}
                            </button>
                          )}
                          <button
                            type="button"
                            className="botao botao-secundario"
                            onClick={() => {
                              nucleo.responderPropostaRecebida(p.jogadorId, 'recusar')
                              atualizar()
                            }}
                          >
                            {textos.diretoria.recusarOferta}
                          </button>
                        </div>
                      </div>
                    ))}
                  </div>
                </section>
              )}
              {conteudo()}
            </>
          )}
        </main>
      </div>
    </div>
  )
}
