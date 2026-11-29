using Jogo.Dominio.Clubes;
using Jogo.Motor;

namespace Jogo.Simulacao.Temporadas;

/// <summary>
/// Um jogo da rodada sendo disputado: de uma divisão (Competicao), de um estadual (Estadual e JogoEstadual)
/// ou da Copa do Brasil (ConfrontoCopa e FaseCopa).
/// </summary>
public sealed record JogoEmAndamento(
    CompeticaoDaTemporada? Competicao,
    JogoAgendado Jogo,
    Clube Mandante,
    Clube Visitante,
    TimeEscalado EscalacaoMandante,
    TimeEscalado EscalacaoVisitante,
    Partida Partida,
    Estaduais.EstadualDaTemporada? Estadual = null,
    Estaduais.JogoEstadualMarcado? JogoEstadual = null,
    Copas.ConfrontoCopa? ConfrontoCopa = null,
    Copas.FaseCopa? FaseCopa = null,
    int PernaCopa = 0,
    Func<Partida, Copas.DisputaPenaltisEmAndamento?>? CriarPenaltis = null,
    Competicoes.CompeticaoContinental? Continental = null,
    Competicoes.ConfrontoContinental? ConfrontoContinental = null,
    Competicoes.FaseContinental? FaseContinental = null,
    int PernaContinental = 0)
{
    /// <summary>Disputa de pênaltis em andamento (criada quando o jogo decisivo termina empatado).</summary>
    public Copas.DisputaPenaltisEmAndamento? Penaltis { get; internal set; }

    /// <summary>Verdadeiro quando os 90 minutos e eventuais pênaltis terminaram.</summary>
    public bool Encerrado => Partida.Encerrada && (Penaltis is null ? CriarPenaltis is null : Penaltis.Encerrada);
}

/// <summary>
/// Uma rodada jogada minuto a minuto: todos os jogos andam juntos, como num "placar da rodada" ao vivo.
/// Cada jogo tem o seu próprio gerador aleatório, então o resultado de um não depende do ritmo dos outros.
/// </summary>
public sealed class RodadaEmAndamento
{
    internal RodadaEmAndamento(
        int rodada,
        IReadOnlyList<JogoEmAndamento> jogos,
        int? dataEstadual = null,
        (Copas.FaseCopa Fase, int Perna)? etapaCopa = null,
        (Competicoes.FaseContinental Fase, int Perna)? etapaContinental = null)
    {
        Rodada = rodada;
        Jogos = jogos;
        DataEstadual = dataEstadual;
        EtapaCopa = etapaCopa;
        EtapaContinental = etapaContinental;
    }

    /// <summary>Rodada do Brasileirão (0 numa data de estaduais; na Copa/Continental, a rodada depois da qual acontece).</summary>
    public int Rodada { get; }

    /// <summary>Data dos estaduais sendo jogada (nula numa rodada do Brasileirão, Copa ou Continental).</summary>
    public int? DataEstadual { get; }

    /// <summary>Etapa da Copa do Brasil sendo jogada (nula fora da Copa).</summary>
    public (Copas.FaseCopa Fase, int Perna)? EtapaCopa { get; }

    /// <summary>Etapa continental (Libertadores/Sul-Americana) sendo jogada (nula fora delas).</summary>
    public (Competicoes.FaseContinental Fase, int Perna)? EtapaContinental { get; }

    public IReadOnlyList<JogoEmAndamento> Jogos { get; }

    public bool Encerrada => Jogos.All(j => j.Partida.Encerrada && (j.Penaltis is null || j.Penaltis.Encerrada));

    /// <summary>Jogo de um clube nesta rodada (nulo se ele não joga).</summary>
    public JogoEmAndamento? JogoDo(string clubeId) =>
        Jogos.FirstOrDefault(j => j.Mandante.Id == clubeId || j.Visitante.Id == clubeId);

    /// <summary>Um minuto em todos os jogos que ainda não terminaram, ou uma cobrança nos que estão nos pênaltis.</summary>
    public void AvancarMinuto()
    {
        foreach (var jogo in Jogos)
        {
            if (!jogo.Partida.Encerrada)
            {
                MotorDePartida.AvancarMinuto(jogo.Partida);
                if (jogo.Partida.Encerrada && jogo.Penaltis is null && jogo.CriarPenaltis is not null)
                {
                    jogo.Penaltis = jogo.CriarPenaltis(jogo.Partida);
                }
            }
            else if (jogo.Penaltis is { Encerrada: false, AguardandoOrdem: false })
            {
                jogo.Penaltis.AvancarCobranca();
            }
        }
    }

    public void AvancarAteOFim()
    {
        foreach (var jogo in Jogos)
        {
            while (!jogo.Partida.Encerrada)
            {
                MotorDePartida.AvancarMinuto(jogo.Partida);
            }

            if (jogo.Penaltis is null && jogo.CriarPenaltis is not null)
            {
                jogo.Penaltis = jogo.CriarPenaltis(jogo.Partida);
            }

            jogo.Penaltis?.AvancarAteOFim();
        }
    }
}
