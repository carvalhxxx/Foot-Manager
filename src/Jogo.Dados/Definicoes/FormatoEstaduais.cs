using System.Text.Json;
using System.Text.Json.Serialization;
using Jogo.Dominio.Competicoes;

namespace Jogo.Dados.Definicoes;

/// <summary>
/// Estaduais em JSON (arquivo opcional <c>estaduais.json</c> das definições e parte do save).
/// O mesmo texto serve aos dois, então o formato só cresce com campos opcionais.
/// </summary>
public static class FormatoEstaduais
{
    public const string Arquivo = "estaduais.json";

    private static readonly ContextoEstaduais Contexto = new(new System.Text.Json.JsonSerializerOptions(FormatoDefinicoes.Contexto.Options));

    public static string Escrever(IEnumerable<Estadual> estaduais)
    {
        ArgumentNullException.ThrowIfNull(estaduais);
        var json = new EstaduaisJson
        {
            VersaoFormato = FormatoDefinicoes.VersaoAtual,
            Estaduais = [.. estaduais.Select(e => new EstadualJson
            {
                Id = e.Id,
                Uf = e.Uf,
                Nome = e.Nome,
                Rebaixados = e.Rebaixados,
                Liga = new FaseDeLigaJson
                {
                    Nome = e.Liga.Nome,
                    Turnos = e.Liga.Turnos,
                    Modo = e.Liga.Modo.ToString(),
                    JogosContraOutrosPotes = e.Liga.Modo == ModoDeLiga.Potes ? e.Liga.JogosContraOutrosPotes : null,
                    Grupos = [.. e.Liga.Grupos.Select(g => g.ToList())],
                },
                MataMata = e.MataMata is not { } mm ? null : new FaseMataMataJson
                {
                    Nome = mm.Nome,
                    Chaveamento = mm.Chaveamento.ToString(),
                    Etapas = [.. mm.Etapas.Select(et => new EtapaJson { Nome = et.Nome, IdaEVolta = et.IdaEVolta, Desempate = et.Desempate.ToString() })],
                },
            })],
        };
        return JsonSerializer.Serialize(json, Contexto.EstaduaisJson);
    }

    /// <summary>Lê os estaduais; lança <see cref="ArgumentException"/> se o texto for inválido.</summary>
    public static IReadOnlyList<Estadual> Ler(string texto)
    {
        EstaduaisJson? json;
        try
        {
            json = JsonSerializer.Deserialize(texto, Contexto.EstaduaisJson);
        }
        catch (JsonException ex)
        {
            throw new ArgumentException($"{Arquivo} não é um JSON válido: {ex.Message}", ex);
        }

        if (json?.Estaduais is null)
        {
            throw new ArgumentException($"{Arquivo} sem a lista de estaduais.");
        }

        return [.. json.Estaduais.Select((e, i) =>
        {
            var liga = e.Liga ?? throw new ArgumentException($"Estadual {i + 1}: falta a fase de liga.");
            var fase = new FaseDeLiga(
                liga.Nome ?? "Primeira fase",
                liga.Turnos ?? 1,
                [.. (liga.Grupos ?? []).Select(g => (IReadOnlyList<string>)[.. g])],
                Enum<ModoDeLiga>(liga.Modo ?? nameof(ModoDeLiga.DentroDoGrupo), "modo"),
                liga.JogosContraOutrosPotes ?? 0);
            var mataMata = e.MataMata is not { } mm ? null : new FaseMataMata(
                mm.Nome ?? "Mata-mata",
                Enum<ChaveamentoMataMata>(mm.Chaveamento ?? nameof(ChaveamentoMataMata.Geral), "chaveamento"),
                [.. (mm.Etapas ?? []).Select(et => new EtapaMataMata(et.Nome ?? "Etapa", et.IdaEVolta ?? false,
                    Enum<DesempateMataMata>(et.Desempate ?? nameof(DesempateMataMata.Penaltis), "desempate")))]);
            return new Estadual(e.Id ?? "", e.Uf ?? "", e.Nome ?? "", fase, mataMata, e.Rebaixados ?? 0);
        })];
    }

    private static T Enum<T>(string nome, string campo)
        where T : struct, System.Enum =>
        System.Enum.TryParse<T>(nome, out var valor) && System.Enum.IsDefined(valor) && !int.TryParse(nome, out _)
            ? valor
            : throw new ArgumentException($"Valor \"{nome}\" inválido para {campo}.");
}

internal sealed class EstaduaisJson
{
    public int? VersaoFormato { get; set; }
    public List<EstadualJson>? Estaduais { get; set; }
}

internal sealed class EstadualJson
{
    public string? Id { get; set; }
    public string? Uf { get; set; }
    public string? Nome { get; set; }
    public int? Rebaixados { get; set; }
    public FaseDeLigaJson? Liga { get; set; }
    public FaseMataMataJson? MataMata { get; set; }
}

internal sealed class FaseDeLigaJson
{
    public string? Nome { get; set; }
    public int? Turnos { get; set; }
    public string? Modo { get; set; }
    public int? JogosContraOutrosPotes { get; set; }
    public List<List<string>>? Grupos { get; set; }
}

internal sealed class FaseMataMataJson
{
    public string? Nome { get; set; }
    public string? Chaveamento { get; set; }
    public List<EtapaJson>? Etapas { get; set; }
}

internal sealed class EtapaJson
{
    public string? Nome { get; set; }
    public bool? IdaEVolta { get; set; }
    public string? Desempate { get; set; }
}

[JsonSerializable(typeof(EstaduaisJson))]
internal sealed partial class ContextoEstaduais : JsonSerializerContext;
