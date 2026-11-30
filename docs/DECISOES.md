# Registro de decisões

Formato curto: contexto → decisão → consequência. Quando houver decisões **propostas**, elas ficam numa seção própria até serem confirmadas.

## Aceitas

### D-001 · .NET 10 LTS (2026-11-13)
- **Contexto:** o projeto pede a LTS mais recente. Em novembro de 2026, a LTS é o .NET 10; o .NET 11 é STS.
- **Decisão:** `net10.0`, SDK fixado em `global.json` (`10.0.100`, `rollForward: latestFeature`).
- **Consequência:** suporte até novembro de 2028. Migrar para o .NET 12 (próxima LTS) quando ele sair.

### D-002 · Estrutura de build centralizada (2026-11-13)
- **Decisão:** solution no formato `.slnx`; `Directory.Build.props` com nullable, `TreatWarningsAsErrors` e analisadores; versões de pacotes centralizadas em `Directory.Packages.props`.
- **Consequência:** nenhum warning entra no código. Atualizar um pacote é mudar uma linha.

### D-003 · Camadas puras (2026-11-13)
- **Contexto:** o motor e a simulação precisam ser reproduzíveis (replay, testes, multiplayer futuro).
- **Decisão:** Dominio, Motor e Simulacao não fazem I/O, não leem o relógio e não têm aleatoriedade própria. Um teste (`Jogo.Arquitetura.Testes`) lê o IL compilado com Mono.Cecil e falha se encontrar `System.IO`, `System.Net`, `DateTime.Now`, `Guid.NewGuid`, `System.Random` etc.
- **Consequência:** a regra não depende de revisão manual. Para adicionar exceções, é preciso mudar o teste explicitamente.

### D-004 · Dependências entre camadas (2026-11-13)
- **Decisão:** Motor → Dominio; Simulacao → Dominio, Motor; Dados → Dominio; App → todos. Os projetos puros só podem depender da biblioteca padrão.
- **Consequência:** verificado pelo mesmo projeto de testes de arquitetura.

### D-005 · Gerador aleatório próprio (2026-11-13)
- **Contexto:** o documento pede um `IRandom` com seed. O algoritmo de `System.Random` não tem garantia de estabilidade entre versões do .NET, o que quebraria saves e replays antigos.
- **Decisão:** `IGeradorAleatorio` (o "IRandom" do documento), implementado com xoshiro256** semeado por SplitMix64, sorteio inteiro sem viés (método de Lemire) e estado capturável (`EstadoGerador`).
- **Consequência:** um teste "golden" trava a sequência de uma seed fixa. Mudar o algoritmo exige nova decisão aqui.

### D-006 · Testes com xUnit v3 + Microsoft.Testing.Platform (2026-11-13)
- **Decisão:** um projeto de testes por camada, mais `Jogo.Arquitetura.Testes`. Runner MTP configurado em `global.json`.
- **Consequência:** projetos de teste ainda vazios usam `--ignore-exit-code 8` temporariamente, para não reprovar por "zero testes".

### D-007 · UI: Avalonia 12, MVVM simples (2026-11-13) · **substituída pela D-019**
- **Decisão:** Avalonia 12 + CommunityToolkit.Mvvm com compiled bindings. Navegação por `PaginaAtual` na janela principal; `ViewLocator` por convenção de nomes. Dependências montadas à mão em `App.axaml.cs`, sem contêiner de DI por enquanto. Textos em `Recursos/Textos.resx` com classe fortemente tipada gerada no build.
- **Consequência:** pouca cerimônia. Um contêiner de DI só entra quando o número de serviços justificar.

### D-008 · Idioma do código (2026-11-13)
- **Decisão:** código, comentários e testes em português. Termos técnicos consagrados ficam em inglês (ViewModel, View, Command).

### D-009 · Licença MIT (2026-11-13)
- **Contexto:** o repositório no GitHub foi criado com a licença MIT.
- **Decisão:** o código é distribuído sob MIT.
- **Consequência:** qualquer pessoa pode reutilizar o código, inclusive comercialmente, desde que mantenha o aviso de copyright. Isso continua impedindo copiar código GPL (OpenFoot Manager, Bygfoot) para cá, porque a GPL exigiria trocar a licença do projeto inteiro.

### D-010 · Adiar o SQLite para depois do motor e da temporada (2026-11-13, era P-001) · **substituída pela D-026**
- **Motivo:** o domínio vai mudar muito durante a calibração. Até lá, o mundo roda em memória, carregado do JSON, e o schema nasce já estável.
- **Impacto:** a entrega 3 passa a ser "Domínio + JSON + gerador de seed"; o SQLite vai para a entrega de save/load.

### D-011 · Dapper em vez de EF Core (2026-11-13, era P-002) · **substituída pela D-026**
- **Motivo:** o jogo carrega o mundo inteiro em memória, simula e grava. Não há consultas complexas nem uso para change tracking. Dapper + scripts SQL numerados (`PRAGMA user_version`) é mais leve e mais amigável ao trimming/AOT para o mobile.

### D-012 · Moral por jogador (2026-11-13, era P-003)
- **Motivo:** o documento cita a moral do time e a moral individual. Decisão: a moral é por jogador, e a moral do time é a média dos titulares.

### D-013 · Regras da liga no MVP (2026-11-13, era P-004)
- **Decisão:** 4 sobem e 4 descem entre as Séries A e B; duas janelas de transferência (pré-temporada e meio do campeonato).

### D-014 · Refinos do motor ficam para a Fase 2 (2026-11-13, era P-005)
- **Contexto:** discutido na fase de planejamento.
- **Decisão:** o motor do MVP segue o pipeline do documento (4 setores, mando de campo configurável). Ficam para a Fase 2: modelo de zonas (corredores central/lados), estilos de jogo, mando decomposto (torcida, gramado), clima e adaptação. O motor já nasce com um objeto `CondicoesPartida` para receber esses fatores sem mudar a API.

### D-015 · Posições e força geral (2026-11-13)
- **Decisão:** 15 posições (GOL, ZAG, LD, LE, ALD, ALE, VOL, MC, MD, ME, MO, PD, PE, SA, ATA). Os dois lados de uma função usam os mesmos pesos. Força geral = média ponderada dos atributos pela posição (pesos inteiros somando 100), convertida de 1-20 para 1-99 por `1 + (m − 1) × 98/19`, em aritmética inteira. Tabela de pesos em `src/Jogo.Dominio/Jogadores/CalculadoraForca.cs`.
- **Consequência:** a força exibida é a da posição principal. Cada jogador tem até 2 posições secundárias, com rendimento de 100%. A penalidade de improviso fica com o motor (E4). Mudar os pesos quebra testes de regressão de propósito.

### D-016 · Modelo das entidades (2026-11-13)
- **Decisão:** entidades são classes com invariantes validadas no construtor e alteradas só por métodos (`AjustarMoral`, `AssinarContrato`...). Valores (`Atributos`, `Contrato`, `Estadio`) são records imutáveis. Todo jogador guarda os 10 atributos (os 8 de linha + Reflexos e Posicionamento), e a tela mostra só os 8 relevantes para a posição. Clubes e divisões usam identificadores de texto (`porto-alegre-fc`) e jogadores usam id numérico. Dinheiro é `decimal` em reais.
- **Consequência:** improvisar um jogador fora da posição já cai naturalmente pelos pesos, sem regra especial. Estado mutável é aceitável porque o determinismo vem do gerador com seed e da ordem fixa de processamento.

### D-017 · Formato das definições em JSON (2026-11-13)
- **Decisão:** cada pasta de definições tem `manifesto.json`, `divisoes.json` e `clubes/<id>.json` (um arquivo por clube, com o elenco dentro). Leitura com System.Text.Json gerado em compilação (sem reflexão). Todos os campos dos modelos JSON são anuláveis, e a conversão gera mensagens em português com arquivo + local + motivo, juntando **todos** os erros antes de falhar. A consistência entre arquivos fica no domínio (`Mundo.Inconsistencias`). A gravação é estável: UTF-8 sem BOM, quebra de linha `\n`, acentos legíveis.
- **Consequência:** patches da comunidade são fáceis de editar e revisar no Git. Força geral, moral e condição não são gravadas nas definições: força é calculada, e moral/condição são estado de carreira (vão para o save).

