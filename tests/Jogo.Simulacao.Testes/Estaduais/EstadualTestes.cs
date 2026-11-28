using Jogo.Dominio.Aleatoriedade;
using Jogo.Dominio.Competicoes;
using Jogo.Simulacao.Estaduais;

namespace Jogo.Simulacao.Testes.Estaduais;

public class EstadualTestes
{
    private static IReadOnlyList<string> Clubes(string prefixo, int n) => [.. Enumerable.Range(1, n).Select(i => $"{prefixo}{i}")];

    /// <summary>O formato do Paulistão 2026: 4 potes de 4, 8 jogos, 8 no mata-mata, final em ida e volta.</summary>
    private static Estadual Paulistao() => new(
        "paulista", "SP", "Paulistão",
        new FaseDeLiga("Primeira fase", 1, [Clubes("a", 4), Clubes("b", 4), Clubes("c", 4), Clubes("d", 4)], ModoDeLiga.Potes, 5),
        new FaseMataMata("Mata-mata", ChaveamentoMataMata.Geral,
        [
            new("Quartas", false, DesempateMataMata.Penaltis),
            new("Semifinal", false, DesempateMataMata.Penaltis),
            new("Final", true, DesempateMataMata.Penaltis),
        ]),
        2);

    /// <summary>Joga o estadual inteiro com placares sorteados (pênaltis quando precisa).</summary>
    private static EstadualDaTemporada JogarTudo(Estadual definicao, ulong seed)
    {
        var estadual = new EstadualDaTemporada(definicao, seed);
        var rng = new GeradorAleatorio(seed + 100);
        for (var data = 1; data <= estadual.TotalDatas; data++)
        {
            foreach (var j in estadual.Jogos(data))
            {
                var (gm, gv) = (rng.Proximo(0, 4), rng.Proximo(0, 4));
                var penaltis = estadual.VaiParaOsPenaltis(j, gm, gv);
                estadual.Registrar(new JogoEstadual(j.Etapa, j.Confronto, j.Perna, data, j.MandanteId, j.VisitanteId, gm, gv,
                    PenaltisMandante: penaltis ? 5 : null, PenaltisVisitante: penaltis ? 4 : null));
            }
        }

        return estadual;
    }

    [Fact]
    public void TodosContraTodos_GrupoImpar_CadaParUmaVezComFolga()
    {
        var datas = CalendarioEstadual.TodosContraTodos(Clubes("x", 5), new GeradorAleatorio(3));

        Assert.Equal(5, datas.Count);
        var pares = datas.SelectMany(d => d).Select(j => string.CompareOrdinal(j.M, j.V) < 0 ? (j.M, j.V) : (j.V, j.M)).ToList();
        Assert.Equal(10, pares.Count);
        Assert.Equal(10, pares.Distinct().Count());
        Assert.All(datas, d => Assert.Equal(d.Count * 2, d.SelectMany(j => new[] { j.M, j.V }).Distinct().Count()));
    }

    [Fact]
    public void Potes_OitoDatasOitoJogosPorClubeSemRepetir()
    {
        var fase = Paulistao().Liga;
        var datas = CalendarioEstadual.Liga(fase, new GeradorAleatorio(7));

        Assert.Equal(8, datas.Count);
        Assert.All(datas, d => Assert.Equal(8, d.Count));
        var jogos = datas.SelectMany(d => d).ToList();
        Assert.All(fase.Grupos.SelectMany(g => g), c => Assert.Equal(8, jogos.Count(j => j.MandanteId == c || j.VisitanteId == c)));
        var pares = jogos.Select(j => string.CompareOrdinal(j.MandanteId, j.VisitanteId) < 0 ? (j.MandanteId, j.VisitanteId) : (j.VisitanteId, j.MandanteId));
        Assert.Equal(64, pares.Distinct().Count());
        // Contra os de outros potes, só 5 jogos por clube.
        Assert.All(fase.Grupos.SelectMany(g => g), c => Assert.Equal(5, jogos.Count(j => (j.MandanteId == c || j.VisitanteId == c) && j.MandanteId[0] != j.VisitanteId[0])));
    }

