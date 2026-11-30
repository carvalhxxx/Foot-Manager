import type { ReactNode } from 'react'
import { Escudo } from '../componentes/Escudo'
import type { CopaEstado, EstaduaisEstado, Estado } from '../nucleo/contrato'
import { formatoDinheiro, textos } from '../textos'

interface Props {
  estado: Estado
  caixa: number
  /** Botões da rodada (jogar ao vivo, simular rápido). */
  acoes: ReactNode
  aoDisputarTorneioEspecial?: (tipo: string) => void
  aoResponderSelecao?: (aceitar: boolean) => void
  aoDisputarSelecao?: () => void
}

/**
 * Coluna lateral do jogo: só o que importa para a próxima partida (adversário, mando, rodada),
 * a situação na tabela, os últimos resultados e os avisos. O elenco fica na área principal.
 */
export function PainelPartida({ estado, caixa, acoes, aoDisputarTorneioEspecial, aoResponderSelecao, aoDisputarSelecao }: Props) {
  const t = textos.inicio
  const proximo = estado.proximoJogo
  const estaduais = estado.estaduais?.emAndamento ? estado.estaduais : undefined
  const copaAgora = !estaduais && estado.copa?.emAndamento && estado.copa.proximoJogo ? estado.copa.proximoJogo : undefined
  const continentalAgora = !estaduais && !copaAgora ? estado.continental : undefined

  return (
    <div className="painel-partida">
      {estaduais ? (
        <CartaoEstadual estaduais={estaduais} acoes={acoes} />
      ) : copaAgora ? (
        <section className="cartao cartao-proximo" aria-label={textos.copa.titulo}>
          <h2>{textos.copa.titulo}</h2>
          <p className="proximo-jogo">
            <Escudo corPrimaria={copaAgora.adversario.corPrimaria} corSecundaria={copaAgora.adversario.corSecundaria} tamanho="grande" />
            <span>
              <strong className="proximo-nome">{copaAgora.adversario.nome}</strong>
              <span className="secundario">
                {textos.copa.fases[copaAgora.fase] ?? copaAgora.fase}
                {copaAgora.perna === 2 ? ' (volta)' : ''} · {copaAgora.emCasa ? t.emCasa : t.fora}
              </span>
            </span>
          </p>
          <p className="secundario">{t.forcaAdversario(copaAgora.adversario.forcaTop11.toFixed(1).replace('.', ','))}</p>
          <div className="acoes-painel">{acoes}</div>
        </section>
      ) : continentalAgora ? (
        <section className="cartao cartao-proximo" aria-label={continentalAgora.nome}>
          <h2>{continentalAgora.nome}</h2>
          <p className="proximo-jogo">
            <span>
              <strong className="proximo-nome">{continentalAgora.adversarioNome}</strong>
              <span className="secundario">
                {textos.copa.fases[continentalAgora.fase] ?? continentalAgora.fase}
                {continentalAgora.perna === 2 ? ' (volta)' : ''} · {continentalAgora.emCasa ? t.emCasa : t.fora}
              </span>
            </span>
          </p>
          <div className="acoes-painel">{acoes}</div>
        </section>
      ) : (
        <section className="cartao cartao-proximo" aria-label={t.proximoJogo}>
          <h2>{estado.temporadaEncerrada ? t.temporada(estado.ano) : t.proximoJogo}</h2>
          {proximo ? (
            <>
              <p className="proximo-jogo">
                <Escudo corPrimaria={proximo.adversario.corPrimaria} corSecundaria={proximo.adversario.corSecundaria} tamanho="grande" />
                <span>
                  <strong className="proximo-nome">{proximo.adversario.nome}</strong>
                  <span className="secundario">
                    {estado.divisaoNome} · {proximo.emCasa ? t.emCasa : t.fora}
                  </span>
                  <span className="secundario">{textos.partida.rodada(proximo.rodada)}</span>
                </span>
              </p>
              <p className="secundario">{t.forcaAdversario(proximo.adversario.forcaTop11.toFixed(1).replace('.', ','))}</p>
              {proximo.dicaAnalista && <p className="secundario dica">{proximo.dicaAnalista}</p>}
            </>
          ) : (
            <p className="secundario">{estado.temporadaEncerrada ? t.fimDaTemporada : t.semJogoAgora}</p>
          )}
          <div className="acoes-painel">{acoes}</div>
        </section>
      )}

      {estado.torneiosEspeciais && estado.torneiosEspeciais.length > 0 && aoDisputarTorneioEspecial && (
        <section className="cartao" aria-label="Finais especiais">
          <h2>🏆 Finais de Campeões</h2>
          <ul className="lista-noticias">
            {estado.torneiosEspeciais.map((te) => (
              <li key={te.tipo} style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
                <span>
                  <strong>{te.nome}</strong> contra {te.adversarioNome} · Prêmio {formatoDinheiro.format(te.premioCampeao)}
                </span>
                <button type="button" className="botao" onClick={() => aoDisputarTorneioEspecial(te.tipo)}>
                  Disputar final
                </button>
              </li>
            ))}
          </ul>
        </section>
      )}

      {estado.ultimoTorneioEspecial && (
        <p className="aviso-destaque" role="status">
          {estado.ultimoTorneioEspecial.venci ? '🏆 Campeão! ' : ''}
          {estado.ultimoTorneioEspecial.nome}: {estado.ultimoTorneioEspecial.meuNome} {estado.ultimoTorneioEspecial.golsMeu} × {estado.ultimoTorneioEspecial.golsAdversario} {estado.ultimoTorneioEspecial.adversarioNome}
          {estado.ultimoTorneioEspecial.penaltisMeu !== undefined
            ? ` (${estado.ultimoTorneioEspecial.penaltisMeu}×${estado.ultimoTorneioEspecial.penaltisAdversario} pên.)`
            : ''}
          {' · '}Prêmio: {formatoDinheiro.format(estado.ultimoTorneioEspecial.premioRecebido)}
        </p>
      )}

      {estado.selecao && (
        <section className="cartao" aria-label="Seleção Brasileira">
          <h2>🇧🇷 Seleção Brasileira</h2>
          {estado.selecao.convitePendente && aoResponderSelecao && (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
              <p>
                A CBF convidou você para comandar a <strong>Seleção Brasileira</strong> na{' '}
                <strong>{estado.selecao.nomeTorneioAtual}</strong> (em paralelo ao seu clube)!
              </p>
              <div className="acoes-rodada">
                <button type="button" className="botao" onClick={() => aoResponderSelecao(true)}>
                  Aceitar convite da CBF
                </button>
                <button type="button" className="botao botao-secundario" onClick={() => aoResponderSelecao(false)}>
                  Recusar
                </button>
              </div>
            </div>
          )}

          {estado.selecao.treinador && estado.selecao.torneioDisponivel && aoDisputarSelecao && (
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
              <span>
                Você é o técnico da Seleção! Convocar os 18 melhores e disputar a{' '}
                <strong>{estado.selecao.nomeTorneioAtual}</strong>.
              </span>
              <button type="button" className="botao" onClick={aoDisputarSelecao}>
                Convocar e jogar {estado.selecao.nomeTorneioAtual}
              </button>
            </div>
          )}

          {estado.selecao.ultimoResultado && (
            <div style={{ marginTop: 8 }}>
              <p className="aviso-destaque" role="status">
                {estado.selecao.ultimoResultado.campeao ? '🏆 ' : ''}
                {estado.selecao.ultimoResultado.resumoFinal}
              </p>
              <ul className="lista-noticias" style={{ marginTop: 6 }}>
                {estado.selecao.ultimoResultado.jogos.map((j) => (
                  <li key={j.fase}>
                    <strong>{j.fase}:</strong> Brasil {j.golsBrasil} × {j.golsAdversario} {j.adversarioNome}
                    {j.penaltisBrasil !== undefined ? ` (${j.penaltisBrasil}×${j.penaltisAdversario} pên.)` : ''}
                  </li>
                ))}
              </ul>
              <details style={{ marginTop: 6 }}>
                <summary className="secundario">Ver 18 convocados ({estado.selecao.ultimoResultado.nomeTorneio})</summary>
                <p className="secundario" style={{ marginTop: 4 }}>
                  {estado.selecao.ultimoResultado.convocados
                    .map((c) => `${c.posicao} ${c.nome} (${c.clubeNome}, ${c.forca})`)
                    .join(' · ')}
                </p>
              </details>
            </div>
          )}
        </section>
      )}

      {estado.copa && <LinhaCopa copa={estado.copa} />}

      <section className="cartao">
        <dl className="resumo-painel">
          <dt>{t.posicao}</dt>
          <dd>
            {estado.rodadaAtual === 0 ? '–' : `${estado.posicao}º`} · {t.pontos(estado.pontos)}
          </dd>
          <dt>{t.rodadaLabel}</dt>
          <dd>{t.rodada(estado.rodadaAtual, estado.totalRodadas)}</dd>
          <dt>{t.caixa}</dt>
          <dd className={caixa < 0 ? 'negativo' : undefined}>{formatoDinheiro.format(caixa)}</dd>
          {estado.diretoria && (
            <>
              <dt>{textos.diretoria.meta}</dt>
              <dd>{estado.diretoria.metaDescricao}</dd>
              <dt>{textos.diretoria.confianca}</dt>
              <dd>
                <span className="barra" aria-label={`${estado.diretoria.confianca}%`}>
                  <span
                    className={`barra-preenchida ${estado.diretoria.confianca < 35 ? 'barra-baixa' : ''}`}
                    style={{ width: `${estado.diretoria.confianca}%` }}
                  />
                </span>{' '}
                {estado.diretoria.confianca}%
              </dd>
            </>
          )}
        </dl>

        <h3 className="subtitulo-painel">{t.ultimos}</h3>
        {estado.ultimosResultados.length === 0 ? (
          <p className="secundario">{t.semJogos}</p>
        ) : (
          <ul className="ultimos">
            {estado.ultimosResultados.map((r) => {
              const tipo = r.golsPro > r.golsContra ? 'vitoria' : r.golsPro === r.golsContra ? 'empate' : 'derrota'
              return (
                <li key={r.rodada} className={`resultado resultado-${tipo}`} title={textos.partida.rodada(r.rodada)}>
                  <span className="resultado-letra">{t[tipo]}</span>
                  {r.golsPro}–{r.golsContra} {r.emCasa ? 'x' : '@'} {r.adversarioSigla}
                </li>
              )
            })}
          </ul>
        )}
      </section>

      {estado.noticias && estado.noticias.length > 0 && (
        <section className="cartao" aria-label={t.jornal}>
          <h2>{t.jornal}</h2>
          <ul className="lista-noticias">
            {estado.noticias.map((n, i) => (
              <li key={`${n.categoria}-${i}`}>{n.manchete}</li>
            ))}
          </ul>
        </section>
      )}

      {estado.janelaAberta && <p className="aviso-destaque">{t.janelaAberta}</p>}
      {estado.contratosAcabando > 0 && <p className="aviso-destaque">{t.contratosAcabando(estado.contratosAcabando)}</p>}
      {estado.ajustesNaEscalacao.length > 0 && (
        <section className="cartao aviso-ajustes" role="note">
          <h2>{t.ajustes}</h2>
          <ul>
            {estado.ajustesNaEscalacao.map((a) => (
              <li key={a}>{a}</li>
            ))}
          </ul>
        </section>
      )}
    </div>
  )
}

