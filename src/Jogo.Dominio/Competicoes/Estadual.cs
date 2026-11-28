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

/// <summary>De onde saem os confrontos da 1ª etapa do mata-mata.</summary>
public enum ChaveamentoMataMata
{
    /// <summary>Pela campanha geral dos classificados: 1º × 8º, 4º × 5º, 2º × 7º, 3º × 6º (chave fixa até a final).</summary>
    Geral,

    /// <summary>Cruzando grupos pares: 1º do A × 2º do B, 1º do B × 2º do A (e assim com C e D).</summary>
    CruzadoPorGrupo,

    /// <summary>
    /// Dentro de cada grupo (Carioca e Gaúcho 2026): 1º × 4º e 2º × 3º do A e do B; na etapa seguinte,
    /// o vencedor de A1 × A4 pega o de B2 × B3 e o de B1 × B4 pega o de A2 × A3.
    /// </summary>
    DentroDoGrupo,

    /// <summary>
    /// Dentro do grupo até a final (Paranaense 2026: 1º × 4º e 2º × 3º de cada grupo; Cearense: 1º × 2º): os
    /// vencedores seguem no próprio grupo e os campeões dos grupos fazem a final.
    /// </summary>
    DentroDoGrupoAteASemi,
}

/// <summary>Quem vai ao mata-mata.</summary>
public enum SelecaoDoMataMata
{
    /// <summary>Os primeiros de cada grupo, em número igual (ou os primeiros da tabela única).</summary>
    PorGrupo,

    /// <summary>Os líderes de cada grupo e os melhores segundos colocados até completar a chave (Mineiro 2026).</summary>
    LideresEMelhoresSegundos,
}

/// <summary>Uma fase de um estadual.</summary>
public abstract record FaseEstadual(string Nome);

/// <summary>
/// Fase de liga. Com mais de um grupo, cada grupo tem a sua tabela, salvo nos potes ou com
/// <paramref name="UmaTabela"/> (grupos só para o cruzamento, como no Goiano e no Paraense 2026).
/// </summary>
public sealed record FaseDeLiga(
    string Nome,
    int Turnos,
    IReadOnlyList<IReadOnlyList<string>> Grupos,
    ModoDeLiga Modo = ModoDeLiga.DentroDoGrupo,
    int JogosContraOutrosPotes = 0,
    bool UmaTabela = false) : FaseEstadual(Nome)
{
    /// <summary>Tabela única (um grupo só, potes ou grupos só para o cruzamento) em vez de uma por grupo.</summary>
    public bool TabelaUnica => Grupos.Count == 1 || Modo == ModoDeLiga.Potes || UmaTabela;
}

/// <summary>
/// Segunda fase de grupos (Cearense 2026): os <paramref name="PorGrupo"/> primeiros de cada grupo da 1ª fase formam um
/// grupo novo, sem levar os pontos, e jogam cruzado contra os do outro grupo. O mata-mata sai das tabelas desta fase.
/// </summary>
public sealed record SegundaFase(string Nome, int PorGrupo, int Turnos = 1) : FaseEstadual(Nome);

/// <summary>
/// Uma etapa de mata-mata (quartas, semifinal, final...). Com <paramref name="Sorteio"/>, os confrontos
/// saem de sorteio em vez da chave fixa; com <paramref name="CampoNeutro"/>, ninguém tem mando nem bilheteria.
/// </summary>
public sealed record EtapaMataMata(string Nome, bool IdaEVolta, DesempateMataMata Desempate, bool Sorteio = false, bool CampoNeutro = false);

/// <summary>
/// Mata-mata depois da fase de liga: entram 2^etapas clubes, ou menos com <paramref name="Vagas"/> (os de melhor
/// campanha folgam na 1ª etapa, como o 1º e o 2º no Pernambucano 2026). O de melhor campanha manda o jogo único
/// (ou a volta) e, conforme a etapa, tem a vantagem do empate.
/// </summary>
public sealed record FaseMataMata(
    string Nome,
    ChaveamentoMataMata Chaveamento,
    IReadOnlyList<EtapaMataMata> Etapas,
    SelecaoDoMataMata Selecao = SelecaoDoMataMata.PorGrupo,
    int Vagas = 0) : FaseEstadual(Nome)
{
    /// <summary>Tamanho da chave (2^etapas).</summary>
    public int Chave => 1 << Etapas.Count;

    /// <summary>Quantos vão ao mata-mata.</summary>
    public int Classificados => Vagas > 0 ? Vagas : Chave;
}