    [Fact]
    public void Cruzado_CadaClubeEnfrentaSoOsDoOutroGrupo()
    {
        var fase = new FaseDeLiga("Fase", 1, [Clubes("a", 6), Clubes("b", 6)], ModoDeLiga.Cruzado);

        var jogos = CalendarioEstadual.Liga(fase, new GeradorAleatorio(1)).SelectMany(d => d).ToList();

        Assert.Equal(36, jogos.Count);
        Assert.All(jogos, j => Assert.NotEqual(j.MandanteId[0], j.VisitanteId[0]));
    }

    [Fact]
    public void Paulistao_JogadoInteiro_TemCampeaoChaveERebaixados()
    {
        var estadual = JogarTudo(Paulistao(), 11);

        Assert.True(estadual.Encerrado);
        Assert.Equal(8 + 1 + 1 + 2, estadual.TotalDatas);
        Assert.Equal([4, 2, 1], estadual.Etapas.Select(e => e.Count));
        var geral = estadual.TabelaGeral();
        var quartas = estadual.Etapas[0];
        Assert.Equal((geral[0].ClubeId, geral[7].ClubeId), (quartas[0].MelhorId, quartas[0].PiorId));
        Assert.Equal((geral[3].ClubeId, geral[4].ClubeId), (quartas[1].MelhorId, quartas[1].PiorId));
        Assert.Contains(estadual.Campeao, estadual.Etapas[1].Select(c => c.Vencedor));
        Assert.Equal(2, estadual.Rebaixados.Count);
        Assert.Equal([geral[14].ClubeId, geral[15].ClubeId], estadual.Rebaixados);
    }

    [Fact]
    public void Paulistao_MesmaSeed_MesmoCampeao()
    {
        Assert.Equal(JogarTudo(Paulistao(), 5).Campeao, JogarTudo(Paulistao(), 5).Campeao);
    }

    [Fact]
    public void MataMata_VantagemDoEmpate_PassaOMelhorColocado()
    {
        var definicao = new Estadual("x", "XX", "X",
            new FaseDeLiga("Liga", 1, [Clubes("c", 4)]),
            new FaseMataMata("Final", ChaveamentoMataMata.Geral, [new("Final", false, DesempateMataMata.MelhorCampanha)]), 0);
        var estadual = new EstadualDaTemporada(definicao, 2);
        for (var data = 1; data <= estadual.DatasDaLiga; data++)
        {
            foreach (var j in estadual.Jogos(data))
            {
                estadual.Registrar(new JogoEstadual(0, j.Confronto, 0, data, j.MandanteId, j.VisitanteId, j.MandanteId == "c1" ? 3 : 0, 0));
            }
        }

        var final = estadual.Jogos(estadual.DatasDaLiga + 1).Single();
        Assert.False(estadual.VaiParaOsPenaltis(final, 1, 1));
        estadual.Registrar(new JogoEstadual(1, 0, 1, estadual.DatasDaLiga + 1, final.MandanteId, final.VisitanteId, 1, 1));

        Assert.Equal(estadual.TabelaGeral()[0].ClubeId, estadual.Campeao);
    }

    [Fact]
    public void CruzadoPorGrupo_PrimeiroDeUmEnfrentaSegundoDoOutro()
    {
        var definicao = new Estadual("y", "YY", "Y",
            new FaseDeLiga("Liga", 1, [Clubes("a", 5), Clubes("b", 5)], ModoDeLiga.Cruzado),
            new FaseMataMata("Mata-mata", ChaveamentoMataMata.CruzadoPorGrupo,
                [new("Semifinal", true, DesempateMataMata.MelhorCampanha), new("Final", true, DesempateMataMata.Penaltis)]), 1);

        var estadual = JogarTudo(definicao, 9);

        var tabelas = estadual.Tabelas();
        var semi = estadual.Etapas[0];
        Assert.Equal(new[] { tabelas[0][0].ClubeId, tabelas[1][1].ClubeId }.Order(), new[] { semi[0].MelhorId, semi[0].PiorId }.Order());
        Assert.NotNull(estadual.Campeao);
    }

    [Fact]
    public void OrdemDaChave_Oito_UmContraOito()
    {
        Assert.Equal([1, 8, 4, 5, 2, 7, 3, 6], EstadualDaTemporada.OrdemDaChave(8));
        Assert.Equal([1, 4, 2, 3], EstadualDaTemporada.OrdemDaChave(4));
    }
}
