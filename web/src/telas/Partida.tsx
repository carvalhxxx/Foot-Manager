import { useState } from 'react'
import { Escudo } from '../componentes/Escudo'
import type { Estatisticas, EventoPartida, Rodada } from '../nucleo/contrato'
import { descreverEvento, eventosImportantes, formatoDinheiro, minutoDoEvento, textos } from '../textos'

interface Props {
  rodada: Rodada
  meuClubeId: string
  aoContinuar?: () => void
  aoAbrirClassificacao?: () => void
}

const LINHAS_ESTATISTICAS: [keyof Estatisticas, string][] = [
  ['finalizacoes', textos.partida.finalizacoes],
  ['noAlvo', textos.partida.noAlvo],
  ['escanteios', textos.partida.escanteios],
  ['faltas', textos.partida.faltas],
  ['amarelos', textos.partida.amarelos],
  ['vermelhos', textos.partida.vermelhos],
]

function tempoCurto(e: EventoPartida): string {
  const tempo = e.minuto <= 45 ? '1º' : '2º'
  const min = e.minuto <= 45 ? e.minuto : e.minuto - 45
  return `${min}'/${tempo}`
}

function formatarGols(eventos: EventoPartida[], nomeDoTime: (eq: EventoPartida['equipe']) => string) {
  const lista: { chave: string; placar: string; autor: string; tempo: string }[] = []
  let gm = 0
  let gv = 0
  for (let i = 0; i < eventos.length; i++) {
    const e = eventos[i]
    if (e.tipo !== 'Gol') continue
    if (e.equipe === 'Mandante') gm++
    else if (e.equipe === 'Visitante') gv++
    lista.push({
      chave: `${e.minuto}-${i}`,
      placar: `${gm}×${gv}`,
      autor: e.jogador ?? nomeDoTime(e.equipe),
      tempo: tempoCurto(e),
    })
  }
  return lista
}

