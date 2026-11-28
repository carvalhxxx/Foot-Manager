# Formato de dados (definições abertas) · versão 1

O jogo lê ligas, clubes e jogadores de arquivos JSON. A pasta padrão é `dados/definicoes/`, e um **patch** é simplesmente outra pasta com a mesma estrutura.

## Estrutura da pasta

```
minha-pasta/
  manifesto.json        nome do pacote, autor e temporada inicial
  divisoes.json         divisões e quais clubes jogam em cada uma
  estaduais.json        opcional: estaduais (formato, grupos e mata-mata)
  clubes/
    porto-alegre-fc.json   um arquivo por clube, com o elenco dentro
    uniao-paulista.json
    ...
```

Um arquivo por clube facilita editar um time sem mexer no resto e revisar mudanças no Git.

## Regras gerais

- **Codificação:** UTF-8. Acentos são escritos normalmente (`"União"`).
- **Comentários** (`// ...`) e **vírgula sobrando** no fim de listas são aceitos.
- **`versaoFormato`** é obrigatório em todo arquivo. O jogo recusa, com mensagem clara, arquivos de uma versão mais nova que a dele.
- **Identificadores** (`id` de clubes e divisões): letras minúsculas sem acento, dígitos e hífen. Ex.: `ceara-atletico`, `serie-b`.
- O **nome do arquivo do clube** precisa ser igual ao `id` dele (`clubes/ceara-atletico.json` → `"id": "ceara-atletico"`).
- **Todos os campos são obrigatórios**, exceto os marcados como opcionais.
- **Campos desconhecidos são ignorados**, para que patches feitos para versões futuras não quebrem à toa.
- Dinheiro é em **reais**, com ponto decimal (`1234567.89`).

## manifesto.json

```jsonc
{
  "versaoFormato": 1,
  "nome": "Foot Manager BR · Base oficial",
  "autor": "Equipe Foot Manager",          // opcional
  "descricao": "Clubes fictícios 2027",    // opcional
  "temporadaInicial": 2027
}
```

## divisoes.json

```jsonc
{
  "versaoFormato": 1,
  "divisoes": [
    {
      "id": "serie-a",
      "nome": "Série A",
      "nivel": 1,                 // 1 é a divisão mais alta; níveis sem buracos (1, 2, 3...)
      "vagasAcesso": 0,           // a primeira divisão não tem acesso
      "vagasRebaixamento": 4,
      "clubes": ["porto-alegre-fc", "uniao-paulista", "..."]
    },
    {
      "id": "serie-b",
      "nome": "Série B",
      "nivel": 2,
      "vagasAcesso": 4,           // precisa ser igual ao rebaixamento da divisão de cima
      "vagasRebaixamento": 0,     // a última divisão não rebaixa
      "vagasDiretas": 2,          // opcional: 2 sobem direto; as outras 2 vagas saem do playoff (3º x 6º, 4º x 5º)
      "clubes": ["ceara-atletico", "..."]
    }
  ]
}
```

Regras:
- Número **par** de clubes por divisão (mínimo 2). Uma divisão de N clubes tem (N − 1) × 2 rodadas.
- Cada clube aparece em **uma e só uma** divisão, e todo arquivo em `clubes/` precisa estar em alguma divisão.
- Acesso e rebaixamento valem no máximo metade dos clubes da divisão.
- `vagasDiretas` (opcional, padrão = `vagasAcesso`): quantas vagas de acesso vão direto pela tabela. Cada vaga restante vira um confronto de ida e volta logo depois da última rodada: o melhor colocado da faixa enfrenta o pior (com 2 diretas e 4 de acesso: 3º x 6º e 4º x 5º). A volta é na casa do melhor colocado e, com empate no agregado, ele se classifica.

## estaduais.json (opcional)

Estaduais jogados antes da 1ª rodada do Brasileirão. Sem o arquivo, o mundo não tem estaduais.