/** Próximo jogo nas datas dos estaduais (antes da 1ª rodada do Brasileirão). */
function CartaoEstadual({ estaduais, acoes }: { estaduais: EstaduaisEstado; acoes: ReactNode }) {
  const t = textos.estaduais
  const meu = estaduais.meu
  const p = meu?.proximoJogo
  const proximaData = estaduais.dataAtual + 1
  return (
    <section className="cartao cartao-proximo" aria-label={textos.inicio.proximoJogo}>
      <h2>{meu?.nome ?? t.titulo}</h2>
      <p className="secundario">{t.datas(proximaData, estaduais.totalDatas)}</p>
      {p && p.data === proximaData ? (
        <>
          <p className="proximo-jogo">
            <Escudo corPrimaria={p.adversario.corPrimaria} corSecundaria={p.adversario.corSecundaria} tamanho="grande" />
            <span>
              <strong className="proximo-nome">{p.adversario.nome}</strong>
              <span className="secundario">
                {t.proximo(p.etapa, p.perna, p.data)} · {p.emCasa ? textos.inicio.emCasa : textos.inicio.fora}
              </span>
            </span>
          </p>
          <p className="secundario">{textos.inicio.forcaAdversario(p.adversario.forcaTop11.toFixed(1))}</p>
        </>
      ) : (
        <p className="secundario">{!meu ? t.semEstadual : meu.situacao !== 'vivo' ? t.situacao[meu.situacao] : t.semJogoNaData}</p>
      )}
      <div className="acoes-painel">{acoes}</div>
    </section>
  )
}

