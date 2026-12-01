// Sintetizador leve via Web Audio API para sons de estádio (grito de torcida e apito).
// Sem arquivos externos; falha silenciosamente em ambientes sem áudio (ex.: testes jsdom).

const CHAVE_SOM = 'est2026-som-ativo'

let ctxCompartilhado: AudioContext | undefined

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
    if (!ctxCompartilhado || ctxCompartilhado.state === 'closed') {
      ctxCompartilhado = new Ctx()
    }
    if (ctxCompartilhado.state === 'suspended') {
      void ctxCompartilhado.resume()
    }
    return ctxCompartilhado
  } catch {
    return undefined
  }
}

/** Cria um buffer de ruído rosa (mais natural que ruído branco para simular multidão). */
function criarRuidoRosa(ctx: AudioContext, duracaoSeg: number): AudioBuffer {
  const tamanho = Math.floor(ctx.sampleRate * duracaoSeg)
  const buffer = ctx.createBuffer(1, tamanho, ctx.sampleRate)
  const dados = buffer.getChannelData(0)
  let b0 = 0
  let b1 = 0
  let b2 = 0
  let b3 = 0
  let b4 = 0
  let b5 = 0
  let b6 = 0
  for (let i = 0; i < tamanho; i++) {
    const branco = Math.random() * 2 - 1
    b0 = 0.99886 * b0 + branco * 0.0555179
    b1 = 0.99332 * b1 + branco * 0.0750759
    b2 = 0.96900 * b2 + branco * 0.1538520
    b3 = 0.86650 * b3 + branco * 0.3104856
    b4 = 0.55000 * b4 + branco * 0.5329522
    b5 = -0.7616 * b5 - branco * 0.0168980
    dados[i] = (b0 + b1 + b2 + b3 + b4 + b5 + b6 + branco * 0.5362) * 0.11
    b6 = branco * 0.115926
  }
  return buffer
}

/** Apito de árbitro com trinado clássico (para fim da partida do seu time). */
export function tocarApito(): void {
  if (!lerSomAtivo()) return
  const ctx = contextoAudio()
  if (!ctx) return
  try {
    const agora = ctx.currentTime
    const osc = ctx.createOscillator()
    const trinado = ctx.createOscillator()
    const ganhoTrinado = ctx.createGain()
    const ganho = ctx.createGain()

    osc.type = 'sine'
    osc.frequency.setValueAtTime(2850, agora)
    osc.frequency.exponentialRampToValueAtTime(2650, agora + 0.32)

    // Trinado da bolinha do apito (~30 Hz)
    trinado.type = 'sine'
    trinado.frequency.setValueAtTime(30, agora)
    ganhoTrinado.gain.setValueAtTime(95, agora)
    trinado.connect(ganhoTrinado)
    ganhoTrinado.connect(osc.frequency)

    ganho.gain.setValueAtTime(0.001, agora)
    ganho.gain.linearRampToValueAtTime(0.075, agora + 0.03)
    ganho.gain.setValueAtTime(0.07, agora + 0.24)
    ganho.gain.exponentialRampToValueAtTime(0.001, agora + 0.35)

    osc.connect(ganho)
    ganho.connect(ctx.destination)
    osc.start(agora)
    trinado.start(agora)
    osc.stop(agora + 0.36)
    trinado.stop(agora + 0.36)
  } catch {
    // ignora bloqueio de autoplay
  }
}

/**
 * Grito de torcida de estádio:
 * - 'gol': explosão eufórica de arquibancada (formantes de "GOOOOL!" + rugido de multidão).
 * - 'contra': reação curta e grave de frustração/vaia quando o adversário marca.
 */
export function tocarSomGol(tipo: 'gol' | 'contra' = 'gol'): void {
  if (!lerSomAtivo()) return
  const ctx = contextoAudio()
  if (!ctx) return
  try {
    const agora = ctx.currentTime
    const ehMeuGol = tipo === 'gol'
    const duracao = ehMeuGol ? 1.85 : 0.95

    const fonte = ctx.createBufferSource()
    fonte.buffer = criarRuidoRosa(ctx, duracao)

    // Formantes vocais de multidão em estádio
    const formantes = ehMeuGol
      ? [
          { freq: 480, q: 2.2, ganho: 0.75 },
          { freq: 960, q: 2.8, ganho: 0.65 },
          { freq: 1950, q: 2.0, ganho: 0.45 },
        ]
      : [
          { freq: 310, q: 2.5, ganho: 0.55 },
          { freq: 620, q: 2.8, ganho: 0.35 },
        ]

    const master = ctx.createGain()
    master.gain.setValueAtTime(0.001, agora)
    if (ehMeuGol) {
      // Explosão da torcida ("GOOOOL!") com pico forte e eco suave
      master.gain.linearRampToValueAtTime(0.32, agora + 0.09)
      master.gain.linearRampToValueAtTime(0.38, agora + 0.45)
      master.gain.exponentialRampToValueAtTime(0.16, agora + 1.15)
      master.gain.exponentialRampToValueAtTime(0.001, agora + duracao)
    } else {
      master.gain.linearRampToValueAtTime(0.16, agora + 0.08)
      master.gain.exponentialRampToValueAtTime(0.001, agora + duracao)
    }

    // Leve ondulação orgânica de arquibancada
    const lfo = ctx.createOscillator()
    const lfoGanho = ctx.createGain()
    lfo.frequency.setValueAtTime(ehMeuGol ? 6.5 : 4.0, agora)
    lfoGanho.gain.setValueAtTime(ehMeuGol ? 0.05 : 0.02, agora)
    lfo.connect(lfoGanho)
    lfoGanho.connect(master.gain)

    for (const f of formantes) {
      const filtro = ctx.createBiquadFilter()
      filtro.type = 'bandpass'
      filtro.frequency.setValueAtTime(f.freq, agora)
      if (ehMeuGol) {
        // Sobe levemente o tom no pico da comemoração
        filtro.frequency.linearRampToValueAtTime(f.freq * 1.12, agora + 0.35)
        filtro.frequency.linearRampToValueAtTime(f.freq * 0.96, agora + duracao)
      }
      filtro.Q.setValueAtTime(f.q, agora)

      const g = ctx.createGain()
      g.gain.setValueAtTime(f.ganho, agora)

      fonte.connect(filtro)
      filtro.connect(g)
      g.connect(master)
    }

    master.connect(ctx.destination)
    fonte.start(agora)
    lfo.start(agora)
    fonte.stop(agora + duracao)
    lfo.stop(agora + duracao)
  } catch {
    // ignora bloqueio de autoplay
  }
}
