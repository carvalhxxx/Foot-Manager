using Jogo.Dominio.Clubes;
using Jogo.Dominio.Competicoes;

namespace Jogo.Dominio;

/// <summary>
/// O estado completo do mundo do jogo: temporada atual, divisões e clubes (com seus elencos).
/// Garante a consistência entre as partes (ex.: todo clube de uma divisão existe e está em uma só divisão).
/// </summary>
public sealed class Mundo
{
    private readonly Dictionary<string, Clube> _clubesPorId;
    private readonly List<Jogadores.Jogador> _agentesLivres = [];

    public Mundo(
        int temporadaAtual,
        IEnumerable<Divisao> divisoes,
        IEnumerable<Clube> clubes,
        IEnumerable<Jogadores.Jogador>? agentesLivres = null,
        IEnumerable<Estadual>? estaduais = null)
    {
        ArgumentNullException.ThrowIfNull(divisoes);
        ArgumentNullException.ThrowIfNull(clubes);

        var listaDivisoes = divisoes.OrderBy(d => d.Nivel).ToArray();
        var listaClubes = clubes.ToArray();
        var listaEstaduais = (estaduais ?? []).ToArray();

        var inconsistencias = Inconsistencias(temporadaAtual, listaDivisoes, listaClubes, listaEstaduais);
        if (inconsistencias.Count > 0)
        {
            throw new ArgumentException("Mundo inconsistente:\n- " + string.Join("\n- ", inconsistencias));
        }

        TemporadaAtual = temporadaAtual;
        Divisoes = listaDivisoes;
        Clubes = listaClubes;
        Estaduais = listaEstaduais;
        _clubesPorId = listaClubes.ToDictionary(c => c.Id, StringComparer.Ordinal);
        foreach (var jogador in agentesLivres ?? [])
        {
            AdicionarAgenteLivre(jogador);
        }
    }

    /// <summary>Jogadores sem clube, que podem ser contratados de graça (só o salário).</summary>
    public IReadOnlyList<Jogadores.Jogador> AgentesLivres => _agentesLivres;

    public void AdicionarAgenteLivre(Jogadores.Jogador jogador)
    {
        ArgumentNullException.ThrowIfNull(jogador);
        if (jogador.Contrato is not null)
        {
            throw new InvalidOperationException($"{jogador.Nome} ainda tem contrato.");
        }

        if (_agentesLivres.Exists(j => j.Id == jogador.Id))
        {
            throw new InvalidOperationException($"O jogador {jogador.Id} já é agente livre.");
        }

        _agentesLivres.Add(jogador);
    }

    public bool RemoverAgenteLivre(int jogadorId) => _agentesLivres.RemoveAll(j => j.Id == jogadorId) > 0;

    public int TemporadaAtual { get; private set; }

    /// <summary>Campeonatos estaduais (disputados antes do Brasileirão; vazio em mundos sem estaduais).</summary>
    public IReadOnlyList<Estadual> Estaduais { get; }

    /// <summary>Clubes de alguma divisão nacional (os que só jogam o estadual ficam de fora).</summary>
    public IEnumerable<Clube> ClubesNacionais => Divisoes.SelectMany(d => d.ClubeIds).Select(Clube);

    /// <summary>Divisões ordenadas por nível (Série A primeiro).</summary>
    public IReadOnlyList<Divisao> Divisoes { get; private set; }

    /// <summary>Troca a composição das divisões (fim de temporada: acesso e rebaixamento).</summary>
    public void ReorganizarDivisoes(IEnumerable<Divisao> novas)
    {
        ArgumentNullException.ThrowIfNull(novas);
        var lista = novas.OrderBy(d => d.Nivel).ToArray();
        var inconsistencias = Inconsistencias(TemporadaAtual, lista, Clubes, Estaduais);
        if (inconsistencias.Count > 0)
        {
            throw new ArgumentException("Divisões inconsistentes:\n- " + string.Join("\n- ", inconsistencias));
        }

        Divisoes = lista;
    }

    /// <summary>Maior id de jogador em uso (para criar jogadores novos sem colisão).</summary>
    public int MaiorIdDeJogador => Clubes.SelectMany(c => c.Elenco).Concat(_agentesLivres).Select(j => j.Id).DefaultIfEmpty(0).Max();

    /// <summary>Clubes na ordem em que foram definidos.</summary>
    public IReadOnlyList<Clube> Clubes { get; }

    public Clube Clube(string id) =>
        _clubesPorId.TryGetValue(id, out var clube)
            ? clube
            : throw new KeyNotFoundException($"Clube \"{id}\" não existe.");

