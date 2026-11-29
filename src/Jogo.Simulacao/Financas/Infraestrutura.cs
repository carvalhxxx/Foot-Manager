using Jogo.Dominio.Clubes;

namespace Jogo.Simulacao.Financas;

/// <summary>
/// Regras de investimento em estrutura do clube (D-050): ampliação de estádio, melhoria de CT/base e foco de treino.
/// </summary>
public static class Infraestrutura
{
    public const int LugaresPorAmpliacao = 5_000;
    public const int CapacidadeMaximaEstadio = 250_000;

    /// <summary>Custo para ampliar o estádio em 5.000 lugares (nulo se já está no máximo).</summary>
    public static decimal? CustoAmpliacaoEstadio(Clube clube)
    {
        ArgumentNullException.ThrowIfNull(clube);
        if (clube.Estadio.Capacidade + LugaresPorAmpliacao > CapacidadeMaximaEstadio)
        {
            return null;
        }

        return 10_000_000m + ((clube.Estadio.Capacidade / LugaresPorAmpliacao) * 2_000_000m);
    }

    /// <summary>Custo para subir o CT/base para o próximo nível (nulo se já está no nível 5).</summary>
    public static decimal? CustoMelhoriaCt(Clube clube)
    {
        ArgumentNullException.ThrowIfNull(clube);
        return clube.NivelCt switch
        {
            1 => 12_000_000m,
            2 => 25_000_000m,
            3 => 45_000_000m,
            4 => 75_000_000m,
            _ => null,
        };
    }

    public static void AmpliarEstadio(Clube clube)
    {
        var custo = CustoAmpliacaoEstadio(clube)
            ?? throw new InvalidOperationException("O estádio já está na capacidade máxima.");
        if (clube.Caixa < custo)
        {
            throw new InvalidOperationException("Caixa insuficiente para ampliar o estádio.");
        }

        clube.Lancar(CategoriaFinanceira.Infraestrutura, -custo);
        clube.AmpliarEstadio(LugaresPorAmpliacao);
    }

    public static void MelhorarCt(Clube clube)
    {
        var custo = CustoMelhoriaCt(clube)
            ?? throw new InvalidOperationException("O CT já está no nível máximo.");
        if (clube.Caixa < custo)
        {
            throw new InvalidOperationException("Caixa insuficiente para melhorar o CT.");
        }

        clube.Lancar(CategoriaFinanceira.Infraestrutura, -custo);
        clube.DefinirNivelCt(clube.NivelCt + 1);
    }

    /// <summary>Bônus de recuperação física por rodada vindo do CT e do foco de treino.</summary>
    public static int BonusRecuperacao(Clube clube) =>
        (clube.NivelCt - Clube.NivelCtMinimo) + (clube.FocoDeTreino == FocoDeTreino.Fisico ? 4 : 0);

    /// <summary>Bônus de força alvo nas revelações da base vindo do nível do CT.</summary>
    public static int BonusBase(Clube clube) => (clube.NivelCt - Clube.NivelCtMinimo) * 2;
}
