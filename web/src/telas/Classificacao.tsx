import { Escudo } from '../componentes/Escudo'
import type { Classificacao as ClassificacaoDto, Continentais, Copa, Estaduais as EstaduaisDto } from '../nucleo/contrato'
import { ChaveamentoCopa } from './ChaveamentoCopa'
import { Estaduais } from './Estaduais'
import { textos } from '../textos'

interface Props {
  divisoes: { id: string; nome: string }[]
  selecionada: string
  aoSelecionar: (divisaoId: string) => void
  /** Tabela da divisão selecionada (ausente quando a aba da Copa está aberta). */
  classificacao?: ClassificacaoDto
  /** Chaveamento da Copa do Brasil, quando a aba da Copa está aberta. */
  copa?: Copa
  /** A temporada tem Copa do Brasil (mostra a aba). */
  temCopa?: boolean
  /** Competições continentais (Libertadores e Sul-Americana), quando a aba está aberta. */
  continentais?: Continentais
  /** A temporada tem competições continentais (mostra a aba). */
  temContinentais?: boolean
  /** Estaduais, quando a aba dos estaduais está aberta. */
  estaduais?: EstaduaisDto
  /** A temporada tem estaduais (mostra a aba). */
  temEstaduais?: boolean
  meuClubeId: string
}

/** Id da aba da Copa na lista de abas da classificação. */
export const ABA_COPA = 'copa'

/** Id da aba das competições continentais. */
export const ABA_CONTINENTAIS = 'continentais'

/** Id da aba dos estaduais. */
export const ABA_ESTADUAIS = 'estaduais'

/** Classe de cor da faixa em que a posição está (as faixas vêm do núcleo). */
function zona(posicao: number, c: ClassificacaoDto): string | undefined {
  const z = c.zonas.find((x) => posicao >= x.de && posicao <= x.ate)
  return z ? `zona-${z.tipo}` : undefined
}