```jsonc
{
  "versaoFormato": 1,
  "estaduais": [
    {
      "id": "paulista",
      "uf": "SP",
      "nome": "Paulistão",
      "rebaixados": 2,                 // últimos da campanha na fase de liga (informativo)
      "liga": {
        "nome": "Primeira fase",
        "turnos": 1,                   // 1 ou 2
        "modo": "Potes",               // DentroDoGrupo (padrão), Cruzado ou Potes
        "jogosContraOutrosPotes": 5,   // só nos potes
        "umaTabela": false,            // opcional: grupos só para o cruzamento, com tabela única (Goiano, Paraense)
        "grupos": [["santos", "palmeiras", "sao-paulo", "corinthians"], ["..."]]
      },
      "mataMata": {                    // opcional
        "nome": "Mata-mata",
        "chaveamento": "Geral",        // Geral (1º x 8º, 4º x 5º...), CruzadoPorGrupo (1º do A x 2º do B) ou DentroDoGrupo (A1 x A4, B2 x B3...) ou DentroDoGrupoAteASemi
        "selecao": "PorGrupo",         // opcional: PorGrupo (padrão) ou LideresEMelhoresSegundos
        "vagas": 6,                    // opcional: menos que a chave; os melhores folgam na 1ª etapa (só chave Geral)
        "etapas": [
          { "nome": "Quartas de final", "idaEVolta": false, "desempate": "Penaltis" },
          { "nome": "Semifinal", "idaEVolta": true, "desempate": "Penaltis", "sorteio": true },
          { "nome": "Final", "idaEVolta": false, "desempate": "MelhorCampanha", "campoNeutro": true }
        ]
      },
      "segundaFase": {                 // opcional: os primeiros de cada grupo formam grupos novos, sem levar pontos (Cearense)
        "nome": "Segunda fase",
        "porGrupo": 3,
        "turnos": 1
      },
      "copa": {                        // opcional: copa paralela
        "nome": "Taça Rio",
        "daEtapa": 1,                  // eliminados desta etapa do mata-mata; 0 = melhores fora do mata-mata
        "reforcoDaEtapa": 2,           // opcional: eliminados desta etapa entram na 2ª etapa da copa
        "etapas": [{ "nome": "Final", "idaEVolta": false, "desempate": "Penaltis" }]
      },
      "grupoDoRebaixamento": {         // opcional: substitui "rebaixados" da fase de liga
        "nome": "Grupo X",
        "porGrupo": 2,                 // últimos de cada grupo que vão para ele
        "turnos": 2,
        "rebaixados": 1,
        "repescagem": 1,               // opcional, informativo
        "mataMata": false,             // opcional: confrontos cruzados (5º A x 6º B...) em vez de grupo; cai quem perde
        "bonusAoMelhor": 0             // opcional: pontos de saída para o melhor da faixa (o melhor 5º)
      }
    }
  ]
}
```

Regras:
- Cada clube pode estar em **um** estadual, além da sua divisão. Um clube que não está em nenhuma divisão precisa estar em um estadual (joga só o estadual).
- `DentroDoGrupo`: todos contra todos em cada grupo (com folga se o grupo for ímpar). `Cruzado`: cada clube enfrenta os dos outros grupos. `Potes`: todos do próprio pote e mais `jogosContraOutrosPotes` sorteados de outros potes, numa tabela só, em turno único.
- O mata-mata tem 1 a 4 etapas e recebe 2, 4, 8 ou 16 clubes. O melhor colocado manda o jogo único ou a volta. `MelhorCampanha` dá a vaga ao melhor colocado quando o confronto termina empatado. `sorteio` sorteia os confrontos da etapa pela seed. `campoNeutro` tira a vantagem de mando e a bilheteria.
- Depois da fase de liga, o mata-mata, a copa paralela e o grupo do rebaixamento correm em paralelo, cada um nas suas datas. A copa tem 1 a 3 etapas e recebe exatamente os eliminados da etapa `daEtapa` (ou, com 0, os melhores que não foram ao mata-mata nem ao grupo do rebaixamento).

