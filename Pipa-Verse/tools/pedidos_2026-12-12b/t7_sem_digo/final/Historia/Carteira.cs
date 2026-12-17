using PipaVerse.Demo;

namespace PipaVerse.Historia
{
    /// <summary>
    /// Reelo Coins (ganhos jogando) e Reelo Rubi (premium) — Bíblia P1 "Moedas, lojas…". Cada crédito/débito tem um
    /// id; o mesmo id nunca é aplicado duas vezes (cliques repetidos, reconexão, reabrir tela — exigência das
    /// Partes 1 e 2). Débito sem saldo não acontece.
    /// 12/12/2026: saiu do EstadoCampanha.cs (o progresso da campanha foi APAGADO com os capítulos); a lógica é a mesma.
    /// </summary>
    public static class Carteira
    {
        /// <summary>Aplica o movimento uma única vez. Devolve false se o id já foi usado ou se falta saldo.</summary>
        public static bool Aplicar(EstadoDemo e, string id, int coins, int rubis)
        {
            if (string.IsNullOrEmpty(id) || e.transacoes.Contains(id)) return false;
            if (e.reeloCoins + coins < 0 || e.reeloRubis + rubis < 0) return false;
            e.reeloCoins += coins;
            e.reeloRubis += rubis;
            e.transacoes.Add(id);
            e.Salvar();
            return true;
        }

        /// <summary>Compra comum na loja (cada clique confirmado é uma compra nova). Devolve false se falta saldo.</summary>
        public static bool Pagar(EstadoDemo e, int coins, int rubis = 0)
        {
            if (coins < 0 || rubis < 0 || e.reeloCoins < coins || e.reeloRubis < rubis) return false;
            e.reeloCoins -= coins;
            e.reeloRubis -= rubis;
            e.Salvar();
            return true;
        }

        public static bool JaAplicado(EstadoDemo e, string id) => e.transacoes.Contains(id);
    }
}
