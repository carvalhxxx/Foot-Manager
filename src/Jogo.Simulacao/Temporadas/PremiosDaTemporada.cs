using Jogo.Dominio;
using Jogo.Dominio.Competicoes;
using Jogo.Dominio.Jogadores;

namespace Jogo.Simulacao.Temporadas;

/// <summary>Um prêmio individual entregue ao fim da temporada.</summary>
public sealed record PremioJogador(string JogadorNome, string ClubeSigla, string Detalhe);

/// <summary>Premiação individual de uma divisão ao fim da temporada (2A).</summary>
public sealed record PremiosDivisao(
    string DivisaoNome,
    PremioJogador? Craque,
    PremioJogador? Artilheiro,
    PremioJogador? MelhorGoleiro,
    PremioJogador? Revelacao);

/// <summary>
/// Calcula os prêmios individuais do fim de temporada (Bola de Ouro, Artilheiro, Melhor Goleiro e Revelação)
/// de forma puramente determinística a partir da tabela, artilharia e elencos.
/// </summary>
public static class PremiosDaTemporada
{
    public const int IdadeMaximaRevelacao = 21;

    public static PremiosDivisao Calcular(Temporada temporada, Mundo mundo, string divisaoId)
    {
        ArgumentNullException.ThrowIfNull(temporada);
        ArgumentNullException.ThrowIfNull(mundo);
        var divisao = mundo.Divisoes.First(d => d.Id == divisaoId);
        var tabela = temporada.Tabela(divisaoId);
        var artilharia = temporada.Artilharia(divisaoId);
        var golsPorJogador = artilharia.ToDictionary(a => a.JogadorId, a => a.Gols);
        var g4 = tabela.Take(4).Select(l => l.ClubeId).ToHashSet(StringComparer.Ordinal);

        var jogadoresDaDivisao = divisao.ClubeIds
            .Select(mundo.Clube)
            .SelectMany(c => c.Elenco.Select(j => (Clube: c, Jogador: j, Gols: golsPorJogador.GetValueOrDefault(j.Id))))
            .ToArray();

        // 1. Bola de Ouro / Craque do Campeonato
        var craqueItem = jogadoresDaDivisao
            .OrderByDescending(x => x.Jogador.ForcaGeral + (x.Gols * 3.5) + (g4.Contains(x.Clube.Id) ? 6.0 : 0.0))
            .ThenByDescending(x => x.Gols)
            .ThenByDescending(x => x.Jogador.ForcaGeral)
            .ThenBy(x => x.Jogador.Id)
            .FirstOrDefault();
        var craque = craqueItem.Jogador is null
            ? null
            : new PremioJogador(
                craqueItem.Jogador.Nome,
                craqueItem.Clube.Sigla,
                craqueItem.Gols > 0
                    ? $"força {craqueItem.Jogador.ForcaGeral} · {craqueItem.Gols} gols"
                    : $"força {craqueItem.Jogador.ForcaGeral}");

        // 2. Artilheiro
        var artilheiroItem = artilharia.FirstOrDefault();
        var nomeArtilheiro = artilheiroItem is null
            ? null
            : mundo.Clubes.SelectMany(c => c.Elenco).Concat(mundo.AgentesLivres)
                .FirstOrDefault(j => j.Id == artilheiroItem.JogadorId)?.Nome;
        var artilheiro = artilheiroItem is null || nomeArtilheiro is null
            ? null
            : new PremioJogador(
                nomeArtilheiro,
                mundo.Clube(artilheiroItem.ClubeId).Sigla,
                $"{artilheiroItem.Gols} gols");

        // 3. Melhor Goleiro (titular da defesa menos vazada)
        var melhorDefesa = tabela
            .OrderBy(l => l.GolsContra)
            .ThenBy(l => l.Posicao)
            .FirstOrDefault();
        PremioJogador? melhorGoleiro = null;
        if (melhorDefesa is not null)
        {
            var clubeDefesa = mundo.Clube(melhorDefesa.ClubeId);
            var goleiro = clubeDefesa.Elenco
                .Where(j => j.PosicaoPrincipal == Posicao.Goleiro)
                .OrderByDescending(j => j.ForcaGeral)
                .ThenBy(j => j.Id)
                .FirstOrDefault();
            if (goleiro is not null)
            {
                melhorGoleiro = new PremioJogador(
                    goleiro.Nome,
                    clubeDefesa.Sigla,
                    $"{melhorDefesa.GolsContra} gols sofridos");
            }
        }

        // 4. Revelação (<= 21 anos)
        var revelacaoItem = jogadoresDaDivisao
            .Where(x => x.Jogador.Idade <= IdadeMaximaRevelacao)
            .OrderByDescending(x => x.Jogador.ForcaGeral + (x.Gols * 3.0))
            .ThenByDescending(x => x.Gols)
            .ThenBy(x => x.Jogador.Idade)
            .ThenBy(x => x.Jogador.Id)
            .FirstOrDefault();
        var revelacao = revelacaoItem.Jogador is null
            ? null
            : new PremioJogador(
                revelacaoItem.Jogador.Nome,
                revelacaoItem.Clube.Sigla,
                revelacaoItem.Gols > 0
                    ? $"{revelacaoItem.Jogador.Idade} anos · {revelacaoItem.Gols} gols"
                    : $"{revelacaoItem.Jogador.Idade} anos · força {revelacaoItem.Jogador.ForcaGeral}");

        return new PremiosDivisao(divisao.Nome, craque, artilheiro, melhorGoleiro, revelacao);
    }
}