### D-018 · Gerador do mundo inicial (2026-11-13)
- **Decisão:** o gerador de jogadores e do mundo fica em `Jogo.Simulacao/Geracao` (puro, com seed), porque também vai gerar as revelações da base no fim de temporada. O catálogo dos 40 clubes fictícios fica em `CatalogoBase`, com nomes inventados a partir de apelidos de cidades, rios e regiões, para não coincidir com clubes reais. Cada clube usa um gerador aleatório próprio (seed XOR hash FNV-1a do id), então mudar um clube não altera os outros. Porte (grande/médio/pequeno) define força do elenco, torcida, reputação, caixa e estádio. Grandes têm 2 craques (+15 de força) e médios da Série A, 0 ou 1.
- **Consequência:** `dados/definicoes` é gerado por `tools/Jogo.GeradorDados` com a seed 2027, e um teste falha se os arquivos commitados não baterem com o gerador. Ao mudar o gerador, é preciso rodar a ferramenta e commitar os dados. Quando a base passar a ser ajustada à mão, esse teste deve ser removido.

### D-019 · Jogo no navegador: React + TypeScript com núcleo C# em WebAssembly (2026-11-14)
- **Contexto:** um jogo desktop seria pouco chamativo; no navegador o jogo fica a um link de distância, roda no celular e não exige instalação.
- **Decisão:** a interface passa a ser React + TypeScript (Vite) em `web/`. O núcleo C# (domínio, gerador, motor, simulação) continua igual e roda **dentro do navegador** via WebAssembly (`src/Jogo.Wasm`, `Microsoft.NET.Sdk.WebAssembly`, `[JSExport]`), trocando JSON com a interface. Sem servidor: hospedagem estática no GitHub Pages, publicada pelo CI. O projeto Avalonia (`Jogo.App`) foi removido.
- **Consequência:** regras do jogo ficam só no C# (testadas com xUnit); o TypeScript só exibe e envia comandos. O primeiro acesso baixa o runtime do .NET (alguns MB, depois em cache). As definições do jogo base entram no site em tempo de build. O leitor de definições passou a aceitar qualquer fonte (`IFonteDefinicoes`: pasta ou memória), o que também prepara patches enviados pelo jogador.

### D-020 · Motor de partida estatístico em 4 setores (2026-11-26)
- **Decisão:** cada jogador em campo vale `força na posição × improviso × condição × moral (× mando)`. Cada posição contribui para Defesa, Meio e Ataque com pesos fixos (ex.: lateral 70% defesa e 30% meio). A força do setor é a qualidade média × (ocupação / ocupação do 4-4-2)^0,5. A cada minuto: posse sorteada por `meio^1,5`; chance de lance de perigo; duelo `ataque^2 × defesa^2`; finalização pela qualidade do atacante contra o goleiro; quando o ataque perde o duelo, saem escanteios e faltas. Há também faltas "de meio de campo", cartões (o segundo amarelo é mais raro), lesões ligadas à propensão e ao cansaço, e uma trava anti-goleada a partir de 3 gols de diferença. Improviso fora da posição: 100% na principal e nas secundárias, 93% no lado oposto, 85% no mesmo setor, 70% fora dele, 50% no gol. Goleiro expulso ou lesionado sem goleiro no banco: o jogador de linha com mais jeito vai para o gol.
- **Consequência:** o meio-campo decide a posse, então tirar os meias (5-0-5) não compensa: a correção do bug do Elifoot está garantida por teste. Todos os números ficam em `ConfiguracaoMotor`, e mudar qualquer um exige recalibrar.

### D-021 · Metas de calibração (2026-11-26)
- **Decisão:** a calibração (`Calibrador` em `Jogo.Simulacao`, CLI `tools/Jogo.Calibracao`) exige: gols por jogo entre 2,3 e 2,7; vitórias do mandante entre 42% e 48%; empates entre 24% e 29%; favorito (+6 de força no top 11) vencendo entre 55% e 80%; cada formação padrão com 40% a 60% dos pontos contra o 4-4-2 (50% = equilíbrio, medido como fatia dos pontos do confronto para não depender da taxa de empates); 5-0-5 e 3-0-7 com no máximo 40%.
- **Consequência:** a CLI sai com erro se uma meta falhar (o CI barra), e uma versão menor roda nos testes. Valores atuais, iguais em 3 seeds: 2,44 gols, 45% mandante, 26% empates, 58% favorito, 23 finalizações e 3,5 amarelos por jogo.
- **Ajuste na E5:** quem finaliza passou a ser sorteado com peso linear na Finalização (antes era ao quadrado), com mais participação dos meias e dos zagueiros nos escanteios. Com o peso ao quadrado, o artilheiro fazia ~37 gols em 38 jogos; agora faz ~25. A chance de gol no alvo subiu de 0,285 para 0,295 para manter a média de gols.

### D-022 · Temporada e carreira (2026-11-26)
- **Calendário:** fatoração canônica do método do círculo, com a ordem dos clubes sorteada pela seed; returno igual ao turno com mandos invertidos.
- **Desempate:** pontos, vitórias, saldo, gols pró, confronto direto (só entre 2 clubes), menos vermelhos, menos amarelos e sorteio determinístico.
- **Pós-jogo:** a condição física fica com o valor do fim do jogo e recupera `15 + Resistência/2` por rodada. Vermelho = 1 jogo de suspensão; 3 amarelos = 1 jogo. A lesão tem a duração sorteada pelo motor. Moral: vitória +3, derrota −3, quem jogou +1, quem não jogou −1, e 10% de volta ao neutro a cada rodada. Entrosamento: até +3% de força quando os titulares vêm jogando juntos há 5 rodadas.
- **Fim de temporada:** a evolução depende da idade e o profissionalismo acelera o crescimento e freia o declínio; o crescimento nunca passa do potencial. Aposentadoria a partir dos 34 (chance crescente; obrigatória aos 39). Revelações da base: 1 ou 2 por ano, mais o que faltar para o elenco ter 25. Contratos vencidos são renovados automaticamente por 2 anos até a E8.
- **Consequência:** cada jogo tem semente própria (ano/divisão/rodada/jogo), então a temporada é reproduzível e mudar um jogo não afeta os outros. Lesões, suspensões e sequências ficam no `Jogador` como estado de carreira (fora das definições JSON; vão para o save na E9).

### D-023 · Metas de temporada (2026-11-26)
- **Decisão:** em simulações independentes da Série A, partindo do mundo base: o clube mais forte é campeão entre 25% e 75% das vezes; o campeão está entre os 4 mais fortes em pelo menos 70% das vezes; o campeão faz entre 68 e 88 pontos; o lanterna, entre 18 e 40.
- **Consequência:** com 30 temporadas, os valores atuais são 67%, 93%, 84 pontos e 27 pontos. Amostras pequenas (10 temporadas) oscilam bastante, por isso a CLI usa 30.

### D-024 · Camada de aplicação e interface do jogo (2026-11-26)
- **Decisão:** os casos de uso da interface ficam em `Jogo.Aplicacao` (`ServicoDeJogo` com DTOs, `ApiJson` com texto JSON entrando e saindo), e o `Jogo.Wasm` só repassa as chamadas. A `Carreira` (em `Jogo.Simulacao`) guarda o clube do jogador e a tática; antes de cada rodada, troca titulares lesionados ou suspensos pelo melhor disponível e avisa o que mudou. O estado do jogo mora no C#; a interface relê os dados depois de cada ação, sem cópia própria. A força mostrada na Tática é a efetiva (com a penalidade de improviso). O atalho para avançar é a barra de espaço.
- **Consequência:** a fronteira inteira (inclusive uma temporada completa e a virada de ano) é testada com xUnit, sem navegador. A interface é testada com um núcleo falso. Uma rodada leva cerca de 0,5 s no WebAssembly (sem AOT); se incomodar, o caminho é compilar com AOT (`wasm-tools`).

