namespace PipaVerse.Demo
{
    /// <summary>
    /// 12/11/2026 (Eduardo, tarefa 28): "Vamos deixar todas as manobras vendidas na loja de graça por enquanto."
    /// Chave ÚNICA para as três lojas de manobras (Reelo Bikes, Reelo Skate e Reelo Pipas). Com <see cref="Gratis"/> = true,
    /// Bike.Preco, SkateLoja.Preco e PipaManobras.Preco devolvem 0 (sem Rubis); a loja mostra "Grátis" e a compra não desconta nada.
    /// Os preços originais continuam intactos em cada catálogo (PrecoOriginal: básica 300 Coins, avançada 600 Coins,
    /// lendária 100 Rubis +20 por lendária já adquirida). Para voltar a cobrar: Gratis = false. A ordem de liberação
    /// (avançadas/lendárias depois das básicas) não é preço e continua valendo.
    /// </summary>
    public static class ManobrasGratis
    {
        /// <summary>true = todas as manobras vendidas nas lojas saem de graça.</summary>
        public static bool Gratis = true;

        /// <summary>Preço efetivo a partir do original: 0 (e sem Rubis) enquanto <see cref="Gratis"/> estiver ligado.</summary>
        public static int Aplicar(int precoOriginal, ref bool rubis)
        {
            if (!Gratis) return precoOriginal;
            rubis = false;
            return 0;
        }
    }
}