/** Situação na Copa do Brasil: próximo jogo (meio de semana), eliminação ou título. */
function LinhaCopa({ copa }: { copa: CopaEstado }) {
  const t = textos.copa
  const fase = (f?: string) => (f ? (t.fases[f] ?? f) : '')
  const p = copa.proximoJogo
  return (
    <section className="cartao cartao-copa" aria-label={t.titulo}>
      <h3 className="subtitulo-painel">{t.titulo}</h3>
      {copa.situacao === 'campeao' ? (
        <p className="positivo">{t.souCampeao}</p>
      ) : copa.situacao === 'eliminado' ? (
        <p className="secundario">{t.eliminado(fase(copa.faseEliminado))}</p>
      ) : p ? (
        <p className="proximo-jogo">
          <Escudo corPrimaria={p.adversario.corPrimaria} corSecundaria={p.adversario.corSecundaria} />
          <span>
            <strong>{p.adversario.nome}</strong>
            <span className="secundario">
              {t.proximo(fase(p.fase), p.perna, p.depoisDaRodada)} · {p.emCasa ? textos.inicio.emCasa : textos.inicio.fora}
            </span>
          </span>
        </p>
      ) : (
        <p className="secundario">{t.aguardandoSorteio}</p>
      )}
    </section>
  )
}
