using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>25/11/2026 (JOGADOR-BIO, LEI DO EDUARDO — CLAUDE.md): o mesmo limite das pernas do jogador (<see cref="LimiteTornozeloJogador"/>:
    /// extensão e rotação do quadril, pé fora do plano da perna; medida da classe Biomecanica, tools/animacao/biomecanica.py) nos NPCs humanos.
    /// Medido ao vivo em 25/11: os moradores com rota própria (donos de cachorro) não passam pelo AndarGenies (AndarGenies.cs:106) e mostram o clipe
    /// "andar" cru, com a perna direita fora da lei (joelho_rot −87°, quadril_rot +79°, quadril_flex −35°).
    /// Roda depois do Animator, do PesNoChaoNpc (10050) e da pose calculada (20000); só enquanto o NPC anda ou corre; gira só o osso necessário e
    /// só o que passa do limite. Os clipes não são tocados. Quem cria: PesNoChaoNpc.Usar.</summary>
    [DefaultExecutionOrder(20100)]
    public class LimitePernasNpc : LimiteTornozeloJogador
    {
        /// <summary>Chave do limite das pernas dos NPCs (teste antes × agora no mesmo Play).</summary>
        public static bool LigadoNpc = true;
        /// <summary>Quem diz o clipe que está tocando.</summary>
        public Personagem personagem;

        protected override bool Agir
        {
            get
            {
                if (!LigadoNpc || an == null || !an.isActiveAndEnabled || personagem == null) return false;
                var a = personagem.Animacao;
                return a != null && (a.StartsWith("andar") || a.StartsWith("correr"));
            }
        }
    }
}
