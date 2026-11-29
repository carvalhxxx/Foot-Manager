// Todos os textos da interface ficam aqui (preparado para tradução no futuro).
// Nada de texto fixo nos componentes.

import type { EventoPartida } from './nucleo/contrato'

export const textos = {
  nomeDoJogo: 'Foot Manager BR',
  menu: {
    navegacao: 'Menu do jogo',
    elenco: 'Elenco',
    tatica: 'Tática',
    partida: 'Partida',
    classificacao: 'Classificação',
    financas: 'Finanças',
    mercado: 'Mercado',
  },
  financas: {
    titulo: 'Finanças',
    caixa: 'Caixa',
    resultado: 'Resultado da temporada',
    folha: 'Folha salarial (mês)',
    receitasFixas: 'Receitas por temporada',
    tv: 'Cota de TV',
    patrocinio: 'Patrocínio',
    extrato: 'Extrato da temporada',
    semLancamentos: 'Nenhum lançamento ainda nesta temporada.',
    ingresso: 'Preço do ingresso',
    sugerido: (preco: string) => `Sugerido: ${preco}`,
    usarSugerido: 'Usar o sugerido',
    aplicar: 'Aplicar',
    dicaIngresso: 'Ingresso caro dá mais renda por torcedor, mas menos público. Boa fase e adversário grande lotam mais.',
    ultimoJogo: (publico: string, capacidade: string, renda: string) => `Último jogo em casa: ${publico} de ${capacidade} lugares, renda de ${renda}.`,
    categorias: {
      Bilheteria: 'Bilheteria',
      CotaDeTv: 'Cota de TV',
      Patrocinio: 'Patrocínio',
      Premiacao: 'Premiação',
      VendaDeJogadores: 'Venda de jogadores',
      Salarios: 'Salários',
      CompraDeJogadores: 'Compra de jogadores',
      Rescisoes: 'Rescisões',
      CustosOperacionais: 'Custos operacionais',
      Infraestrutura: 'Infraestrutura',
    } as Record<string, string>,
    estrutura: {
      titulo: 'Estrutura e Treino',
      estadio: (capacidade: string) => `Estádio: ${capacidade} lugares`,
      ampliar: (custo: string) => `Ampliar (+5.000) · ${custo}`,
      estadioMaximo: 'Estádio na capacidade máxima.',
      ct: (nivel: number) => `CT e Base: nível ${nivel} de 5`,
      melhorarCt: (custo: string) => `Melhorar CT · ${custo}`,
      ctMaximo: 'CT no nível máximo.',
      dicaCt: 'Cada nível do CT acelera a recuperação física e melhora as revelações da base.',
      treino: 'Foco de treino',
      focos: {
        Equilibrado: 'Equilibrado',
        Fisico: 'Físico (+recuperação)',
        Ataque: 'Ataque',
        Defesa: 'Defesa',
      } as Record<string, string>,
    },
  },
  tema: {
    alternarParaEscuro: 'Tema escuro',
    alternarParaClaro: 'Tema claro',
  },
  carregando: 'Carregando o núcleo do jogo…',
  simulando: 'Simulando a rodada…',
  erro: {
    titulo: 'Não foi possível iniciar o jogo',
    tentarDeNovo: 'Tentar de novo',
    inesperado: 'Erro inesperado ao carregar o núcleo.',
  },
  avancar: {
    rodada: 'Jogar rodada',
    voltarAoJogo: 'Voltar ao jogo',
    simularRapido: 'Simular rápido',
    atalho: 'Espaço',
    encerrarTemporada: 'Encerrar temporada',
  },
  aoVivo: {
    menu: 'Ao vivo',
    intervalo: 'Intervalo',
    encerrado: 'Encerrado',
    continuar: 'Continuar',
    pausar: 'Pausar',
    velocidade: 'Velocidade',
    velocidades: { normal: '1×', rapida: '3×', turbo: '10×' } as Record<string, string>,
    pularParaOFim: 'Pular para o fim',
    verResumo: 'Ver resumo da rodada',
    narracao: 'Narração',
    meuTime: 'Seu time',
    semJogoMeu: 'Seu time não joga nesta rodada. Acompanhe os outros jogos.',
    placarDaRodada: 'Placar da rodada',
    substituicao: 'Substituição',
    sai: 'Sai',
    entra: 'Entra',
    substituir: 'Substituir',
    escolha: 'Escolha…',
    restantes: (n: number) => `${n} ${n === 1 ? 'substituição restante' : 'substituições restantes'}`,
    semSubstituicoes: 'Sem substituições restantes.',
    vaga: (nome: string) => `${nome} (lesionado, saiu)`,
    pausas: {
      intervalo: 'Intervalo! Faça seus ajustes e continue quando quiser.',
      lesao: '🚑 Um jogador seu se machucou. Faça a substituição para não ficar com um a menos.',
      expulsao: '🟥 Seu time teve um jogador expulso. Que tal reorganizar o time?',
      penaltis: '⚽ Empate! Disputa de pênaltis: confirme ou ajuste a ordem dos batedores.',
      fim: 'Fim de jogo!',
    } as Record<string, string>,
    penaltis: {
      titulo: 'Disputa de pênaltis',
      modalTitulo: 'Escolha a ordem dos batedores',
      modalSubtitulo: 'Os 5 primeiros batem a série inicial; se empatar, a lista segue nas alternadas.',
      ordem: '#',
      pos: 'Pos',
      jogador: 'Jogador',
      finalizacao: 'Fin',
      condicao: 'Físico',
      subir: (nome: string) => `Subir ${nome} na ordem`,
      descer: (nome: string) => `Descer ${nome} na ordem`,
      bater: 'Iniciar cobranças',
      gol: (jogador: string) => `⚽ ${jogador} converte!`,
      errou: (jogador: string) => `✖ ${jogador} desperdiça!`,
    },
    agregado: (m: number, v: number) => `Agregado: ${m} × ${v}`,
  },
  saves: {
    titulo: 'Suas carreiras',
    subtitulo: 'O jogo salva sozinho depois de cada rodada, aqui no seu navegador.',
    continuar: 'Continuar',
    apagar: 'Apagar',
    confirmarApagar: 'Confirmar exclusão',
    novoJogo: 'Novo jogo',
    importar: 'Importar save',
    exportar: 'Exportar save',
    menuInicial: 'Menu inicial',
    resumo: (ano: number, divisao: string, rodada: number) => `${ano} · ${divisao} · rodada ${rodada}`,
    salvoEm: (quando: string) => `Salvo ${quando}`,
    erroAoSalvar: 'Não foi possível salvar neste navegador. Exporte o save para não perder o progresso.',
    erroAoImportar: 'Não foi possível abrir este arquivo.',
    semArmazenamento: 'Este navegador não permite guardar dados: exporte o save para continuar depois.',
    nomeDoArquivo: (clube: string, ano: number, rodada: number) =>
      `foot-manager-${clube}-${ano}-rodada-${rodada}.json`,
  },
  escolher: {
    titulo: 'Escolha seu clube',
    subtitulo: 'Clubes grandes têm elenco forte e cobrança alta. Os pequenos são um desafio de verdade.',
    forca: 'Força',
    torcida: 'Torcida',
    comecar: (nome: string) => `Assumir o ${nome}`,
    comoJogar: 'Como jogar',
    dicas: [
      'Escale o time em Tática (ou deixe no automático) e jogue a rodada ao vivo ou no modo rápido. Atalho: Espaço.',
      'De olho no caixa: salários saem a cada rodada. Ingresso, vendas e premiação ajudam a pagar a conta.',
      'Nas janelas de transferência, reforce o time no Mercado. Renove no Elenco quem está no último ano de contrato.',
    ],
  },
  inicio: {
    temporada: (ano: number) => `Temporada ${ano}`,
    rodada: (atual: number, total: number) => `Rodada ${atual} de ${total}`,
    proximoJogo: 'Próximo jogo',
    forcaAdversario: (forca: string) => `Força do adversário: ${forca}`,
    rodadaLabel: 'Rodada',
    caixa: 'Caixa',
    emCasa: 'em casa',
    fora: 'fora',
    contra: 'contra',
    posicao: 'Posição',
    pontos: (p: number) => `${p} pontos`,
    ultimos: 'Últimos resultados',
    semJogos: 'Nenhum jogo disputado ainda.',
    ajustes: 'Ajustes na escalação para o próximo jogo',
    fimDaTemporada: 'A temporada acabou! Encerre-a para ver o resumo e começar a próxima.',
    semJogoAgora: 'Sua divisão já terminou. Faltam as rodadas do playoff de acesso: jogue-as para fechar a temporada.',
    janelaAberta: 'A janela de transferências está aberta: veja o Mercado.',
    contratosAcabando: (n: number) =>
      `${n} ${n === 1 ? 'jogador está' : 'jogadores estão'} no último ano de contrato: renove no Elenco ou ${n === 1 ? 'ele sai' : 'eles saem'} de graça no fim da temporada.`,
    vitoria: 'V',
    empate: 'E',
    derrota: 'D',
  },
  elenco: {
    titulo: 'Elenco',
    pos: 'Pos',
    nome: 'Nome',
    idade: 'Idade',
    forca: 'Força',
    condicao: 'Físico',
    moral: 'Moral',
    jogos: 'J',
    gols: 'G',
    salario: 'Salário',
    contrato: 'Contrato',
    situacao: 'Situação',
    estrela: 'Destaque',
    lesionado: (n: number) => `Lesionado (${n} ${n === 1 ? 'rodada' : 'rodadas'})`,
    suspenso: 'Suspenso',
    pendurado: (n: number) => `${n} amarelos`,
    disponivel: 'Disponível',
    valor: 'Valor',
    ultimoAno: 'Último ano',
    detalhes: (nome: string) => `Ver contrato de ${nome}`,
    contratoAte: (ano: number) => `Contrato até ${ano}`,
    salarioAtual: (salario: string) => `Salário: ${salario} por mês`,
    valorDeMercado: (valor: string) => `Valor de mercado: ${valor}`,
    renovar: 'Renovar',
    pedido: (salario: string) => `Para renovar, pede ${salario} por mês.`,
    anos: 'Duração',
    opcaoAnos: (n: number) => `${n} ${n === 1 ? 'ano' : 'anos'}`,
    semRenovacao: 'Sem renovação, ele sai de graça no fim da temporada.',
    dispensar: 'Dispensar',
    custoDispensa: (valor: string) => `Dispensar custa ${valor} de rescisão (3 salários).`,
    confirmarDispensa: (nome: string) => `Confirmar dispensa de ${nome}`,
    cancelar: 'Cancelar',
    fechar: 'Fechar',
    verPropostas: 'Ver propostas',
    proposta: (clube: string, valor: string) => `O ${clube} oferece ${valor}.`,
    semProposta: 'Nenhum clube quer contratá-lo agora.',
    janelaFechada: 'A janela de transferências está fechada.',
    vender: (valor: string) => `Vender por ${valor}`,
  },
  mercado: {
    titulo: 'Mercado',
    janelaAberta: 'Janela aberta: compre de outros clubes ou contrate agentes livres.',
    janelaFechada: 'Janela fechada: só agentes livres podem ser contratados agora.',
    caixa: (valor: string) => `Caixa: ${valor}`,
    posicao: 'Posição',
    todas: 'Todas',
    forcaMinima: 'Força mínima',
    precoMaximo: 'Preço máximo (R$)',
    apenasLivres: 'Só agentes livres',
    buscar: 'Buscar',
    clube: 'Clube',
    livre: 'Livre',
    preco: 'Preço',
    salario: 'Salário',
    nenhum: 'Nenhum jogador encontrado com esses filtros.',
    negociar: (nome: string) => `Negociar ${nome}`,
    proposta: (nome: string, clube: string, preco: string) => `Comprar ${nome} do ${clube} por ${preco}.`,
    propostaLivre: (nome: string) => `Contratar ${nome}, agente livre, sem custo de transferência.`,
    contrato: (salario: string, anos: number) => `Salário de ${salario} por mês, contrato de ${anos} ${anos === 1 ? 'ano' : 'anos'}.`,
    confirmar: 'Confirmar contratação',
    cancelar: 'Cancelar',
    contratado: (nome: string) => `${nome} foi contratado!`,
  },
  tatica: {
    titulo: 'Tática',
    formacao: 'Formação',
    mentalidade: 'Mentalidade',
    titulares: 'Titulares',
    reservas: 'Reservas',
    automatica: 'Escalação automática',
    dicaArrastar: 'Arraste um jogador para outra vaga, ou toque em um e depois no outro para trocar.',
    escolhaDestino: 'Agora toque onde ele deve ir (toque de novo nele para cancelar).',
    titularNaPosicao: (nome: string, posicao: string) => `${nome}, titular na posição ${posicao}`,
    noBanco: (nome: string) => `${nome}, no banco`,
    vagaNoBanco: (n: number) => `Vaga ${n} no banco`,
    foraDoTime: 'Fora do time',
    estilo: 'Estilo de jogo',
    marcacao: 'Marcação',
    marcacoes: { Leve: 'Leve', Normal: 'Normal', Forte: 'Forte' } as Record<string, string>,
    concentracao: 'Concentrar ataques',
    concentracoes: { Variado: 'Variado', Esquerda: 'Pela esquerda', Meio: 'Pelo meio', Direita: 'Pela direita' } as Record<string, string>,
    dicaMarcacao: 'Forte: o rival finaliza menos, mas seu time faz mais faltas, leva mais cartões e cansa mais.',
    dicaConcentracao: 'Ataque pelo lado em que seus jogadores são melhores que a defesa rival.',
    funcoes: 'Capitão e bola parada',
    capitao: 'Capitão',
    capitaoAutomatico: (nome: string) => `${nome} (automático)`,
    cobrador: 'Cobrador de faltas',
    semCobrador: 'Nenhum fixo: bate quem estiver na jogada.',
    sugestao: (nomes: string) => `Melhores para bater: ${nomes}.`,
    fazerCapitao: (nome: string) => `Fazer ${nome} capitão`,
    fazerCobrador: (nome: string) => `${nome} bate as faltas`,
    capitaoAuto: 'Capitão automático',
    tirarCobrador: 'Sem cobrador fixo',
    seloCapitao: 'Capitão',
    seloCobrador: 'Cobrador de faltas',
    foraDoTimeJogador: (nome: string) => `${nome}, fora do time`,
    improvisado: 'Improvisado',
    forcaNaPosicao: 'Força na posição',
    mentalidades: {
      MuitoDefensiva: 'Muito defensiva',
      Defensiva: 'Defensiva',
      Equilibrada: 'Equilibrada',
      Ofensiva: 'Ofensiva',
      MuitoOfensiva: 'Muito ofensiva',
    } as Record<string, string>,
  },
  partida: {
    mercado: 'Mercado da rodada',
    transferencia: (jogador: string, de: string, para: string) => `${jogador}: ${de} → ${para}`,
    agenteLivre: 'livre',
    semPartida: 'Nenhuma partida jogada ainda. Avance a rodada para jogar.',
    semJogoMeu: 'Seu time não jogou nesta rodada.',
    rodada: (n: number) => `Rodada ${n}`,
    posse: 'Posse de bola',
    finalizacoes: 'Finalizações',
    noAlvo: 'No alvo',
    escanteios: 'Escanteios',
    faltas: 'Faltas',
    amarelos: 'Amarelos',
    vermelhos: 'Vermelhos',
    lances: 'Lances',
    todosOsLances: 'Mostrar todos os lances',
    outrosJogos: 'Outros jogos da rodada',
  },
  copa: {
    titulo: 'Copa do Brasil',
    fases: {
      PrimeiraFase: '1ª fase',
      SegundaFase: '2ª fase',
      Oitavas: 'Oitavas de final',
      Quartas: 'Quartas de final',
      Semifinal: 'Semifinal',
      Final: 'Final',
    } as Record<string, string>,
    regra:
      'Mata-mata com os 60 clubes. 1ª fase em jogo único, na casa do clube de divisão mais baixa; da 2ª fase à final, ida e volta. Empate no agregado vai para os pênaltis (gol fora não conta). Os jogos são no meio de semana.',
    cabecas: (nomes: string) => `Entram direto na 2ª fase: ${nomes}.`,
    datas: (ida: number, volta?: number) =>
      volta === undefined ? `Depois da rodada ${ida}` : `Ida depois da rodada ${ida} · volta depois da rodada ${volta}`,
    agregado: 'Agregado',
    penaltis: (a: number, b: number) => `pên. ${a} × ${b}`,
    campeao: (nome: string) => `Campeão: ${nome}`,
    proximo: (fase: string, perna: number, rodada: number) => `${fase}${perna === 2 ? ' (volta)' : ''} · depois da rodada ${rodada}`,
    eliminado: (fase: string) => `Eliminado na ${fase}`,
    souCampeao: 'Campeão da Copa do Brasil!',
    meioDeSemana: 'Copa do Brasil · meio de semana',
    classificou: 'Classificado para a próxima fase!',
    caiu: 'Eliminado da Copa.',
    venceuACopa: 'Campeão da Copa do Brasil!',
    penaltisDisputa: (m: number, v: number) => `Pênaltis: ${m} × ${v}`,
    outrosJogos: 'Outros jogos da Copa',
    aguardandoSorteio: 'Aguardando o sorteio da próxima fase.',
    aba: 'Copa do Brasil',
    fimCampeao: (campeao: string, vice: string) => `Copa do Brasil: ${campeao} campeão, ${vice} vice.`,
  },
  continentais: {
    aba: 'Continentais',
    fimLibertadores: (campeao: string) => `🏆 Libertadores: ${campeao} campeão.`,
    fimSulAmericana: (campeao: string) => `🏆 Sul-Americana: ${campeao} campeão.`,
    vagasTitulo: (ano: number) => `Classificados para ${ano}`,
    libertadoresGrupos: 'Libertadores (grupos)',
    libertadoresPreliminar: 'Libertadores (preliminar)',
    sulAmericana: 'Sul-Americana',
  },
  diretoria: {
    meta: 'Meta',
    confianca: 'Confiança',
    metaCumprida: '✓ Meta da diretoria cumprida!',
    metaNaoCumprida: '✖ Meta da diretoria não atingida.',
    propostasFim: 'Propostas de outros clubes',
    assumir: 'Assumir clube',
    historico: 'Histórico da carreira',
    demitidoTitulo: 'Você foi demitido',
    demitidoTexto: (clube: string) =>
      `A diretoria do ${clube} perdeu a confiança no seu trabalho. Escolha uma das propostas abaixo para continuar sua carreira:`,
    propostasRecebidas: 'Propostas pelos seus jogadores',
    aceitarOferta: 'Aceitar',
    pedirMais: 'Pedir +20%',
    recusarOferta: 'Recusar',
  },
  baseOlheiro: {
    baseTitulo: 'Categorias de Base (opcional)',
    baseDica: 'A base evolui sozinha conforme o nível do CT. Promova quem quiser para o elenco profissional.',
    promover: 'Promover',
    potencial: 'Potencial',
    olheirosTitulo: 'Olheiros pelo mundo',
    olheirosDica: 'Envie um olheiro para descobrir 3 jogadores exclusivos (volta em 3 rodadas).',
    regiao: 'Região',
    perfil: 'Perfil',
    enviar: 'Enviar olheiro',
    emMissao: (regiao: string, perfil: string, rodadas: number) =>
      `Olheiro em ${regiao} (${perfil}) — volta em ${rodadas} ${rodadas === 1 ? 'rodada' : 'rodadas'}.`,
    contratar: 'Contratar',
    descartar: 'Descartar',
    regioes: {
      BrasilInterior: 'Brasil · Interior (R$ 400 mil)',
      AmericaDoSul: 'América do Sul (R$ 1 mi)',
      Africa: 'África (R$ 1,2 mi)',
      Europa: 'Europa (R$ 2,5 mi)',
    } as Record<string, string>,
    perfis: {
      Jovem: 'Jovem promessa (17–21)',
      Pronto: 'Jogador pronto (22–31)',
    } as Record<string, string>,
  },
  estaduais: {
    titulo: 'Estaduais',
    aba: 'Estaduais',
    datas: (atual: number, total: number) => `Estaduais: data ${atual} de ${total}`,
    data: (n: number) => `Estaduais · data ${n}`,
    antesDoBrasileirao: 'Os estaduais vêm antes da 1ª rodada do Brasileirão.',
    semJogoNaData: 'Seu clube não joga nesta data. Jogue a data para seguir com os estaduais.',
    semEstadual: 'Seu clube não disputa estadual. Jogue as datas para chegar ao Brasileirão.',
    proximo: (etapa: string, perna: number, data: number) => `${etapa}${perna === 2 ? ' (volta)' : ''} · data ${data}`,
    situacao: {
      eliminado: 'Eliminado no mata-mata.',
      'nao-classificado': 'Não se classificou para o mata-mata.',
      campeao: 'Campeão estadual!',
      'campeao-copa': 'Campeão da copa paralela!',
      'grupo-rebaixamento': 'Disputando o grupo do rebaixamento.',
      rebaixado: 'Rebaixado no estadual (informativo).',
      encerrado: 'Estadual encerrado.',
      vivo: 'Aguardando a próxima etapa.',
    } as Record<string, string>,
    zonaClassificacao: (n: number, segundaFase: boolean) => `Os ${n} primeiros vão ${segundaFase ? 'à segunda fase' : 'ao mata-mata'}`,
    zonaRebaixamento: (n: number) => (n === 1 ? 'O último da campanha cai (informativo)' : `Os ${n} últimos da campanha caem (informativo)`),
    zonaGrupoRebaixamento: (n: number) => `Os ${n} últimos de cada grupo vão ao grupo do rebaixamento (informativo)`,
    campeaoDaCopa: (copa: string, nome: string) => `${copa}: ${nome}`,
    repescagem: (nomes: string) => `Repescagem: ${nomes}`,
    campeao: (nome: string) => `Campeão: ${nome}`,
    vice: (nome: string) => `Vice: ${nome}`,
    rebaixados: (nomes: string) => `Rebaixados: ${nomes}`,
    escolher: 'Estadual',
    semEstaduais: 'Nenhum estadual nesta temporada.',
    outrosJogos: 'Jogos dos estaduais',
    penaltisDisputa: (m: number, v: number) => `Pênaltis: ${m} × ${v}`,
  },
  classificacao: {
    titulo: 'Classificação',
    clube: 'Clube',
    pontos: 'P',
    jogos: 'J',
    vitorias: 'V',
    empates: 'E',
    derrotas: 'D',
    golsPro: 'GP',
    golsContra: 'GC',
    saldo: 'SG',
    artilharia: 'Artilharia',
    gols: 'Gols',
    regrasELegenda: 'Regras e legenda',
    zonas: {
      Libertadores: 'Taça Libertadores',
      LibertadoresQualificacao: 'Taça Libertadores (fase preliminar)',
      SulAmericana: 'Copa Sul-Americana',
      Acesso: 'Acesso direto',
      Playoff: 'Playoff de acesso',
      Rebaixamento: 'Rebaixamento',
    } as Record<string, string>,
    faixa: (de: number, ate: number) => (de === ate ? `${de}º` : `${de}º ao ${ate}º`),
    desempate: 'No caso de duas (ou mais) equipes terem o mesmo número de pontos, aplicam-se as seguintes regras:',
    criterios: {
      Vitorias: 'Número de vitórias',
      Saldo: 'Saldo de gols',
      GolsPro: 'Gols marcados',
      ConfrontoDireto: 'Confronto direto (entre duas equipes)',
      Vermelhos: 'Menos cartões vermelhos',
      Amarelos: 'Menos cartões amarelos',
      Sorteio: 'Sorteio',
    } as Record<string, string>,
    continentaisEmBreve: 'As competições continentais ainda não são disputadas: por enquanto as vagas só aparecem na tabela.',
    legendaAcesso: 'Acesso',
    legendaAcessoDireto: 'Acesso direto',
    legendaPlayoff: 'Playoff de acesso',
    playoff: 'Playoff de acesso',
    regraPlayoff: (diretas: number, inicio: number, fim: number) =>
      `${diretas} sobem direto. Do ${inicio}º ao ${fim}º: ida e volta, o melhor colocado decide em casa; empate no agregado classifica o melhor colocado.`,
    ida: 'Ida',
    volta: 'Volta',
    aguardando: 'Começa depois da última rodada.',
    classificado: (nome: string) => `${nome} sobe!`,
    legendaRebaixamento: 'Rebaixamento',
    legendaCampeao: 'Campeão',
  },
  fim: {
    titulo: (ano: number) => `Fim da temporada ${ano}`,
    suaCampanha: (posicao: number, divisao: string) => `Seu time terminou em ${posicao}º na ${divisao}.`,
    conquistouTitulo: '🏆 Campeão!',
    acesso: '⬆️ Acesso conquistado!',
    rebaixamento: '⬇️ Rebaixado.',
    campeao: 'Campeão',
    sobem: 'Sobem',
    descem: 'Descem',
    artilheiro: 'Artilheiro',
    resultadoFinanceiro: (valor: string) => `Resultado financeiro da temporada: ${valor}.`,
    viradaDeAno: (aposentados: number, revelacoes: number) =>
      `${aposentados} jogadores se aposentaram e ${revelacoes} jovens subiram da base.`,
    comecar: (ano: number) => `Começar a temporada ${ano}`,
  },
} as const

