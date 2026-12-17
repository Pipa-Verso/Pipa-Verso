using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 24/11/2026 (P07, medido no Play): puxando a pipa do fio com a pose de empinar, a manga do moletom (roupa larga) encostava
    /// 9,7–20,9 mm no tronco do moletom, perto da axila. Aqui, depois da pose calculada (PoseCalculadaGenies, ordem 20000) e antes do
    /// carretel (CarretelNaMao, 21000), cada braço gira em volta do eixo OMBRO→PUNHO: o cotovelo sai para fora (a axila abre) e a mão
    /// fica exatamente onde estava, com a mesma rotação (o carretel e a linha não mudam). Só enquanto a criança puxa a pipa do fio
    /// (<see cref="Rival.PuxandoDoFio"/>), entrando e saindo em 0,3 s.
    /// </summary>
    [DefaultExecutionOrder(20500)]
    public class AbrirBracoPuxando : MonoBehaviour
    {
        /// <summary>Quanto o cotovelo gira para fora em volta do eixo ombro→punho (graus). Ajustável no teste.</summary>
        public static float Graus = 15f;
        /// <summary>Quem puxa (o Rival da criança) e a fonte que sabe qual é o corpo visível.</summary>
        public Rival bot;
        EmpinarComoJogador fonte;
        float peso;
        Transform raizVista, hips, neck;
        readonly Transform[] braco = new Transform[2], ante = new Transform[2], mao = new Transform[2];

        void LateUpdate()
        {
            if (bot == null) return;
            peso = Mathf.MoveTowards(peso, bot.PuxandoDoFio ? 1f : 0f, Time.deltaTime / 0.3f);
            if (peso <= 0.001f) return;
            if (fonte == null) fonte = GetComponent<EmpinarComoJogador>();
            var raiz = fonte != null ? fonte.RaizVisivelParaPose : null;
            if (raiz == null) return;
            if (raiz != raizVista) Achar(raiz);
            if (hips == null || neck == null) return;
            for (int s = 0; s < 2; s++)
            {
                var b = braco[s]; var a = ante[s]; var m = mao[s];
                if (b == null || a == null || m == null) continue;
                var eixo = m.position - b.position; float L = eixo.magnitude; if (L < 0.05f) continue;
                eixo /= L;
                // o sentido que afasta o cotovelo da linha do meio do corpo (quadril→pescoço)
                var c0 = a.position;
                float g = Graus * peso;
                var q1 = Quaternion.AngleAxis(g, eixo); var q2 = Quaternion.AngleAxis(-g, eixo);
                var meio0 = hips.position; var meioD = (neck.position - hips.position).normalized;
                float d1 = DistLinha(b.position + q1 * (c0 - b.position), meio0, meioD), d2 = DistLinha(b.position + q2 * (c0 - b.position), meio0, meioD);
                var q = d1 >= d2 ? q1 : q2;
                var rotMao = m.rotation; var posMao = m.position;
                b.rotation = q * b.rotation;     // gira o braço (e tudo abaixo) em volta do eixo ombro→punho: a mão fica no lugar
                m.SetPositionAndRotation(posMao, rotMao);   // a pegada não muda (mesma rotação da mão)
            }
        }

        static float DistLinha(Vector3 p, Vector3 a, Vector3 d) { var v = p - a; return (v - d * Vector3.Dot(v, d)).magnitude; }

        void Achar(Transform raiz)
        {
            raizVista = raiz; hips = neck = null;
            foreach (var t in raiz.GetComponentsInChildren<Transform>())
            {
                var n = t.name;
                if (Fim(n, "Hips")) hips = t; else if (Fim(n, "Neck")) neck = t;
                else if (Fim(n, "RightArm")) braco[0] = t; else if (Fim(n, "RightForeArm")) ante[0] = t; else if (Fim(n, "RightHand")) mao[0] = t;
                else if (Fim(n, "LeftArm")) braco[1] = t; else if (Fim(n, "LeftForeArm")) ante[1] = t; else if (Fim(n, "LeftHand")) mao[1] = t;
            }
        }

        static bool Fim(string n, string osso) => n == osso || n.EndsWith(":" + osso) || n.EndsWith("_" + osso);
    }
}