export function Classificacao({
  divisoes,
  selecionada,
  aoSelecionar,
  classificacao,
  copa,
  temCopa,
  continentais,
  temContinentais,
  estaduais,
  temEstaduais,
  meuClubeId,
}: Props) {
  const t = textos.classificacao

  return (
    <>
      <header className="cabecalho cabecalho-acoes">
        <h1>{t.titulo}</h1>
        <div className="abas" role="tablist">
          {divisoes.map((d) => (
            <button
              key={d.id}
              type="button"
              role="tab"
              aria-selected={d.id === selecionada}
              className={`pilula ${d.id === selecionada ? 'pilula-ativa' : ''}`}
              onClick={() => aoSelecionar(d.id)}
            >
              {d.nome}
            </button>
          ))}
          {temCopa && (
            <button
              type="button"
              role="tab"
              aria-selected={selecionada === ABA_COPA}
              className={`pilula ${selecionada === ABA_COPA ? 'pilula-ativa' : ''}`}
              onClick={() => aoSelecionar(ABA_COPA)}
            >
              {textos.copa.aba}
            </button>
          )}
          {temContinentais && (
            <button
              type="button"
              role="tab"
              aria-selected={selecionada === ABA_CONTINENTAIS}
              className={`pilula ${selecionada === ABA_CONTINENTAIS ? 'pilula-ativa' : ''}`}
              onClick={() => aoSelecionar(ABA_CONTINENTAIS)}
            >
              {textos.continentais.aba}
            </button>
          )}
          {temEstaduais && (
            <button
              type="button"
              role="tab"
              aria-selected={selecionada === ABA_ESTADUAIS}
              className={`pilula ${selecionada === ABA_ESTADUAIS ? 'pilula-ativa' : ''}`}
              onClick={() => aoSelecionar(ABA_ESTADUAIS)}
            >
              {textos.estaduais.aba}
            </button>
          )}
        </div>
      </header>

      {estaduais ? (
        <Estaduais estaduais={estaduais} meuClubeId={meuClubeId} />
      ) : continentais ? (
        <div className="continentais">
          {[continentais.libertadores, continentais.sulAmericana].map(
            (comp) =>
              comp && (
                <section key={comp.tipo} className="cartao">
                  <h2>{comp.nome}</h2>
                  {comp.grupos && comp.grupos.length > 0 && (
                    <div className="painel" style={{ marginBottom: '1rem' }}>
                      {comp.grupos.map((g) => (
                        <div key={g.nome}>
                          <h3>{g.nome}</h3>
                          <table className="tabela">
                            <thead>
                              <tr>
                                <th>#</th>
                                <th>{t.clube}</th>
                                <th className="numero">{t.pontos}</th>
                                <th className="numero">{t.jogos}</th>
                                <th className="numero">{t.vitorias}</th>
                                <th className="numero">{t.saldo}</th>
                              </tr>
                            </thead>
                            <tbody>
                              {g.linhas.map((l) => (
                                <tr
                                  key={l.clubeId}
                                  className={[
                                    l.posicao <= (comp.tipo === 'Libertadores' ? 2 : 1)
                                      ? 'zona-acesso'
                                      : l.posicao === (comp.tipo === 'Libertadores' ? 3 : 2)
                                        ? 'zona-playoff'
                                        : '',
                                    l.clubeId === meuClubeId ? 'meu-clube' : '',
                                  ]
                                    .filter(Boolean)
                                    .join(' ')}
                                >
                                  <td className="numero">{l.posicao}</td>
                                  <td>
                                    <Escudo corPrimaria={l.corPrimaria} corSecundaria={l.corSecundaria} />
                                    <span>{l.nome}</span>
                                  </td>
                                  <td className="numero">
                                    <strong>{l.pontos}</strong>
                                  </td>
                                  <td className="numero">{l.jogos}</td>
                                  <td className="numero">{l.vitorias}</td>
                                  <td className="numero">{l.saldo > 0 ? `+${l.saldo}` : l.saldo}</td>
                                </tr>
                              ))}
                            </tbody>
                          </table>
                        </div>
                      ))}
                    </div>
                  )}
                  <ChaveamentoCopa copa={{ fases: comp.fases, cabecas: [], campeaoNome: comp.campeaoNome }} />
                </section>
              ),
          )}
        </div>
      ) : copa ? (
        <ChaveamentoCopa copa={copa} />
      ) : (
        classificacao && <TabelaDivisao classificacao={classificacao} meuClubeId={meuClubeId} />
      )}
    </>
  )
}