### D-025 · Partida ao vivo (2026-11-26)
- **Decisão:** a `Temporada` joga a rodada em três passos (`IniciarRodada`, `RodadaEmAndamento.AvancarMinuto`, `ConcluirRodada`); o modo rápido é só "avançar até o fim". Na rodada ao vivo, o time do jogador fica sem treinador automático e as decisões passam por `Carreira` (substituição, mentalidade, formação com reposicionamento pelo `Escalador.Distribuir`). A API devolve sempre a foto completa do jogo, e o C# indica quando pausar (intervalo, lesão ou expulsão do time do jogador, fim). A narração é texto de interface: fica em `web/src/narracao.ts`, com vários modelos por tipo de lance, escolhidos por um hash do lance (o mesmo lance sempre tem a mesma frase).
- **Consequência:** cada jogo usa o seu gerador, então o ritmo não muda resultados: o modo rápido continua idêntico ao anterior. Na tela, uma trava síncrona impede que um minuto extra passe depois de uma pausa na velocidade 10×. Abrir a rodada leva cerca de 0,5 s (a IA escalando os 40 clubes); cada minuto é instantâneo.

### D-026 · Saves no navegador (2026-11-27, era P-006)
- **Decisão:** sem SQLite nem Dapper. O save é a carreira serializada em JSON pelo C# (`ConversorSave`), guardada no IndexedDB do navegador (resumos e conteúdos em "tabelas" separadas) e exportável como arquivo. Guarda o mundo inteiro (o save não depende das definições do jogo base nem de patches), as rodadas disputadas de forma compacta (placar, cartões, quem jogou, quem marcou) e os lances completos só do jogo do jogador na última rodada. O calendário não é salvo: é recalculado pela seed. Salvamento automático depois de cada rodada; não dá para salvar no meio de um jogo ao vivo (fechar a página no meio volta ao fim da rodada anterior). PWA com service worker "rede primeiro".
- **Consequência:** a garantia "salvar e carregar = jogar direto" é testada comparando o save final byte a byte. Mudanças futuras no formato aumentam `VersaoFormato`; saves de versão mais nova são recusados com mensagem clara. Sem compressão por enquanto (~460 KB no fim da temporada; ~70 KB se comprimido, caso precise no futuro).

### D-027 · Economia do clube (2026-11-27)
- **Decisão:** a cada rodada, cada clube recebe 1/38 da cota de TV (linear na reputação; Série B recebe 35%) e do patrocínio (reputação³ × fator, para crescer no ritmo da folha dos grandes) e paga 12/38 da folha mensal. O mandante recebe a bilheteria: público = torcida × 300 × fase (últimos 5 jogos, ±30%) × atração do adversário (até +30%) × (preço sugerido ÷ preço)^1,3, limitado à capacidade. O preço sugerido é reputação × R$ 0,35 (mínimo R$ 5); o jogador pode definir o próprio preço. No fim da temporada, a premiação vai de R$ 10 mi (campeão da Série A) a 1/20 disso para o último (Série B: 25%). Tudo fica num extrato por categoria, zerado a cada temporada; o caixa continua.
- **Consequência:** calibrado para uma temporada sem mercado: grandes ≈ +R$ 7 mi, pequenos ≈ +R$ 1 mi, nenhum clube no vermelho. As metas entram na calibração e no CI. O save foi para a versão 2 (extrato, preço do ingresso e último jogo em casa); saves da versão 1 continuam carregando.

### D-028 · Contratos e agentes livres (2026-11-27)
- **Contexto:** até aqui todo contrato vencido era renovado automaticamente por 2 anos, e ninguém saía dos clubes a não ser por aposentadoria.
- **Decisão:** valor de mercado = R$ 60 mil × 1,15^(força − 40), multiplicado pela idade (jovem com margem de potencial vale até 1,4× ou mais; a partir dos 31 cai) e pelo contrato (último ano: 0,5×; dois anos: 0,8×). O salário pedido é o de mercado para a força, de +20% (moral baixa) a 0% (moral alta), nunca abaixo de 90% do atual. O jogador renova só no último ano de contrato, por 1 a 4 anos. Dispensar custa 3 salários (categoria Rescisões) e exige elenco acima de 18. Quem não renova sai de graça no fim da temporada. A IA renova jogadores de até 30 anos e os de até 33 que estejam entre os 18 melhores do elenco; o resto vira agente livre. Os agentes livres ficam no `Mundo` (no máximo 150, os mais fortes), envelhecem e se aposentam como os demais.
- **Consequência:** a renovação automática acabou. A calibração da temporada e das finanças continua dentro das metas. Os agentes livres entram no save como campo opcional (a versão continua 2, e saves sem o campo carregam com a lista vazia).

### D-029 · Mercado de transferências (2026-11-27)
- **Contexto:** a E8 pedia comprar e vender sem leilões, empréstimos ou negociação longa (regra dos 10 segundos).
- **Decisão:** há duas janelas, antes das rodadas 1 a 3 (pré-temporada) e antes das rodadas 18 a 21. Agentes livres podem ser contratados a qualquer momento. A compra é por preço fixo (valor de mercado × 1,2) e pelo salário pedido, com contrato de 4 anos até os 25, encurtando com a idade até 1 ano. Tudo se resolve numa única confirmação. A venda vai para a melhor proposta imediata da IA: clubes que teriam o jogador entre os 18 melhores, com espaço e caixa, pagam o valor de mercado, ou +10% se ele chegar como titular. Elenco entre 18 e 32 jogadores. Depois de cada rodada com a janela aberta, cada clube da IA com caixa positivo tem 15% de chance de reforçar a posição mais fraca (força pelo menos 3 acima, até metade do caixa, com salário compatível). Clubes no vermelho vendem o reserva mais valioso. A IA nunca mexe no elenco do jogador. O sorteio usa a seed do ano e da rodada.
- **Consequência:** nada de novo no save (contratos, caixa e extrato já são salvos), e a garantia "salvar e carregar = jogar direto" continua valendo. A calibração segue dentro das metas. Na primeira temporada ainda não há agentes livres; eles surgem com dispensas e na virada do ano.

### D-030 · Polimento para o lançamento (2026-11-27)
- **Contexto:** a calibração media só uma temporada isolada, sem mercado. Faltava saber se, ao longo dos anos, surge uma dinastia ou se o dinheiro se concentra.
- **Decisão:** a calibração ganhou "carreiras com mercado": 6 carreiras de 5 anos seguidos, com acesso, contratos e IA negociando. As metas são de 2 a 4,5 campeões diferentes, no máximo 3,5 títulos para o maior campeão, de 15 a 80 transferências da IA por ano, no máximo 60% do caixa com os 4 mais ricos e elencos entre 18 e 35. Para dar rotatividade, a chance de a IA reforçar o time subiu de 15% para 25% por rodada de janela. Toda carreira nova começa com 40 agentes livres (nível de Série B, todas as posições), sorteados pela seed. Isso não acontece ao carregar um save.
- **Consequência:** com a seed 1, as carreiras têm em média 3 campeões diferentes em 5 anos, cerca de 28 transferências da IA por ano e 3% de clubes no vermelho. A calibração no CI passou a levar cerca de 2 minutos.

### D-031 · Tática no campo, arrastando (2026-11-27)
- **Contexto:** escalar com listas de seleção era lento e pouco visual. O dono do projeto pediu um campo em que se arrastam os jogadores.
- **Decisão:** a tela Tática mostra os titulares num campo desenhado, nas posições da formação, com a força na posição e o aviso de improvisado. Ao lado ficam o banco (7 vagas) e quem está fora do time. Há duas formas de trocar: arrastar (pointer events, funciona com mouse e com toque) ou tocar em um jogador e depois no outro (funciona com teclado e em telas pequenas). A interface só rearruma as vagas; quem valida a escalação continua sendo o núcleo C#. O visual é próprio, sem copiar outros jogos.
- **Consequência:** as coordenadas no campo e as regras de troca de vaga ficam em `web/src/telas/campoTatico.ts`, com testes próprios.

