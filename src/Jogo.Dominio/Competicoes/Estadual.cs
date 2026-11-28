namespace Jogo.Dominio.Competicoes;

/// <summary>Como os clubes de uma fase de liga se enfrentam.</summary>
public enum ModoDeLiga
{
    /// <summary>Todos contra todos dentro de cada grupo (um grupo só = pontos corridos).</summary>
    DentroDoGrupo,

    /// <summary>Cada clube enfrenta todos os clubes dos outros grupos, e ninguém do próprio grupo.</summary>
    Cruzado,

    /// <summary>
    /// Potes (Paulistão 2026): cada clube enfrenta todos do próprio pote e mais alguns sorteados dos outros
    /// potes (<see cref="FaseDeLiga.JogosContraOutrosPotes"/>), numa tabela única.
    /// </summary>
    Potes,
}

/// <summary>O que acontece quando um confronto de mata-mata termina empatado (no placar ou no agregado).</summary>
public enum DesempateMataMata
{
    Penaltis,

    /// <summary>Passa o clube de melhor campanha na fase de liga.</summary>
    MelhorCampanha,
}

/// <summary>De onde saem os confrontos do mata-mata.</summary>
public enum ChaveamentoMataMata
{
    /// <summary>Pela campanha geral na fase de liga: 1º × 8º, 4º × 5º, 2º × 7º, 3º × 6º (chave fixa até a final).</summary>
    Geral,

    /// <summary>Cruzando grupos pares: 1º do A × 2º do B, 1º do B × 2º do A (e assim com C e D).</summary>
    CruzadoPorGrupo,
}

/// <summary>Uma fase de um estadual.</summary>
public abstract record FaseEstadual(string Nome);

/// <summary>
/// Fase de liga. Com mais de um grupo, cada grupo tem a sua tabela (salvo nos potes, que usam tabela única).
/// </summary>
public sealed record FaseDeLiga(
    string Nome,
    int Turnos,
    IReadOnlyList<IReadOnlyList<string>> Grupos,
    ModoDeLiga Modo = ModoDeLiga.DentroDoGrupo,
    int JogosContraOutrosPotes = 0) : FaseEstadual(Nome)
{
    /// <summary>Tabela única (um grupo só, ou potes) em vez de uma por grupo.</summary>
    public bool TabelaUnica => Grupos.Count == 1 || Modo == ModoDeLiga.Potes;
}

/// <summary>Uma etapa do mata-mata (quartas, semifinal, final...).</summary>
public sealed record EtapaMataMata(string Nome, bool IdaEVolta, DesempateMataMata Desempate);

/// <summary>
/// Mata-mata depois da fase de liga: entram 2^etapas clubes. O de melhor campanha manda o jogo único
/// (ou a volta) e, conforme a etapa, tem a vantagem do empate.
/// </summary>
public sealed record FaseMataMata(
    string Nome,
    ChaveamentoMataMata Chaveamento,
    IReadOnlyList<EtapaMataMata> Etapas) : FaseEstadual(Nome)
{
    public int Classificados => 1 << Etapas.Count;
}

/// <summary>
/// Um campeonato estadual: uma fase de liga e, opcionalmente, um mata-mata. Os rebaixados são os últimos
/// da campanha na fase de liga (informativo: não há segunda divisão estadual no jogo).
/// </summary>
public sealed class Estadual
{
    public Estadual(string id, string uf, string nome, FaseDeLiga liga, FaseMataMata? mataMata, int rebaixados)
    {
        ArgumentNullException.ThrowIfNull(liga);

        Id = Validacao.Identificador(id, nameof(id));
        Uf = Validacao.Texto(uf, nameof(uf));
        Nome = Validacao.Texto(nome, nameof(nome));
        Liga = liga;
        MataMata = mataMata;

        var problemas = Problemas(liga, mataMata);
        if (problemas.Count > 0)
        {
            throw new ArgumentException($"Estadual \"{id}\" inválido: {string.Join(" ", problemas)}");
        }

        ClubeIds = [.. liga.Grupos.SelectMany(g => g)];
        Rebaixados = Validacao.Faixa(rebaixados, 0, ClubeIds.Count / 2, nameof(rebaixados));
    }

    public string Id { get; }
    public string Uf { get; }
    public string Nome { get; }
    public FaseDeLiga Liga { get; }
    public FaseMataMata? MataMata { get; }
    public int Rebaixados { get; }

    /// <summary>Todos os participantes, na ordem dos grupos.</summary>
    public IReadOnlyList<string> ClubeIds { get; }

    private static List<string> Problemas(FaseDeLiga liga, FaseMataMata? mataMata)
    {
        var problemas = new List<string>();
        var clubes = liga.Grupos.SelectMany(g => g).ToArray();
        if (liga.Grupos.Count == 0 || liga.Grupos.Any(g => g.Count == 0))
        {
            problemas.Add("A fase de liga precisa de grupos com clubes.");
        }

        foreach (var id in clubes)
        {
            Validacao.Identificador(id, "clube");
        }

        if (clubes.Distinct(StringComparer.Ordinal).Count() != clubes.Length)
        {
            problemas.Add("Clube repetido.");
        }

        if (clubes.Length < 2)
        {
            problemas.Add("São precisos ao menos 2 clubes.");
        }

        if (liga.Turnos is not (1 or 2))
        {
            problemas.Add("A fase de liga tem 1 ou 2 turnos.");
        }

        if (liga.Modo == ModoDeLiga.Cruzado && liga.Grupos.Count < 2)
        {
            problemas.Add("O modo cruzado precisa de pelo menos 2 grupos.");
        }

        if (liga.Modo == ModoDeLiga.Potes)
        {
            var outros = clubes.Length - liga.Grupos.Max(g => g.Count);
            if (liga.Grupos.Count < 2 || liga.JogosContraOutrosPotes < 1 || liga.JogosContraOutrosPotes > outros
                || clubes.Length * liga.JogosContraOutrosPotes % 2 != 0 || liga.Turnos != 1)
            {
                problemas.Add("Potes: ao menos 2 potes, turno único e um número possível de jogos contra outros potes.");
            }
        }

        if (mataMata is not null)
        {
            if (mataMata.Etapas.Count is < 1 or > 4)
            {
                problemas.Add("O mata-mata tem de 1 a 4 etapas.");
            }
            else if (mataMata.Classificados > clubes.Length)
            {
                problemas.Add($"O mata-mata pede {mataMata.Classificados} classificados, mais do que os clubes.");
            }

            if (mataMata.Chaveamento == ChaveamentoMataMata.CruzadoPorGrupo
                && (liga.TabelaUnica || liga.Grupos.Count % 2 != 0 || mataMata.Classificados != 2 * liga.Grupos.Count))
            {
                problemas.Add("O chaveamento cruzado precisa de um número par de grupos e de 2 classificados por grupo.");
            }
        }

        return problemas;
    }
}
