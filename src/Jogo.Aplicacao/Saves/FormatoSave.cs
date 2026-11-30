using System.Text.Json.Serialization;

namespace Jogo.Aplicacao.Saves;

// Formato do save (versão 1). Guarda tudo que não dá para recalcular:
// o mundo inteiro (com o estado de carreira de cada jogador), as rodadas disputadas e a tática.
// O calendário NÃO é salvo: é recalculado pela seed e sai idêntico.
// Dos jogos guardamos só o necessário para tabela, artilharia e estatísticas do elenco;
// os lances completos ficam apenas para o jogo do clube do jogador na última rodada.

internal sealed class SaveJson
{
    public int VersaoFormato { get; set; }
    public string? VersaoJogo { get; set; }
    public string? ClubeId { get; set; }

    /// <summary>Seed como texto: inteiro de 64 bits não cabe com segurança em número JavaScript.</summary>
    public string? Seed { get; set; }

    public int Ano { get; set; }
    public List<DivisaoSave>? Divisoes { get; set; }
    public List<ClubeSave>? Clubes { get; set; }
    public TemporadaSave? Temporada { get; set; }
    public TaticaSave? Tatica { get; set; }

    /// <summary>Jogadores sem clube (versão 2 em diante; ausente = nenhum).</summary>
    public List<JogadorSave>? AgentesLivres { get; set; }

    /// <summary>Definição dos estaduais, no mesmo texto de <c>estaduais.json</c> (ausente = mundo sem estaduais).</summary>
    public string? Estaduais { get; set; }

    /// <summary>Estado da diretoria e histórico da carreira (D-049; ausentes em saves antigos).</summary>
    public int? Confianca { get; set; }
    public bool? Demitido { get; set; }
    public List<string>? Propostas { get; set; }
    public List<RegistroDeCarreiraSave>? Historico { get; set; }
}

internal sealed class RegistroDeCarreiraSave
{
    public int Ano { get; set; }
    public string? ClubeId { get; set; }
    public string? ClubeNome { get; set; }
    public string? DivisaoNome { get; set; }
    public int Posicao { get; set; }
    public List<string>? Titulos { get; set; }
}

internal sealed class DivisaoSave
{
    public string? Id { get; set; }
    public string? Nome { get; set; }
    public int Nivel { get; set; }
    public List<string>? Clubes { get; set; }
    public int VagasAcesso { get; set; }
    public int VagasRebaixamento { get; set; }

    /// <summary>Ausente = todas as vagas de acesso são diretas (saves sem playoff).</summary>
    public int? VagasDiretas { get; set; }

    public bool? FormatoQuadrangular { get; set; }

    public bool? FormatoGruposMataMata { get; set; }
}

internal sealed class ClubeSave
{
    public string? Id { get; set; }
    public string? Nome { get; set; }
    public string? Sigla { get; set; }
    public string? Cidade { get; set; }
    public string? Uf { get; set; }
    public string? CorPrimaria { get; set; }
    public string? CorSecundaria { get; set; }
    public string? Estadio { get; set; }
    public int Capacidade { get; set; }
    public int Torcida { get; set; }
    public int Reputacao { get; set; }
    public decimal Caixa { get; set; }
    public List<JogadorSave>? Elenco { get; set; }

    // Versão 2 em diante (ausentes nos saves da versão 1) ---------------------

    /// <summary>Extrato da temporada: categoria → valor.</summary>
    public Dictionary<string, decimal>? Extrato { get; set; }

    public decimal? PrecoIngresso { get; set; }
    public int? UltimoPublico { get; set; }
    public decimal? UltimaRenda { get; set; }

    /// <summary>Estrutura e foco de treino (D-050; ausentes em saves antigos).</summary>
    public int? NivelCt { get; set; }
    public string? FocoTreino { get; set; }
    public decimal? DividaBancaria { get; set; }
    public decimal? ParcelaEmprestimo { get; set; }
}

internal sealed class JogadorSave
{
    public int Id { get; set; }
    public string? Nome { get; set; }
    public int Idade { get; set; }
    public string? Posicao { get; set; }
    public List<string>? Secundarias { get; set; }

    /// <summary>Os 10 atributos na ordem de <c>TipoAtributo</c>.</summary>
    public int[]? Atributos { get; set; }

    /// <summary>Potencial, propensão a lesão e profissionalismo.</summary>
    public int[]? Ocultos { get; set; }

    public decimal Salario { get; set; }
    public int ContratoAte { get; set; }
    public int Condicao { get; set; }
    public int Moral { get; set; }
    public int Lesao { get; set; }
    public int Suspensao { get; set; }
    public int Amarelos { get; set; }
    public int Sequencia { get; set; }
}

internal sealed class TemporadaSave
{
    public int RodadaAtual { get; set; }
    public List<JogoSave>? Jogos { get; set; }

    /// <summary>Jogos da Copa do Brasil (ausente em saves antigos = Copa ainda sem jogos).</summary>
    public List<JogoCopaSave>? Copa { get; set; }

    /// <summary>Jogos da Libertadores e Sul-Americana (ausentes em saves antigos).</summary>
    public List<JogoCopaSave>? Libertadores { get; set; }
    public List<JogoCopaSave>? SulAmericana { get; set; }

    /// <summary>Última data de estaduais jogada (ausente = nenhuma).</summary>
    public int? DataEstadual { get; set; }