### D-032 · Marcação, concentração, capitão e cobrador (2026-11-27)
- **Contexto:** o dono do projeto pediu essas quatro opções táticas. Cada uma precisa caber numa linha e não pode virar a "tática vencedora".
- **Decisão:**
  - **Marcação** Leve/Normal/Forte. A forte tira 10% dos lances do adversário, dá +35% de faltas (e de cartões) e +15% de desgaste. A leve faz o contrário.
  - **Concentrar ataques** Variado/Esquerda/Meio/Direita. O ataque ganha ou perde até 6% conforme a força média de quem ataca por aquele lado em relação a quem defende aquele lado no rival. Uma vantagem de 15% já dá o efeito máximo. É uma versão simples do modelo de zonas da Fase 2E.
  - **Capitão** (padrão: o titular de maior Determinação). Dá até +2% de força enquanto está em campo, e com ele em campo a derrota tira metade da moral.
  - **Cobrador de faltas** (opcional). Bate as faltas diretas com Finalização e Passe e melhora os escanteios pelo Passe (até +15%). Se sair de campo, o melhor em campo assume. Sem cobrador escolhido, bate quem estiver na jogada, como antes.
  - Marcação e concentração podem ser trocadas no jogo ao vivo (evento `TrocaDeEstilo`). Tudo é salvo (campos opcionais na tática do save). A IA usa Normal/Variado, o capitão automático e não escolhe cobrador.
- **Consequência:** a calibração ganhou 5 metas, cada opção contra o padrão entre 45% e 55% dos pontos (resultado: de 50,0% a 52,3%). Um cobrador automático "ideal" para todos os times deixava o mais forte campeão em cerca de 78% das temporadas (meta: até 75%). Por isso o cobrador só existe quando o jogador escolhe, e escolher vira uma vantagem pequena e real.

### D-033 · Clubes e jogadores reais (2026-11-27)
- **Contexto:** até aqui o jogo usava 40 clubes e jogadores fictícios, por regra do `CLAUDE.md`. O dono do projeto decidiu usar os clubes reais das Séries A e B de 2026 e os elencos reais de novembro de 2026.
- **Riscos avisados antes da decisão:** nomes de clubes são marcas registradas, e nome e imagem de atletas têm proteção legal (os jogos licenciados pagam por isso). A recomendação foi manter o jogo publicado fictício e permitir importar dados localmente. O dono decidiu usar os nomes reais mesmo assim; antes de um lançamento comercial, vale ouvir um advogado.
- **Decisão:** nomes reais de clubes, cidades, estádios e cores, e nomes, idades e posições reais dos jogadores. Escudos, logotipos e fotos ficam de fora. Os atributos são estimados por nós (valor de mercado, idade, posição); nada é copiado de outros jogos ou de patches de comunidade.
- **Como foi feito:** a composição das Séries A e B de 2026 e os estádios vêm da Wikipédia (26/11/2026). Os elencos vêm do ogol.com.br (nome, idade e valor de mercado, 34 clubes) e, para São Paulo, Grêmio, Fortaleza e Novorizontino, da Wikipédia (sem idade nem valor). O Transfermarkt bloqueia leitura automática. Avaí e América-MG ficaram sem fonte: o elenco deles é gerado até alguém trazer os dados. Os dados brutos ficam em `tools/Jogo.GeradorDados/reais/` (texto com "|"), e o gerador (`GeradorDeMundoReal`) estima a força pelo valor (100 mil € ≈ 50, 1 mi € ≈ 61, 10 mi € ≈ 73, 60 mi € ≈ 80, com ajuste por idade). Quem não tem valor fica no quartil de baixo do elenco, e as posições que a fonte só dá por grupo (defensor, meia, atacante) são distribuídas para o elenco ter laterais, volantes e pontas. A temporada inicial passa a ser 2026.
- **Consequência:** os dados reais ficam desatualizados a cada janela de transferências; atualizar é editar os `.txt` e rodar o gerador. Para a calibração continuar passando com os clubes reais: patrocínio com fator 8 (era 18); a IA reforça qualquer posição que o jogador saiba jogar e compra com até 32 no elenco; e a meta "o mais forte é campeão" virou "um dos 2 mais fortes é campeão" (40% a 85%), porque Flamengo e Palmeiras começam praticamente empatados. O catálogo fictício (`CatalogoBase`) continua só para os testes.

### D-034 · Tela inicial com o elenco e a partida ao lado (2026-11-27)
- **Contexto:** o dono do projeto pediu a organização clássica dos managers: o elenco como tela principal e, ao lado, só os dados da próxima partida.
- **Decisão:** o menu foi para uma barra no topo (clube, telas, save e tema). Uma coluna à esquerda mostra o próximo jogo (adversário, mando, rodada, força do rival), os botões da rodada, a posição, a caixa, os últimos resultados e os avisos. A tela inicial passou a ser o Elenco, em tabela densa (uma linha por jogador). A antiga tela "Início" deixou de existir; o conteúdo dela está na coluna. No jogo ao vivo e no fim de temporada a coluna some. No celular, a coluna fica acima do conteúdo.
- **Consequência:** layout próprio (sem copiar o visual de outros jogos); o que muda é só a organização das telas.

### D-035 · Playoff de acesso na Série B (2026-11-27)
- **Contexto:** o dono do projeto pediu o formato da Série B de 2026: 2 sobem direto e do 3º ao 6º há playoff de ida e volta (3º x 6º e 4º x 5º).
- **Decisão:** a divisão ganhou `vagasDiretas` (opcional no formato de dados e no save). Quando a fase de pontos corridos termina, a temporada cria duas rodadas extras só para quem tem playoff: a ida na casa do pior colocado e a volta na casa do melhor. Vale o agregado; empate classifica o melhor colocado da fase de pontos corridos (o motor ainda não tem pênaltis, previstos para a Copa do Brasil, Fase 2C). Sobem os 2 primeiros e os vencedores do playoff; o rebaixamento não muda. A tabela conta só os pontos corridos. Clubes de outras divisões não jogam nessas rodadas: a coluna e a tela ao vivo mostram só os outros jogos.
- **Consequência:** a temporada tem 40 rodadas (38 + 2). A garantia "salvar e carregar = jogar direto" foi testada no meio do playoff; a calibração segue dentro das metas.

### D-036 · Vagas continentais e regras na tabela (2026-11-27)
- **Contexto:** o dono do projeto pediu a legenda da tabela no padrão do Brasileirão (Libertadores, fase preliminar da Libertadores, Sul-Americana, rebaixamento) e as regras de desempate visíveis.
- **Decisão:** as faixas da tabela saem do núcleo (`ZonasDaTabela`): Série A com Libertadores do 1º ao 4º, fase preliminar no 5º e 6º e Sul-Americana do 7º ao 12º; Série B com acesso direto e playoff; rebaixamento nas duas. Os critérios de desempate (vitórias, saldo, gols marcados, confronto direto, vermelhos, amarelos, sorteio) já eram os aplicados e agora aparecem no quadro "Regras e legenda".
- **Consequência:** por enquanto as vagas continentais são só informativas; as competições continentais são uma entrega própria.

### D-037 · Distribuição das vagas continentais (2026-11-27)
- **Contexto:** o dono do projeto trouxe as regras de 2026: 1º a 4º na fase de grupos da Libertadores, 5º na preliminar, 6º a 11º na Sul-Americana, mais as 2 vagas da Copa do Brasil e as redistribuições.
- **Decisão:** a tabela mostra a distribuição base (corrige a D-036, que tinha 5º e 6º na preliminar e 7º a 12º na Sul-Americana). As redistribuições ficam em `VagasContinentais.Distribuir`, função pura: títulos da Libertadores e da Sul-Americana dão vaga própria na fase de grupos, e quem já estava no G-5 abre vaga para o seguinte. O Brasileirão preenche 4 vagas de grupos e 1 de preliminar pulando quem já está classificado. Na Copa do Brasil, se o campeão já está no G-4, o vice herda os grupos e a preliminar volta para a tabela; se os dois finalistas já estão classificados, as duas vagas voltam. A Sul-Americana vai para os 6 seguintes que não foram à Libertadores. Quem tem duas classificações fica com a melhor, e rebaixados não recebem vaga.
- **Consequência:** cada exemplo do regulamento virou um teste. A função ainda não é usada no jogo: entra quando as competições continentais e a Copa do Brasil forem disputadas.

