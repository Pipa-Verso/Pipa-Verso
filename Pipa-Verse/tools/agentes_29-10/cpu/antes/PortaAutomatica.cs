using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Porta de vidro de correr das lojas Reelo Bikes/Reelo Skate (17/10/2026): as duas folhas deslizam para os lados quando o
    /// jogador chega a menos de <see cref="alcance"/> m da porta e fecham quando ele se afasta. As folhas são objetos próprios
    /// do modelo da loja (SM_Porta0_*, SM_Porta1_*), com o pivô no pé da fachada; abrem ao longo do x local.
    /// </summary>
    public class PortaAutomatica : MonoBehaviour
    {
        public Transform folhaEsq, folhaDir;
        /// <summary>Centro da porta no espaço local da loja (no chão, na linha do vidro).</summary>
        public Vector3 centroLocal = new Vector3(0f, 0f, 0.07f);
        public float alcance = 2.6f, abertura = 0.82f, velocidade = 1.8f;

        Transform jogador;
        Vector3 baseEsq, baseDir;
        float aberta;

        void Start()
        {
            if (folhaEsq) baseEsq = folhaEsq.localPosition;
            if (folhaDir) baseDir = folhaDir.localPosition;
        }

        void Update()
        {
            if (jogador == null)
            {
                var j = FindAnyObjectByType<Jogador>();
                if (j == null) return;
                jogador = j.transform;
            }
            var d = jogador.position - transform.TransformPoint(centroLocal); d.y = 0f;
            float alvo = d.magnitude < alcance ? 1f : 0f;
            if (Mathf.Approximately(alvo, aberta)) return;
            aberta = Mathf.MoveTowards(aberta, alvo, Time.deltaTime * velocidade);
            float s = Mathf.SmoothStep(0f, 1f, aberta) * abertura;
            if (folhaEsq) folhaEsq.localPosition = baseEsq + Vector3.left * s;
            if (folhaDir) folhaDir.localPosition = baseDir + Vector3.right * s;
        }
    }
}
