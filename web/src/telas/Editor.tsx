import { useMemo, useState } from 'react'
import { Escudo } from '../componentes/Escudo'

interface AtributosEditaveis {
  finalizacao: number
  passe: number
  desarme: number
  drible: number
  velocidade: number
  resistencia: number
  decisao: number
  determinacao: number
  reflexos: number
  posicionamento: number
}

const POSICOES_VALIDAS = ['GOL', 'ZAG', 'LD', 'LE', 'ALD', 'ALE', 'VOL', 'MC', 'MD', 'ME', 'MO', 'PD', 'PE', 'SA', 'ATA'] as const

interface JogadorEditavel {
  id: number
  nome: string
  idade: number
  posicao: string
  atributos: AtributosEditaveis
  ocultos: {
    potencial: number
    propensaoLesao: number
    profissionalismo: number
  }
  salario: number
  contratoAte: number
}

interface ClubeEditavel {
  versaoFormato: number
  id: string
  nome: string
  sigla: string
  cidade: string
  uf: string
  cores: { primaria: string; secundaria: string }
  estadio: { nome: string; capacidade: number }
  torcida: number
  reputacao: number
  caixa: number
  elenco: JogadorEditavel[]
}

interface ArquivoPatch {
  versao?: number
  nome?: string
  clubes?: Record<string, ClubeEditavel>
}

interface Props {
  arquivosBase: Record<string, string>
  arquivosAtuais: Record<string, string>
  errosAplicacao?: string[]
  aoAplicar: (arquivos: Record<string, string>) => void
  aoVoltar: () => void
}

const CHAVES_ATRIBUTOS: readonly (keyof AtributosEditaveis)[] = [
  'finalizacao',
  'passe',
  'desarme',
  'drible',
  'velocidade',
  'resistencia',
  'decisao',
  'determinacao',
  'reflexos',
  'posicionamento',
]

function limitar(valor: number, min: number, max: number): number {
  return Math.max(min, Math.min(max, Math.round(valor)))
}

function mediaJogador(a: AtributosEditaveis): number {
  const soma = CHAVES_ATRIBUTOS.reduce((acc, k) => acc + (a[k] ?? 10), 0)
  return Math.round((soma / CHAVES_ATRIBUTOS.length) * 5)
}