### D-038 · Elencos da API-Football só para uso local (2026-11-27)
- **Contexto:** a API-Football traz os elencos atuais (nome, idade, grupo de posição) com IDs estáveis, inclusive de clubes estrangeiros, mas os termos de uso podem não permitir publicar os dados. O plano grátis (100 requisições por dia) não dá estatísticas de 2026, só elencos.
- **Decisão:** a API alimenta só a cópia local de quem joga. `dotnet run --project tools/Jogo.GeradorDados -- --api` lê a chave da variável de ambiente `API_FOOTBALL_KEY`, acha o ID de cada clube (busca por nome; ajustes em `dados/local/api/times-manuais.txt`), baixa os elencos com cache e uma pausa de 7 s entre chamadas, cruza com os dados pesquisados e gera `dados/local/definicoes`. No cruzamento a API decide quem está no elenco e a idade; dos nossos dados ficam o valor de mercado (força) e a posição exata, e o nome mais completo. Nomes abreviados ("A. Rossi") casam por inicial e sobrenome, e apelidos só quando há um único candidato. O site usa esses dados com `npm run dev:local` ou `npm run build:local`. `dados/local/` está no `.gitignore`, e o site publicado e o CI continuam com `dados/definicoes`.
- **Consequência:** a chave nunca entra no repositório. O relatório do cruzamento (`dados/local/api/relatorio.txt`) mostra quem entrou e quem saiu de cada elenco, para conferência.

### D-039 · Série C (2026-11-27)
- **Contexto:** o dono do projeto quis mais divisões. A Série D de 2026 tem cerca de 96 clubes em grupos regionais; a Série C, 20 clubes.
- **Decisão:** entra só a Série C, com os 20 clubes reais de 2026 (Wikipédia) e elencos do ogol (16 clubes; Guarani, Ferroviária, Volta Redonda e Ypiranga ficaram gerados porque o ogol abriu a página errada). Formato simplificado: turno e returno, 4 sobem direto para a Série B e não há rebaixamento (não existe Série D no jogo). A Série B passa a rebaixar 4. A Série D fica para depois, se for simplificada.
- **Consequência:** 60 clubes e 3 divisões; a calibração continua dentro das metas. Na cópia local, a importação da API (D-038) completa os elencos da Série C quando houver quota.

### D-040 · Copa do Brasil (2026-11-27)
- **Contexto:** o dono do projeto aprovou o desenho da Copa do Brasil como primeira competição de mata-mata, antes das continentais.
- **Decisão:** todos os clubes do jogo disputam (com 60, os 4 de melhor reputação da Série A entram na 2ª fase e os outros 56 fazem 28 jogos únicos, na casa do clube de divisão mais baixa). Da 2ª fase à final, ida e volta; empate no agregado vai para os pênaltis, sem gol fora e sem prorrogação. Cada fase é sorteada pela seed da temporada quando a anterior termina. Os jogos acontecem "no meio de semana", logo depois das rodadas 3, 7, 9, 13, 15, 19, 21, 25, 27, 31 e 33, e nesta versão são simulados direto (a escalação do jogador vale se todos os titulares estiverem disponíveis; senão a IA escala), com cansaço, cartões, lesões, bilheteria para o mandante e prêmio para quem avança (valores trocados pela escala real na D-041), e a renda dos jogos da Copa é dividida meio a meio entre os dois clubes. Pênaltis: 5 cobranças alternadas e depois alternadas até alguém errar; a chance depende da Finalização do batedor contra os Reflexos do goleiro (entre 55% e 92%). O save guarda só os placares; o sorteio é refeito pela seed. Os cabeças são escolhidos pela reputação, que não muda durante a temporada, para que o sorteio refeito bata com o salvo.
- **Consequência:** a Copa dá dinheiro aos grandes, que jogam mais: a meta de calibração "resultado dos grandes" passou de 0 a 15 para 0 a 18 R$ mi por ano (sem a Copa ficava em 13,8; com ela, 16,8). Campeão e vice saem no fim de temporada, prontos para alimentar `VagasContinentais` quando as continentais existirem. Jogar a Copa ao vivo fica para uma próxima entrega.

### D-041 · Economia na escala real (2026-11-27)
- **Contexto:** o dono do projeto quis valores próximos dos reais. Antes, o maior clube faturava cerca de R$ 20 mi por ano, e o Flamengo real fatura perto de R$ 1,5 a 2 bi (EY e Sports Value, 2025).
- **Decisão:** valores aproximados de 2025/2026:
  - **TV:** reputação³ × fator, de cerca de R$ 70 mi a R$ 330 mi na Série A; a Série B recebe 25% e a Série C, 6%.
  - **Patrocínio e receitas comerciais:** reputação⁵ × fator, de poucos milhões até cerca de R$ 550 mi.
  - **Ingresso sugerido:** cerca de R$ 20 nos pequenos e R$ 90 nos maiores.
  - **Prêmios do Brasileirão:** campeão da Série A com R$ 48 mi; nas divisões de baixo, 7% disso.
  - **Copa do Brasil:** cotas de 2026, com R$ 78 mi para o campeão (R$ 34 mi garantidos ao vencer a semifinal, mais R$ 44 mi pelo título).
  - **Salários:** curva real, de cerca de R$ 20 mil com força 55 a R$ 4 mi com força 81, com piso de R$ 3 mil e teto de R$ 5 mi.
  - **Valor de mercado:** o inverso da força tirada do valor real (€ 1 ≈ R$ 6).
  - **Caixa inicial:** de R$ 3 mi a cerca de R$ 400 mi.
  - **Custos operacionais (nova despesa):** 55% da TV e do patrocínio, cobrindo encargos, comissão técnica, CT, viagens e estrutura. Na vida real a folha é só parte do custo.
- **Saves antigos:** a versão do save passou para 3 e os saves antigos são convertidos ao carregar. Cada salário vira o da nova curva para a mesma força. Caixa, extrato e última renda são multiplicados por quanto a folha do clube cresceu, e o preço do ingresso escolhido acompanha o sugerido.
- **Consequência:**
  - A meta "resultado dos grandes" passou a 0 a 300 R$ mi; com essa escala, o resultado médio deles fica perto de R$ 210 mi.
  - O mundo fictício dos testes ganhou caixa maior e grandes um pouco mais fracos (força 71).
  - A calibração ganhou `--financas`, um relatório por clube para comparar com a realidade.
  - Os números são aproximados, porque as fontes divergem.

### D-042 · Estaduais antes do Brasileirão, começando pelo Paulistão (2026-11-28)
- **Contexto:** o dono do projeto quis os 27 estaduais, com o formato de cada federação, clubes e elencos reais, feitos em etapas. Os clubes que só jogam o estadual não têm elenco em fonte pública que dê para ler; o dono do projeto aceitou o risco de publicar uma leitura única da API-Football (revoga em parte a D-038).
- **Decisão:**
  - **Formato:** cada estadual tem uma fase de liga (turno único ou ida e volta; todos contra todos no grupo, cruzado entre grupos ou potes como no Paulistão 2026) e, opcionalmente, um mata-mata de 1 a 4 etapas. A chave é fixa pela campanha (1º × 8º, 4º × 5º, 2º × 7º, 3º × 6º) ou cruzada por grupo (1º do A × 2º do B). O melhor colocado manda o jogo único ou a volta. O empate vai para os pênaltis ou dá a vaga ao de melhor campanha, conforme a etapa. Rebaixamento só informativo, porque não há segunda divisão estadual.
  - **Calendário:** os estaduais são jogados em datas antes da 1ª rodada do Brasileirão (todos ao mesmo tempo; o mais longo define quantas datas há), ao vivo ou simulados. Clube sem estadual só espera as datas passarem.
  - **Dinheiro e mercado:** nas datas do estadual há bilheteria para o mandante, mas não há TV, patrocínio, salários ou custos, que as 38 rodadas do Brasileirão já cobrem no ano. A IA não negocia nessas datas, para o ritmo do mercado continuar o das rodadas; o jogador pode negociar.
  - **Participantes e clubes só do estadual:** os participantes são fixos de um ano para o outro. Clubes que só jogam o estadual (divisão 0 em `clubes.txt`) não entram na Copa do Brasil nem podem ser escolhidos pelo jogador. Também não pagam salário: por enquanto só recebem a bilheteria.
  - **Dados:** as regras ficam em `tools/Jogo.GeradorDados/reais/estaduais.json`, escritas à mão, e o gerador as copia para `dados/definicoes/estaduais.json`, um arquivo opcional. Os elencos dos clubes só do estadual vêm de uma leitura da API-Football em 28/11/2026, convertida para o nosso formato em `elencos-estaduais.txt`: nome, posição por grupo e idade, sem valor (a força sai da reputação). Não é atualizada depois.
  - **Save:** guarda a definição dos estaduais, a data atual e os placares. O calendário e as chaves são refeitos pela seed. Saves antigos continuam valendo, sem estaduais.
