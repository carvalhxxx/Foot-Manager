import path from 'node:path'
import { fileURLToPath } from 'node:url'
import react from '@vitejs/plugin-react'
import { loadEnv, type Plugin } from 'vite'
import { defineConfig } from 'vitest/config'
import { empacotarDefinicoes } from './scripts/empacotar-definicoes.ts'

const ARQUIVO_DEFINICOES = 'definicoes.json'
const PASTA_WEB = path.dirname(fileURLToPath(import.meta.url))
const PASTA_DADOS = path.resolve(PASTA_WEB, '..', 'dados')

/**
 * Serve e emite as definições do jogo como um arquivo estático `definicoes.json`, fora do bundle JS.
 * Em dev lê do disco a cada requisição (mudanças em `dados/` refletem ao recarregar); no build emite o asset.
 */
function pluginDefinicoes(base: string, usarLocais: boolean): Plugin {
  const rotaComBase = `${base.endsWith('/') ? base : `${base}/`}${ARQUIVO_DEFINICOES}`

  return {
    name: 'foot-manager-definicoes',
    configureServer(servidor) {
      servidor.middlewares.use((req, res, next) => {
        const caminho = req.url?.split('?')[0]
        if (req.method !== 'GET' || (caminho !== rotaComBase && caminho !== `/${ARQUIVO_DEFINICOES}`)) {
          next()
          return
        }

        const { json } = empacotarDefinicoes(PASTA_DADOS, usarLocais)
        res.setHeader('Content-Type', 'application/json; charset=utf-8')
        res.setHeader('Cache-Control', 'no-cache')
        res.end(json)
      })
    },
    generateBundle() {
      const { json } = empacotarDefinicoes(PASTA_DADOS, usarLocais)
      this.emitFile({
        type: 'asset',
        fileName: ARQUIVO_DEFINICOES,
        source: json,
      })
    },
  }
}

export default defineConfig(({ mode }) => {
  // No GitHub Pages o site fica em /<repositório>/; o CI define BASE_PATH.
  const base = process.env.BASE_PATH ?? '/'
  const env = loadEnv(mode, PASTA_WEB, 'VITE_')
  const usarLocais = env.VITE_DADOS_LOCAIS === '1'

  return {
    base,
    plugins: [react(), pluginDefinicoes(base, usarLocais)],
    test: {
      environment: 'jsdom',
      setupFiles: ['./src/testes/preparar.ts'],
    },
  }
})
