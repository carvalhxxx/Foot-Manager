# Definições do jogo base

Ligas, clubes e jogadores **reais** em JSON (atributos estimados pelo jogo): 87 clubes, sendo 60 das Séries A, B e C e 27 que só jogam o estadual (Paulistão, Carioca, Mineiro e Gauchão), com elencos de 25 a 30 jogadores, além dos estaduais em `estaduais.json`. O formato está documentado em [`docs/FORMATO_DADOS.md`](../../docs/FORMATO_DADOS.md).

Estes arquivos são **gerados** pela ferramenta `tools/Jogo.GeradorDados` com a seed 2027:

```bash
dotnet run --project tools/Jogo.GeradorDados
```

Para criar um patch, copie esta pasta, edite os arquivos e aponte o jogo para a sua cópia.