export function Partida({ rodada, meuClubeId, aoContinuar, aoAbrirClassificacao }: Props) {
  const t = textos.partida
  const [todos, setTodos] = useState(false)
  const estadual = rodada.minhaPartida ? undefined : rodada.minhaEstadual
  const p = rodada.minhaPartida ?? estadual?.partida
  const te = textos.estaduais
  const blocos = [...rodada.divisoes, ...(rodada.jogosEstaduais ?? [])]
  const titulo = (n: number) => (rodada.dataEstadual !== undefined ? te.data(rodada.dataEstadual) : t.rodada(n))
  const rotuloDoJogo = estadual
    ? `${estadual.estadualNome} · ${estadual.etapa}${estadual.perna === 2 ? ` (${textos.classificacao.volta.toLowerCase()})` : ''}`
    : undefined
  const tc = textos.copa
  const copa = rodada.minhaCopa

  const cartaoCopa = copa && (
    <section className="cartao placar placar-copa" aria-label={tc.meioDeSemana}>
      <p className="secundario">
        {tc.meioDeSemana} · {tc.fases[copa.fase] ?? copa.fase}
        {copa.perna === 2 ? ` (${textos.classificacao.volta.toLowerCase()})` : ''}
      </p>
      <div className="placar-linha">
        <span className="placar-time">
          <Escudo corPrimaria={copa.partida.mandante.corPrimaria} corSecundaria={copa.partida.mandante.corSecundaria} />
          {copa.partida.mandante.nome}
        </span>
        <span className="placar-gols">
          {copa.partida.golsMandante} <span aria-hidden="true">×</span> {copa.partida.golsVisitante}
        </span>
        <span className="placar-time placar-time-visitante">
          {copa.partida.visitante.nome}
          <Escudo corPrimaria={copa.partida.visitante.corPrimaria} corSecundaria={copa.partida.visitante.corSecundaria} />
        </span>
      </div>
      {copa.penaltisMandante !== undefined && copa.penaltisVisitante !== undefined && (
        <p>
          <strong>{tc.penaltisDisputa(copa.penaltisMandante, copa.penaltisVisitante)}</strong>
        </p>
      )}
      {copa.confrontoEncerrado && (
        <p className={copa.classificado ? 'positivo' : 'negativo'}>
          {copa.classificado ? (copa.fase === 'Final' ? tc.venceuACopa : tc.classificou) : tc.caiu}
        </p>
      )}
      <ul className="lista-simples">
        {copa.partida.eventos
          .filter((e) => e.tipo === 'Gol' || e.tipo === 'CartaoVermelho')
          .map((e, i) => (
            <li key={`${e.minuto}-${i}`}>
              {minutoDoEvento(e)}{' '}
              {descreverEvento(e, (eq) =>
                eq === 'Mandante' ? copa.partida.mandante.nome : eq === 'Visitante' ? copa.partida.visitante.nome : '',
              )}
            </li>
          ))}
      </ul>
    </section>
  )

  const quadroLateralJogos = (
    <aside className="sumula-lateral" aria-label={t.outrosJogos}>
      <h2 className="sumula-lateral-titulo">{t.outrosJogos}</h2>
      {blocos.map((d) => (
        <div key={d.divisaoId} className="sumula-lateral-bloco">
          <h3>{d.divisaoNome}</h3>
          <ul>
            {d.jogos.map((j) => {
              const ehMeu = j.mandanteId === meuClubeId || j.visitanteId === meuClubeId
              return (
                <li key={`${j.mandanteId}-${j.visitanteId}`} className={ehMeu ? 'meu-jogo' : undefined}>
                  <span className="sumula-lat-time" title={j.mandanteNome}>
                    {j.mandanteSigla}
                  </span>
                  <strong className="sumula-lat-placar">
                    {j.golsMandante}×{j.golsVisitante}
                  </strong>
                  <span className="sumula-lat-time sumula-lat-vis" title={j.visitanteNome}>
                    {j.visitanteSigla}
                  </span>
                </li>
              )
            })}
          </ul>
        </div>
      ))}
      {rodada.jogosDaCopa && rodada.jogosDaCopa.length > 0 && (
        <div className="sumula-lateral-bloco">
          <h3>{tc.outrosJogos}</h3>
          <ul>
            {rodada.jogosDaCopa.map((j) => {
              const ehMeu = j.mandanteId === meuClubeId || j.visitanteId === meuClubeId
              return (
                <li key={`${j.mandanteId}-${j.visitanteId}`} className={ehMeu ? 'meu-jogo' : undefined}>
                  <span className="sumula-lat-time" title={j.mandanteNome}>
                    {j.mandanteSigla}
                  </span>
                  <strong className="sumula-lat-placar">
                    {j.golsMandante}×{j.golsVisitante}
                  </strong>
                  <span className="sumula-lat-time sumula-lat-vis" title={j.visitanteNome}>
                    {j.visitanteSigla}
                  </span>
                </li>
              )
            })}
          </ul>
        </div>
      )}
    </aside>
  )

  const cartaoTransferencias = rodada.transferencias.length > 0 && (
    <section className="cartao">
      <h2>{t.mercado}</h2>
      <ul className="lista-simples">
        {rodada.transferencias.map((tr) => (
          <li key={`${tr.jogador}-${tr.paraSigla}`}>
            <span title={tr.paraNome}>{t.transferencia(tr.jogador, tr.deSigla ?? t.agenteLivre, tr.paraSigla)}</span>
            {tr.valor > 0 && <span className="secundario"> · {formatoDinheiro.format(tr.valor)}</span>}
          </li>
        ))}
      </ul>
    </section>
  )

  if (!p) {
    return blocos.length === 0 && !copa ? (
      <p className="aviso">{t.semPartida}</p>
    ) : (
      <>
        <header className="cabecalho">
          <h1>{titulo(rodada.rodada)}</h1>
          <p>{t.semJogoMeu}</p>
        </header>
        {cartaoCopa}
        {quadroLateralJogos}
        {cartaoTransferencias}
      </>
    )
  }

  const nomeDoTime = (equipe: EventoPartida['equipe']) =>
    equipe === 'Mandante' ? p.mandante.nome : equipe === 'Visitante' ? p.visitante.nome : ''
  const eventos = p.eventos.filter((e) => todos || eventosImportantes.has(e.tipo))

  // Lista cronológica de gols com placar acumulado (1×0, 2×0...) no formato clássico.
  const golsFormatados = formatarGols(p.eventos, nomeDoTime)

  const destaquesEquipe = (equipe: 'Mandante' | 'Visitante') =>
    p.eventos.filter(
      (e) =>
        e.equipe === equipe &&
        (e.tipo === 'Gol' || e.tipo === 'Substituicao' || e.tipo === 'Lesao'),
    )

  const cartoesEquipe = (equipe: 'Mandante' | 'Visitante') =>
    p.eventos.filter((e) => e.equipe === equipe && (e.tipo === 'CartaoAmarelo' || e.tipo === 'CartaoVermelho'))

  const destaquesM = destaquesEquipe('Mandante')
  const destaquesV = destaquesEquipe('Visitante')
  const cartoesM = cartoesEquipe('Mandante')
  const cartoesV = cartoesEquipe('Visitante')

  return (
    <div className="sumula-layout">
      {quadroLateralJogos}

      <div className="sumula-principal">
        <section className="sumula-placar-topo" aria-label={rotuloDoJogo ?? t.rodada(p.rodada)}>
          <Escudo corPrimaria={p.mandante.corPrimaria} corSecundaria={p.mandante.corSecundaria} tamanho="grande" />
          <div className="sumula-placar-centro">
            <p className="sumula-titulo-comp">{rotuloDoJogo ?? t.rodada(p.rodada)}</p>
            <p className="sumula-placar-num">
              {p.golsMandante} <span>×</span> {p.golsVisitante}
            </p>
            {estadual?.penaltisMandante !== undefined && estadual.penaltisVisitante !== undefined && (
              <p className="sumula-penaltis">{te.penaltisDisputa(estadual.penaltisMandante, estadual.penaltisVisitante)}</p>
            )}
          </div>
          <Escudo corPrimaria={p.visitante.corPrimaria} corSecundaria={p.visitante.corSecundaria} tamanho="grande" />
        </section>

        <div className="sumula-miolo">
          <section className="sumula-coluna-time">
            <h2 className="sumula-faixa-time">{p.mandante.nome}</h2>
            <ul className="sumula-lista-eventos">
              {destaquesM.length === 0 ? (
                <li className="sumula-vazio">Sem destaques registrados</li>
              ) : (
                destaquesM.map((e, i) => (
                  <li key={`${e.minuto}-${i}`}>
                    <span>
                      {e.tipo === 'Gol' && '⚽ '}
                      {e.tipo === 'Substituicao' && '🔄 '}
                      {e.tipo === 'Lesao' && '🚑 '}
                      {e.tipo === 'Substituicao'
                        ? `${e.outroJogador ?? ''} ← ${e.jogador ?? ''}`
                        : (e.jogador ?? p.mandante.sigla)}
                    </span>
                    <span className="sumula-tempo">{tempoCurto(e)}</span>
                  </li>
                ))
              )}
            </ul>
          </section>

          <section className="sumula-coluna-centro">
            <div className="sumula-box-estadio">
              <strong>{p.mandante.nome}</strong>
              <span>
                {p.mandante.cidade}/{p.mandante.uf}
              </span>
            </div>
            <div className="sumula-box-gols">
              <h3>⚽ GOLS</h3>
              {golsFormatados.length === 0 ? (
                <p className="sumula-vazio">Sem gols na partida</p>
              ) : (
                <ul>
                  {golsFormatados.map((g) => (
                    <li key={g.chave}>
                      <strong>{g.placar}</strong> {g.autor} <span>{g.tempo}</span>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          </section>

          <section className="sumula-coluna-time">
            <h2 className="sumula-faixa-time">{p.visitante.nome}</h2>
            <ul className="sumula-lista-eventos">
              {destaquesV.length === 0 ? (
                <li className="sumula-vazio">Sem destaques registrados</li>
              ) : (
                destaquesV.map((e, i) => (
                  <li key={`${e.minuto}-${i}`}>
                    <span>
                      {e.tipo === 'Gol' && '⚽ '}
                      {e.tipo === 'Substituicao' && '🔄 '}
                      {e.tipo === 'Lesao' && '🚑 '}
                      {e.tipo === 'Substituicao'
                        ? `${e.outroJogador ?? ''} ← ${e.jogador ?? ''}`
                        : (e.jogador ?? p.visitante.sigla)}
                    </span>
                    <span className="sumula-tempo">{tempoCurto(e)}</span>
                  </li>
                ))
              )}
            </ul>
          </section>
        </div>

        <div className="sumula-rodape-stats">
          <div className="sumula-cartoes">
            <h3>Cartões</h3>
            {cartoesM.length === 0 ? (
              <p className="sumula-vazio">—</p>
            ) : (
              <ul>
                {cartoesM.map((e, i) => (
                  <li key={`${e.minuto}-${i}`}>
                    {e.tipo === 'CartaoVermelho' ? '🟥' : '🟨'} {e.jogador} {tempoCurto(e)}
                  </li>
                ))}
              </ul>
            )}
          </div>

          <section className="sumula-stats-centro" aria-label={t.posse}>
            <h3>Estatísticas</h3>
            <table className="sumula-tabela-stats">
              <tbody>
                <tr>
                  <td className="num">{p.posseMandante}%</td>
                  <th scope="row">{t.posse}</th>
                  <td className="num">{100 - p.posseMandante}%</td>
                </tr>
                {LINHAS_ESTATISTICAS.map(([chave, rotulo]) => (
                  <tr key={chave}>
                    <td className="num">{p.estatisticasMandante[chave]}</td>
                    <th scope="row">{rotulo}</th>
                    <td className="num">{p.estatisticasVisitante[chave]}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </section>

          <div className="sumula-cartoes">
            <h3>Cartões</h3>
            {cartoesV.length === 0 ? (
              <p className="sumula-vazio">—</p>
            ) : (
              <ul>
                {cartoesV.map((e, i) => (
                  <li key={`${e.minuto}-${i}`}>
                    {e.tipo === 'CartaoVermelho' ? '🟥' : '🟨'} {e.jogador} {tempoCurto(e)}
                  </li>
                ))}
              </ul>
            )}
          </div>
        </div>

        <div className="sumula-acoes">
          {aoAbrirClassificacao ? (
            <button type="button" className="botao botao-secundario" onClick={aoAbrirClassificacao}>
              Classificação
            </button>
          ) : (
            <span />
          )}
          {aoContinuar && (
            <button type="button" className="botao botao-grande" onClick={aoContinuar}>
              Continuar »
            </button>
          )}
        </div>

        <details className="cartao sumula-lances-detalhes">
          <summary>{t.lances}</summary>
          <label className="alternador" style={{ marginTop: 8 }}>
            <input type="checkbox" checked={todos} onChange={(e) => setTodos(e.target.checked)} />
            {t.todosOsLances}
          </label>
          <ol className="linha-do-tempo">
            {eventos.map((e, i) => (
              <li
                key={`${e.minuto}-${e.acrescimo}-${i}`}
                className={`evento evento-${e.tipo} ${e.equipe ? `evento-${e.equipe.toLowerCase()}` : ''}`}
              >
                <span className="evento-minuto">{minutoDoEvento(e)}</span>
                <span>{descreverEvento(e, nomeDoTime)}</span>
              </li>
            ))}
          </ol>
        </details>

        {cartaoCopa}
        {cartaoTransferencias}
      </div>
    </div>
  )
}
