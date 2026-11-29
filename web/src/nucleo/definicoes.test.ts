import { describe, expect, it, vi } from 'vitest'
import { carregarDefinicoesBase } from './definicoes'

describe('carregarDefinicoesBase', () => {
  it('busca definicoes.json na base do site e devolve o texto bruto', async () => {
    const corpo = '{"manifesto.json":"{\\"versaoFormato\\":1}"}'
    const buscar = vi.fn<typeof fetch>(() => Promise.resolve(new Response(corpo, { status: 200 })))

    const texto = await carregarDefinicoesBase(buscar)

    expect(buscar).toHaveBeenCalledWith(`${import.meta.env.BASE_URL}definicoes.json`)
    expect(texto).toBe(corpo)
  })

  it('falha com mensagem clara quando o servidor responde erro', async () => {
    const buscar = vi.fn<typeof fetch>(() => Promise.resolve(new Response('erro', { status: 503 })))

    await expect(carregarDefinicoesBase(buscar)).rejects.toThrow(/503/)
  })
})
