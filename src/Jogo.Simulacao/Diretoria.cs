using Jogo.Dominio;
using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Clubes;
using Jogo.Dominio.Competicoes;

namespace Jogo.Simulacao;

/// <summary>Registro resumido de uma temporada já concluída na carreira do treinador.</summary>
public sealed record RegistroDeCarreira(
    int Ano,
    string ClubeId,
    string ClubeNome,
    string DivisaoNome,
    int Posicao,
    IReadOnlyList<string> Titulos);

/// <summary>
/// Regras da diretoria (D-049): meta da temporada, variação de confiança (0–100), demissão e propostas de outros clubes.
/// Tudo puro e determinístico com seed.
/// </summary>
public static class Diretoria
{
    public const int ConfiancaInicial = 70;
    public const int ConfiancaNovoClube = 75;
    public const int LimiteDemissao = 10;
    public const int RodadaMinimaDemissao = 10;

    /// <summary>Meta de posição na divisão, baseada na reputação relativa do clube.</summary>
    public static (int Posicao, string Descricao) DefinirMeta(Mundo mundo, Clube clube, Divisao divisao)
    {
        ArgumentNullException.ThrowIfNull(mundo);
        ArgumentNullException.ThrowIfNull(clube);
        ArgumentNullException.ThrowIfNull(divisao);

        var ranking = divisao.ClubeIds
            .Select(mundo.Clube)
            .OrderByDescending(c => c.Reputacao)
            .ThenBy(c => c.Id, StringComparer.Ordinal)
            .ToList();
        var indice = ranking.FindIndex(c => c.Id == clube.Id) + 1;

        return divisao.Nivel switch
        {
            1 => indice <= 3 ? (3, "Brigar pelo título (top 3)")
                : indice <= 8 ? (6, "Vaga na Libertadores (top 6)")
                : indice <= 14 ? (12, "Meio de tabela (top 12)")
                : (16, "Permanecer na Série A (top 16)"),
            2 => indice <= 6 ? (4, "Subir para a Série A (top 4)")
                : indice <= 14 ? (12, "Meio de tabela (top 12)")
                : (16, "Permanecer na Série B (top 16)"),
            _ => indice <= 6 ? (4, "Subir para a Série B (top 4)")
                : (10, "Boa campanha (top 10)"),
        };
    }

    /// <summary>Atualiza a confiança (0–100) após uma rodada do Brasileirão.</summary>
    public static int AtualizarConfianca(int atual, int golsPro, int golsContra, int posicaoAtual, int metaPosicao, int rodada)
    {
        var delta = golsPro > golsContra ? 3 : golsPro == golsContra ? 0 : -3;
        if (rodada >= RodadaMinimaDemissao)
        {
            if (posicaoAtual <= metaPosicao)
            {
                delta += 1;
            }
            else if (posicaoAtual >= metaPosicao + 5)
            {
                delta -= 2;
            }
        }

        return Math.Clamp(atual + delta, 0, 100);
    }

    public static bool DeveDemitir(int confianca, int rodada) =>
        rodada >= RodadaMinimaDemissao && confianca <= LimiteDemissao;

    /// <summary>
    /// Gera até 3 propostas de outros clubes nacionais.
    /// Em demissão: clubes de reputação menor ou similar. Em fim de ano positivo: clubes maiores ou da divisão acima.
    /// </summary>
    public static IReadOnlyList<string> GerarPropostas(Mundo mundo, Clube atual, bool porDemissao, IGeradorAleatorio aleatorio)
    {
        ArgumentNullException.ThrowIfNull(mundo);
        ArgumentNullException.ThrowIfNull(atual);
        ArgumentNullException.ThrowIfNull(aleatorio);

        var outros = mundo.ClubesNacionais.Where(c => c.Id != atual.Id).ToList();
        var candidatos = porDemissao
            ? outros.Where(c => c.Reputacao <= atual.Reputacao + 2).OrderByDescending(c => c.Reputacao).ThenBy(c => c.Id, StringComparer.Ordinal).Take(12).ToList()
            : outros.Where(c => c.Reputacao > atual.Reputacao).OrderBy(c => c.Reputacao).ThenBy(c => c.Id, StringComparer.Ordinal).Take(12).ToList();

        if (candidatos.Count == 0 && porDemissao)
        {
            candidatos = [.. outros.OrderBy(c => c.Reputacao).ThenBy(c => c.Id, StringComparer.Ordinal).Take(6)];
        }

        for (var i = candidatos.Count - 1; i > 0; i--)
        {
            var j = aleatorio.Proximo(0, i + 1);
            (candidatos[i], candidatos[j]) = (candidatos[j], candidatos[i]);
        }

        return [.. candidatos.Take(3).OrderByDescending(c => c.Reputacao).ThenBy(c => c.Id, StringComparer.Ordinal).Select(c => c.Id)];
    }
}