/** Descrição curta de um evento da partida (a narração completa chega na E7). */
export function descreverEvento(e: EventoPartida, nomeDoTime: (equipe: EventoPartida['equipe']) => string): string {
  const time = nomeDoTime(e.equipe)
  switch (e.tipo) {
    case 'InicioDeJogo':
      return 'Começa o jogo!'
    case 'Intervalo':
      return 'Fim do primeiro tempo.'
    case 'FimDeJogo':
      return 'Fim de jogo!'
    case 'Gol':
      return `⚽ GOL do ${time}! ${e.jogador ?? ''}${e.origem === 'Escanteio' ? ', de cabeça após escanteio' : e.origem === 'Falta' ? ', de falta' : ''}.`
    case 'FinalizacaoDefendida':
      return `${e.jogador} finaliza e ${e.outroJogador ?? 'o goleiro'} defende.`
    case 'FinalizacaoNaTrave':
      return `${e.jogador} acerta a trave!`
    case 'FinalizacaoNoTravessao':
      return `${e.jogador} carimba o travessão!`
    case 'FinalizacaoPorCima':
      return `${e.jogador} chuta por cima.`
    case 'FinalizacaoParaFora':
      return `${e.jogador} finaliza para fora.`
    case 'Escanteio':
      return `Escanteio para o ${time}.`
    case 'Falta':
      return `Falta de ${e.jogador}.`
    case 'CartaoAmarelo':
      return `🟨 Amarelo para ${e.jogador} (${time}).`
    case 'CartaoVermelho':
      return `🟥 Expulso! ${e.jogador} (${time}).`
    case 'Lesao':
      return `🚑 ${e.jogador} (${time}) se machuca e sai.`
    case 'Substituicao':
      return `🔁 ${time}: sai ${e.jogador}, entra ${e.outroJogador}.`
    case 'TrocaDeMentalidade':
      return `${time} muda a postura: ${textos.tatica.mentalidades[e.detalhe ?? ''] ?? e.detalhe}.`
    case 'TrocaDeFormacao':
      return `${time} muda para o ${e.detalhe}.`
    case 'TrocaDeEstilo':
      return `${time} muda o estilo: ${descreverEstilo(e.detalhe)}.`
    default:
      return e.tipo
  }
}

/** Eventos que aparecem no resumo da partida (os demais só com "todos os lances"). */
export const eventosImportantes = new Set([
  'InicioDeJogo',
  'Intervalo',
  'FimDeJogo',
  'Gol',
  'CartaoAmarelo',
  'CartaoVermelho',
  'Lesao',
  'Substituicao',
  'FinalizacaoNaTrave',
  'FinalizacaoNoTravessao',
])

export function minutoDoEvento(e: EventoPartida): string {
  return e.acrescimo > 0 ? `${e.minuto}+${e.acrescimo}'` : `${e.minuto}'`
}

export const formatoDinheiro = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
  maximumFractionDigits: 0,
})

/** "Forte/Esquerda" → "marcação forte, ataques pela esquerda". */
export function descreverEstilo(detalhe: string | undefined): string {
  const [marcacao = '', concentracao = ''] = (detalhe ?? '').split('/')
  const m = (textos.tatica.marcacoes[marcacao] ?? marcacao).toLowerCase()
  const c = (textos.tatica.concentracoes[concentracao] ?? concentracao).toLowerCase()
  return `marcação ${m}, ataques ${c === 'variado' ? 'variados' : c}`
}
