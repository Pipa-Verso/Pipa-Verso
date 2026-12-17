using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Lobby
{
    /// <summary>
    /// 12/12/2026 (T3, lobby online V4): cisalha a malha de um texto/ícone (o itálico de "Entrar no mundo do PIPA VERSO", o
    /// "Lobby online" inclinado −9° do título). Só a malha desenhada muda; o RectTransform (alvo do clique) continua reto.
    /// </summary>
    public class InclinarGrafico : BaseMeshEffect
    {
        /// <summary>Graus: positivo = topo para a direita (o skewX negativo do CSS).</summary>
        public float graus = 9f;

        static readonly List<UIVertex> vs = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || Mathf.Approximately(graus, 0f)) return;
            var rt = (RectTransform)transform;
            float cy = rt.rect.center.y, k = Mathf.Tan(graus * Mathf.Deg2Rad);
            vs.Clear();
            vh.GetUIVertexStream(vs);
            for (int i = 0; i < vs.Count; i++)
            {
                var v = vs[i];
                v.position.x += k * (v.position.y - cy);
                vs[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(vs);
        }
    }
}
