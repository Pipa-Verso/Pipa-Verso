using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Recompensas (19/10/2026, Eduardo): "a cada pipa cortada o jogador deve ganhar 10 Reelo Coins". Vale para todo corte que a
    /// linha do jogador faz: no mundo livre (molecada da Missao), no rival e nos combates das missões (amistoso da 2.5).
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Reelo Coins por pipa cortada pelo jogador.</summary>
        public const int COINS_POR_CORTE = 10;

        /// <summary>Texto que vai junto do aviso de corte ("Você cortou…! +10 Reelo Coins").</summary>
        public static string TextoRecompensaCorte => $"+{COINS_POR_CORTE} Reelo Coins";

        /// <summary>O jogador cortou uma pipa: credita as moedas, grava o save, atualiza o HUD e toca o som das moedas.</summary>
        void RecompensaCorte()
        {
            if (estado == null) return;
            estado.reeloCoins += COINS_POR_CORTE;
            estado.Salvar();
            hud.Moedas(estado.reeloCoins, estado.reeloRubis);
            Audio.SonsCidade.Moedas();
        }
    }
}
