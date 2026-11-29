// Empacota os arquivos JSON de uma pasta de definições (dados/definicoes ou dados/local/definicoes)
// em um único mapa JSON ("caminho/relativo.json" → conteúdo), pronto para o núcleo C# (ApiJson.CarregarDefinicoes).
// Cada arquivo interno é minificado para reduzir o tamanho enviado ao navegador sem perder nenhum dado.

import { existsSync, readdirSync, readFileSync } from 'node:fs'
import path from 'node:path'

export interface PacoteDefinicoes {
  arquivos: Record<string, string>
  json: string
  usandoDadosLocais: boolean
}

function listarJson(pasta: string, raiz = pasta): string[] {
  if (!existsSync(pasta)) {
    return []
  }

  const encontrados: string[] = []
  for (const entrada of readdirSync(pasta, { withFileTypes: true })) {
    const completo = path.join(pasta, entrada.name)
    if (entrada.isDirectory()) {
      encontrados.push(...listarJson(completo, raiz))
    } else if (entrada.isFile() && entrada.name.endsWith('.json')) {
      encontrados.push(path.relative(raiz, completo).split(path.sep).join('/'))
    }
  }
  return encontrados.sort((a, b) => (a < b ? -1 : a > b ? 1 : 0))
}

function minificarJson(conteudo: string): string {
  try {
    return JSON.stringify(JSON.parse(conteudo))
  } catch {
    // Mantém o texto original se houver comentários/vírgulas de JSONC (o leitor C# aceita).
    return conteudo
  }
}

/** Lê a pasta de definições (local se pedida e disponível; senão a base) e devolve o pacote JSON. */
export function empacotarDefinicoes(pastaDados: string, usarLocais = false): PacoteDefinicoes {
  const pastaLocal = path.join(pastaDados, 'local', 'definicoes')
  const caminhosLocais = usarLocais ? listarJson(pastaLocal) : []
  const usandoDadosLocais = caminhosLocais.length > 0
  const pasta = usandoDadosLocais ? pastaLocal : path.join(pastaDados, 'definicoes')
  const caminhos = usandoDadosLocais ? caminhosLocais : listarJson(pasta)

  const arquivos: Record<string, string> = {}
  for (const relativo of caminhos) {
    const bruto = readFileSync(path.join(pasta, relativo), 'utf8')
    arquivos[relativo] = minificarJson(bruto)
  }

  return { arquivos, json: JSON.stringify(arquivos), usandoDadosLocais }
}
