import { useState } from 'react'
import type { Financas as FinancasDto } from '../nucleo/contrato'
import { formatoDinheiro, textos } from '../textos'

interface Props {
  financas: FinancasDto
  erros: string[]
  aoDefinirPreco: (preco: number | undefined) => void
  aoAmpliarEstadio?: () => void
  aoMelhorarCt?: () => void
  aoDefinirFocoTreino?: (foco: string) => void
  aoPegarEmprestimo?: (valor: number) => void
  aoQuitarEmprestimo?: () => void
}

const formatoNumero = new Intl.NumberFormat('pt-BR')
const FOCOS = ['Equilibrado', 'Fisico', 'Ataque', 'Defesa'] as const

export function Financas({
  financas,
  erros,
  aoDefinirPreco,
  aoAmpliarEstadio,
  aoMelhorarCt,
  aoDefinirFocoTreino,
  aoPegarEmprestimo,
  aoQuitarEmprestimo,
}: Props) {
  const t = textos.financas
  const [preco, setPreco] = useState(String(financas.precoIngresso))
  const [aba, setAba] = useState<'resumo' | 'estrutura'>('resumo')
  const dinheiro = (v: number) => formatoDinheiro.format(v)

  return (
    <>
      <header className="cabecalho cabecalho-acoes">
        <h1>{t.titulo}</h1>
        <div className="abas" role="tablist">
          <button
            type="button"
            role="tab"
            aria-selected={aba === 'resumo'}
            className={`pilula ${aba === 'resumo' ? 'pilula-ativa' : ''}`}
            onClick={() => setAba('resumo')}
          >
            Resumo e Extrato
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={aba === 'estrutura'}
            className={`pilula ${aba === 'estrutura' ? 'pilula-ativa' : ''}`}
            onClick={() => setAba('estrutura')}
          >
            {t.estrutura.titulo}
          </button>
        </div>
      </header>

      {aba === 'estrutura' ? (
        <section className="cartao">
          <h2>{t.estrutura.titulo}</h2>
          <p>{t.estrutura.estadio(formatoNumero.format(financas.capacidade))}</p>
          {financas.custoAmpliacaoEstadio !== undefined && aoAmpliarEstadio ? (
            <button
              type="button"
              className="botao botao-secundario"
              disabled={financas.caixa < financas.custoAmpliacaoEstadio}
              onClick={aoAmpliarEstadio}
            >
              {t.estrutura.ampliar(dinheiro(financas.custoAmpliacaoEstadio))}
            </button>
          ) : (
            <p className="secundario">{t.estrutura.estadioMaximo}</p>
          )}

          <p style={{ marginTop: '0.75rem' }}>{t.estrutura.ct(financas.nivelCt ?? 1)}</p>
          {financas.custoMelhoriaCt !== undefined && aoMelhorarCt ? (
            <button
              type="button"
              className="botao botao-secundario"
              disabled={financas.caixa < financas.custoMelhoriaCt}
              onClick={aoMelhorarCt}
            >
              {t.estrutura.melhorarCt(dinheiro(financas.custoMelhoriaCt))}
            </button>
          ) : (
            <p className="secundario">{t.estrutura.ctMaximo}</p>
          )}
          <p className="secundario dica">{t.estrutura.dicaCt}</p>

          {aoDefinirFocoTreino && (
            <fieldset className="mentalidades" style={{ marginTop: '0.75rem' }}>
              <legend>{t.estrutura.treino}</legend>
              {FOCOS.map((f) => (
                <button
                  key={f}
                  type="button"
                  className={`pilula ${(financas.focoTreino ?? 'Equilibrado') === f ? 'pilula-ativa' : ''}`}
                  aria-pressed={(financas.focoTreino ?? 'Equilibrado') === f}
                  onClick={() => aoDefinirFocoTreino(f)}
                >
                  {t.estrutura.focos[f] ?? f}
                </button>
              ))}
            </fieldset>
          )}
        </section>
      ) : (
        <>

      <div className="painel">
        <section className="cartao">
          <h2>{t.caixa}</h2>
          <p className={`numero-grande ${financas.caixa < 0 ? 'negativo' : ''}`}>{dinheiro(financas.caixa)}</p>
          <p className="secundario">
            {t.resultado}:{' '}
            <strong className={financas.resultadoDaTemporada < 0 ? 'negativo' : 'positivo'}>
              {dinheiro(financas.resultadoDaTemporada)}
            </strong>
          </p>
        </section>

        <section className="cartao">
          <h2>{t.folha}</h2>
          <p className="numero-grande">{dinheiro(financas.folhaMensal)}</p>
          <p className="secundario">
            {t.receitasFixas}: {t.tv} {dinheiro(financas.cotaTvAnual)} · {t.patrocinio} {dinheiro(financas.patrocinioAnual)}
          </p>
        </section>

        <section className="cartao">
          <h2>{t.ingresso}</h2>
          <form
            className="form-ingresso"
            onSubmit={(e) => {
              e.preventDefault()
              aoDefinirPreco(Number(preco.replace(',', '.')))
            }}
          >
            <label className="campo-dinheiro">
              R$
              <input
                type="number"
                inputMode="decimal"
                value={preco}
                aria-label={t.ingresso}
                onChange={(e) => setPreco(e.target.value)}
              />
            </label>
            <button type="submit" className="botao">
              {t.aplicar}
            </button>
            {financas.precoPersonalizado && (
              <button
                type="button"
                className="botao botao-secundario"
                onClick={() => {
                  setPreco(String(financas.precoSugerido))
                  aoDefinirPreco(undefined)
                }}
              >
                {t.usarSugerido}
              </button>
            )}
          </form>
          <p className="secundario">{t.sugerido(dinheiro(financas.precoSugerido))}</p>
          {financas.ultimoPublico !== undefined && financas.ultimaRenda !== undefined && (
            <p className="secundario">
              {t.ultimoJogo(formatoNumero.format(financas.ultimoPublico), formatoNumero.format(financas.capacidade), dinheiro(financas.ultimaRenda))}
            </p>
          )}
          <p className="secundario dica">{t.dicaIngresso}</p>
          {erros.length > 0 && (
            <ul className="erro-lista" role="alert">
              {erros.map((e) => (
                <li key={e}>{e}</li>
              ))}
            </ul>
          )}
        </section>
      </div>

      {(aoPegarEmprestimo || aoQuitarEmprestimo) && (
        <section className="cartao" aria-label="Empréstimo bancário">
          <h2>Empréstimo bancário</h2>
          {financas.dividaBancaria && financas.dividaBancaria > 0 ? (
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 12, flexWrap: 'wrap' }}>
              <p style={{ margin: 0 }}>
                Saldo devedor: <strong className="negativo">{dinheiro(financas.dividaBancaria)}</strong> · Parcela por rodada:{' '}
                <strong>{dinheiro(financas.parcelaEmprestimo ?? 0)}</strong>
              </p>
              {aoQuitarEmprestimo && (
                <button
                  type="button"
                  className="botao botao-secundario"
                  disabled={financas.caixa < financas.dividaBancaria}
                  onClick={aoQuitarEmprestimo}
                >
                  Quitar empréstimo
                </button>
              )}
            </div>
          ) : (
            <div>
              <p className="secundario" style={{ marginTop: 0 }}>
                15% de juros, pago em 20 parcelas automáticas por rodada.
              </p>
              <div className="acoes">
                {[5_000_000, 15_000_000, 30_000_000].map((v) => (
                  <button key={v} type="button" className="botao botao-secundario" onClick={() => aoPegarEmprestimo?.(v)}>
                    Pegar {dinheiro(v)}
                  </button>
                ))}
              </div>
            </div>
          )}
        </section>
      )}

      <section className="cartao">
        <h2>{t.extrato}</h2>
        {financas.extrato.length === 0 ? (
          <p className="secundario">{t.semLancamentos}</p>
        ) : (
          <table className="tabela">
            <tbody>
              {financas.extrato.map((l) => (
                <tr key={l.categoria}>
                  <th scope="row">{t.categorias[l.categoria] ?? l.categoria}</th>
                  <td className={`numero ${l.valor < 0 ? 'negativo' : 'positivo'}`}>{dinheiro(l.valor)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>
        </>
      )}
    </>
  )
}
