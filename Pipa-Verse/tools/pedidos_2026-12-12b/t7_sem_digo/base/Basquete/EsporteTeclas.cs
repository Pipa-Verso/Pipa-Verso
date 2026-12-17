namespace PipaVerse
{
    /// <summary>Teclas tomadas pelos esportes (16/10/2026): na quadra (basquete) ou jogando a pelada, clique, Espaço, C, Ctrl, E, Q e X
    /// são do esporte — socos, chutes, rolar, pulo e o "Q falar" dos moradores ficam de fora.</summary>
    public static class EsporteTeclas
    {
        public static bool Basquete, Futebol;
        public static bool Ocupadas => Basquete || Futebol;
        /// <summary>
        /// De bike, de skate ou empinando as teclas Q E R T (22/11/2026; eram J I K L desde 20/10) são das 4 vagas de manobra
        /// (JogoManobras): o "Q falar" dos moradores (VidaNpc) fica de fora. A guarda da luta continua como em 20/10:
        /// a luta GTA IV não lê o J (pegar/arremessar, Arremesso) nem o K (coronhada, EntradaLuta). Fica fora de <see cref="Ocupadas"/>
        /// de propósito: o resto do jogo (soco G, chute B) continua como estava.
        /// </summary>
        public static bool Manobras;
    }
}
