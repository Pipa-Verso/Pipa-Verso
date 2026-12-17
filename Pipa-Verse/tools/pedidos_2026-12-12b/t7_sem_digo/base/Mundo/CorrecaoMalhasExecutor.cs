using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// 01/12/2026: anda a fila do <see cref="CorrecaoMalhas"/> (calçadas e toldos) no máximo <see cref="CorrecaoMalhas.OrcamentoMs"/>
    /// por quadro. Criado sozinho na primeira vez que a fila recebe trabalho; sobrevive à troca de cena e fica desligado quando a
    /// fila esvazia (não custa nada parado).
    /// </summary>
    public class CorrecaoMalhasExecutor : MonoBehaviour
    {
        static CorrecaoMalhasExecutor eu;

        /// <summary>Garante o executor vivo e ligado (chamado quando entra trabalho na fila).</summary>
        public static void Garantir()
        {
            if (eu == null)
            {
                var go = new GameObject("CorrecaoMalhasExecutor") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(go);
                eu = go.AddComponent<CorrecaoMalhasExecutor>();
            }
            eu.enabled = true;
        }

        static float ultimoLog = -999f;

        void Update()
        {
            CorrecaoMalhas.Andar();
            if (CorrecaoMalhas.Pendentes > 0) return;
            enabled = false;
            // uma linha no log quando a fila esvazia (no máximo uma por minuto: o streaming carrega setor o tempo todo)
            if (Time.realtimeSinceStartup - ultimoLog > 60f) { ultimoLog = Time.realtimeSinceStartup; Debug.Log("[CorrecaoMalhas] " + CorrecaoMalhas.Relatorio); }
        }
    }
}
