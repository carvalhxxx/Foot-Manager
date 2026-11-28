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

    private static EtapaMataMata Etapa(string nome, bool idaEVolta, bool sorteio = false, bool neutro = false) =>
        new(nome, idaEVolta, DesempateMataMata.Penaltis, sorteio, neutro);

    /// <summary>O formato do Carioca 2026: Taça Guanabara cruzada, quartas no grupo, semis sorteadas, Taça Rio e Grupo X.</summary>
    private static Estadual Carioca() => new(
        "carioca", "RJ", "Carioca",
        new FaseDeLiga("Taça Guanabara", 1, [Clubes("a", 6), Clubes("b", 6)], ModoDeLiga.Cruzado),
        new FaseMataMata("Mata-mata", ChaveamentoMataMata.DentroDoGrupo,
            [Etapa("Quartas", false), Etapa("Semifinal", true, sorteio: true), Etapa("Final", false)]),
        1,
        new CopaParalela("Taça Rio", 1, [Etapa("Semifinal", true, sorteio: true), Etapa("Final", false)]),
        new GrupoDeRebaixamento("Grupo X", 2, 2, 1, 1));

    /// <summary>O formato do Mineiro 2026: 3 grupos, líderes e o melhor segundo, final neutra e Troféu Inconfidência.</summary>
    private static Estadual Mineiro() => new(
        "mineiro", "MG", "Mineiro",
        new FaseDeLiga("Primeira fase", 1, [Clubes("a", 4), Clubes("b", 4), Clubes("c", 4)], ModoDeLiga.Cruzado),
        new FaseMataMata("Mata-mata", ChaveamentoMataMata.Geral, [Etapa("Semifinal", true), Etapa("Final", false, neutro: true)],
            SelecaoDoMataMata.LideresEMelhoresSegundos),
        2,
        new CopaParalela("Troféu Inconfidência", 0, [Etapa("Semifinal", true), Etapa("Final", true)]));

    [Fact]
    public void Carioca_JogadoInteiro_QuartasNoGrupoTacaRioEGrupoX()
    {
        var estadual = JogarTudo(Carioca(), 11);

        Assert.True(estadual.Encerrado);
        var (a, b) = (estadual.Tabelas()[0], estadual.Tabelas()[1]);
        var quartas = estadual.Etapas[0].Select(c => (c.MelhorId, c.PiorId)).ToList();
        Assert.Equal([(a[0].ClubeId, a[3].ClubeId), (b[1].ClubeId, b[2].ClubeId), (b[0].ClubeId, b[3].ClubeId), (a[1].ClubeId, a[2].ClubeId)], quartas);
        // Taça Rio com os 4 eliminados das quartas.
        var eliminados = estadual.Etapas[0].Select(c => c.Vencedor == c.MelhorId ? c.PiorId : c.MelhorId).Order(StringComparer.Ordinal);
        Assert.Equal(eliminados, estadual.EtapasDaCopa[0].SelectMany(c => new[] { c.MelhorId, c.PiorId }).Order(StringComparer.Ordinal));
        Assert.NotNull(estadual.CampeaoDaCopa);
        // Grupo X: os 2 últimos de cada grupo, ida e volta, sem os pontos da Taça Guanabara.
        var grupoX = new[] { a[4], a[5], b[4], b[5] }.Select(l => l.ClubeId).Order(StringComparer.Ordinal);
        Assert.Equal(grupoX, estadual.ClubesDoRebaixamento.Order(StringComparer.Ordinal));
        Assert.All(estadual.TabelaDoRebaixamento(), l => Assert.Equal(6, l.Jogos));
        Assert.Equal([estadual.TabelaDoRebaixamento()[3].ClubeId], estadual.Rebaixados);
        Assert.Equal([estadual.TabelaDoRebaixamento()[2].ClubeId], estadual.Repescagem);
        // As três trilhas correm juntas depois da liga: Grupo X (6 datas) é a mais longa.
        Assert.Equal(6 + 6, estadual.TotalDatas);
    }

    [Fact]
    public void Carioca_SemifinalSorteada_DependeDaSeed()
    {
        var semis = Enumerable.Range(1, 12).Select(s =>
        {
            var e = JogarTudo(Carioca(), (ulong)s);
            var vencedores = e.Etapas[0].Select(c => c.Vencedor!).ToList();
            // Sem sorteio, o vencedor do 1º confronto pegaria o do 2º.
            return e.Etapas[1].Any(c => new[] { c.MelhorId, c.PiorId }.Order(StringComparer.Ordinal)
                .SequenceEqual(new[] { vencedores[0], vencedores[1] }.Order(StringComparer.Ordinal)));
        }).ToList();

        Assert.Contains(true, semis);
        Assert.Contains(false, semis);
        Assert.Equal(JogarTudo(Carioca(), 5).Campeao, JogarTudo(Carioca(), 5).Campeao);
    }

    [Fact]
    public void Mineiro_LideresEMelhorSegundoFinalNeutraEInconfidencia()
    {
        var estadual = JogarTudo(Mineiro(), 3);

        Assert.True(estadual.Encerrado);
        var tabelas = estadual.Tabelas();
        var geral = estadual.TabelaGeral().Select(l => l.ClubeId).ToList();
        var melhorSegundo = tabelas.Select(t => t[1].ClubeId).OrderBy(geral.IndexOf).First();
        var classificados = tabelas.Select(t => t[0].ClubeId).Append(melhorSegundo).OrderBy(geral.IndexOf).ToList();
        var semis = estadual.Etapas[0];
        Assert.Equal((classificados[0], classificados[3]), (semis[0].MelhorId, semis[0].PiorId));
        Assert.Equal((classificados[1], classificados[2]), (semis[1].MelhorId, semis[1].PiorId));
        Assert.True(estadual.CampoNeutro(2));
        Assert.False(estadual.CampoNeutro(1));
        // Inconfidência: os 4 melhores que não foram ao mata-mata.
        var inconfidencia = geral.Where(id => !classificados.Contains(id)).Take(4).Order(StringComparer.Ordinal);
        Assert.Equal(inconfidencia, estadual.EtapasDaCopa[0].SelectMany(c => new[] { c.MelhorId, c.PiorId }).Order(StringComparer.Ordinal));
        Assert.Equal(EtapaEstadual.Copa + 2, estadual.EtapasDaCopa[1][0].Etapa);
        Assert.Equal(geral.TakeLast(2), estadual.Rebaixados);
    }

    [Fact]
    public void Estadual_CopaDeEtapaQueNaoExiste_Recusa()
    {
        Assert.Throws<ArgumentException>(() => new Estadual(
            "x", "XX", "X", new FaseDeLiga("Fase", 1, [Clubes("a", 8)]),
            new FaseMataMata("Mata-mata", ChaveamentoMataMata.Geral, [Etapa("Semi", false), Etapa("Final", false)]), 0,
            new CopaParalela("Copa", 2, [Etapa("Semi", false), Etapa("Final", false)])));
    }

    [Fact]
    public void Pernambucano_PrimeiroESegundoFolgam_TerceiroASextoJogamASegundaFase()
    {
        var definicao = new Estadual("pernambucano", "PE", "Pernambucano",
            new FaseDeLiga("Primeira fase", 1, [Clubes("p", 8)]),
            new FaseMataMata("Mata-mata", ChaveamentoMataMata.Geral,
                [Etapa("Segunda fase", true), Etapa("Semifinal", true), Etapa("Final", true)], Vagas: 6),
            1);

        var estadual = JogarTudo(definicao, 21);

        Assert.True(estadual.Encerrado);
        var geral = estadual.TabelaGeral().Select(l => l.ClubeId).ToList();
        Assert.Equal([geral[0], geral[1]], estadual.Folgados);
        Assert.Equal([(geral[3], geral[4]), (geral[2], geral[5])], estadual.Etapas[0].Select(c => (c.MelhorId, c.PiorId)));
        var semis = estadual.Etapas[1];
        Assert.Equal(geral[0], semis[0].MelhorId);
        Assert.Equal(estadual.Etapas[0][0].Vencedor, semis[0].PiorId);
        Assert.Equal(geral[1], semis[1].MelhorId);
        Assert.Equal(estadual.Etapas[0][1].Vencedor, semis[1].PiorId);
        Assert.Equal(7 + 2 + 2 + 2, estadual.TotalDatas);
    }

    [Fact]
    public void Paranaense_MataMataSoNoGrupoETorneioDaMorte()
    {
        var definicao = new Estadual("paranaense", "PR", "Paranaense",
            new FaseDeLiga("Primeira fase", 1, [Clubes("a", 6), Clubes("b", 6)], ModoDeLiga.Cruzado),
            new FaseMataMata("Mata-mata", ChaveamentoMataMata.DentroDoGrupoAteASemi,
                [Etapa("Quartas", true), Etapa("Semifinal", true), Etapa("Final", true)]),
            2,
            grupoDoRebaixamento: new GrupoDeRebaixamento("Torneio da Morte", 2, 2, 2, MataMata: true));

        var estadual = JogarTudo(definicao, 8);

        Assert.True(estadual.Encerrado);
        // Semifinais dentro do grupo: a final é entre um clube do A e um do B.
        Assert.All(estadual.Etapas[1], c => Assert.Equal(c.MelhorId[0], c.PiorId[0]));
        var final = estadual.Etapas[2][0];
        Assert.NotEqual(final.MelhorId[0], final.PiorId[0]);
        // Torneio da Morte: 5º do A × 6º do B e 6º do A × 5º do B; cai quem perde.
        var (a, b) = (estadual.Tabelas()[0], estadual.Tabelas()[1]);
        var confrontos = estadual.ConfrontosDoRebaixamento.Select(c => new[] { c.MelhorId, c.PiorId }.Order(StringComparer.Ordinal).ToArray()).ToList();
        Assert.Contains(confrontos, c => c.SequenceEqual(new[] { a[4].ClubeId, b[5].ClubeId }.Order(StringComparer.Ordinal)));
        Assert.Contains(confrontos, c => c.SequenceEqual(new[] { a[5].ClubeId, b[4].ClubeId }.Order(StringComparer.Ordinal)));
        Assert.Equal(2, estadual.Rebaixados.Count);
        Assert.All(estadual.ConfrontosDoRebaixamento, c => Assert.Contains(c.Vencedor == c.MelhorId ? c.PiorId : c.MelhorId, estadual.Rebaixados));
        Assert.Empty(estadual.TabelaDoRebaixamento());
    }

    [Fact]
    public void Catarinense_TacaComReforcoDaSemifinalEBonusAoMelhorQuinto()
    {
        var definicao = new Estadual("catarinense", "SC", "Catarinense",
            new FaseDeLiga("Primeira fase", 1, [Clubes("a", 6), Clubes("b", 6)], ModoDeLiga.Cruzado),
            new FaseMataMata("Mata-mata", ChaveamentoMataMata.DentroDoGrupo,
                [Etapa("Quartas", true), Etapa("Semifinal", true), Etapa("Final", true)]),
            3,
            new CopaParalela("Taça", 1, [Etapa("Repescagem", true), Etapa("Semifinal", false), Etapa("Final", true)], ReforcoDaEtapa: 2),
            new GrupoDeRebaixamento("Quadrangular", 2, 2, 3, BonusAoMelhor: 1));

        var estadual = JogarTudo(definicao, 4);

        Assert.True(estadual.Encerrado);
        Assert.NotNull(estadual.CampeaoDaCopa);
        // Semifinal da taça: os vencedores da repescagem contra os eliminados das semifinais do principal.
        var eliminadosSemi = estadual.Etapas[1].Select(c => c.Vencedor == c.MelhorId ? c.PiorId : c.MelhorId).ToHashSet();
        var vencedoresRepescagem = estadual.EtapasDaCopa[0].Select(c => c.Vencedor!).ToHashSet();
        Assert.All(estadual.EtapasDaCopa[1], c =>
            Assert.True(eliminadosSemi.Contains(c.MelhorId) ^ eliminadosSemi.Contains(c.PiorId)));
        Assert.All(estadual.EtapasDaCopa[1], c =>
            Assert.True(vencedoresRepescagem.Contains(c.MelhorId) || vencedoresRepescagem.Contains(c.PiorId)));
        // A 2ª etapa da taça só começa depois das semifinais do principal.
        var fimDaSemi = estadual.Etapas[1].Max(c => c.Volta!.Data);
        Assert.All(estadual.EtapasDaCopa[1], c => Assert.True(c.Primeiro!.Data > fimDaSemi));
        // Bônus: o melhor 5º começa com 1 ponto; caem 3.
        var (a, b) = (estadual.Tabelas()[0], estadual.Tabelas()[1]);
        var geral = estadual.TabelaGeral().Select(l => l.ClubeId).ToList();
        var melhorQuinto = new[] { a[4].ClubeId, b[4].ClubeId }.OrderBy(geral.IndexOf).First();
        var tabela = estadual.TabelaDoRebaixamento();
        Assert.Equal(1, tabela.Single(l => l.ClubeId == melhorQuinto).Bonus);
        Assert.Equal(1, tabela.Sum(l => l.Bonus));
        Assert.Equal(tabela.Skip(1).Select(l => l.ClubeId), estadual.Rebaixados);
    }

    [Fact]
    public void Cearense_SegundaFaseComOsTresPrimeirosESemifinalNoGrupoNovo()
    {
        var definicao = new Estadual("cearense", "CE", "Cearense",
            new FaseDeLiga("Primeira fase", 1, [Clubes("a", 5), Clubes("b", 5)]),
            new FaseMataMata("Mata-mata", ChaveamentoMataMata.DentroDoGrupoAteASemi, [Etapa("Semifinal", true), Etapa("Final", true)]),
            2,
            grupoDoRebaixamento: new GrupoDeRebaixamento("Quadrangular", 2, 1, 2),
            segundaFase: new SegundaFase("Segunda fase", 3));

        var estadual = JogarTudo(definicao, 6);

        Assert.True(estadual.Encerrado);
        Assert.Equal(3, estadual.DatasDaSegunda);
        var (a, b) = (estadual.Tabelas()[0], estadual.Tabelas()[1]);
        var grupos = estadual.GruposDaSegunda;
        Assert.Equal(a.Take(3).Select(l => l.ClubeId).Order(), grupos[0].Order());
        Assert.Equal(b.Take(3).Select(l => l.ClubeId).Order(), grupos[1].Order());
        // Segunda fase sem levar pontos: cada clube joga 3 vezes, só contra o outro grupo novo.
        Assert.All(estadual.TabelasDaSegunda().SelectMany(t => t), l => Assert.Equal(3, l.Jogos));
        // Semifinal 1º × 2º de cada grupo novo; a final cruza os grupos.
        var segunda = estadual.TabelasDaSegunda();
        Assert.All(estadual.Etapas[0], c => Assert.Contains(segunda, t =>
            t.Take(2).Select(l => l.ClubeId).Order().SequenceEqual(new[] { c.MelhorId, c.PiorId }.Order())));
        Assert.Equal(4, estadual.ClubesDoRebaixamento.Count);
        Assert.Equal(2, estadual.Rebaixados.Count);
    }

    [Fact]
    public void Goiano_GruposSoParaOCruzamentoComTabelaUnica()
    {
        var definicao = new Estadual("goiano", "GO", "Goianão",
            new FaseDeLiga("Primeira fase", 1, [Clubes("a", 4), Clubes("b", 4), Clubes("c", 4)], ModoDeLiga.Cruzado, UmaTabela: true),
            new FaseMataMata("Mata-mata", ChaveamentoMataMata.Geral, [Etapa("Quartas", true), Etapa("Semifinal", true), Etapa("Final", true)]),
            2);

        var estadual = JogarTudo(definicao, 9);

        Assert.True(estadual.Encerrado);
        Assert.Single(estadual.Tabelas());
        Assert.All(estadual.TabelaGeral(), l => Assert.Equal(8, l.Jogos));
        var top8 = estadual.TabelaGeral().Take(8).Select(l => l.ClubeId).ToHashSet();
        Assert.All(estadual.Etapas[0], c => Assert.True(top8.Contains(c.MelhorId) && top8.Contains(c.PiorId)));
        Assert.Equal(estadual.TabelaGeral().TakeLast(2).Select(l => l.ClubeId).Order(), estadual.Rebaixados.Order());
    }
}
