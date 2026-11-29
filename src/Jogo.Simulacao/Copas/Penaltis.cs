using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Jogadores;
using Jogo.Motor;

namespace Jogo.Simulacao.Copas;

/// <summary>Uma cobrança: quem bateu, por qual equipe e se foi gol.</summary>
public sealed record CobrancaDePenalti(Equipe Equipe, int JogadorId, bool Gol);

/// <summary>
/// Disputa de pênaltis (D-040): 5 cobranças alternadas e, se empatar, alternadas até alguém errar.
/// Chance de gol = 75% + 1,5 ponto por ponto de Finalização do batedor acima dos Reflexos do goleiro
/// (entre 55% e 92%). Bate primeiro o cobrador de faltas, depois os melhores finalizadores.
/// Para quando a disputa já está decidida.
/// </summary>
public static class Penaltis
{
    public const int CobrancasIniciais = 5;

    public static (int Mandante, int Visitante, IReadOnlyList<CobrancaDePenalti> Cobrancas) Disputar(
        IReadOnlyList<Jogador> mandante, int? cobradorMandante,
        IReadOnlyList<Jogador> visitante, int? cobradorVisitante,
        IGeradorAleatorio aleatorio)
    {
        var disputa = new DisputaPenaltisEmAndamento(mandante, cobradorMandante, visitante, cobradorVisitante, aleatorio);
        disputa.AvancarAteOFim();
        return (disputa.GolsMandante, disputa.GolsVisitante, disputa.Cobrancas);
    }

    /// <summary>Ordem sugerida dos batedores: cobrador de faltas primeiro, depois os melhores finalizadores.</summary>
    public static IReadOnlyList<Jogador> OrdemPadrao(IReadOnlyList<Jogador> time, int? cobrador)
    {
        ArgumentNullException.ThrowIfNull(time);
        var deLinha = time.Where(j => j.PosicaoPrincipal != Posicao.Goleiro).ToList();
        var lista = deLinha.Count > 0 ? deLinha : [.. time];
        return [.. lista.OrderByDescending(j => j.Id == cobrador).ThenByDescending(j => j.Atributos.Finalizacao).ThenBy(j => j.Id)];
    }

    /// <summary>Probabilidade de converter: Finalização do batedor contra Reflexos do goleiro.</summary>
    public static double Chance(Jogador batedor, Jogador? goleiro) =>
        Math.Clamp(0.75 + (0.015 * (batedor.Atributos.Finalizacao - (goleiro?.Atributos.Reflexos ?? 8))), 0.55, 0.92);

    /// <summary>Alguém já não alcança o outro nas cobranças que restam (das 5 iniciais)?</summary>
    internal static bool Decidida(int golsM, int golsV, int batidasM, int batidasV)
    {
        var restamM = CobrancasIniciais - batidasM;
        var restamV = CobrancasIniciais - batidasV;
        return golsM + restamM < golsV || golsV + restamV < golsM;
    }

    internal static Jogador? Goleiro(IReadOnlyList<Jogador> time) =>
        time.FirstOrDefault(j => j.PosicaoPrincipal == Posicao.Goleiro) ?? time.FirstOrDefault();
}

/// <summary>
/// Disputa de pênaltis cobrança a cobrança (para o jogo ao vivo).
/// Com a ordem padrão e a mesma seed, produz o mesmo resultado exato de <see cref="Penaltis.Disputar"/>.
/// </summary>
public sealed class DisputaPenaltisEmAndamento
{
    private readonly IReadOnlyList<Jogador> _todosMandante;
    private readonly IReadOnlyList<Jogador> _todosVisitante;
    private readonly Jogador? _goleiroMandante;
    private readonly Jogador? _goleiroVisitante;
    private readonly IGeradorAleatorio _aleatorio;
    private readonly List<CobrancaDePenalti> _cobrancas = [];
    private List<Jogador> _batedoresMandante;
    private List<Jogador> _batedoresVisitante;

    public DisputaPenaltisEmAndamento(
        IReadOnlyList<Jogador> mandante, int? cobradorMandante,
        IReadOnlyList<Jogador> visitante, int? cobradorVisitante,
        IGeradorAleatorio aleatorio,
        bool aguardarOrdem = false)
    {
        ArgumentNullException.ThrowIfNull(mandante);
        ArgumentNullException.ThrowIfNull(visitante);
        ArgumentNullException.ThrowIfNull(aleatorio);

        _todosMandante = [.. mandante];
        _todosVisitante = [.. visitante];
        _batedoresMandante = [.. Penaltis.OrdemPadrao(mandante, cobradorMandante)];
        _batedoresVisitante = [.. Penaltis.OrdemPadrao(visitante, cobradorVisitante)];
        _goleiroMandante = Penaltis.Goleiro(mandante);
        _goleiroVisitante = Penaltis.Goleiro(visitante);
        _aleatorio = aleatorio;
        AguardandoOrdem = aguardarOrdem;
    }