## clubes/&lt;id&gt;.json

```jsonc
{
  "versaoFormato": 1,
  "id": "porto-alegre-fc",
  "nome": "Porto Alegre FC",
  "sigla": "PAF",                      // 3 letras maiúsculas, sem acento
  "cidade": "Porto Alegre",
  "uf": "RS",                          // sigla de estado brasileiro válida
  "cores": { "primaria": "#0A3D91", "secundaria": "#FFFFFF" },   // formato #RRGGBB
  "estadio": { "nome": "Arena do Guaíba", "capacidade": 45000 }, // 1.000 a 250.000
  "torcida": 70,                       // tamanho da torcida, 1 a 100
  "reputacao": 65,                     // 1 a 100
  "caixa": 5000000.00,                 // saldo inicial em reais (pode ser negativo)
  "elenco": [
    {
      "id": 1001,                      // número inteiro positivo, único em todo o mundo
      "nome": "Luizão",
      "idade": 27,                     // 15 a 50
      "posicao": "ATA",
      "posicoesSecundarias": ["SA"],   // opcional, no máximo 2, sem repetir a principal
      "atributos": {                   // todos de 1 a 20
        "finalizacao": 17, "passe": 10, "desarme": 4, "drible": 13,
        "velocidade": 14, "resistencia": 12, "decisao": 15, "determinacao": 13,
        "reflexos": 2, "posicionamento": 3
      },
      "ocultos": {
        "potencial": 82,               // teto de força geral, 1 a 99
        "propensaoLesao": 8,           // 1 a 20 (maior = mais lesões)
        "profissionalismo": 14         // 1 a 20 (maior = evolui melhor)
      },
      "salario": 85000.00,             // mensal, em reais (maior que zero)
      "contratoAte": 2029              // última temporada do contrato
    }
  ]
}
```

### Posições (siglas)

| Sigla | Posição | Sigla | Posição |
|---|---|---|---|
| `GOL` | Goleiro | `MC` | Meia Central |
| `ZAG` | Zagueiro | `MD` | Meia Direito |
| `LD` | Lateral Direito | `ME` | Meia Esquerdo |
| `LE` | Lateral Esquerdo | `MO` | Meia Ofensivo |
| `ALD` | Ala Direito | `PD` | Ponta Direita |
| `ALE` | Ala Esquerdo | `PE` | Ponta Esquerda |
| `VOL` | Volante | `SA` | Segundo Atacante |
| | | `ATA` | Centroavante |

### Atributos

Todo jogador tem os 10 atributos. Os goleiros devem ter Finalização e Drible baixos; os jogadores de linha, Reflexos e Posicionamento baixos. A **força geral** (1-99) não é gravada: o jogo calcula a partir dos atributos e da posição principal (ver D-015 em `docs/DECISOES.md`).

## Erros

Quando um patch tem problemas, o jogo lista **todos** de uma vez, cada um com arquivo, local e motivo. Exemplo:

```
clubes/porto-alegre-fc.json: Sigla "pa" inválida: use 3 letras maiúsculas sem acento.
clubes/porto-alegre-fc.json → elenco[1]: idade deve estar entre 15 e 50.
clubes/porto-alegre-fc.json → elenco[2].posicao: Posição "XYZ" desconhecida. Use uma de: GOL, ZAG, LD, ...
(conjunto): A divisão "serie-b" cita o clube "goiania-ec", que não existe.
```

Erros marcados como `(conjunto)` envolvem mais de um arquivo (clube ausente, jogador com id repetido, acesso e rebaixamento que não batem).

## Evolução do formato

- Campos novos entram sempre como **opcionais**, então patches da versão 1 continuam funcionando.
- Mudanças incompatíveis aumentam `versaoFormato`, e o jogo converte automaticamente as versões antigas que ainda suportar.
- Já previstos para a Fase 2 (opcionais): `estadio.gramado`, `estadio.estadoGramado`, `regiaoClimatica` e coordenadas da cidade.
