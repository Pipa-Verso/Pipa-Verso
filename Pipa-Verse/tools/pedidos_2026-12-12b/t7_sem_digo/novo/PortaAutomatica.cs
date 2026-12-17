using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Porta de vidro de correr das lojas Reelo Bikes/Reelo Skate (17/10/2026): as duas folhas deslizam para os lados quando o
    /// jogador chega a menos de <see cref="alcance"/> m da porta e fecham quando ele se afasta. As folhas são objetos próprios
    /// do modelo da loja (SM_Porta0_*, SM_Porta1_*), com o pivô no pé da fachada; abrem ao longo do x local.
    /// 11/11/2026 (Eduardo, item 12: "as portas das lojas ficam sempre abertas"): com <see cref="sempreAberta"/> as folhas já
    /// começam abertas e não fecham mais; o jogador entra andando (o "E entrar" da porta saiu de JogoLojasRodas).
    /// </summary>
    public class PortaAutomatica : MonoBehaviour
    {
        public Transform folhaEsq, folhaDir;
        /// <summary>Centro da porta no espaço local da loja (no chão, na linha do vidro).</summary>
        public Vector3 centroLocal = new Vector3(0f, 0f, 0.07f);
        public float alcance = 2.6f, abertura = 0.82f, velocidade = 1.8f;
        /// <summary>11/11/2026 (item 12): porta aberta o tempo todo (loja aberta), sem depender da distância do jogador.</summary>
        public bool sempreAberta = true;

        Transform jogador;
        Vector3 baseEsq, baseDir;
        float aberta;

        void Start()
        {
            if (folhaEsq) baseEsq = folhaEsq.localPosition;
            if (folhaDir) baseDir = folhaDir.localPosition;
            if (sempreAberta) { aberta = 1f; Aplicar(); }
        }

        void Aplicar()
        {
            float s = Mathf.SmoothStep(0f, 1f, aberta) * abertura;
            if (folhaEsq) folhaEsq.localPosition = baseEsq + Vector3.left * s;
            if (folhaDir) folhaDir.localPosition = baseDir + Vector3.right * s;
        }

        void Update()
        {
            if (sempreAberta) { if (aberta < 1f) { aberta = 1f; Aplicar(); } return; }
            if (jogador == null)
            {
                var j = Jogador.Atual;
                if (j == null) return;
                jogador = j.transform;
            }
            var d = jogador.position - transform.TransformPoint(centroLocal); d.y = 0f;
            float alvo = d.magnitude < alcance ? 1f : 0f;
            if (Mathf.Approximately(alvo, aberta)) return;
            aberta = Mathf.MoveTowards(aberta, alvo, Time.deltaTime * velocidade);
            Aplicar();
        }
    }
}
