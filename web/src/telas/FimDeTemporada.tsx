import { Escudo } from '../componentes/Escudo'
import type { FimDeTemporada as FimDto } from '../nucleo/contrato'
import { formatoDinheiro, textos } from '../textos'

interface Props {
  fim: FimDto
  aoContinuar: () => void
  aoAceitarProposta?: (clubeId: string) => void
}

export function FimDeTemporada({ fim, aoContinuar, aoAceitarProposta }: Props) {
  const t = textos.fim
  const destaque =
    fim.movimento === 'titulo' ? t.conquistouTitulo
    : fim.movimento === 'acesso' ? t.acesso
    : fim.movimento === 'rebaixamento' ? t.rebaixamento
    : undefined

  return (
    <>
      <header className="cabecalho">
        <h1>{t.titulo(fim.ano)}</h1>
        <p>{t.suaCampanha(fim.minhaPosicao, fim.minhaDivisao)}</p>
        {destaque && <p className={`destaque-fim destaque-${fim.movimento}`}>{destaque}</p>}
      </header>

      <div className="painel">
        {fim.divisoes.map((d) => (
          <section key={d.nome} className="cartao">
            <h2>{d.nome}</h2>
            <dl className="resumo-fim">
              <dt>{t.campeao}</dt>
              <dd>{d.campeao}</dd>
              {d.promovidos.length > 0 && (
                <>
                  <dt>{t.sobem}</dt>
                  <dd>{d.promovidos.join(', ')}</dd>
                </>
              )}
              {d.rebaixados.length > 0 && (
                <>
                  <dt>{t.descem}</dt>
                  <dd>{d.rebaixados.join(', ')}</dd>
                </>
              )}
              {d.artilheiro && (
                <>
                  <dt>{t.artilheiro}</dt>
                  <dd>
                    {d.artilheiro.jogador} ({d.artilheiro.clubeSigla}) · {d.artilheiro.gols}
                  </dd>
                </>
              )}
            </dl>
          </section>
        ))}
      </div>

      {fim.premios && (
        <section className="cartao">
          <h2>{t.premiosTitulo(fim.premios.divisaoNome)}</h2>
          <dl className="resumo-fim">
            {fim.premios.craque && (
              <>
                <dt>{t.premioCraque}</dt>
                <dd>
                  <strong>{fim.premios.craque.jogadorNome}</strong> ({fim.premios.craque.clubeSigla}) · {fim.premios.craque.detalhe}
                </dd>
              </>
            )}
            {fim.premios.artilheiro && (
              <>
                <dt>{t.premioArtilheiro}</dt>
                <dd>
                  <strong>{fim.premios.artilheiro.jogadorNome}</strong> ({fim.premios.artilheiro.clubeSigla}) · {fim.premios.artilheiro.detalhe}
                </dd>
              </>
            )}
            {fim.premios.melhorGoleiro && (
              <>
                <dt>{t.premioGoleiro}</dt>
                <dd>
                  <strong>{fim.premios.melhorGoleiro.jogadorNome}</strong> ({fim.premios.melhorGoleiro.clubeSigla}) · {fim.premios.melhorGoleiro.detalhe}
                </dd>
              </>
            )}
            {fim.premios.revelacao && (
              <>
                <dt>{t.premioRevelacao}</dt>
                <dd>
                  <strong>{fim.premios.revelacao.jogadorNome}</strong> ({fim.premios.revelacao.clubeSigla}) · {fim.premios.revelacao.detalhe}
                </dd>
              </>
            )}
          </dl>
        </section>
      )}

      {fim.campeaoCopa && fim.viceCopa && <p>{textos.copa.fimCampeao(fim.campeaoCopa, fim.viceCopa)}</p>}
      {fim.campeaoLibertadores && <p>{textos.continentais.fimLibertadores(fim.campeaoLibertadores)}</p>}
      {fim.campeaoSulAmericana && <p>{textos.continentais.fimSulAmericana(fim.campeaoSulAmericana)}</p>}
      {fim.vagasContinentais && fim.vagasContinentais.length > 0 && (
        <section className="cartao">
          <h2>{textos.continentais.vagasTitulo(fim.proximoAno)}</h2>
          <dl className="resumo-fim">
            <dt>{textos.continentais.libertadoresGrupos}</dt>
            <dd>
              {fim.vagasContinentais
                .filter((v) => v.destino === 'LibertadoresGrupos')
                .map((v) => v.clubeNome)
                .join(', ')}
            </dd>
            <dt>{textos.continentais.libertadoresPreliminar}</dt>
            <dd>
              {fim.vagasContinentais
                .filter((v) => v.destino === 'LibertadoresPreliminar')
                .map((v) => v.clubeNome)
                .join(', ')}
            </dd>
            <dt>{textos.continentais.sulAmericana}</dt>
            <dd>
              {fim.vagasContinentais
                .filter((v) => v.destino === 'SulAmericana')
                .map((v) => v.clubeNome)
                .join(', ')}
            </dd>
          </dl>
        </section>
      )}
      {fim.metaCumprida !== undefined && (
        <p className={fim.metaCumprida ? 'positivo' : 'negativo'}>
          {fim.metaCumprida ? textos.diretoria.metaCumprida : textos.diretoria.metaNaoCumprida}
        </p>
      )}
      <p className="secundario">{t.resultadoFinanceiro(formatoDinheiro.format(fim.meuResultadoFinanceiro))}</p>
      <p className="secundario">{t.viradaDeAno(fim.aposentados, fim.revelacoes)}</p>

      {fim.propostas && fim.propostas.length > 0 && aoAceitarProposta && (
        <section className="cartao">
          <h2>{textos.diretoria.propostasFim}</h2>
          <div className="lista-propostas">
            {fim.propostas.map((c) => (
              <div key={c.id} className="proposta-item">
                <Escudo corPrimaria={c.corPrimaria} corSecundaria={c.corSecundaria} />
                <span>
                  <strong>{c.nome}</strong> ({c.cidade}/{c.uf}) · {textos.escolher.forca}: {c.forcaTop11.toFixed(1)}
                </span>
                <button type="button" className="botao botao-secundario" onClick={() => aoAceitarProposta(c.id)}>
                  {textos.diretoria.assumir}
                </button>
              </div>
            ))}
          </div>
        </section>
      )}

      {fim.historico && fim.historico.length > 0 && (
        <section className="cartao">
          <h2>{textos.diretoria.historico}</h2>
          <ul className="lista-historico">
            {[...fim.historico].reverse().map((h) => (
              <li key={`${h.ano}-${h.clubeNome}`}>
                <strong>{h.ano}</strong> · {h.clubeNome} ({h.divisaoNome}) · {h.posicao}º
                {h.titulos.length > 0 && ` · 🏆 ${h.titulos.join(', ')}`}
              </li>
            ))}
          </ul>
        </section>
      )}

      <button type="button" className="botao botao-grande" onClick={aoContinuar}>
        {t.comecar(fim.proximoAno)}
      </button>
    </>
  )
}
