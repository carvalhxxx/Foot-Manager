using Jogo.Dominio;
using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Clubes;
using Jogo.Dominio.Jogadores;
using Jogo.Simulacao.Financas;
using Jogo.Simulacao.Geracao;

namespace Jogo.Simulacao.Mercado;

public enum RegiaoOlheiro
{
    BrasilInterior,
    AmericaDoSul,
    Africa,
    Europa,
}

public enum PerfilOlheiro
{
    Jovem,
    Pronto,
}

/// <summary>Missão de olheiro em andamento (volta com 3 descobertas quando RodadasRestantes chega a 0).</summary>
public sealed record MissaoOlheiro(RegiaoOlheiro Regiao, PerfilOlheiro Perfil, int RodadasRestantes);

/// <summary>
/// Categorias de base opcionais, olheiros pelo mundo e dica tática do analista (D-053).
/// Tudo puro e determinístico com seed.
/// </summary>
public static class BaseEOlheiros
{
    public const int DuracaoMissao = 3;
    public const int JogadoresNaBase = 4;
    public const int DescobertasPorMissao = 3;

    public static decimal CustoMissao(RegiaoOlheiro regiao) => regiao switch
    {
        RegiaoOlheiro.BrasilInterior => 400_000m,
        RegiaoOlheiro.AmericaDoSul => 1_000_000m,
        RegiaoOlheiro.Africa => 1_200_000m,
        _ => 2_500_000m,
    };

    /// <summary>Converte potencial oculto (1–99) em 1 a 5 estrelas para exibição.</summary>
    public static int EstrelasPotencial(int potencial) => potencial switch
    {
        >= 84 => 5,
        >= 77 => 4,
        >= 70 => 3,
        >= 63 => 2,
        _ => 1,
    };

    /// <summary>Gera os garotos da base (16–18 anos) para a temporada, escalando com o nível do CT.</summary>
    public static List<Jogador> GerarBase(Clube clube, int temporada, ref int proximoId, IGeradorAleatorio aleatorio)
    {
        ArgumentNullException.ThrowIfNull(clube);
        ArgumentNullException.ThrowIfNull(aleatorio);

        var gerador = new GeradorDeJogadores(aleatorio);
        var nomes = new GeradorDeNomes(aleatorio);
        var bonusCt = Infraestrutura.BonusBase(clube);
        Posicao[] posicoes =
        [
            Posicao.Zagueiro, Posicao.LateralDireito, Posicao.LateralEsquerdo, Posicao.Volante,
            Posicao.MeiaCentral, Posicao.MeiaOfensivo, Posicao.PontaDireita, Posicao.PontaEsquerda, Posicao.Centroavante, Posicao.Goleiro,
        ];

        var lista = new List<Jogador>(JogadoresNaBase);
        var usados = clube.Elenco.Select(j => j.Nome).ToHashSet(StringComparer.Ordinal);
        for (var i = 0; i < JogadoresNaBase; i++)
        {
            var pos = posicoes[aleatorio.Proximo(0, posicoes.Length)];
            var idade = aleatorio.Proximo(16, 19);
            var forcaAlvo = Math.Clamp(52 + bonusCt + aleatorio.Proximo(0, 12), 50, 74);
            var j = gerador.Gerar(proximoId++, nomes.Gerar(usados), pos, forcaAlvo, clube.Id, temporada, idade: idade, alvoExato: true);
            j.EncerrarContrato();
            lista.Add(j);
        }

        return lista;
    }

