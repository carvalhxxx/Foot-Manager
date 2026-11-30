// Sintetizador leve via Web Audio API para efeitos retrô opcionais (apito e gol).
// Sem arquivos externos; falha silenciosamente em ambientes sem áudio (ex.: testes jsdom).

const CHAVE_SOM = 'est2026-som-ativo'

export function lerSomAtivo(): boolean {
  try {
    return localStorage.getItem(CHAVE_SOM) !== '0'
  } catch {
    return true
  }
}

export function salvarSomAtivo(ativo: boolean): void {
  try {
    localStorage.setItem(CHAVE_SOM, ativo ? '1' : '0')
  } catch {
    // ignora em navegação privada
  }
}

function contextoAudio(): AudioContext | undefined {
  if (typeof window === 'undefined') return undefined
  const Ctx = window.AudioContext
  if (!Ctx) return undefined
  try {
    return new Ctx()
  } catch {
    return undefined
  }
}

export function tocarApito(): void {
  if (!lerSomAtivo()) return
  const ctx = contextoAudio()
  if (!ctx) return
  try {
    const osc = ctx.createOscillator()
    const ganho = ctx.createGain()
    osc.type = 'sine'
    osc.frequency.setValueAtTime(2600, ctx.currentTime)
    osc.frequency.exponentialRampToValueAtTime(2200, ctx.currentTime + 0.18)
    ganho.gain.setValueAtTime(0.08, ctx.currentTime)
    ganho.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + 0.22)
    osc.connect(ganho)
    ganho.connect(ctx.destination)
    osc.start()
    osc.stop(ctx.currentTime + 0.23)
  } catch {
    // ignora bloqueio de autoplay
  }
}

export function tocarSomGol(): void {
  if (!lerSomAtivo()) return
  const ctx = contextoAudio()
  if (!ctx) return
  try {
    const notas = [523.25, 659.25, 783.99]
    notas.forEach((freq, i) => {
      const osc = ctx.createOscillator()
      const ganho = ctx.createGain()
      const inicio = ctx.currentTime + i * 0.08
      osc.type = 'triangle'
      osc.frequency.setValueAtTime(freq, inicio)
      ganho.gain.setValueAtTime(0.09, inicio)
      ganho.gain.exponentialRampToValueAtTime(0.001, inicio + 0.2)
      osc.connect(ganho)
      ganho.connect(ctx.destination)
      osc.start(inicio)
      osc.stop(inicio + 0.22)
    })
  } catch {
    // ignora bloqueio de autoplay
  }
}
