using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Dados de um morador vindos do NPC_SPECS do jogo Three.js (rota, andar,
    /// espera, objetos). O comportamento (andar pela rota, esperar, olhar para o
    /// jogador) lê daqui.
    /// </summary>
    public class MoradorInfo : MonoBehaviour
    {
        /// <summary>"pedestre" ou "parado"</summary>
        public string kind;
        public string andar;
        public string espera;
        /// <summary>m/s</summary>
        public float velocidade = 1f;
        public List<Vector3> rota = new List<Vector3>();
        /// <summary>vassoura, lata, celular, banquinho, amarelinha_chao</summary>
        public List<string> props = new List<string>();
    }
}