    /// <summary>Gera 3 jogadores exclusivos descobertos por uma missão de olheiro.</summary>
    public static List<Jogador> GerarDescobertas(
        Clube clube, RegiaoOlheiro regiao, PerfilOlheiro perfil, int temporada, ref int proximoId, IGeradorAleatorio aleatorio)
    {
        ArgumentNullException.ThrowIfNull(clube);
        ArgumentNullException.ThrowIfNull(aleatorio);

        var gerador = new GeradorDeJogadores(aleatorio);
        var nomes = new GeradorDeNomes(aleatorio);
        var bonusRegiao = regiao switch
        {
            RegiaoOlheiro.BrasilInterior => 0,
            RegiaoOlheiro.AmericaDoSul => 4,
            RegiaoOlheiro.Africa => 3,
            _ => 8,
        };
        var bonusCt = Infraestrutura.BonusBase(clube) / 2;
        Posicao[] posicoes =
        [
            Posicao.Goleiro, Posicao.Zagueiro, Posicao.LateralDireito, Posicao.LateralEsquerdo,
            Posicao.Volante, Posicao.MeiaCentral, Posicao.MeiaOfensivo, Posicao.PontaDireita, Posicao.PontaEsquerda, Posicao.Centroavante,
        ];

        var lista = new List<Jogador>(DescobertasPorMissao);
        var usados = clube.Elenco.Select(j => j.Nome).ToHashSet(StringComparer.Ordinal);
        for (var i = 0; i < DescobertasPorMissao; i++)
        {
            var pos = posicoes[aleatorio.Proximo(0, posicoes.Length)];
            var idade = perfil == PerfilOlheiro.Jovem ? aleatorio.Proximo(17, 22) : aleatorio.Proximo(22, 32);
            var baseForca = perfil == PerfilOlheiro.Jovem ? 60 : 65;
            var forcaAlvo = Math.Clamp(baseForca + bonusRegiao + bonusCt + aleatorio.Proximo(-3, 7), 56, 84);
            var j = gerador.Gerar(proximoId++, nomes.Gerar(usados), pos, forcaAlvo, clube.Id, temporada, idade: idade, alvoExato: true);
            j.EncerrarContrato();
            lista.Add(j);
        }

        return lista;
    }

    /// <summary>1 linha de dica tática do analista sobre o próximo adversário.</summary>
    public static string DicaDoAnalista(Clube meuClube, Clube adversario)
    {
        ArgumentNullException.ThrowIfNull(meuClube);
        ArgumentNullException.ThrowIfNull(adversario);

        static double MediaPos(Clube c, params Posicao[] pos)
        {
            var valores = c.Elenco.Where(j => j.Disponivel && pos.Contains(j.PosicaoPrincipal))
                .OrderByDescending(j => j.ForcaGeral).Take(2).Select(j => (double)j.ForcaGeral).ToArray();
            return valores.Length == 0 ? 50 : valores.Average();
        }

        var defEsq = MediaPos(adversario, Posicao.LateralEsquerdo, Posicao.AlaEsquerdo);
        var defDir = MediaPos(adversario, Posicao.LateralDireito, Posicao.AlaDireito);
        var defMeio = MediaPos(adversario, Posicao.Zagueiro, Posicao.Volante);

        if (defDir + 3 < defEsq && defDir + 3 < defMeio)
        {
            return $"Analista: lado direito defensivo do {adversario.Sigla} é o ponto mais fraco — ataques pela esquerda rendem mais.";
        }

        if (defEsq + 3 < defDir && defEsq + 3 < defMeio)
        {
            return $"Analista: lado esquerdo defensivo do {adversario.Sigla} é vulnerável — concentre ataques pela direita.";
        }

        var minhaForca = meuClube.Elenco.OrderByDescending(j => j.ForcaGeral).Take(11).Average(j => j.ForcaGeral);
        var rivalForca = adversario.Elenco.OrderByDescending(j => j.ForcaGeral).Take(11).Average(j => j.ForcaGeral);
        if (rivalForca - minhaForca >= 5)
        {
            return $"Analista: {adversario.Sigla} tem elenco superior — postura defensiva e marcação forte reduzem o risco.";
        }

        if (minhaForca - rivalForca >= 5)
        {
            return $"Analista: seu elenco é superior ao do {adversario.Sigla} — vale jogar ofensivo para pressionar.";
        }

        return $"Analista: confronto equilibrado contra o {adversario.Sigla} — controle do meio-campo será decisivo.";
    }
}
