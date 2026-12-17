using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// 25/11/2026 (T26 b27, variante "topo inteiro"): os colisores deste objeto NÃO colidem com o CharacterController do jogador;
    /// continuam valendo para todo o resto (pipa, rabiola, linha, raios, NPCs, veículos). Posto pelo script de aplicar em cada
    /// "T26_ColisorEscada" (caixas atrás das laterais das escadas de mão, que na variante vão até 5 cm abaixo da laje): a cápsula
    /// do jogador (raio 0,32) cruza o volume dessas caixas ao sair/entrar pelo topo da escada, com o controlador desligado
    /// (EscadasMao.cs, ComecarTopo e a saída no topo). Mesmo padrão de BikeTombada.cs e CorpoAtivo.cs (Physics.IgnoreCollision).
    /// O par é refeito sozinho quando o setor carrega (OnEnable), quando o jogador é recriado (outro CharacterController) e
    /// quando o controlador volta a ser ligado (desligar um colisor pode apagar o par ignorado).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IgnorarJogador : MonoBehaviour
    {
        Collider[] meus;
        CharacterController feito;
        bool ligadoAntes;

        /// <summary>Quantos componentes estão ligados agora (setores carregados); só para medida e teste.</summary>
        public static int Vivos { get; private set; }

        void OnEnable()
        {
            meus = GetComponents<Collider>(); feito = null; ligadoAntes = false; Vivos++;
            Conferir();
        }

        void OnDisable()
        {
            Vivos--; feito = null; ligadoAntes = false;
        }

        // LateUpdate: depois de todos os Update do quadro (o EscadaMaoControle liga o controlador no Update dele).
        void LateUpdate()
        {
            Conferir();
        }

        /// <summary>Refaz o par jogador × colisores quando o jogador é outro ou o controlador acabou de ser ligado.</summary>
        void Conferir()
        {
            var j = Jogador.Atual;
            var cc = j != null ? j.cc : null;
            bool ligado = cc != null && cc.enabled && cc.gameObject.activeInHierarchy;
            if (ligado && (cc != feito || !ligadoAntes))
            {
                foreach (var m in meus) if (m != null && m.enabled) Physics.IgnoreCollision(cc, m, true);
                feito = cc;
            }
            ligadoAntes = ligado;
        }
    }
}
