using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// 03/11/2026 (Eduardo, vídeos Arena e NPCs): marcador salvo na cena pelo Editor/PovoarArena. No começo do jogo vira um
    /// morador de verdade: cópia de um morador-base da cena (MoradorInfo, como o PovoarCidade faz), então entra sozinho no laço
    /// dos moradores (Morador, Genies montado por proximidade em NpcsGenies, LodPersonagens, agenda só para quem anda).
    /// Só animações já aprovadas do modelo-base (espera, sentado, amarelinha, espera_adolescente, beber, andar).
    /// </summary>
    public class PontoPovoar : MonoBehaviour
    {
        [Tooltip("Nome do morador da cena que serve de motor (MoradorInfo).")] public string baseNome = "Pedestre apressado";
        public string nome = "Morador da praça";
        [Tooltip("parado ou pedestre")] public string kind = "parado";
        [Tooltip("Vazio = a espera do morador-base.")] public string espera = "";
        public float velocidade = 1.1f;
        public List<Vector3> rota = new List<Vector3>();
        public List<string> props = new List<string>();
        [Tooltip("Cão junto: vazio = sem cão; raça de Resources/Animais/Caes.")] public string caoRaca = "";
        [Tooltip("1 = passeia junto com o dono; 2 = brinca correndo em volta da criança.")] public int caoModo = 0;

        void OnDrawGizmos()
        {
            Gizmos.color = kind == "pedestre" ? Color.cyan : Color.magenta;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.35f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.9f, transform.position + Vector3.up * 0.9f + transform.forward * 0.7f);
        }
    }
}