    public List<JogoEstadualSave>? JogosEstaduais { get; set; }
}

/// <summary>Um jogo de estadual: o calendário e o chaveamento saem da seed e dos placares.</summary>
internal sealed class JogoEstadualSave
{
    [JsonPropertyName("e")] public string? Estadual { get; set; }
    [JsonPropertyName("et")] public int Etapa { get; set; }
    [JsonPropertyName("c")] public int Confronto { get; set; }
    [JsonPropertyName("p")] public int Perna { get; set; }
    [JsonPropertyName("d")] public int Data { get; set; }
    [JsonPropertyName("m")] public string? Mandante { get; set; }
    [JsonPropertyName("v")] public string? Visitante { get; set; }
    [JsonPropertyName("gm")] public int GolsMandante { get; set; }
    [JsonPropertyName("gv")] public int GolsVisitante { get; set; }
    [JsonPropertyName("am")] public int? AmarelosMandante { get; set; }
    [JsonPropertyName("av")] public int? AmarelosVisitante { get; set; }
    [JsonPropertyName("vm")] public int? VermelhosMandante { get; set; }
    [JsonPropertyName("vv")] public int? VermelhosVisitante { get; set; }
    [JsonPropertyName("pm")] public int? PenaltisMandante { get; set; }
    [JsonPropertyName("pv")] public int? PenaltisVisitante { get; set; }
}

/// <summary>Um jogo da Copa: o sorteio é refeito pela seed, então basta o placar (e os pênaltis).</summary>
internal sealed class JogoCopaSave
{
    [JsonPropertyName("f")] public string? Fase { get; set; }
    [JsonPropertyName("c")] public int Confronto { get; set; }
    [JsonPropertyName("p")] public int Perna { get; set; }
    [JsonPropertyName("r")] public int Rodada { get; set; }
    [JsonPropertyName("m")] public string? Mandante { get; set; }
    [JsonPropertyName("v")] public string? Visitante { get; set; }
    [JsonPropertyName("gm")] public int GolsMandante { get; set; }
    [JsonPropertyName("gv")] public int GolsVisitante { get; set; }
    [JsonPropertyName("pm")] public int? PenaltisMandante { get; set; }
    [JsonPropertyName("pv")] public int? PenaltisVisitante { get; set; }
}

/// <summary>Um jogo disputado, em forma compacta (são 760 por temporada).</summary>
internal sealed class JogoSave
{
    [JsonPropertyName("d")] public string? Divisao { get; set; }
    [JsonPropertyName("r")] public int Rodada { get; set; }
    [JsonPropertyName("m")] public string? Mandante { get; set; }
    [JsonPropertyName("v")] public string? Visitante { get; set; }
    [JsonPropertyName("gm")] public int GolsMandante { get; set; }
    [JsonPropertyName("gv")] public int GolsVisitante { get; set; }
    [JsonPropertyName("am")] public int AmarelosMandante { get; set; }
    [JsonPropertyName("av")] public int AmarelosVisitante { get; set; }
    [JsonPropertyName("vm")] public int VermelhosMandante { get; set; }
    [JsonPropertyName("vv")] public int VermelhosVisitante { get; set; }

    /// <summary>Ids de quem entrou em campo pelo mandante.</summary>
    [JsonPropertyName("pm")] public int[]? ParticipantesMandante { get; set; }

    [JsonPropertyName("pv")] public int[]? ParticipantesVisitante { get; set; }

    /// <summary>Id de quem marcou, uma vez por gol.</summary>
    [JsonPropertyName("sm")] public int[]? AutoresMandante { get; set; }

    [JsonPropertyName("sv")] public int[]? AutoresVisitante { get; set; }

    /// <summary>Lances e estatísticas completas (só o jogo do jogador na última rodada).</summary>
    [JsonPropertyName("x")] public DetalheSave? Detalhe { get; set; }
}

internal sealed class DetalheSave
{
    /// <summary>Gols, posse, finalizações, no alvo, escanteios, faltas, amarelos, vermelhos.</summary>
    public int[]? EstatisticasMandante { get; set; }

    public int[]? EstatisticasVisitante { get; set; }
    public List<EventoSave>? Eventos { get; set; }
}

internal sealed class EventoSave
{
    [JsonPropertyName("m")] public int Minuto { get; set; }
    [JsonPropertyName("a")] public int Acrescimo { get; set; }
    [JsonPropertyName("t")] public string? Tipo { get; set; }
    [JsonPropertyName("e")] public string? Equipe { get; set; }
    [JsonPropertyName("j")] public int? Jogador { get; set; }
    [JsonPropertyName("o")] public int? Outro { get; set; }
    [JsonPropertyName("or")] public string? Origem { get; set; }
    [JsonPropertyName("dt")] public string? Detalhe { get; set; }
}

internal sealed class TaticaSave
{
    public string? Formacao { get; set; }
    public string? Mentalidade { get; set; }
    public List<int>? Titulares { get; set; }
    public List<int>? Reservas { get; set; }

    // Versão 2 em diante, opcionais (ausentes = Normal, Variado e automáticos).
    public string? Marcacao { get; set; }
    public string? Concentracao { get; set; }
    public int? Capitao { get; set; }
    public int? Cobrador { get; set; }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(SaveJson))]
internal sealed partial class ContextoSave : JsonSerializerContext;
