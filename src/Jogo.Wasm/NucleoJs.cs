using System.Reflection;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using Jogo.Aplicacao;

namespace Jogo.Wasm;

/// <summary>
/// Funções do núcleo expostas ao JavaScript. Só repassam para <see cref="ApiJson"/>, que é testada fora do navegador.
/// O estado do jogo vive aqui dentro: uma carreira por aba.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class NucleoJs
{
    private static readonly ApiJson Api = new();

    [JSExport]
    internal static string Versao() =>
        typeof(NucleoJs).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";

    [JSExport]
    internal static string CarregarDefinicoes(string arquivosJson) => Api.CarregarDefinicoes(arquivosJson);

    [JSExport]
    internal static string NovaCarreira(string clubeId, string seed) => Api.NovaCarreira(clubeId, seed);

    [JSExport]
    internal static string Estado() => Api.Estado();

    [JSExport]
    internal static string AceitarProposta(string clubeId) => Api.AceitarProposta(clubeId);

    [JSExport]
    internal static string DisputarTorneioEspecial(string tipo) => Api.DisputarTorneioEspecial(tipo);

    [JSExport]
    internal static string ResponderConviteSelecao(bool aceitar) => Api.ResponderConviteSelecao(aceitar);

    [JSExport]
    internal static string DisputarTorneioSelecao() => Api.DisputarTorneioSelecao();

    [JSExport]
    internal static string ResponderPropostaRecebida(int jogadorId, string acao) => Api.ResponderPropostaRecebida(jogadorId, acao);

    [JSExport]
    internal static string Base() => Api.Base();

    [JSExport]
    internal static string PromoverDaBase(int jogadorId) => Api.PromoverDaBase(jogadorId);

    [JSExport]
    internal static string Olheiro() => Api.Olheiro();

    [JSExport]
    internal static string EnviarOlheiro(string regiao, string perfil) => Api.EnviarOlheiro(regiao, perfil);

    [JSExport]
    internal static string ContratarDescoberta(int jogadorId) => Api.ContratarDescoberta(jogadorId);

    [JSExport]
    internal static string DescartarDescoberta(int jogadorId) => Api.DescartarDescoberta(jogadorId);

    [JSExport]
    internal static string Elenco() => Api.Elenco();

    [JSExport]
    internal static string Tatica() => Api.Tatica();

    [JSExport]
    internal static string DefinirTatica(string definicaoJson) => Api.DefinirTatica(definicaoJson);

    [JSExport]
    internal static string EscalacaoAutomatica() => Api.EscalacaoAutomatica();

    [JSExport]
    internal static string AvancarRodada() => Api.AvancarRodada();

    [JSExport]
    internal static string UltimaRodada() => Api.UltimaRodada();

    [JSExport]
    internal static string Classificacao(string divisaoId) => Api.Classificacao(divisaoId);

    [JSExport]
    internal static string EncerrarTemporada() => Api.EncerrarTemporada();

    [JSExport]
    internal static string Copa() => Api.Copa();

    [JSExport]
    internal static string Continentais() => Api.Continentais();

    [JSExport]
    internal static string Estaduais() => Api.Estaduais();

    [JSExport]
    internal static string IniciarAoVivo() => Api.IniciarAoVivo();

    [JSExport]
    internal static string AoVivo() => Api.AoVivo();

    [JSExport]
    internal static string AvancarAoVivo(int minutos) => Api.AvancarAoVivo(minutos);

    [JSExport]
    internal static string DecidirAoVivo(string decisaoJson) => Api.DecidirAoVivo(decisaoJson);

    [JSExport]
    internal static string ConcluirAoVivo() => Api.ConcluirAoVivo();

    [JSExport]
    internal static string Financas() => Api.Financas();

    [JSExport]
    internal static string Calendario() => Api.Calendario();

    [JSExport]
    internal static string DefinirPrecoIngresso(string preco) => Api.DefinirPrecoIngresso(preco);

    [JSExport]
    internal static string AmpliarEstadio() => Api.AmpliarEstadio();

    [JSExport]
    internal static string MelhorarCt() => Api.MelhorarCt();

    [JSExport]
    internal static string DefinirFocoDeTreino(string foco) => Api.DefinirFocoDeTreino(foco);

    [JSExport]
    internal static string PegarEmprestimo(string valor) => Api.PegarEmprestimo(valor);

    [JSExport]
    internal static string QuitarEmprestimo() => Api.QuitarEmprestimo();

    [JSExport]
    internal static string EmprestarJogador(int jogadorId) => Api.EmprestarJogador(jogadorId);

    [JSExport]
    internal static string Mercado(string buscaJson) => Api.Mercado(buscaJson);

    [JSExport]
    internal static string Comprar(int jogadorId) => Api.Comprar(jogadorId);

    [JSExport]
    internal static string OfertaPor(int jogadorId) => Api.OfertaPor(jogadorId);

    [JSExport]
    internal static string Vender(int jogadorId) => Api.Vender(jogadorId);

    [JSExport]
    internal static string RenovarContrato(int jogadorId, int anos) => Api.RenovarContrato(jogadorId, anos);

    [JSExport]
    internal static string Dispensar(int jogadorId) => Api.Dispensar(jogadorId);

    [JSExport]
    internal static string ExportarSave() => Api.ExportarSave();

    [JSExport]
    internal static string CarregarSave(string conteudo) => Api.CarregarSave(conteudo);
}
