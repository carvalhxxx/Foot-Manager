using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Competicoes;
using Jogo.Simulacao.Temporadas;

namespace Jogo.Simulacao.Estaduais;

/// <summary>
/// Datas da fase de liga de um estadual: todos contra todos (com folga quando o grupo é ímpar),
/// cruzado entre grupos ou potes. Todos os grupos jogam nas mesmas datas.
/// </summary>
public static class CalendarioEstadual
{
    public static IReadOnlyList<IReadOnlyList<JogoAgendado>> Liga(FaseDeLiga fase, IGeradorAleatorio aleatorio)
    {
        ArgumentNullException.ThrowIfNull(fase);
        ArgumentNullException.ThrowIfNull(aleatorio);

        List<List<(string M, string V)>> datas = fase.Modo switch
        {
            ModoDeLiga.DentroDoGrupo => Juntar(fase.Grupos.Select(g => TodosContraTodos(g, aleatorio)).ToList()),
            ModoDeLiga.Cruzado => Cruzado(fase.Grupos, aleatorio),
            _ => Potes(fase, aleatorio),
        };

        if (fase.Turnos == 2)
        {
            datas = [.. datas, .. datas.Select(d => d.Select(j => (j.V, j.M)).ToList())];
        }

        return [.. datas.Select((d, i) => (IReadOnlyList<JogoAgendado>)[.. d.Select(j => new JogoAgendado(i + 1, j.M, j.V))])];
    }

    /// <summary>Turno único todos contra todos pelo método do círculo; com número ímpar, um clube folga por data.</summary>
    public static List<List<(string M, string V)>> TodosContraTodos(IReadOnlyList<string> clubes, IGeradorAleatorio aleatorio)
    {
        var ordem = Embaralhar(clubes, aleatorio).Select(c => (string?)c).ToList();
        if (ordem.Count % 2 != 0)
        {
            ordem.Add(null);
        }

        var n = ordem.Count;
        var datas = new List<List<(string, string)>>();
        for (var r = 0; r < n - 1; r++)
        {
            var jogos = new List<(string, string)>();
            for (var i = 0; i < n / 2; i++)
            {
                // O último é fixo e enfrenta o clube r; os demais formam os pares (r + i, r − i).
                var a = i == 0 ? ordem[n - 1] : ordem[(r + i) % (n - 1)];
                var b = i == 0 ? ordem[r] : ordem[((r - i) % (n - 1) + (n - 1)) % (n - 1)];
                if (a is null || b is null)
                {
                    continue;
                }

                // Mando alternado pela paridade, como no Brasileirão.
                jogos.Add((i + r) % 2 == 0 ? (a, b) : (b, a));
            }

            datas.Add(jogos);
        }

        return datas;
    }

    /// <summary>Junta os calendários de vários grupos data a data (grupos menores acabam antes).</summary>
    private static List<List<(string M, string V)>> Juntar(List<List<List<(string M, string V)>>> grupos) =>
        [.. Enumerable.Range(0, grupos.Max(g => g.Count)).Select(i => grupos.Where(g => i < g.Count).SelectMany(g => g[i]).ToList())];

    private static List<(string A, string B)> ParesCruzados(IReadOnlyList<IReadOnlyList<string>> grupos)
    {
        var pares = new List<(string, string)>();
        for (var g = 0; g < grupos.Count; g++)
        {
            for (var h = g + 1; h < grupos.Count; h++)
            {
                pares.AddRange(grupos[g].SelectMany(a => grupos[h].Select(b => (a, b))));
            }
        }

        return pares;
    }

    /// <summary>
    /// Cruzado: com grupos do mesmo tamanho e número par de clubes, cada data é um emparelhamento perfeito sorteado
    /// (todos jogam em todas as datas, no menor número de datas possível, como no Carioca e no Mineiro 2026).
    /// Senão, distribui os pares por coloração gulosa.
    /// </summary>
    private static List<List<(string M, string V)>> Cruzado(IReadOnlyList<IReadOnlyList<string>> grupos, IGeradorAleatorio aleatorio)
    {
        var pares = ParesCruzados(grupos);
        var clubes = grupos.SelectMany(g => g).Order(StringComparer.Ordinal).ToList();
        if (clubes.Count % 2 == 0 && grupos.All(g => g.Count == grupos[0].Count))
        {
            var grupoDe = grupos.SelectMany((g, i) => g.Select(c => (c, i))).ToDictionary(x => x.c, x => x.i, StringComparer.Ordinal);
            var datas = clubes.Count - grupos[0].Count;
            var jogados = new HashSet<(string, string)>();
            for (var tentativa = 0; tentativa < 200; tentativa++)
            {
                jogados.Clear();
                var rodadas = new List<List<(string, string)>>();
                while (rodadas.Count < datas
                    && Emparelhar(clubes, (a, b) => grupoDe[a] != grupoDe[b] && !jogados.Contains(Par(a, b)), aleatorio) is { } emparelhamento)
                {
                    jogados.UnionWith(emparelhamento.Select(p => Par(p.Item1, p.Item2)));
                    rodadas.Add(emparelhamento);
                }

                if (rodadas.Count == datas)
                {
                    return Mandos(rodadas, [], aleatorio);
                }
            }
        }

        return PorCores(pares, aleatorio);
    }