/// <summary>
/// Copa paralela (Taça Rio, Taça Farroupilha, Troféu Inconfidência, Taça ACESC): um mata-mata próprio com os
/// eliminados de uma etapa do mata-mata principal (<paramref name="DaEtapa"/> ≥ 1) ou, com <paramref name="DaEtapa"/> = 0,
/// com os de melhor campanha que não foram ao mata-mata. Com <paramref name="ReforcoDaEtapa"/>, os eliminados dessa
/// etapa do principal entram na 2ª etapa da copa contra os vencedores da 1ª (Catarinense 2026).
/// </summary>
public sealed record CopaParalela(string Nome, int DaEtapa, IReadOnlyList<EtapaMataMata> Etapas, int ReforcoDaEtapa = 0) : FaseEstadual(Nome)
{
    /// <summary>Clubes na 1ª etapa (com reforço, ela tem o dobro dos que restam na 2ª menos o reforço).</summary>
    public int Clubes => ReforcoDaEtapa > 0 ? 1 << (Etapas.Count - 1) : 1 << Etapas.Count;
}

/// <summary>
/// Grupo do rebaixamento (Grupo X do Carioca, quadrangular do Gaúcho): os últimos de cada grupo jogam entre si,
/// sem levar os pontos da fase de liga; caem os <paramref name="Rebaixados"/> últimos, e os
/// <paramref name="Repescagem"/> seguintes vão à repescagem contra a divisão de baixo (informativo).
/// </summary>
/// <remarks>
/// Com <paramref name="MataMata"/> (Torneio da Morte do Paranaense), em vez de grupo há confrontos cruzados
/// (5º do A × 6º do B, 6º do A × 5º do B) e cai quem perde. <paramref name="BonusAoMelhor"/>: pontos de saída para
/// o de melhor campanha entre os primeiros da faixa de cada grupo (o melhor 5º no Catarinense 2026).
/// </remarks>
public sealed record GrupoDeRebaixamento(
    string Nome, int PorGrupo, int Turnos, int Rebaixados, int Repescagem = 0, bool MataMata = false, int BonusAoMelhor = 0) : FaseEstadual(Nome);

/// <summary>
/// Um campeonato estadual: uma fase de liga e, opcionalmente, um mata-mata, uma copa paralela e um grupo do
/// rebaixamento. Sem grupo do rebaixamento, caem os últimos da campanha na fase de liga (informativo: não há
/// segunda divisão estadual no jogo).
/// </summary>
public sealed class Estadual
{
    public Estadual(
        string id, string uf, string nome, FaseDeLiga liga, FaseMataMata? mataMata, int rebaixados,
        CopaParalela? copa = null, GrupoDeRebaixamento? grupoDoRebaixamento = null, SegundaFase? segundaFase = null)
    {
        ArgumentNullException.ThrowIfNull(liga);

        Id = Validacao.Identificador(id, nameof(id));
        Uf = Validacao.Texto(uf, nameof(uf));
        Nome = Validacao.Texto(nome, nameof(nome));
        Liga = liga;
        MataMata = mataMata;
        Copa = copa;
        GrupoDoRebaixamento = grupoDoRebaixamento;
        SegundaFase = segundaFase;

        var problemas = Problemas(liga, mataMata, copa, grupoDoRebaixamento);
        if (segundaFase is not null && (liga.TabelaUnica || liga.Grupos.Count != 2 || segundaFase.PorGrupo < 2
            || segundaFase.Turnos is not (1 or 2) || liga.Grupos.Any(g => g.Count < segundaFase.PorGrupo)
            || mataMata is null || mataMata.Classificados > 2 * segundaFase.PorGrupo))
        {
            problemas.Add("Segunda fase: 2 grupos na 1ª fase e o mata-mata saindo dos grupos novos.");
        }

        if (problemas.Count > 0)
        {
            throw new ArgumentException($"Estadual \"{id}\" inválido: {string.Join(" ", problemas)}");
        }

        ClubeIds = [.. liga.Grupos.SelectMany(g => g)];
        Rebaixados = grupoDoRebaixamento is null
            ? Validacao.Faixa(rebaixados, 0, ClubeIds.Count / 2, nameof(rebaixados))
            : grupoDoRebaixamento.Rebaixados;
    }

    public string Id { get; }
    public string Uf { get; }
    public string Nome { get; }
    public FaseDeLiga Liga { get; }
    public FaseMataMata? MataMata { get; }
    public CopaParalela? Copa { get; }
    public GrupoDeRebaixamento? GrupoDoRebaixamento { get; }
    public SegundaFase? SegundaFase { get; }

    /// <summary>Quantos caem (os últimos do grupo do rebaixamento, se houver; senão os últimos da campanha).</summary>
    public int Rebaixados { get; }

    /// <summary>Todos os participantes, na ordem dos grupos.</summary>
    public IReadOnlyList<string> ClubeIds { get; }

