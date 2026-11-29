import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { describe, expect, it } from 'vitest'
import { empacotarDefinicoes } from './empacotar-definicoes.ts'

const PASTA_DADOS = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..', 'dados')

describe('empacotarDefinicoes', () => {
  it('empacota manifesto, divisões, estaduais e os 138 clubes com caminhos relativos e JSON minificado', () => {
    const { arquivos, json, usandoDadosLocais } = empacotarDefinicoes(PASTA_DADOS, false)

    expect(usandoDadosLocais).toBe(false)
    expect(arquivos['manifesto.json']).toContain('"versaoFormato":1')
    expect(arquivos['divisoes.json']).toContain('"serie-a"')
    expect(Object.keys(arquivos).filter((c) => c.startsWith('clubes/'))).toHaveLength(138)
    expect(arquivos['estaduais.json']).toContain('"paulista"')
    expect(arquivos['clubes/flamengo.json']).toContain('Flamengo')
    expect(arquivos['clubes/flamengo.json']).not.toContain('\n')
    expect(JSON.parse(json)).toEqual(arquivos)
  })
})