function TabelaDivisao({ classificacao, meuClubeId }: { classificacao: ClassificacaoDto; meuClubeId: string }) {
  const t = textos.classificacao
  return (
    <div className="grade-classificacao">
      <section className="cartao rolagem">
        <table className="tabela tabela-classificacao">
          <thead>
            <tr>
              <th scope="col" className="numero">#</th>
              <th scope="col">{t.clube}</th>
              <th scope="col" className="numero">{t.pontos}</th>
              <th scope="col" className="numero">{t.jogos}</th>
              <th scope="col" className="numero">{t.vitorias}</th>
              <th scope="col" className="numero">{t.empates}</th>
              <th scope="col" className="numero">{t.derrotas}</th>
              <th scope="col" className="numero ocultar-celular">{t.golsPro}</th>
              <th scope="col" className="numero ocultar-celular">{t.golsContra}</th>
              <th scope="col" className="numero">{t.saldo}</th>
            </tr>
          </thead>
          <tbody>
            {classificacao.linhas.map((l) => (
              <tr
                key={l.clubeId}
                className={[zona(l.posicao, classificacao), l.clubeId === meuClubeId ? 'meu-clube' : '']
                  .filter(Boolean)
                  .join(' ')}
              >
                <td className="numero">{l.posicao}</td>
                <td>
                  <Escudo corPrimaria={l.corPrimaria} corSecundaria={l.corSecundaria} />
                  <span className="nome-completo">{l.nome}</span>
                  <span className="nome-curto">{l.sigla}</span>
                </td>
                <td className="numero">
                  <strong>{l.pontos}</strong>
                </td>
                <td className="numero">{l.jogos}</td>
                <td className="numero">{l.vitorias}</td>
                <td className="numero">{l.empates}</td>
                <td className="numero">{l.derrotas}</td>
                <td className="numero ocultar-celular">{l.golsPro}</td>
                <td className="numero ocultar-celular">{l.golsContra}</td>
                <td className="numero">{l.saldo > 0 ? `+${l.saldo}` : l.saldo}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>

      {classificacao.quadrangular && (
        <section className="cartao" aria-label="Quadrangulares do acesso">
          <h2>2ª fase · Quadrangulares do acesso (2 sobem por grupo)</h2>
          <div className="painel">
            {[
              { titulo: 'Grupo A', linhas: classificacao.quadrangular.grupoA },
              { titulo: 'Grupo B', linhas: classificacao.quadrangular.grupoB },
            ].map((g) => (
              <div key={g.titulo}>
                <h3>{g.titulo}</h3>
                <table className="tabela">
                  <thead>
                    <tr>
                      <th>#</th>
                      <th>{t.clube}</th>
                      <th className="numero">{t.pontos}</th>
                      <th className="numero">{t.jogos}</th>
                      <th className="numero">{t.vitorias}</th>
                      <th className="numero">{t.saldo}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {g.linhas.map((l) => (
                      <tr
                        key={l.clubeId}
                        className={[l.posicao <= 2 ? 'zona-acesso' : '', l.clubeId === meuClubeId ? 'meu-clube' : '']
                          .filter(Boolean)
                          .join(' ')}
                      >
                        <td className="numero">{l.posicao}</td>
                        <td>
                          <Escudo corPrimaria={l.corPrimaria} corSecundaria={l.corSecundaria} />
                          <span>{l.nome}</span>
                        </td>
                        <td className="numero">
                          <strong>{l.pontos}</strong>
                        </td>
                        <td className="numero">{l.jogos}</td>
                        <td className="numero">{l.vitorias}</td>
                        <td className="numero">{l.saldo > 0 ? `+${l.saldo}` : l.saldo}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            ))}
          </div>
          {classificacao.quadrangular.final && (
            <p style={{ marginTop: '0.75rem' }}>
              <strong>Final:</strong> {classificacao.quadrangular.final.melhorNome} × {classificacao.quadrangular.final.piorNome}
              {classificacao.quadrangular.final.vencedorNome
                ? ` — Campeão: ${classificacao.quadrangular.final.vencedorNome}`
                : ''}
            </p>
          )}
        </section>
      )}

      {classificacao.gruposMataMata && (
        <section className="cartao" aria-label="Grupos e mata-mata do acesso">
          <h2>Fase de grupos (4 avançam por grupo) e Mata-mata do acesso</h2>
          <div className="painel">
            {[
              { titulo: 'Grupo A', linhas: classificacao.gruposMataMata.grupoA },
              { titulo: 'Grupo B', linhas: classificacao.gruposMataMata.grupoB },
            ].map((g) => (
              <div key={g.titulo}>
                <h3>{g.titulo}</h3>
                <table className="tabela">
                  <thead>
                    <tr>
                      <th>#</th>
                      <th>{t.clube}</th>
                      <th className="numero">{t.pontos}</th>
                      <th className="numero">{t.jogos}</th>
                      <th className="numero">{t.vitorias}</th>
                      <th className="numero">{t.saldo}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {g.linhas.map((l) => (
                      <tr
                        key={l.clubeId}
                        className={[l.posicao <= 4 ? 'zona-acesso' : '', l.clubeId === meuClubeId ? 'meu-clube' : '']
                          .filter(Boolean)
                          .join(' ')}
                      >
                        <td className="numero">{l.posicao}</td>
                        <td>
                          <Escudo corPrimaria={l.corPrimaria} corSecundaria={l.corSecundaria} />
                          <span>{l.nome}</span>
                        </td>
                        <td className="numero">
                          <strong>{l.pontos}</strong>
                        </td>
                        <td className="numero">{l.jogos}</td>
                        <td className="numero">{l.vitorias}</td>
                        <td className="numero">{l.saldo > 0 ? `+${l.saldo}` : l.saldo}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            ))}
          </div>
          {classificacao.gruposMataMata.quartas.length > 0 && (
            <div style={{ marginTop: '0.75rem' }}>
              <h3>Quartas de final (vencedores sobem para a Série C)</h3>
              <ul className="lista-noticias">
                {classificacao.gruposMataMata.quartas.map((q, i) => (
                  <li key={i}>
                    {q.melhorNome} × {q.piorNome}
                    {q.vencedorNome ? ` — Sobe: ${q.vencedorNome}` : ''}
                  </li>
                ))}
              </ul>
            </div>
          )}
          {classificacao.gruposMataMata.semis.length > 0 && (
            <div style={{ marginTop: '0.5rem' }}>
              <h3>Semifinais</h3>
              <ul className="lista-noticias">
                {classificacao.gruposMataMata.semis.map((s, i) => (
                  <li key={i}>
                    {s.melhorNome} × {s.piorNome}
                    {s.vencedorNome ? ` — Classificado: ${s.vencedorNome}` : ''}
                  </li>
                ))}
              </ul>
            </div>
          )}
          {classificacao.gruposMataMata.final && (
            <p style={{ marginTop: '0.5rem' }}>
              <strong>Final:</strong> {classificacao.gruposMataMata.final.melhorNome} × {classificacao.gruposMataMata.final.piorNome}
              {classificacao.gruposMataMata.final.vencedorNome
                ? ` — Campeão: ${classificacao.gruposMataMata.final.vencedorNome}`
                : ''}
            </p>
          )}
        </section>
      )}

      <section className="cartao regras-legenda" aria-label={t.regrasELegenda}>
        <h2>{t.regrasELegenda}</h2>
        <ul className="legenda-lista">
          {classificacao.zonas.map((z) => (
            <li key={z.tipo} className={`legenda-zona zona-${z.tipo}`}>
              {t.zonas[z.tipo] ?? z.tipo} <span className="secundario">({t.faixa(z.de, z.ate)})</span>
            </li>
          ))}
        </ul>
        <p>{t.desempate}</p>
        <ol className="criterios">
          {classificacao.criteriosDeDesempate.map((c) => (
            <li key={c}>{t.criterios[c] ?? c}</li>
          ))}
        </ol>
      </section>

      {classificacao.vagasDiretas < classificacao.vagasAcesso && (
        <section className="cartao" aria-label={t.playoff}>
          <h2>{t.playoff}</h2>
          <p className="secundario dica">
            {t.regraPlayoff(
              classificacao.vagasDiretas,
              classificacao.vagasDiretas + 1,
              classificacao.vagasDiretas + 2 * (classificacao.vagasAcesso - classificacao.vagasDiretas),
            )}
          </p>
          {classificacao.playoff.length === 0 ? (
            <p className="secundario">{t.aguardando}</p>
          ) : (
            <ul className="lista-simples playoff">
              {classificacao.playoff.map((c) => (
                <li key={c.melhorSigla}>
                  <strong>
                    {c.melhorPosicao}º {c.melhorNome} × {c.piorPosicao}º {c.piorNome}
                  </strong>
                  <span className="secundario">
                    {t.ida}: {c.idaGolsPior ?? '–'} × {c.idaGolsMelhor ?? '–'} ({c.piorSigla} em casa) · {t.volta}: {c.voltaGolsMelhor ?? '–'} ×{' '}
                    {c.voltaGolsPior ?? '–'} ({c.melhorSigla} em casa)
                  </span>
                  {c.vencedorNome && <span className="positivo">{t.classificado(c.vencedorNome)}</span>}
                </li>
              ))}
            </ul>
          )}
        </section>
      )}

      <section className="cartao">
        <h2>{t.artilharia}</h2>
        <ol className="artilharia">
          {classificacao.artilharia.map((a) => (
            <li key={`${a.jogador}-${a.clubeSigla}`}>
              <span className="artilheiro-linha">
                <span>
                  {a.jogador} <span className="secundario">{a.clubeSigla}</span>
                </span>
                <strong>{a.gols}</strong>
              </span>
            </li>
          ))}
        </ol>
      </section>
    </div>
  )
}