- **Consequência:** nesta etapa entra o Paulistão (16 clubes; Capivariano, Noroeste, Portuguesa, Primavera e Velo Clube são novos e só jogam o estadual). O mundo tem 65 clubes, e a calibração segue dentro das metas, contando só os clubes nacionais. Faltam os outros 26 estaduais, em lotes, cada um com a pesquisa do formato e a leitura única dos elencos novos (cerca de 200 chamadas da API, 2 a 3 dias de cota). A conta dos clubes só do estadual, que acumulam bilheteria sem pagar salário, precisa ser revista quando houver muitos deles.

### D-043 · Carioca, Mineiro e Gauchão: copas paralelas, grupo do rebaixamento, sorteio e campo neutro (2026-11-28)
- **Contexto:** a etapa 2 dos estaduais traz os três formatos "iguais ao regulamento", segundo o dono do projeto: Taça Rio, Taça Farroupilha, Troféu Inconfidência, Grupo X e quadrangular do rebaixamento, a final do Mineiro em campo neutro e as semifinais do Carioca sorteadas.
- **Decisão:**
  - **Trilhas paralelas:** depois da fase de liga correm juntos o mata-mata, a copa paralela e o grupo do rebaixamento, cada um nas suas datas. A copa começa depois da etapa que a alimenta; a que recebe "os melhores fora do mata-mata" começa logo depois da liga. O estadual dura até a trilha mais longa acabar.
  - **Copa paralela:** mata-mata com os eliminados de uma etapa do principal (Taça Rio e Taça Farroupilha: eliminados das quartas) ou com os de melhor campanha que não foram ao mata-mata nem ao grupo do rebaixamento (Troféu Inconfidência). A chave do Inconfidência é estimativa nossa (1º × 4º, 2º × 3º pela campanha), porque o regulamento não deixa claro.
  - **Grupo do rebaixamento:** os últimos de cada grupo jogam entre si, sem os pontos da liga, e caem os últimos. A repescagem do Carioca é só informativa.
  - **Mata-mata:** a chave pode ficar dentro do grupo (1º × 4º e 2º × 3º do A e do B, como no Carioca e no Gauchão). A classificação pode ser "líderes e melhores segundos" (Mineiro). Uma etapa pode ser sorteada pela seed ou ser em campo neutro, sem vantagem de mando para o motor e sem bilheteria.
  - **Liga cruzada:** com grupos do mesmo tamanho, cada data é um emparelhamento perfeito, então todos jogam em todas as datas (6 no Carioca, 8 no Mineiro).
  - **Save:** os números de etapa ganham faixas (0 liga, 1 a 9 mata-mata, 11 em diante copa, -1 rebaixamento). Saves antigos continuam valendo.
  - **Mercado:** os clubes que só jogam estadual não negociam por conta própria. Não pagam salário (D-042), por isso compravam sem parar e passavam a meta de transferências da IA. Os outros clubes ainda podem contratar jogadores deles.
- **Consequência:** são 22 clubes novos, só do estadual, e o mundo passa a ter 87. Os elencos vieram da leitura única da API-Football em 28/11/2026. O Betim veio vazio da API e tem elenco gerado pelo jogo. As cores de oito clubes pequenos são estimativa nossa. Faltam 23 estaduais.

### D-044 · Paranaense, Catarinense, Baiano e Pernambucano: folgas, Torneio da Morte e taça com reforço (2026-11-28)
- **Contexto:** terceiro lote dos estaduais. Formatos lidos na Wikipédia (o Catarinense, na versão em inglês); onde a fonte não era clara, a regra é estimativa nossa.
- **Decisão:**
  - **Folgas no mata-mata:** com `vagas` menor que a chave, os de melhor campanha passam direto da 1ª etapa (Pernambucano: 1º e 2º vão à semifinal; 3º × 6º e 4º × 5º na 2ª fase).
  - **Chave só no grupo até a semifinal** (Paranaense): quartas e semifinal dentro do grupo, a final junta os campeões dos grupos.
  - **Rebaixamento em mata-mata** (Torneio da Morte do Paranaense): 5º do A × 6º do B e 6º do A × 5º do B, em ida e volta; cai quem perde.
  - **Bônus no grupo do rebaixamento** (Catarinense): o melhor 5º começa o quadrangular com 1 ponto; caem 3 dos 4.
  - **Copa com reforço** (Taça ACESC do Catarinense): os eliminados das quartas jogam uma repescagem e os vencedores enfrentam os eliminados das semifinais; a etapa espera as semifinais acabarem. Cada etapa de mata-mata agora tem a sua data de início.
  - **Calibração:** com mais clubes da Série A jogando estadual (que serve de pré-temporada e dá entrosamento), a meta "campeão entre os 4 mais fortes" ficou mais perto do limite e oscilava cerca de 10 pontos com 30 temporadas. O padrão subiu para 90 temporadas (77% com a seed 1).
- **Consequência:** são 26 clubes novos só do estadual, e o mundo passa a ter 113. O Galo Maringá veio vazio da API e tem elenco gerado. As cores dos clubes novos são estimativa nossa. Detalhes não confirmados na fonte: a final do Paranaense em ida e volta, o mando na Taça ACESC e o cruzamento da semifinal dela. Faltam 19 estaduais.

### D-045 · Cearense, Goiano e Paraense: segunda fase de grupos e tabela única com cruzamento (2026-11-28)
- **Contexto:** quarto lote dos estaduais. Formatos lidos na Wikipédia e em matérias de jornal; onde a fonte não era clara, a regra é estimativa nossa.
- **Decisão:**
  - **Segunda fase** (Cearense): os 3 primeiros de cada grupo da 1ª fase formam os grupos C e D, sem levar os pontos, e jogam cruzado (3 jogos). Os 2 primeiros de cada grupo novo fazem a semifinal entre si, e a final junta os vencedores. Os 2 últimos de cada grupo da 1ª fase jogam o quadrangular da permanência; caem 2.
  - **Tabela única com grupos** (`umaTabela`): no Goiano (3 grupos de 4) e no Paraense (2 de 6) os grupos só definem quem enfrenta quem; a classificação é uma só e vão ao mata-mata os 8 primeiros.
  - **Fora por enquanto:** disputas de 3º e 5º lugar e a Taça Padre Cícero (Cearense), o playoff entre 10º e 11º e o torneio de 5º a 8º (Goiano).
- **Consequência:** são 25 clubes novos só do estadual, e o mundo passa a ter 138. A composição dos grupos do Goiano e do Cearense é estimativa nossa. São Raimundo-PA e Amazônia vieram vazios da API e têm elenco gerado; São Francisco-PA e Bragantino-PA vieram incompletos e o jogo completa. As cores dos clubes novos são estimativa nossa. Faltam 16 estaduais.

### D-046 · Definições servidas como arquivo estático fora do bundle JS (2026-11-28)
- **Contexto:** com 138 clubes (e mais 16 estaduais previstos), o `import.meta.glob` embutia `dados/definicoes` num chunk JS de 2,21 MB (224 módulos), gerando aviso no Vite, parse JS pesado no celular e uma reserialização via `JSON.stringify` antes de enviar ao núcleo WASM.
- **Decisão:** um plugin do Vite (`web/vite.config.ts` + `web/scripts/empacotar-definicoes.ts`) empacota e minifica os JSONs em um único arquivo estático `definicoes.json` (servido do disco em `dev`/`dev:local` e emitido no build), baixado via `fetch` em paralelo ao runtime .NET e entregue como texto bruto direto ao `ApiJson.CarregarDefinicoes`. O nome fixo `definicoes.json` evita acumular arquivos antigos no cache *rede primeiro* do service worker (`sw.js`). Na interface, `estado` e `financas` passaram a ser memoizados por versão em `JogoEmAndamento.tsx` para evitar leituras repetidas na ponte WASM em mudanças locais de tela.
- **Consequência:** o chunk JS das definições desapareceu (módulos do build caíram de 224 para 40, sem aviso de tamanho) e o payload caiu para 1,51 MB bruto (149 kB gzip), sem parse JS nem `JSON.stringify` na abertura. Novos estaduais não aumentam mais o bundle JavaScript.

