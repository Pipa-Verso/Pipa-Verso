namespace PipaVerse
{
    /// <summary>Teclas tomadas pelos esportes (16/10/2026): na quadra (basquete) ou jogando a pelada, clique, Espaço, C, Ctrl, E, Q e X
    /// são do esporte — socos, chutes, rolar, pulo e o "Q falar" dos moradores ficam de fora.</summary>
    public static class EsporteTeclas
    {
        public static bool Basquete, Futebol;
        public static bool Ocupadas => Basquete || Futebol;
        /// <summary>
        /// 20/10/2026: de bike, de skate ou empinando as teclas J I K L são das 4 vagas de manobra (JogoManobras). Enquanto valer,
        /// a luta GTA IV não lê o J (pegar/arremessar, Arremesso) nem o K (coronhada, EntradaLuta). Fica fora de <see cref="Ocupadas"/>
        /// de propósito: o resto do jogo (soco G, chute B, Q falar) continua como estava.
        /// </summary>
        public static bool Manobras;
    }
}
