using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 07/12/2026 (Eduardo, reformulação do combate de pipa, item 12): o pedaço da rabiola que uma linha cortou. Sai com a forma e a
    /// velocidade que tinha no corte (Verlet, trechos de 0,3 m como a <see cref="Rabiola"/>), cai com a gravidade, freado pelo ar e
    /// levado de leve pelo vento, deita no chão (raio para baixo a cada 0,2 s) e some 20 s depois de pousar. No máximo
    /// <see cref="MAX_PEDACOS"/> no mundo (o mais antigo sai primeiro). Um MonoBehaviour por arquivo (LEI).
    /// </summary>
    public class PedacoRabiola : MonoBehaviour
    {
        const float SEG = 0.3f, ARRASTO = 1.6f, VIDA_NO_CHAO = 20f;
        /// <summary>Pedaços caindo/no chão ao mesmo tempo no mundo inteiro.</summary>
        public const int MAX_PEDACOS = 12;
        static readonly List<PedacoRabiola> vivos = new List<PedacoRabiola>();

        Vector3[] p, q;
        int n;
        LineRenderer lr;
        Vento vento;
        float chaoY = float.NegativeInfinity, chaoT, noChaoT = -1f;

        /// <summary>Cria o pedaço com os pontos <paramref name="de"/>..<paramref name="ate"/>−1 da rabiola (posição agora e anterior;
        /// <paramref name="passo"/> = tempo entre as duas, para a velocidade de saída).</summary>
        public static PedacoRabiola Criar(Vector3[] pontos, Vector3[] anteriores, int de, int ate, float passo, Material mat, float largura, Color corA, Color corB, Vento vento)
        {
            int m = ate - de;
            if (m < 2) return null;
            while (vivos.Count >= MAX_PEDACOS) { var velho = vivos[0]; vivos.RemoveAt(0); if (velho != null) Destroy(velho.gameObject); }
            var go = new GameObject("PedacoRabiola");
            var pr = go.AddComponent<PedacoRabiola>();
            pr.n = m; pr.p = new Vector3[m]; pr.q = new Vector3[m]; pr.vento = vento;
            // a velocidade de cada ponto continua (posição anterior reescalada para o passo deste pedaço, 1/60 s)
            float k = Mathf.Clamp01((1f / 60f) / Mathf.Max(1e-3f, passo));
            for (int i = 0; i < m; i++) { pr.p[i] = pontos[de + i]; pr.q[i] = pontos[de + i] - (pontos[de + i] - anteriores[de + i]) * k; }
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.positionCount = m;
            lr.sharedMaterial = mat; lr.widthMultiplier = largura > 0f ? largura : 0.014f;
            lr.startColor = corA; lr.endColor = corB;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.SetPositions(pr.p);
            pr.lr = lr;
            vivos.Add(pr);
            return pr;
        }

        void OnDestroy() { vivos.Remove(this); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            int passos = Mathf.CeilToInt(dt / (1f / 60f));
            float h = dt / passos;
            for (int s = 0; s < passos; s++) Passo(h);
            lr.SetPositions(p);
            if (noChaoT >= 0f && (noChaoT += dt) > VIDA_NO_CHAO) Destroy(gameObject);
        }

        void Passo(float h)
        {
            var w = vento != null ? vento.Amostra(p[0]) * 0.3f : Vector3.zero;
            float am = Mathf.Exp(-ARRASTO * h);
            if ((chaoT -= h) <= 0f)
            {
                chaoT = 0.2f;
                chaoY = Physics.Raycast(p[0] + Vector3.up * 0.5f, Vector3.down, out var hit, 200f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : float.NegativeInfinity;
            }
            bool tocou = false;
            for (int i = 0; i < n; i++)
            {
                var v = (p[i] - q[i]) * am + (w - (p[i] - q[i]) / h) * (1f - am) * h * 0.5f;
                q[i] = p[i];
                p[i] += v + Vector3.down * (9.81f * h * h);
                if (p[i].y < chaoY + 0.01f) { p[i].y = chaoY + 0.01f; q[i] = Vector3.Lerp(q[i], p[i], 0.6f); tocou = true; }
            }
            for (int it = 0; it < 2; it++)
                for (int i = 1; i < n; i++)
                {
                    var d = p[i] - p[i - 1]; float l = d.magnitude;
                    if (l < 1e-5f) continue;
                    var c = d * (0.5f * (l - SEG) / l);
                    p[i - 1] += c; p[i] -= c;
                }
            if (tocou && noChaoT < 0f) noChaoT = 0f;
        }
    }
}
