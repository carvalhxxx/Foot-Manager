using Jogo.Dados.Definicoes;
using Jogo.Dominio.Competicoes;

namespace Jogo.Dados.Testes.Definicoes;

public class FormatoEstaduaisTestes
{
    private static readonly Estadual Paulistao = new("paulista", "SP", "Paulistão",
        new FaseDeLiga("Primeira fase", 1, [["a1", "a2"], ["b1", "b2"], ["c1", "c2"], ["d1", "d2"]], ModoDeLiga.Potes, 3),
        new FaseMataMata("Mata-mata", ChaveamentoMataMata.Geral,
            [new("Semifinal", false, DesempateMataMata.Penaltis), new("Final", true, DesempateMataMata.MelhorCampanha)]),
        2);

    [Fact]
    public void EscreverELer_DevolveOMesmoEstadual()
    {
        var texto = FormatoEstaduais.Escrever([Paulistao]);

        var lido = Assert.Single(FormatoEstaduais.Ler(texto));

        Assert.Contains("Paulistão", texto, StringComparison.Ordinal);
        Assert.Equal(texto, FormatoEstaduais.Escrever([lido]));
        Assert.Equal(ModoDeLiga.Potes, lido.Liga.Modo);
        Assert.Equal(3, lido.Liga.JogosContraOutrosPotes);
        Assert.Equal(DesempateMataMata.MelhorCampanha, lido.MataMata!.Etapas[1].Desempate);
        Assert.Equal(Paulistao.ClubeIds, lido.ClubeIds);
    }

    [Theory]
    [InlineData("nao é json")]
    [InlineData("{\"estaduais\":[{\"id\":\"x\",\"uf\":\"XX\",\"nome\":\"X\",\"liga\":{\"modo\":\"Inventado\",\"grupos\":[[\"a\",\"b\"]]}}]}")]
    public void Ler_TextoInvalido_ArgumentException(string texto)
    {
        Assert.ThrowsAny<ArgumentException>(() => FormatoEstaduais.Ler(texto));
    }
}