function baixarJson(nomeArquivo: string, conteudo: string) {
  const blob = new Blob([conteudo], { type: 'application/json;charset=utf-8' })
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = nomeArquivo
  document.body.append(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}

export function Editor({ arquivosBase, arquivosAtuais, errosAplicacao, aoAplicar, aoVoltar }: Props) {
  const [arquivos, setArquivos] = useState<Record<string, string>>(() => ({ ...arquivosAtuais }))
  const [busca, setBusca] = useState('')
  const [mensagem, setMensagem] = useState<string | undefined>()
  const [erroLocal, setErroLocal] = useState<string | undefined>()

  const chavesClubes = useMemo(
    () => Object.keys(arquivos).filter((k) => k.startsWith('clubes/') && k.endsWith('.json')).sort(),
    [arquivos],
  )

  const clubesResumo = useMemo(() => {
    return chavesClubes
      .map((chave) => {
        try {
          const dados = JSON.parse(arquivos[chave]) as ClubeEditavel
          return {
            chave,
            id: dados.id,
            nome: dados.nome,
            uf: dados.uf,
            modificado: arquivos[chave] !== arquivosBase[chave],
          }
        } catch {
          return { chave, id: chave, nome: chave, uf: '', modificado: true }
        }
      })
      .sort((a, b) => a.nome.localeCompare(b.nome, 'pt-BR'))
  }, [arquivos, arquivosBase, chavesClubes])

  const clubesFiltrados = useMemo(() => {
    const q = busca.trim().toLowerCase()
    if (!q) return clubesResumo
    return clubesResumo.filter((c) => c.nome.toLowerCase().includes(q) || c.uf.toLowerCase().includes(q))
  }, [busca, clubesResumo])

  const [chaveSelecionada, setChaveSelecionada] = useState<string>(() => clubesResumo[0]?.chave ?? '')

  const clube = useMemo<ClubeEditavel | undefined>(() => {
    const bruto = arquivos[chaveSelecionada]
    if (!bruto) return undefined
    try {
      return JSON.parse(bruto) as ClubeEditavel
    } catch {
      return undefined
    }
  }, [arquivos, chaveSelecionada])

  const totalModificados = useMemo(
    () => chavesClubes.filter((k) => arquivos[k] !== arquivosBase[k]).length,
    [arquivos, arquivosBase, chavesClubes],
  )

  const atualizarClube = (proximo: ClubeEditavel) => {
    setErroLocal(undefined)
    setMensagem(undefined)
    setArquivos((prev) => ({
      ...prev,
      [chaveSelecionada]: JSON.stringify(proximo, null, 2),
    }))
  }

  const ajustarForcaJogador = (idx: number, delta: number) => {
    if (!clube) return
    const novoElenco = clube.elenco.map((j, i) => {
      if (i !== idx) return j
      const novosAtributos = { ...j.atributos }
      for (const k of CHAVES_ATRIBUTOS) {
        novosAtributos[k] = limitar(novosAtributos[k] + delta, 1, 20)
      }
      return { ...j, atributos: novosAtributos }
    })
    atualizarClube({ ...clube, elenco: novoElenco })
  }

  const ajustarForcaElenco = (delta: number) => {
    if (!clube) return
    const novoElenco = clube.elenco.map((j) => {
      const novosAtributos = { ...j.atributos }
      for (const k of CHAVES_ATRIBUTOS) {
        novosAtributos[k] = limitar(novosAtributos[k] + delta, 1, 20)
      }
      return { ...j, atributos: novosAtributos }
    })
    atualizarClube({ ...clube, elenco: novoElenco })
  }

  const atualizarJogador = (idx: number, parcial: Partial<JogadorEditavel>) => {
    if (!clube) return
    const novoElenco = clube.elenco.map((j, i) => (i === idx ? { ...j, ...parcial } : j))
    atualizarClube({ ...clube, elenco: novoElenco })
  }

  const exportarPatch = () => {
    const modificados = chavesClubes.filter((k) => arquivos[k] !== arquivosBase[k])
    const chavesParaExportar = modificados.length > 0 ? modificados : chaveSelecionada ? [chaveSelecionada] : []
    const clubesPatch: Record<string, ClubeEditavel> = {}
    for (const k of chavesParaExportar) {
      clubesPatch[k] = JSON.parse(arquivos[k]) as ClubeEditavel
    }
    const patch: ArquivoPatch = {
      versao: 1,
      nome: `Patch EST 2026 (${chavesParaExportar.length} clube${chavesParaExportar.length === 1 ? '' : 's'})`,
      clubes: clubesPatch,
    }
    baixarJson('patch-est2026.json', JSON.stringify(patch, null, 2))
    setMensagem(`Patch exportado com ${chavesParaExportar.length} clube(s).`)
  }

  const importarPatch = async (arquivo: File | undefined) => {
    if (!arquivo) return
    setErroLocal(undefined)
    try {
      const texto = await arquivo.text()
      const bruto = JSON.parse(texto) as ArquivoPatch | Record<string, string>
      const proximo = { ...arquivos }
      let aplicados = 0

      if (bruto && typeof bruto === 'object' && 'clubes' in bruto && bruto.clubes && typeof bruto.clubes === 'object') {
        for (const [chave, dados] of Object.entries(bruto.clubes)) {
          const destino = chave.startsWith('clubes/') ? chave : `clubes/${chave}.json`
          if (destino in proximo) {
            proximo[destino] = JSON.stringify(dados, null, 2)
            aplicados++
          }
        }
      } else if (bruto && typeof bruto === 'object') {
        for (const [chave, valor] of Object.entries(bruto)) {
          if (chave in proximo && typeof valor === 'string') {
            proximo[chave] = valor
            aplicados++
          }
        }
      }

      if (aplicados === 0) {
        setErroLocal('Nenhum clube compatível encontrado no arquivo de patch.')
        return
      }
      setArquivos(proximo)
      setMensagem(`Patch importado: ${aplicados} clube(s) atualizado(s). Clique em "Aplicar alterações" para jogar com o patch.`)
    } catch {
      setErroLocal('Não foi possível ler o patch. Verifique se o arquivo é um JSON válido.')
    }
  }

  const restaurarPadrao = () => {
    setArquivos({ ...arquivosBase })
    setErroLocal(undefined)
    setMensagem('Dados originais restaurados.')
  }

  return (
    <div className="editor">
      <header className="cabecalho cabecalho-acoes">
        <div>
          <h1>Editor de Clubes e Patches</h1>
          <p>
            Personalize nomes, cores, estádios, caixa e elencos. Exporte e importe patches <code>.json</code> para compartilhar.
          </p>
        </div>
        <div className="acoes-rodada">
          <button type="button" className="botao botao-secundario" onClick={aoVoltar}>
            Voltar
          </button>
          <button type="button" className="botao botao-secundario" onClick={exportarPatch}>
            Exportar patch (.json)
          </button>
          <label className="botao botao-secundario botao-arquivo">
            Importar patch (.json)
            <input type="file" accept=".json,application/json" onChange={(e) => void importarPatch(e.target.files?.[0])} />
          </label>
          {totalModificados > 0 && (
            <button type="button" className="botao botao-secundario" onClick={restaurarPadrao}>
              Restaurar padrão ({totalModificados})
            </button>
          )}
          <button type="button" className="botao botao-grande" onClick={() => aoAplicar(arquivos)}>
            Aplicar alterações
          </button>
        </div>
      </header>

      {mensagem && (
        <p className="aviso" role="status">
          {mensagem}
        </p>
      )}

      {(erroLocal || (errosAplicacao && errosAplicacao.length > 0)) && (
        <div className="erro-lista" role="alert">
          {erroLocal && <p>{erroLocal}</p>}
          {errosAplicacao?.map((e) => (
            <p key={e}>{e}</p>
          ))}
        </div>
      )}

      <section className="cartao editor-barra-clube">
        <div className="editor-seletor">
          <label>
            Filtrar clube
            <input
              type="search"
              placeholder="Buscar por nome ou UF..."
              value={busca}
              onChange={(e) => setBusca(e.target.value)}
            />
          </label>
          <label>
            Clube ({clubesFiltrados.length})
            <select value={chaveSelecionada} onChange={(e) => setChaveSelecionada(e.target.value)}>
              {clubesFiltrados.map((c) => (
                <option key={c.chave} value={c.chave}>
                  {c.nome} ({c.uf}){c.modificado ? ' ★' : ''}
                </option>
              ))}
            </select>
          </label>
        </div>

        {clube && (
          <div className="editor-cabecalho-clube">
            <Escudo corPrimaria={clube.cores.primaria} corSecundaria={clube.cores.secundaria} tamanho="grande" />
            <div>
              <strong>{clube.nome}</strong>
              <span className="secundario">
                {clube.sigla} · {clube.cidade}/{clube.uf} · {clube.elenco.length} jogadores
              </span>
            </div>
          </div>
        )}
      </section>

      {clube && (
        <>
          <section className="cartao">
            <h2>Dados do clube</h2>
            <div className="editor-grade">
              <label>
                Nome
                <input
                  type="text"
                  value={clube.nome}
                  onChange={(e) => atualizarClube({ ...clube, nome: e.target.value })}
                />
              </label>
              <label>
                Sigla
                <input
                  type="text"
                  maxLength={4}
                  value={clube.sigla}
                  onChange={(e) => atualizarClube({ ...clube, sigla: e.target.value.toUpperCase() })}
                />
              </label>
              <label>
                Cidade
                <input
                  type="text"
                  value={clube.cidade}
                  onChange={(e) => atualizarClube({ ...clube, cidade: e.target.value })}
                />
              </label>
              <label>
                UF
                <input
                  type="text"
                  maxLength={2}
                  value={clube.uf}
                  onChange={(e) => atualizarClube({ ...clube, uf: e.target.value.toUpperCase() })}
                />
              </label>
              <label>
                Cor primária
                <input
                  type="color"
                  value={clube.cores.primaria}
                  onChange={(e) =>
                    atualizarClube({ ...clube, cores: { ...clube.cores, primaria: e.target.value } })
                  }
                />
              </label>
              <label>
                Cor secundária
                <input
                  type="color"
                  value={clube.cores.secundaria}
                  onChange={(e) =>
                    atualizarClube({ ...clube, cores: { ...clube.cores, secundaria: e.target.value } })
                  }
                />
              </label>
              <label>
                Estádio
                <input
                  type="text"
                  value={clube.estadio.nome}
                  onChange={(e) =>
                    atualizarClube({ ...clube, estadio: { ...clube.estadio, nome: e.target.value } })
                  }
                />
              </label>
              <label>
                Capacidade
                <input
                  type="number"
                  min={1000}
                  max={200000}
                  step={500}
                  value={clube.estadio.capacidade}
                  onChange={(e) =>
                    atualizarClube({
                      ...clube,
                      estadio: { ...clube.estadio, capacidade: Math.max(1000, Number(e.target.value) || 1000) },
                    })
                  }
                />
              </label>
              <label>
                Caixa (R$)
                <input
                  type="number"
                  min={0}
                  step={1000000}
                  value={clube.caixa}
                  onChange={(e) => atualizarClube({ ...clube, caixa: Math.max(0, Number(e.target.value) || 0) })}
                />
              </label>
              <label>
                Torcida (1–100)
                <input
                  type="number"
                  min={1}
                  max={100}
                  value={clube.torcida}
                  onChange={(e) =>
                    atualizarClube({ ...clube, torcida: limitar(Number(e.target.value) || 1, 1, 100) })
                  }
                />
              </label>
            </div>
          </section>

          <section className="cartao">
            <div className="cabecalho-acoes">
              <h2>Elenco ({clube.elenco.length} jogadores)</h2>
              <div className="acoes-rodada">
                <button
                  type="button"
                  className="botao botao-secundario"
                  onClick={() => ajustarForcaElenco(-1)}
                >
                  -1 geral no elenco
                </button>
                <button
                  type="button"
                  className="botao botao-secundario"
                  onClick={() => ajustarForcaElenco(1)}
                >
                  +1 geral no elenco
                </button>
              </div>
            </div>

            <div className="tabela-rolagem">
              <table className="tabela">
                <thead>
                  <tr>
                    <th>Nome</th>
                    <th>Pos.</th>
                    <th className="num">Idade</th>
                    <th className="num">Salário (R$)</th>
                    <th className="num">Força aprox.</th>
                    <th>Ajustar</th>
                  </tr>
                </thead>
                <tbody>
                  {clube.elenco.map((j, idx) => (
                    <tr key={j.id}>
                      <td>
                        <input
                          type="text"
                          className="editor-input-tabela"
                          value={j.nome}
                          onChange={(e) => atualizarJogador(idx, { nome: e.target.value })}
                        />
                      </td>
                      <td>
                        <select
                          className="editor-input-tabela"
                          value={j.posicao}
                          onChange={(e) => atualizarJogador(idx, { posicao: e.target.value })}
                        >
                          {POSICOES_VALIDAS.map((sigla) => (
                            <option key={sigla} value={sigla}>
                              {sigla}
                            </option>
                          ))}
                        </select>
                      </td>
                      <td className="num">
                        <input
                          type="number"
                          className="editor-input-num"
                          min={16}
                          max={45}
                          value={j.idade}
                          onChange={(e) =>
                            atualizarJogador(idx, { idade: limitar(Number(e.target.value) || 18, 16, 45) })
                          }
                        />
                      </td>
                      <td className="num">
                        <input
                          type="number"
                          className="editor-input-salario"
                          min={5000}
                          step={10000}
                          value={j.salario}
                          onChange={(e) =>
                            atualizarJogador(idx, { salario: Math.max(5000, Number(e.target.value) || 5000) })
                          }
                        />
                      </td>
                      <td className="num">
                        <strong>{mediaJogador(j.atributos)}</strong>
                      </td>
                      <td>
                        <div className="acoes-rodada">
                          <button
                            type="button"
                            className="botao botao-secundario"
                            onClick={() => ajustarForcaJogador(idx, -1)}
                            aria-label={`Reduzir força de ${j.nome}`}
                          >
                            -1
                          </button>
                          <button
                            type="button"
                            className="botao botao-secundario"
                            onClick={() => ajustarForcaJogador(idx, 1)}
                            aria-label={`Aumentar força de ${j.nome}`}
                          >
                            +1
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        </>
      )}
    </div>
  )
}