### D-047 · Copa do Brasil ao vivo e pênaltis lance a lance com ordem de batedores (2026-11-28)
- **Contexto:** na D-040 a Copa do Brasil era simulada automaticamente dentro de `ConcluirRodada`, impedindo o jogador de escalar/poupar para o mata-mata ou acompanhar os jogos e pênaltis ao vivo.
- **Decisão:**
  - **Etapa própria:** depois das rodadas do calendário da Copa (`3, 7, 9, ...`), `Temporada.CopaPendente` abre a etapa da Copa como uma rodada própria. Se o clube do jogador **não** participa dela (já eliminado ou cabeça na 1ª fase), `Carreira` simula automaticamente na virada da rodada para não interromper o Brasileirão.
  - **Pênaltis ao vivo (`DisputaPenaltisEmAndamento`):** compartilha a lógica e a seed de `Penaltis.cs` (mesmo resultado no modo rápido e ao vivo com a ordem padrão). Quando um jogo decisivo do jogador empata no agregado (na Copa ou nos Estaduais), o jogo pausa (`pausa: 'penaltis'`) e abre um modal listando os jogadores em campo (posição, finalização, condição) na ordem sugerida, permitindo subir/descer batedores antes de iniciar as cobranças lance a lance.
  - **Save:** `CopaPendente` é derivável de `RodadaAtual` + `Copa.Disputados`; o formato do save não muda.
- **Consequência:** o jogador escala e decide a Copa do Brasil ao vivo com placar agregado em tempo real e disputa de pênaltis interativa, sem quebrar saves antigos nem a calibração.

### D-048 · Competições continentais: Libertadores e Sul-Americana (2026-11-28)
- **Contexto:** o último item do backlog do MVP era disputar Libertadores e Sul-Americana e ligar `VagasContinentais` (D-037) na virada de temporada.
- **Decisão:**
  - **Formato:** chave de 16 clubes em cada torneio (Oitavas, Quartas e Semifinal em ida e volta; Final em jogo único e campo neutro; pênaltis no empate do agregado, sem gol fora). Os brasileiros classificados são completados por 19 clubes sul-americanos de `CatalogoContinental`, com elencos gerados deterministicamente pela seed em memória (sem aumentar `dados/definicoes` nem o save).
  - **Calendário:** 7 datas livres da Copa do Brasil (depois das rodadas `10, 12, 16, 18, 22, 24 e 35`), simuladas deterministicamente com `MotorDePartida` + `Penaltis`, pagando premiação aos brasileiros que avançam.
  - **Classificação anual:** na 1ª temporada entram pela reputação na Série A (top 7 Libertadores, 8º–13º Sul-Americana). Na virada de temporada, `FimDeTemporada` chama `VagasContinentais.Distribuir` com Série A, rebaixados, campeões continentais brasileiros e finalistas da Copa do Brasil, alimentando a temporada seguinte e exibindo o quadro de classificados no Fim de Temporada.
- **Consequência:** fecha o backlog do MVP (Fase 1). A aba "Continentais" na Classificação mostra os dois chaveamentos. Jogar partidas continentais ao vivo e altitude ficam para a Fase 2F.

### D-049 · Diretoria: metas, confiança, demissão, propostas e histórico (2026-11-28)
- **Contexto:** primeira entrega da Fase 2A (Carreira), dando consequência real às campanhas sem sair da regra dos 10 segundos.
- **Decisão:**
  - **Meta:** definida automaticamente pela reputação relativa do clube na divisão (`Diretoria.DefinirMeta`).
  - **Confiança (0–100):** começa em 65 (70 em clube novo), varia a cada rodada do Brasileirão por resultado e posição frente à meta (a partir da rodada 8). Confiança ≤ 10 a partir da rodada 8 gera demissão com 3 propostas imediatas de clubes disponíveis (sorteadas pela seed).
  - **Propostas no fim de ano:** cumprir a meta ou conquistar título gera até 3 propostas de clubes maiores na tela de Fim de Temporada; `AceitarProposta` troca o clube da carreira e recalcula meta/tática.
  - **Save:** `Confianca`, `Demitido`, `Propostas` e `Historico` entram como campos opcionais em `SaveJson`, mantendo compatibilidade com saves antigos.
- **Consequência:** o jogador tem progressão de carreira (subir para clubes maiores ou se recuperar após demissão) com barra de confiança sempre visível no painel lateral.

### D-050 · Estádio, CT/base e foco de treino simples (2026-11-28)
- **Contexto:** primeira entrega da Fase 2D, dando destino estratégico ao caixa do clube sem criar telas novas nem sair da regra dos 10 segundos.
- **Decisão:**
  - **Ampliação do estádio:** +5.000 lugares por obra (até o teto de 250.000), custo `R$ 10 mi + (capacidade / 5.000) × R$ 2 mi`, lançado na nova categoria `Infraestrutura`.
  - **CT e base (níveis 1 a 5):** custos de R$ 12 mi, 25 mi, 45 mi e 75 mi. Cada nível acima de 1 dá `+1` de recuperação física entre rodadas e `+2` de bônus nas revelações da base.
  - **Foco de treino (`Equilibrado`, `Fisico`, `Ataque`, `Defesa`):** `Fisico` dá `+4` de recuperação física por rodada.
  - **UI e Save:** tudo integrado na tela Finanças (cartão "Estrutura e Treino"); `NivelCt` e `FocoTreino` salvos como campos opcionais no `ClubeSave` (saves antigos carregam no nível 1 / Equilibrado).
- **Consequência:** o jogador pode reinvestir lucros em receita recorrente (bilheteria) e desgaste/base, mantendo saves e calibração intactos.

### D-051 · Libertadores e Sul-Americana ao vivo (2026-11-28)
- **Contexto:** na D-048 as partidas continentais eram simuladas automaticamente no fim das rodadas `10, 12, 16, 18, 22, 24 e 35`.
- **Decisão:** `Temporada.ContinentalPendente` abre a etapa continental como rodada própria (`IniciarEtapaContinental` / `ConcluirEtapaContinental`), no mesmo modelo da Copa do Brasil (D-047). Quando o clube do jogador não participa da etapa, `Carreira` simula automaticamente na virada da rodada; quando participa, o `PainelPartida` exibe o confronto e o jogador pode escalar e jogar ao vivo com agregado e pênaltis lance a lance (incluindo o modal de ordem dos batedores).
- **Consequência:** todos os mata-matas do jogo (Estaduais, Copa do Brasil, Libertadores e Sul-Americana) são jogáveis ao vivo, sem alterar o formato do save.

### D-052 · Propostas recebidas da IA e do exterior (2026-11-28)
- **Contexto:** o mercado era unilateral (o jogador só vendia quando ia buscar oferta). Propostas chegando na janela criam decisões tensas e realistas.
- **Decisão:** em cada rodada com a janela aberta, `Transferencias.GerarPropostaRecebida` tem 45% de chance (seed determinística) de gerar uma proposta por um dos 15 melhores jogadores do elenco (até 2 pendentes). Destaques (força ≥ 74) podem receber ofertas do exterior (`compradorId: "exterior"`, removendo o jogador do mundo nacional e creditando o valor no caixa). O jogador pode **Aceitar**, **Pedir +20%** (55% de chance de o comprador subir a oferta; senão desiste) ou **Recusar**. Quando a janela fecha, propostas pendentes expiram.
- **Consequência:** mercado vivo nas janelas, sem alterar o formato do save nem quebrar a calibração.

