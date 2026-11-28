import { describe, expect, it } from 'vitest'
import { arquivosDaBase } from './definicoes'

describe('arquivosDaBase', () => {
  it('traz manifesto, divisões, estaduais e os 138 clubes com caminhos relativos', () => {
    const arquivos = arquivosDaBase()

    expect(arquivos['manifesto.json']).toContain('"versaoFormato": 1')
    expect(arquivos['divisoes.json']).toContain('"serie-a"')
    expect(Object.keys(arquivos).filter((c) => c.startsWith('clubes/'))).toHaveLength(138)
    expect(arquivos['estaduais.json']).toContain('"paulista"')
    expect(arquivos['clubes/flamengo.json']).toContain('Flamengo')
  })
})
