import { useMemo, useState } from 'react'
import { Escudo } from '../componentes/Escudo'
import type { ClubeResumo, ResumoMundo } from '../nucleo/contrato'
import { textos } from '../textos'

interface Props {
  mundo: ResumoMundo
  aoEscolher: (clubeId: string) => void
  aoAbrirEditor?: () => void
}

const formatoForca = new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })

const ROTULO_DIVISAO: Record<string, string> = {
  'serie-a': '1ª divisão · Série A',
  'serie-b': '2ª divisão · Série B',
  'serie-c': '3ª divisão · Série C',
  'serie-d': '4ª divisão · Série D',
}

export function EscolherClube({ mundo, aoEscolher, aoAbrirEditor }: Props) {
  const t = textos.escolher
  const todosClubes = useMemo(() => {
    const mapa = new Map<string, { clube: ClubeResumo; divisaoId: string; divisaoNome: string }>()
    for (const d of mundo.divisoes) {
      for (const c of d.clubes) {
        mapa.set(c.id, { clube: c, divisaoId: d.id, divisaoNome: d.nome })
      }
    }
    return mapa
  }, [mundo.divisoes])

  const primeiroClubeId = mundo.divisoes[0]?.clubes[0]?.id ?? ''
  const [selecionadoId, setSelecionadoId] = useState<string>(primeiroClubeId)
  const selecionado = todosClubes.get(selecionadoId) ?? (primeiroClubeId ? todosClubes.get(primeiroClubeId) : undefined)

  return (
    <div className="escolher escolher-classico">
      <h1 className="sr-only">{t.titulo}</h1>
      <div className="escolher-topo-pais">
        <label className="escolher-label-pais" htmlFor="seletor-pais">
          Treinar time do país:
        </label>
        <select id="seletor-pais" className="escolher-select-pais" value="BR" onChange={() => {}}>
          <option value="BR">🇧🇷 Brasil</option>
        </select>
        {aoAbrirEditor && (
          <button type="button" className="botao botao-secundario" onClick={aoAbrirEditor}>
            Editor / Patches
          </button>
        )}
      </div>

      <hr className="escolher-divisoria" />

      <div className="escolher-divisoes-selects" aria-label={t.titulo}>
        {mundo.divisoes.map((divisao) => {
          const rotulo = ROTULO_DIVISAO[divisao.id] ?? divisao.nome
          const valorAtual = selecionado?.divisaoId === divisao.id ? selecionado.clube.id : ''
          const ordenados = [...divisao.clubes].sort((a, b) => a.nome.localeCompare(b.nome, 'pt-BR'))
          return (
            <div key={divisao.id} className="escolher-linha-divisao">
              <select
                aria-label={divisao.nome}
                className={`escolher-select-divisao ${valorAtual ? 'ativo' : ''}`}
                value={valorAtual}
                onChange={(e) => {
                  if (e.target.value) {
                    setSelecionadoId(e.target.value)
                  }
                }}
              >
                <option value="">{rotulo}</option>
                {ordenados.map((clube) => (
                  <option key={clube.id} value={clube.id}>
                    {clube.nome} ({clube.uf}) — Força {formatoForca.format(clube.forcaTop11)}
                  </option>
                ))}
              </select>
            </div>
          )
        })}
      </div>

      {selecionado && (
        <section className="cartao escolher-selecionado" aria-label={selecionado.clube.nome}>
          <div className="escolher-selecionado-info">
            <Escudo
              corPrimaria={selecionado.clube.corPrimaria}
              corSecundaria={selecionado.clube.corSecundaria}
              tamanho="grande"
            />
            <div>
              <strong className="escolher-selecionado-nome">{selecionado.clube.nome}</strong>
              <span className="secundario">
                {selecionado.divisaoNome} · {selecionado.clube.cidade}/{selecionado.clube.uf}
              </span>
              <span className="cartao-clube-numeros">
                {t.forca} <strong>{formatoForca.format(selecionado.clube.forcaTop11)}</strong> · {t.torcida}{' '}
                <strong>{selecionado.clube.torcida}</strong>
              </span>
            </div>
          </div>
          <button
            type="button"
            className="botao botao-grande"
            onClick={() => aoEscolher(selecionado.clube.id)}
            aria-label={t.comecar(selecionado.clube.nome)}
          >
            Começar carreira
          </button>
        </section>
      )}

      <details className="cartao dicas escolher-dicas" role="region" aria-label={t.comoJogar}>
        <summary>{t.comoJogar}</summary>
        <ol>
          {t.dicas.map((d) => (
            <li key={d}>{d}</li>
          ))}
        </ol>
      </details>
    </div>
  )
}