    /// <summary>
    /// Lista todos os problemas de consistência de uma vez (em vez de parar no primeiro),
    /// para que quem edita um patch veja tudo o que precisa corrigir.
    /// </summary>
    public static IReadOnlyList<string> Inconsistencias(
        int temporadaAtual,
        IReadOnlyList<Divisao> divisoes,
        IReadOnlyList<Clube> clubes,
        IReadOnlyList<Estadual>? estaduais = null)
    {
        estaduais ??= [];
        ArgumentNullException.ThrowIfNull(divisoes);
        ArgumentNullException.ThrowIfNull(clubes);

        var problemas = new List<string>();

        if (temporadaAtual is < 1900 or > 9999)
        {
            problemas.Add($"Temporada {temporadaAtual} inválida.");
        }

        if (divisoes.Count == 0)
        {
            problemas.Add("É preciso ao menos uma divisão.");
        }

        problemas.AddRange(Repetidos(divisoes.Select(d => d.Id)).Select(id => $"Divisão \"{id}\" definida mais de uma vez."));
        problemas.AddRange(Repetidos(clubes.Select(c => c.Id)).Select(id => $"Clube \"{id}\" definido mais de uma vez."));

        var niveis = divisoes.Select(d => d.Nivel).OrderBy(n => n).ToArray();
        if (!niveis.SequenceEqual(Enumerable.Range(1, niveis.Length)))
        {
            problemas.Add($"Os níveis das divisões devem ser 1, 2, 3... sem buracos nem repetição (encontrados: {string.Join(", ", niveis)}).");
        }

        var idsClubes = clubes.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        var divisaoDoClube = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var divisao in divisoes)
        {
            foreach (var clubeId in divisao.ClubeIds)
            {
                if (!idsClubes.Contains(clubeId))
                {
                    problemas.Add($"A divisão \"{divisao.Id}\" cita o clube \"{clubeId}\", que não existe.");
                }

                if (!divisaoDoClube.TryAdd(clubeId, divisao.Id))
                {
                    problemas.Add($"O clube \"{clubeId}\" está em mais de uma divisão (\"{divisaoDoClube[clubeId]}\" e \"{divisao.Id}\").");
                }
            }
        }

        problemas.AddRange(Repetidos(estaduais.Select(e => e.Id)).Select(id => $"Estadual \"{id}\" definido mais de uma vez."));
        var estadualDoClube = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var estadual in estaduais)
        {
            foreach (var clubeId in estadual.ClubeIds)
            {
                if (!idsClubes.Contains(clubeId))
                {
                    problemas.Add($"O estadual \"{estadual.Id}\" cita o clube \"{clubeId}\", que não existe.");
                }

                if (!estadualDoClube.TryAdd(clubeId, estadual.Id))
                {
                    problemas.Add($"O clube \"{clubeId}\" está em mais de um estadual (\"{estadualDoClube[clubeId]}\" e \"{estadual.Id}\").");
                }
            }
        }

        problemas.AddRange(clubes
            .Where(c => !divisaoDoClube.ContainsKey(c.Id) && !estadualDoClube.ContainsKey(c.Id))
            .Select(c => $"O clube \"{c.Id}\" não está em nenhuma divisão nem em nenhum estadual."));

        var ordenadas = divisoes.OrderBy(d => d.Nivel).ToArray();
        foreach (var (divisao, abaixo) in ordenadas.Zip(ordenadas.Skip(1)))
        {
            if (divisao.VagasRebaixamento != abaixo.VagasAcesso)
            {
                problemas.Add($"\"{divisao.Id}\" rebaixa {divisao.VagasRebaixamento}, mas \"{abaixo.Id}\" promove {abaixo.VagasAcesso}: os números precisam ser iguais.");
            }
        }

        if (ordenadas.Length > 0 && ordenadas[^1].VagasRebaixamento != 0)
        {
            problemas.Add($"\"{ordenadas[^1].Id}\" é a última divisão e não pode rebaixar ninguém.");
        }

        var jogadores = clubes.SelectMany(c => c.Elenco.Select(j => (Clube: c, Jogador: j))).ToArray();
        problemas.AddRange(Repetidos(jogadores.Select(x => x.Jogador.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)))
            .Select(id => $"Jogador com id {id} aparece mais de uma vez."));

        problemas.AddRange(jogadores
            .Where(x => x.Jogador.Contrato is not null && x.Jogador.Contrato.ClubeId != x.Clube.Id)
            .Select(x => $"O jogador {x.Jogador.Id} ({x.Jogador.Nome}) está no elenco de \"{x.Clube.Id}\" mas tem contrato com \"{x.Jogador.Contrato!.ClubeId}\"."));

        return problemas;
    }

    /// <summary>Avança para a próxima temporada (chamado no fim de temporada).</summary>
    public void AvancarTemporada() => TemporadaAtual++;

    private static IEnumerable<string> Repetidos(IEnumerable<string> valores) =>
        valores.GroupBy(v => v, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).Order(StringComparer.Ordinal);
}
