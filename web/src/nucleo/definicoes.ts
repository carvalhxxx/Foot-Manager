// As definições do jogo são servidas como arquivo estático (`definicoes.json`), fora do bundle JS,
// gerado em tempo de build/dev a partir de `dados/definicoes` (ou `dados/local/definicoes` no modo local).
// O texto JSON já está no formato esperado pelo núcleo C# (`ApiJson.CarregarDefinicoes`), evitando
// parse e reserialização no navegador.

/** Busca o pacote JSON das definições do jogo base (em paralelo com o carregamento do runtime .NET). */
export async function carregarDefinicoesBase(buscar: typeof fetch = fetch): Promise<string> {
  const url = `${import.meta.env.BASE_URL}definicoes.json`
  const resposta = await buscar(url)
  if (!resposta.ok) {
    throw new Error(`Não foi possível carregar as definições do jogo (${resposta.status}).`)
  }
  return resposta.text()
}
