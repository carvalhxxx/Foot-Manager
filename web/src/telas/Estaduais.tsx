import { useState } from 'react'
import { Escudo } from '../componentes/Escudo'
import type { EtapaEstadual, Estaduais as EstaduaisDto, GrupoEstadual } from '../nucleo/contrato'
import { LinhaConfronto } from './ChaveamentoCopa'
import { textos } from '../textos'

interface Props {
  estaduais: EstaduaisDto
  meuClubeId: string
}

/** Estaduais da temporada: tabela(s) da fase de liga, mata-mata, grupo do rebaixamento e copa paralela. Abre no estadual do meu clube. */
export function Estaduais({ estaduais, meuClubeId }: Props) {
  const t = textos.estaduais
  const lista = estaduais.estaduais
  const [escolhido, setEscolhido] = useState(() => (lista.find((e) => e.meu) ?? lista[0])?.id)
  const estadual = lista.find((e) => e.id === escolhido) ?? lista[0]

  if (!estadual) {
    return <p className="secundario">{t.semEstaduais}</p>
  }

  return (
    <div className="grade-classificacao">
      {lista.length > 1 && (
        <div className="abas" role="tablist" aria-label={t.escolher}>
          {lista.map((e) => (
            <button
              key={e.id}
              type="button"
              role="tab"
              aria-selected={e.id === estadual.id}
              className={`pilula ${e.id === estadual.id ? 'pilula-ativa' : ''}`}
              onClick={() => setEscolhido(e.id)}
            >
              {e.nome}
            </button>
          ))}
        </div>
      )}

      {estadual.grupos.map((g) => (
        <TabelaGrupo
          key={g.nome}
          grupo={g}
          titulo={`${estadual.nome} · ${g.nome}`}
          classificados={estadual.classificadosPorGrupo}
          rebaixados={estadual.zonaDoRebaixamento}
          meuClubeId={meuClubeId}
        />
      ))}

      {(estadual.gruposDaSegunda ?? []).map((g) => (
        <TabelaGrupo
          key={g.nome}
          grupo={g}
          titulo={`${estadual.nome} · ${g.nome}`}
          classificados={estadual.classificadosDaSegunda}
          rebaixados={0}
          meuClubeId={meuClubeId}
        />
      ))}

      {estadual.etapas.map((etapa) => (
        <Etapa key={etapa.nome} etapa={etapa} titulo={etapa.nome} />
      ))}

      {estadual.grupoDoRebaixamento && (
        <TabelaGrupo
          grupo={estadual.grupoDoRebaixamento}
          titulo={`${estadual.nome} · ${estadual.grupoDoRebaixamento.nome}`}
          classificados={0}
          rebaixados={estadual.rebaixados}
          meuClubeId={meuClubeId}
        />
      )}

      {estadual.rebaixamentoMataMata && (
        <Etapa etapa={estadual.rebaixamentoMataMata} titulo={`${estadual.nome} · ${estadual.rebaixamentoMataMata.nome}`} />
      )}

      {(estadual.etapasDaCopa ?? []).map((etapa) => (
        <Etapa key={etapa.nome} etapa={etapa} titulo={`${estadual.copaNome ?? ''}: ${etapa.nome}`} />
      ))}

      <section className="cartao regras-legenda">
        <h2>{estadual.nome}</h2>
        {estadual.campeaoNome && <p className="positivo">{t.campeao(estadual.campeaoNome)}</p>}
        {estadual.viceNome && <p>{t.vice(estadual.viceNome)}</p>}
        {estadual.campeaoDaCopaNome && estadual.copaNome && <p>{t.campeaoDaCopa(estadual.copaNome, estadual.campeaoDaCopaNome)}</p>}
        {estadual.rebaixadosNomes.length > 0 && <p className="secundario">{t.rebaixados(estadual.rebaixadosNomes.join(', '))}</p>}
        {(estadual.repescagemNomes ?? []).length > 0 && (
          <p className="secundario">{t.repescagem((estadual.repescagemNomes ?? []).join(', '))}</p>
        )}
        <ul className="legenda-lista">
          {estadual.classificadosPorGrupo > 0 && (
            <li className="legenda-zona zona-Acesso">{t.zonaClassificacao(estadual.classificadosPorGrupo, estadual.gruposDaSegunda !== undefined || estadual.classificadosDaSegunda > 0)}</li>
          )}
          {estadual.zonaDoRebaixamento > 0 && (
            <li className="legenda-zona zona-Rebaixamento">
              {estadual.grupoDoRebaixamento || estadual.grupos.length > 1
                ? t.zonaGrupoRebaixamento(estadual.zonaDoRebaixamento)
                : t.zonaRebaixamento(estadual.zonaDoRebaixamento)}
            </li>
          )}
        </ul>
        <p className="secundario dica">{t.antesDoBrasileirao}</p>
      </section>
    </div>
  )
}

/** Uma etapa de mata-mata (do principal ou da copa paralela). */
function Etapa({ etapa, titulo }: { etapa: EtapaEstadual; titulo: string }) {
  return (
    <section className="cartao" aria-label={titulo}>
      <h2>{titulo}</h2>
      <ul className="lista-simples chaveamento">
        {etapa.confrontos.map((c) => (
          <LinhaConfronto key={`${c.aSigla}-${c.bSigla}`} c={c} jogoUnico={!etapa.idaEVolta} />
        ))}
      </ul>
    </section>
  )
}

interface PropsGrupo {
  grupo: GrupoEstadual
  titulo: string
  classificados: number
  rebaixados: number
  meuClubeId: string
}

function TabelaGrupo({ grupo, titulo, classificados, rebaixados, meuClubeId }: PropsGrupo) {
  const t = textos.classificacao
  const total = grupo.linhas.length
  const zona = (p: number) => (p <= classificados ? 'zona-Acesso' : p > total - rebaixados ? 'zona-Rebaixamento' : '')
  return (
    <section className="cartao rolagem" aria-label={titulo}>
      <h2>{titulo}</h2>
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
            <th scope="col" className="numero">{t.saldo}</th>
          </tr>
        </thead>
        <tbody>
          {grupo.linhas.map((l) => (
            <tr key={l.clubeId} className={[zona(l.posicao), l.clubeId === meuClubeId ? 'meu-clube' : ''].filter(Boolean).join(' ')}>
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
              <td className="numero">{l.saldo > 0 ? `+${l.saldo}` : l.saldo}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
