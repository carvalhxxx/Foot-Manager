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

    [Fact]
    public void EscreverELer_CopaGrupoDoRebaixamentoSorteioECampoNeutro()
    {
        var etapa = new EtapaMataMata("Semifinal", true, DesempateMataMata.Penaltis, Sorteio: true);
        var final = new EtapaMataMata("Final", false, DesempateMataMata.Penaltis, CampoNeutro: true);
        var carioca = new Estadual("carioca", "RJ", "Carioca",
            new FaseDeLiga("Taça Guanabara", 1, [["a1", "a2", "a3", "a4", "a5", "a6"], ["b1", "b2", "b3", "b4", "b5", "b6"]], ModoDeLiga.Cruzado),
            new FaseMataMata("Mata-mata", ChaveamentoMataMata.DentroDoGrupo, [new("Quartas", false, DesempateMataMata.Penaltis), etapa, final]),
            1,
            new CopaParalela("Taça Rio", 1, [etapa, final]),
            new GrupoDeRebaixamento("Grupo X", 2, 2, 1, 1));

        var texto = FormatoEstaduais.Escrever([carioca]);
        var lido = Assert.Single(FormatoEstaduais.Ler(texto));

        Assert.Equal(texto, FormatoEstaduais.Escrever([lido]));
        Assert.Equal(ChaveamentoMataMata.DentroDoGrupo, lido.MataMata!.Chaveamento);
        Assert.True(lido.MataMata.Etapas[1].Sorteio);
        Assert.True(lido.MataMata.Etapas[2].CampoNeutro);
        Assert.Equal(new CopaParalela("Taça Rio", 1, lido.Copa!.Etapas), lido.Copa with { });
        Assert.Equal(new GrupoDeRebaixamento("Grupo X", 2, 2, 1, 1), lido.GrupoDoRebaixamento);
        Assert.DoesNotContain("\"sorteio\": false", texto, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("nao é json")]
    [InlineData("{\"estaduais\":[{\"id\":\"x\",\"uf\":\"XX\",\"nome\":\"X\",\"liga\":{\"modo\":\"Inventado\",\"grupos\":[[\"a\",\"b\"]]}}]}")]
    public void Ler_TextoInvalido_ArgumentException(string texto)
    {
        Assert.ThrowsAny<ArgumentException>(() => FormatoEstaduais.Ler(texto));
    }
}