    public int GolsMandante { get; private set; }
    public int GolsVisitante { get; private set; }
    public bool Encerrada { get; private set; }

    /// <summary>Verdadeiro enquanto espera o jogador confirmar ou ajustar a ordem dos batedores.</summary>
    public bool AguardandoOrdem { get; private set; }

    public IReadOnlyList<CobrancaDePenalti> Cobrancas => _cobrancas;
    public IReadOnlyList<Jogador> BatedoresMandante => _batedoresMandante;
    public IReadOnlyList<Jogador> BatedoresVisitante => _batedoresVisitante;

    /// <summary>Define a ordem dos batedores de uma equipe antes da primeira cobrança e libera a disputa.</summary>
    public void DefinirOrdem(Equipe equipe, IReadOnlyList<int> ordemIds)
    {
        ArgumentNullException.ThrowIfNull(ordemIds);
        if (_cobrancas.Count > 0)
        {
            throw new InvalidOperationException("A disputa de pênaltis já começou.");
        }

        if (ordemIds.Count > 0)
        {
            var elenco = equipe == Equipe.Mandante ? _todosMandante : _todosVisitante;
            var porId = elenco.ToDictionary(j => j.Id);
            var nova = new List<Jogador>(elenco.Count);
            var usados = new HashSet<int>();
            foreach (var id in ordemIds)
            {
                if (!porId.TryGetValue(id, out var jogador))
                {
                    throw new ArgumentException("Há batedor que não está em campo.", nameof(ordemIds));
                }

                if (!usados.Add(id))
                {
                    throw new ArgumentException("Um jogador não pode aparecer duas vezes na ordem.", nameof(ordemIds));
                }

                nova.Add(jogador);
            }

            // Completa com quem não foi listado, na ordem padrão, caso a disputa vá para alternadas.
            var padrao = equipe == Equipe.Mandante ? _batedoresMandante : _batedoresVisitante;
            nova.AddRange(padrao.Where(j => usados.Add(j.Id)));

            if (equipe == Equipe.Mandante)
            {
                _batedoresMandante = nova;
            }
            else
            {
                _batedoresVisitante = nova;
            }
        }

        AguardandoOrdem = false;
    }

    /// <summary>Executa uma cobrança (mandante nas pares, visitante nas ímpares). Devolve a cobrança ou nulo.</summary>
    public CobrancaDePenalti? AvancarCobranca()
    {
        if (Encerrada || AguardandoOrdem)
        {
            return null;
        }

        var indice = _cobrancas.Count;
        var rodada = indice / 2;
        var ehMandante = indice % 2 == 0;
        var batedores = ehMandante ? _batedoresMandante : _batedoresVisitante;
        var goleiro = ehMandante ? _goleiroVisitante : _goleiroMandante;
        var batedor = batedores[rodada % batedores.Count];
        var gol = _aleatorio.Chance(Penaltis.Chance(batedor, goleiro));

        if (ehMandante)
        {
            GolsMandante += gol ? 1 : 0;
        }
        else
        {
            GolsVisitante += gol ? 1 : 0;
        }

        var cobranca = new CobrancaDePenalti(ehMandante ? Equipe.Mandante : Equipe.Visitante, batedor.Id, gol);
        _cobrancas.Add(cobranca);

        var batidasM = (_cobrancas.Count + 1) / 2;
        var batidasV = _cobrancas.Count / 2;
        if (ehMandante)
        {
            if (rodada < Penaltis.CobrancasIniciais && Penaltis.Decidida(GolsMandante, GolsVisitante, batidasM, batidasV))
            {
                Encerrada = true;
            }
        }
        else
        {
            if (batidasV < Penaltis.CobrancasIniciais
                ? Penaltis.Decidida(GolsMandante, GolsVisitante, batidasM, batidasV)
                : GolsMandante != GolsVisitante)
            {
                Encerrada = true;
            }
        }

        return cobranca;
    }

    /// <summary>Libera a ordem (se ainda aguardava) e executa todas as cobranças restantes.</summary>
    public void AvancarAteOFim()
    {
        AguardandoOrdem = false;
        while (!Encerrada)
        {
            AvancarCobranca();
        }
    }
}
