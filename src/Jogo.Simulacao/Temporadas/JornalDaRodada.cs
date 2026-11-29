using System.Globalization;
using Jogo.Dominio;
using Jogo.Simulacao.Mercado;

namespace Jogo.Simulacao.Temporadas;

/// <summary>Uma manchete curta gerada ao fim da rodada (2A).</summary>
public sealed record NoticiaDaRodada(string Categoria, string Manchete);

/// <summary>
/// Gera manchetes curtas e determinísticas da rodada (goleadas, zebras, grandes transferências,
/// pressão na diretoria e liderança) para dar vida ao campeonato.
/// </summary>
public static class JornalDaRodada
{
    public static IReadOnlyList<NoticiaDaRodada> Gerar(
        Temporada temporada,
        Mundo mundo,
        IReadOnlyList<Transferencia> transferencias,
        string minhaDivisaoId)
    {
        ArgumentNullException.ThrowIfNull(temporada);
        ArgumentNullException.ThrowIfNull(mundo);
        var noticias = new List<NoticiaDaRodada>();

        if (temporada.RodadaAtual > 0)
        {
            var jogos = temporada.Competicoes
                .SelectMany(c => c.Disputados
                    .TakeLast(c.Divisao.ClubeIds.Count / 2)
                    .Select(j => (DivisaoId: c.Divisao.Id, DivisaoNome: c.Divisao.Nome, Jogo: j.Placar)))
                .ToArray();

            // 1. Maior goleada da rodada (diferença >= 3)
            var goleada = jogos
                .Where(x => Math.Abs(x.Jogo.GolsMandante - x.Jogo.GolsVisitante) >= 3)
                .OrderByDescending(x => x.DivisaoId == minhaDivisaoId)
                .ThenByDescending(x => Math.Abs(x.Jogo.GolsMandante - x.Jogo.GolsVisitante))
                .ThenByDescending(x => x.Jogo.GolsMandante + x.Jogo.GolsVisitante)
                .ThenBy(x => x.Jogo.Jogo.MandanteId, StringComparer.Ordinal)
                .FirstOrDefault();
            if (goleada.Jogo is not null)
            {
                var mandanteVenceu = goleada.Jogo.GolsMandante > goleada.Jogo.GolsVisitante;
                var vencedor = mundo.Clube(mandanteVenceu ? goleada.Jogo.Jogo.MandanteId : goleada.Jogo.Jogo.VisitanteId).Nome;
                var perdedor = mundo.Clube(mandanteVenceu ? goleada.Jogo.Jogo.VisitanteId : goleada.Jogo.Jogo.MandanteId).Nome;
                var gv = Math.Max(goleada.Jogo.GolsMandante, goleada.Jogo.GolsVisitante);
                var gp = Math.Min(goleada.Jogo.GolsMandante, goleada.Jogo.GolsVisitante);
                noticias.Add(new NoticiaDaRodada("goleada", $"Goleada! {vencedor} faz {gv}×{gp} no {perdedor} pela {goleada.DivisaoNome}."));
            }

            // 2. Maior zebra da rodada (diferença de reputação >= 16)
            var zebra = jogos
                .Where(x => x.Jogo.GolsMandante != x.Jogo.GolsVisitante)
                .Select(x =>
                {
                    var mandanteVenceu = x.Jogo.GolsMandante > x.Jogo.GolsVisitante;
                    var v = mundo.Clube(mandanteVenceu ? x.Jogo.Jogo.MandanteId : x.Jogo.Jogo.VisitanteId);
                    var p = mundo.Clube(mandanteVenceu ? x.Jogo.Jogo.VisitanteId : x.Jogo.Jogo.MandanteId);
                    return (Vencedor: v, Perdedor: p, DiferencaRep: p.Reputacao - v.Reputacao, x.Jogo);
                })
                .Where(x => x.DiferencaRep >= 16)
                .OrderByDescending(x => x.DiferencaRep)
                .ThenBy(x => x.Vencedor.Id, StringComparer.Ordinal)
                .FirstOrDefault();
            if (zebra.Vencedor is not null)
            {
                var gv = Math.Max(zebra.Jogo.GolsMandante, zebra.Jogo.GolsVisitante);
                var gp = Math.Min(zebra.Jogo.GolsMandante, zebra.Jogo.GolsVisitante);
                noticias.Add(new NoticiaDaRodada("zebra", $"Zebra na rodada! {zebra.Vencedor.Nome} vence o {zebra.Perdedor.Nome} por {gv}×{gp}."));
            }
        }

        // 3. Grande contratação da rodada
        var maiorTransferencia = transferencias
            .Where(t => t.Valor > 0)
            .OrderByDescending(t => t.Valor)
            .ThenBy(t => t.JogadorId)
            .FirstOrDefault();
        if (maiorTransferencia is not null)
        {
            var comprador = mundo.Clube(maiorTransferencia.ParaClubeId).Nome;
            var valorTexto = FormatarValor(maiorTransferencia.Valor);
            noticias.Add(new NoticiaDaRodada("mercado", $"Mercado: {comprador} contrata {maiorTransferencia.Jogador} por {valorTexto}."));
        }

        // 4. Pressão em clube grande no Z4 da Série A (a partir da rodada 10)
        if (temporada.RodadaAtual >= 10 && mundo.Divisoes.Count > 0)
        {
            var serieA = mundo.Divisoes[0];
            var tabelaA = temporada.Tabela(serieA.Id);
            var z4 = tabelaA.TakeLast(serieA.VagasRebaixamento)
                .Select(l => (Linha: l, Clube: mundo.Clube(l.ClubeId)))
                .Where(x => x.Clube.Reputacao >= 75)
                .OrderByDescending(x => x.Clube.Reputacao)
                .ThenByDescending(x => x.Linha.Posicao)
                .FirstOrDefault();
            if (z4.Clube is not null)
            {
                noticias.Add(new NoticiaDaRodada("crise", $"Crise no {z4.Clube.Nome}: diretoria pressionada com o clube em {z4.Linha.Posicao}º na {serieA.Nome}."));
            }
        }

        // 5. Liderança na divisão do jogador (a partir da rodada 5, se ainda houver espaço)
        if (temporada.RodadaAtual >= 5 && noticias.Count < 3)
        {
            var divisao = mundo.Divisoes.FirstOrDefault(d => d.Id == minhaDivisaoId);
            if (divisao is not null)
            {
                var lider = temporada.Tabela(divisao.Id)[0];
                var clube = mundo.Clube(lider.ClubeId).Nome;
                noticias.Add(new NoticiaDaRodada("lider", $"Liderança: {clube} comanda a {divisao.Nome} com {lider.Pontos} pontos."));
            }
        }

        return noticias;
    }

    private static string FormatarValor(decimal valor) =>
        valor >= 1_000_000m
            ? $"R$ {(valor / 1_000_000m).ToString("0.#", CultureInfo.GetCultureInfo("pt-BR"))} mi"
            : $"R$ {(valor / 1_000m).ToString("0", CultureInfo.GetCultureInfo("pt-BR"))} mil";
}
