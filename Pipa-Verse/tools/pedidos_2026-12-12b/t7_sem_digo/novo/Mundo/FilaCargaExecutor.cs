using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 05/11/2026 (agente FF): roda a <see cref="FilaCarga"/> um pedaço por quadro (Update). Criado sozinho na cena ativa no
    /// primeiro pedido; some com a cena (sair da cidade) e a fila é limpa junto.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public class FilaCargaExecutor : MonoBehaviour
    {
        static FilaCargaExecutor atual;

        /// <summary>Garante um executor vivo na cena ativa.</summary>
        public static void Garantir()
        {
            if (atual != null) return;
            atual = new GameObject("FilaCarga").AddComponent<FilaCargaExecutor>();
        }

        void Update() => FilaCarga.Passo();

        void OnDestroy() { if (atual == this) atual = null; }
    }
}