    /// <summary>
    /// Potes: o turno do próprio pote (todos os potes em paralelo) e depois datas com um adversário sorteado
    /// de outro pote, sem repetir confronto.
    /// </summary>
    private static List<List<(string M, string V)>> Potes(FaseDeLiga fase, IGeradorAleatorio aleatorio)
    {
        var datas = Juntar(fase.Grupos.Select(g => TodosContraTodos(g, aleatorio)).ToList());
        var poteDe = fase.Grupos.SelectMany((g, i) => g.Select(c => (c, i))).ToDictionary(x => x.c, x => x.i, StringComparer.Ordinal);
        var clubes = poteDe.Keys.Order(StringComparer.Ordinal).ToList();
        var jogados = new HashSet<(string, string)>();

        for (var tentativa = 0; tentativa < 500; tentativa++)
        {
            var cruzadas = new List<List<(string, string)>>();
            jogados.Clear();
            for (var k = 0; k < fase.JogosContraOutrosPotes; k++)
            {
                var emparelhamento = Emparelhar(clubes, (a, b) => poteDe[a] != poteDe[b] && !jogados.Contains(Par(a, b)), aleatorio);
                if (emparelhamento is null)
                {
                    break;
                }

                foreach (var (a, b) in emparelhamento)
                {
                    jogados.Add(Par(a, b));
                }

                cruzadas.Add(emparelhamento);
            }

            if (cruzadas.Count == fase.JogosContraOutrosPotes)
            {
                return [.. datas, .. Mandos(cruzadas, datas, aleatorio)];
            }
        }

        throw new InvalidOperationException("Não foi possível sortear os jogos entre potes.");
    }

    /// <summary>Emparelhamento perfeito aleatório respeitando a regra (backtracking a partir de uma ordem sorteada).</summary>
    private static List<(string, string)>? Emparelhar(List<string> clubes, Func<string, string, bool> pode, IGeradorAleatorio aleatorio)
    {
        var ordem = Embaralhar(clubes, aleatorio);
        var livres = new List<string>(ordem);
        var pares = new List<(string, string)>();
        var passos = 0;

        bool Buscar()
        {
            if (livres.Count == 0)
            {
                return true;
            }

            if (++passos > 20_000)
            {
                return false;
            }

            var a = livres[0];
            livres.RemoveAt(0);
            foreach (var b in livres.Where(b => pode(a, b)).ToList())
            {
                livres.Remove(b);
                pares.Add((a, b));
                if (Buscar())
                {
                    return true;
                }

                pares.RemoveAt(pares.Count - 1);
                livres.Add(b);
            }

            livres.Insert(0, a);
            return false;
        }

        return Buscar() ? pares : null;
    }

    /// <summary>Mando dos jogos sorteados: quem jogou menos em casa até ali manda (empate: sorteio).</summary>
    private static List<List<(string M, string V)>> Mandos(
        List<List<(string, string)>> pares, List<List<(string M, string V)>> anteriores, IGeradorAleatorio aleatorio)
    {
        var emCasa = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (m, _) in anteriores.SelectMany(d => d))
        {
            emCasa[m] = emCasa.GetValueOrDefault(m) + 1;
        }

        var datas = new List<List<(string M, string V)>>();
        foreach (var data in pares)
        {
            var jogos = new List<(string, string)>();
            foreach (var (a, b) in data)
            {
                var (ca, cb) = (emCasa.GetValueOrDefault(a), emCasa.GetValueOrDefault(b));
                var aManda = ca != cb ? ca < cb : aleatorio.Proximo(0, 2) == 0;
                var (m, v) = aManda ? (a, b) : (b, a);
                emCasa[m] = emCasa.GetValueOrDefault(m) + 1;
                jogos.Add((m, v));
            }

            datas.Add(jogos);
        }

        return datas;
    }

    /// <summary>
    /// Distribui pares em datas sem que um clube jogue duas vezes na mesma data (coloração gulosa).
    /// Mando: quem tem menos jogos em casa.
    /// </summary>
    private static List<List<(string M, string V)>> PorCores(List<(string A, string B)> pares, IGeradorAleatorio aleatorio)
    {
        var pendentes = Embaralhar(pares, aleatorio).ToList();
        var datas = new List<List<(string M, string V)>>();
        var emCasa = new Dictionary<string, int>(StringComparer.Ordinal);
        while (pendentes.Count > 0)
        {
            var usados = new HashSet<string>(StringComparer.Ordinal);
            var data = new List<(string, string)>();
            foreach (var par in pendentes.ToList())
            {
                if (usados.Contains(par.A) || usados.Contains(par.B))
                {
                    continue;
                }

                usados.Add(par.A);
                usados.Add(par.B);
                pendentes.Remove(par);
                var (m, v) = emCasa.GetValueOrDefault(par.A) <= emCasa.GetValueOrDefault(par.B) ? (par.A, par.B) : (par.B, par.A);
                emCasa[m] = emCasa.GetValueOrDefault(m) + 1;
                data.Add((m, v));
            }

            datas.Add(data);
        }

        return datas;
    }

    private static (string, string) Par(string a, string b) => string.CompareOrdinal(a, b) < 0 ? (a, b) : (b, a);

    internal static List<T> Embaralhar<T>(IEnumerable<T> itens, IGeradorAleatorio aleatorio)
    {
        var lista = itens.ToList();
        for (var i = lista.Count - 1; i > 0; i--)
        {
            var j = aleatorio.Proximo(0, i + 1);
            (lista[i], lista[j]) = (lista[j], lista[i]);
        }

        return lista;
    }
}
