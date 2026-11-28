namespace PipaVerse
{
    /// <summary>
    /// Clima do Jogo (ClimaHorario). 26/11/2026 (T14): a chuva saiu do jogo — saíram BloqueiaChuva e VentoAqui (só a chuva usava).
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Dentro de uma sala fechada (fora do mapa, sem vista da rua). As lojas "no mapa" (vitrine para a rua) não contam:
        /// lá a luz é a mesma de fora.</summary>
        public bool DentroDeSalaFechada => DentroDeLoja && !salaNoMapa;
    }
}