    private static List<string> Problemas(FaseDeLiga liga, FaseMataMata? mataMata, CopaParalela? copa, GrupoDeRebaixamento? rebaixamento)
    {
        var problemas = new List<string>();
        var clubes = liga.Grupos.SelectMany(g => g).ToArray();
        if (liga.Grupos.Count == 0 || liga.Grupos.Any(g => g.Count == 0))
        {
            problemas.Add("A fase de liga precisa de grupos com clubes.");
            return problemas;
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

        var noMataMata = 0;
        if (mataMata is not null)
        {
            noMataMata = mataMata.Classificados;
            if (mataMata.Etapas.Count is < 1 or > 4)
            {
                problemas.Add("O mata-mata tem de 1 a 4 etapas.");
            }
            else if (mataMata.Classificados > clubes.Length)
            {
                problemas.Add($"O mata-mata pede {mataMata.Classificados} classificados, mais do que os clubes.");
            }

            var grupos = liga.TabelaUnica ? 1 : liga.Grupos.Count;
            if (mataMata.Chaveamento == ChaveamentoMataMata.CruzadoPorGrupo
                && (liga.TabelaUnica || liga.Grupos.Count % 2 != 0 || mataMata.Classificados != 2 * liga.Grupos.Count))
            {
                problemas.Add("O chaveamento cruzado precisa de um número par de grupos e de 2 classificados por grupo.");
            }

            if (mataMata.Chaveamento == ChaveamentoMataMata.DentroDoGrupo
                && (liga.TabelaUnica || liga.Grupos.Count != 2 || mataMata.Classificados != 8))
            {
                problemas.Add("O chaveamento dentro do grupo precisa de 2 grupos e 4 classificados por grupo.");
            }

            if (mataMata.Chaveamento == ChaveamentoMataMata.DentroDoGrupoAteASemi
                && (liga.TabelaUnica || liga.Grupos.Count != 2 || mataMata.Classificados is not (4 or 8)))
            {
                problemas.Add("O chaveamento só no grupo precisa de 2 grupos e 2 ou 4 classificados por grupo.");
            }

            if (mataMata.Vagas != 0 && (mataMata.Vagas <= mataMata.Chave / 2 || mataMata.Vagas > mataMata.Chave
                || mataMata.Chaveamento != ChaveamentoMataMata.Geral || mataMata.Selecao != SelecaoDoMataMata.PorGrupo || !liga.TabelaUnica))
            {
                problemas.Add("Folgas no mata-mata: só na chave geral de tabela única, com mais da metade da chave classificada.");
            }

            if (mataMata.Selecao == SelecaoDoMataMata.PorGrupo && mataMata.Classificados % grupos != 0)
            {
                problemas.Add("Com seleção por grupo, os classificados se dividem igualmente entre os grupos.");
            }

            if (mataMata.Selecao == SelecaoDoMataMata.LideresEMelhoresSegundos
                && (liga.TabelaUnica || mataMata.Classificados <= grupos || mataMata.Classificados > 2 * grupos))
            {
                problemas.Add("Líderes e melhores segundos: mais classificados do que grupos, e no máximo 2 por grupo.");
            }
        }

        var noRebaixamento = 0;
        if (rebaixamento is not null)
        {
            noRebaixamento = rebaixamento.PorGrupo * (liga.TabelaUnica ? 1 : liga.Grupos.Count);
            if (rebaixamento.PorGrupo < 1 || noRebaixamento < 2 || rebaixamento.Turnos is not (1 or 2)
                || rebaixamento.Rebaixados < 0 || rebaixamento.Repescagem < 0 || rebaixamento.BonusAoMelhor < 0
                || rebaixamento.Rebaixados + rebaixamento.Repescagem > noRebaixamento)
            {
                problemas.Add("Grupo do rebaixamento inválido.");
            }

            if (rebaixamento.MataMata && (liga.TabelaUnica || liga.Grupos.Count != 2 || rebaixamento.Rebaixados != rebaixamento.PorGrupo
                || rebaixamento.Repescagem != 0 || rebaixamento.BonusAoMelhor != 0))
            {
                problemas.Add("Rebaixamento em mata-mata: 2 grupos, cruzando os últimos, e cai um por confronto.");
            }
        }

        if (copa is not null)
        {
            if (mataMata is null || copa.Etapas.Count is < 1 or > 3)
            {
                problemas.Add("A copa paralela precisa do mata-mata principal e de 1 a 3 etapas.");
            }
            else if (copa.ReforcoDaEtapa > 0
                && (copa.Etapas.Count < 2 || copa.ReforcoDaEtapa <= copa.DaEtapa || copa.ReforcoDaEtapa > mataMata.Etapas.Count
                    || mataMata.Chave >> copa.ReforcoDaEtapa != copa.Clubes / 2))
            {
                problemas.Add("O reforço da copa paralela precisa trazer tantos clubes quantos passam da 1ª etapa da copa.");
            }
            else if (copa.DaEtapa > 0)
            {
                var eliminados = copa.DaEtapa <= mataMata.Etapas.Count && mataMata.Vagas == 0 ? mataMata.Chave >> copa.DaEtapa : 0;
                if (eliminados != copa.Clubes)
                {
                    problemas.Add("A copa paralela precisa receber exatamente os eliminados da etapa indicada.");
                }
            }
            else if (copa.Clubes > clubes.Length - noMataMata - noRebaixamento)
            {
                problemas.Add("Não há clubes suficientes fora do mata-mata para a copa paralela.");
            }
        }

        if (noMataMata + noRebaixamento > clubes.Length)
        {
            problemas.Add("Mata-mata e grupo do rebaixamento pedem mais clubes do que há.");
        }

        return problemas;
    }
}
