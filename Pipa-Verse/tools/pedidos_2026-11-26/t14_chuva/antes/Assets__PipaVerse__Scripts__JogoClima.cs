using PipaVerse.Demo;
using PipaVerse.Historia;

namespace PipaVerse
{
    /// <summary>
    /// Chuva, etapa 1 (18/10/2026): o Eduardo pediu que nunca chova durante missão ou cutscene. Aqui o Jogo diz ao
    /// ChuvaClima quando está em uma: missão da campanha (MotorHistoria), Prólogo, menu/criação/cutscene 1 (tela fora do jogo)
    /// e as fases da missão introdutória da demo (Digo).
    /// </summary>
    public partial class Jogo
    {
        /// <summary>true = não pode chover agora (missão, cena ou fora do jogo).</summary>
        public bool BloqueiaChuva =>
            MotorHistoria.EmMissao
            || emPrologo
            || tela == TelaDemo.Menu || tela == TelaDemo.Criacao
            || (missao != null && missao.fase != Missao.Fase.Inativa && missao.fase != Missao.Fase.Livre);

        /// <summary>Dentro de uma sala fechada (fora do mapa, sem vista da rua). As lojas "no mapa" (vitrine para a rua) não contam:
        /// lá a luz é a mesma de fora e a chuva aparece pelo vidro.</summary>
        public bool DentroDeSalaFechada => DentroDeLoja && !salaNoMapa;

        /// <summary>Chuva etapa 2: vento do jogo (o mesmo da pipa) num ponto — inclina as gotas.</summary>
        public UnityEngine.Vector3 VentoAqui(UnityEngine.Vector3 p) => vento.Amostra(p);
    }
}
