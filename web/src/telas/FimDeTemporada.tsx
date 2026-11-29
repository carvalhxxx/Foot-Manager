import type { FimDeTemporada as FimDto } from '../nucleo/contrato'
import { formatoDinheiro, textos } from '../textos'

interface Props {
  fim: FimDto
  aoContinuar: () => void
}

export function FimDeTemporada({ fim, aoContinuar }: Props) {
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
      <p className="secundario">{t.resultadoFinanceiro(formatoDinheiro.format(fim.meuResultadoFinanceiro))}</p>
      <p className="secundario">{t.viradaDeAno(fim.aposentados, fim.revelacoes)}</p>
      <button type="button" className="botao botao-grande" onClick={aoContinuar}>
        {t.comecar(fim.proximoAno)}
      </button>
    </>
  )
}