### D-053 · Base opcional, olheiros pelo mundo e dica do analista (2026-11-28)
- **Contexto:** dar utilidade tangível ao nível do CT, permitir garimpar jovens e jogadores prontos fora do mercado comum e oferecer suporte tático rápido sem quebrar a regra dos 10 segundos.
- **Decisão:**
  - **Base opcional (`BaseEOlheiros.GerarBase`):** gera 4 garotos (16–18 anos) por temporada, escalando com `NivelCt`, exibidos na tela Elenco com potencial em 1–5 estrelas e botão **Promover** (contrato de 4 anos, salário reduzido). Opcional: ignorar a base não trava nada.
  - **Olheiros (`EnviarOlheiro` / `AvancarOlheiro`):** na tela Mercado, escolhe região (`BrasilInterior`, `AmericaDoSul`, `Africa`, `Europa`) e perfil (`Jovem` 17–21 ou `Pronto` 22–31); paga taxa de viagem na categoria `Infraestrutura` e após 3 rodadas recebe 3 jogadores exclusivos para contratar pelo valor de mercado ou descartar.
  - **Analista (`BaseEOlheiros.DicaDoAnalista`):** 1 linha de leitura tática do próximo adversário no `PainelPartida` (lado defensivo mais fraco ou diferença de força do elenco).
- **Consequência:** aprofunda elenco, mercado e pré-jogo mantendo telas enxutas, determinismo pela seed e compatibilidade total com saves antigos.

### D-054 · Série D (2026-11-29)
- **Contexto:** expandir a pirâmide nacional para 4 divisões (80 clubes jogáveis) mantendo o loop simples (regra dos 10 segundos).
- **Decisão:** 20 clubes reais já presentes nos Estaduais (com elencos reais em `elencos-estaduais.txt`, cobrindo todos os 11 estados do jogo) passam para a `divisão 4` (`serie-d`), em turno e returno: 4 sobem direto para a Série C, e a Série C passa a rebaixar 4. Na Copa do Brasil, acima de 64 clubes nacionais entram os 64 melhores por divisão e reputação (32 jogos na 1ª fase). Nas finanças, a Série D recebe cota mínima anual de participação (`CotaTvMinimaSerieD = R$ 7,5 mi`, equivalente a ~R$ 3,4 mi líquidos após custos operacionais) para manter clubes menores e rebaixados da C viáveis em carreiras longas.
- **Consequência:** 80 clubes nacionais em 4 divisões; calibração (`Jogo.Calibracao`) ajustada proporcionalmente para 80 clubes (gols por jogo 2,25–2,70 e transferências/ano 15–115) e passando em todas as metas.

### D-055 · Prêmios da temporada e Jornal da rodada (2026-11-29)
- **Contexto:** dar mais imersão à carreira sem adicionar complexidade de tela ou aumentar o tamanho do save.
- **Decisão:** `PremiosDaTemporada` calcula deterministicamente 4 prêmios individuais da divisão do jogador no encerramento da temporada (Bola de Ouro, Artilheiro, Melhor Goleiro pela defesa menos vazada e Revelação ≤ 21 anos), exibidos na tela `FimDeTemporada`. `JornalDaRodada` gera até 4 manchetes curtas a partir da última rodada disputada, transferências e tabela (goleadas, zebras, grandes contratações, pressão em grandes no Z4 e liderança), exibidas no painel `Início`.
- **Consequência:** zero impacto no formato de save e na calibração; 100% determinístico e testado em `PremiosEJornalTestes`.

### D-056 · Clima, gramado e altitude (2026-11-29)
- **Contexto:** dar mais tempero tático às partidas (principalmente jogos fora na Libertadores/Sul-Americana na altitude e jogos em regiões quentes ou sob chuva) sem quebrar a calibração nem complicar a interface.
- **Decisão:** `CondicoesPartida` recebe `Clima` (`Ameno`, `Chuva`, `Calor`), `EstadoGramado` (`Bom`, `Pesado`) e `AltitudeMetros` (La Paz 3.640 m, Quito 2.850 m, Bogotá 2.640 m). `ClimaEAltitude.ParaPartida` gera as condições deterministicamente por UF/estádio e seed. No `MotorDePartida`, calor (`+8%`) e gramado pesado (`+4%`) aumentam o desgaste; altitude ≥ 2.500 m reduz o rendimento do visitante (`-4%`) e aumenta seu desgaste (`+25%`). Quando há condição especial, `AoVivo.tsx` exibe o resumo em 1 linha abaixo do placar.
- **Consequência:** 100% determinístico, retrocompatível (`CondicoesPartida.Padrao` mantém os testes existentes e a calibração), coberto por `CondicoesPartidaTestes`.

### D-057 · Série C e Série D oficiais + Libertadores e Sul-Americana de 32 clubes (2026-11-30)
- **Contexto:** substituir formatos genéricos pelas regras oficiais da CBF e CONMEBOL (temporada 2026 real e sorteios dinâmicos a partir de 2027).
- **Decisão:** Série C em 19 rodadas + 2 quadrangulares + Final; Série D em 2 grupos de 10 + Quartas valendo acesso + Semifinal + Final; Libertadores e Sul-Americana com 32 clubes (8 grupos A–H), 77 clubes sul-americanos com cores/altitudes reais, grupos reais de 2026 e sorteio por 4 potes com trava de país em 2027+; pré-Libertadores com queda para Sul-Americana; auto-skip de datas vazias de estaduais/outras divisões.
- **Consequência:** competições fiéis ao calendário real sem rodadas ociosas para o jogador.

### D-058 · Placar ao vivo com autor do gol e sons retrô opcionais (2026-11-30)
- **Contexto:** enriquecer a mesa verde-gramado do modo ao vivo com feedback sonoro e visual imediato.
- **Decisão:** `PlacarAoVivoDto.UltimoGol` exibe o autor e o minuto/tempo do último gol em cada linha da rodada; `web/src/sons.ts` sintetiza apito e gol via Web Audio API sem arquivos externos, com botão de mudo persistido em `localStorage`.
- **Consequência:** zero assets binários novos e experiência nostálgica completa.

### D-059 · Supercopa Rei, Recopa Sul-Americana e Mundial de Clubes (2026-11-30)
- **Contexto:** recompensar campeões da temporada com finais únicas especiais e premiação.
- **Decisão:** `TorneiosEspeciais` adiciona Supercopa Rei (R$ 10 mi), Recopa Sul-Americana (R$ 12 mi) e Mundial de Clubes (R$ 30 mi contra gigantes europeus), disparados em 2026 para Flamengo/Corinthians e dinamicamente a cada virada de temporada, jogáveis direto no painel Início com registro no histórico de títulos.
- **Consequência:** fecha o ciclo de taças do calendário brasileiro e internacional.

### D-060 · Empréstimo bancário e empréstimo de jovens no Mercado (2026-11-30)
- **Contexto:** ampliar opções financeiras e de elenco para clubes de orçamento curto.
- **Decisão:** Finanças permite empréstimo bancário (15% de juros, 20 parcelas automáticas por rodada, quitação antecipada, persistido no save); Mercado permite trazer jogadores ≤ 23 anos por empréstimo de 1 temporada pagando 50% do salário e sem taxa de transferência.
- **Consequência:** mais estratégia de gestão sem quebrar o equilíbrio econômico da calibração.

### D-061 · Editor de clubes/elencos e patches `.json` (2026-11-30)
- **Contexto:** permitir customização total da base de clubes e compartilhamento de patches pela comunidade.
- **Decisão:** tela `Editor.tsx` acessível do menu inicial e da seleção de clube, editando em memória os JSONs de `clubes/*.json` (nome, sigla, cores, estádio, caixa, torcida e elenco), com exportação/importação de patches `.json` e validação imediata via `nucleo.carregarDefinicoes`.
- **Consequência:** editor completo no navegador sem alterar o núcleo C#.

### D-062 · Convite da Seleção Brasileira — Copa América e Copa do Mundo (2026-11-30)
- **Contexto:** coroamento de carreira para treinadores em destaque na Série A ou campeões de grandes taças.
- **Decisão:** `SelecaoBrasileira` avalia convite da CBF durante a Série A (G3 a partir da rodada 15) ou no fim da temporada (G4 / campeão da Copa do Brasil ou Libertadores). Ao aceitar, o jogador convoca os 18 melhores atletas do país e disputa Copa do Mundo (anos pares) ou Copa América (anos ímpares) em mata-mata (Quartas, Semifinal e Final) com registro do título no histórico.
- **Consequência:** progressão máxima de carreira mantendo determinismo pela seed e compatibilidade com saves.
