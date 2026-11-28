using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// Rótulos projetados sobre o mundo (WorldLabels.ts): objetivo da rota e
    /// pipa (sempre visíveis; fora da tela grudam na borda com uma seta),
    /// lugares e pessoas (aparecem ao se aproximar).
    /// </summary>
    public class RotulosMundo : MonoBehaviour
    {
        public class Rotulo
        {
            public string kind, text;
            public Vector3 position;
            public float offsetY;
            public RectTransform el;
            public Text textEl, distEl;
            public RectTransform chev;
            public CanvasGroup grupo;
            public bool visible;
        }

        const float EDGE_MARGIN = 34f;
        public bool enabled_ = true;
        Canvas canvas;
        RectTransform root;
        readonly List<Rotulo> labels = new List<Rotulo>();

        public void Configurar(Canvas canvas)
        {
            this.canvas = canvas;
            root = UIUtil.Vazio(canvas.transform, "rotulos");
            UIUtil.Esticar(root);
            root.SetAsFirstSibling();
        }

        static (float show, float fade) Alcance(string kind)
        {
            switch (kind)
            {
                case "lugar": return (70f, 40f);
                case "pessoa": return (45f, 25f);
                default: return (float.PositiveInfinity, float.PositiveInfinity);
            }
        }

        public Rotulo Add(string kind, string text, Vector3 position, float offsetY = 2.2f)
        {
            var el = Pv.Arredondado(root, "rotulo", new Color(Pv.Papel.r, Pv.Papel.g, Pv.Papel.b, 0.94f), 13f).rectTransform;   // pílula de papel (visual Pipaverso, 08/10)
            el.anchorMin = el.anchorMax = Vector2.zero;
            el.pivot = new Vector2(0.5f, 0.5f);
            el.sizeDelta = new Vector2(140, 26);
            var cor = kind == "rota" ? Pv.Laranja : kind == "pipa" ? Pv.Azul : Pv.Tinta;
            var dot = UIUtil.Imagem(el, "dot", UIUtil.Circulo(), cor);
            UIUtil.Ancorar(dot.rectTransform, new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(8, 8));
            var t = Pv.Texto(el, "t", text, 13, Pv.Tinta);
            UIUtil.Ancorar(t.rectTransform, new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(80, 24));
            var d = Pv.Texto(el, "d", "", 12, Pv.Mudo, TextAnchor.MiddleRight);
            UIUtil.Ancorar(d.rectTransform, new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(50, 24));
            var chevGo = new GameObject("chev", typeof(RectTransform), typeof(CanvasRenderer));
            chevGo.transform.SetParent(el, false);
            var chev = (RectTransform)chevGo.transform;
            UIUtil.Ancorar(chev, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12, 12));
            var seta = chevGo.AddComponent<Seta>();
            seta.color = cor;
            seta.raycastTarget = false;
            chevGo.SetActive(false);
            var grupo = el.gameObject.AddComponent<CanvasGroup>();
            var L = new Rotulo { kind = kind, text = text, position = position, offsetY = offsetY, el = el, textEl = t, distEl = d, chev = chev, grupo = grupo };
            el.gameObject.SetActive(false);
            labels.Add(L);
            return L;
        }

        public void Remove(Rotulo L)
        {
            labels.Remove(L);
            if (L.el != null) Destroy(L.el.gameObject);
        }

        public void SetVisible(Rotulo L, bool v) => L.visible = v;

        public void Atualizar(Camera camera, Vector3 player)
        {
            float W = Screen.width, H = Screen.height;
            float sf = canvas.scaleFactor;
            foreach (var L in labels)
            {
                if (!enabled_ || !L.visible || PipaVerse.Demo.Dialogo.EmConversa) { L.el.gameObject.SetActive(false); continue; }
                float dist = new Vector2(L.position.x - player.x, L.position.z - player.z).magnitude;
                var range = Alcance(L.kind);
                if (dist > range.show) { L.el.gameObject.SetActive(false); continue; }
                if (L.kind == "pipa")
                {
                    // 18/10 (Eduardo): "Sua pipa" fixo no alto, logo abaixo do Réelo Rubi (HudUI: 170×42 em (3, −21))
                    UIUtil.Ancorar(L.el, new Vector2(0.5f, 1f), new Vector2(3f, -69f), new Vector2(140f, 26f));
                    L.chev.gameObject.SetActive(false);
                    L.grupo.alpha = 1f;
                    L.el.gameObject.SetActive(true);
                    L.distEl.text = dist >= 1000f ? $"{dist / 1000f:F1} km" : $"{Mathf.RoundToInt(dist)} m";
                    continue;
                }
                var v = L.position + Vector3.up * L.offsetY;
                var sp = camera.WorldToScreenPoint(v);
                bool behind = sp.z < 0f;
                float x = sp.x, y = sp.y;
                if (behind) { x = W - x; y = H - y; }
                bool sticky = L.kind == "rota" || L.kind == "pipa";
                bool off = behind || x < EDGE_MARGIN || x > W - EDGE_MARGIN || y < EDGE_MARGIN || y > H - EDGE_MARGIN;
                if (off && !sticky) { L.el.gameObject.SetActive(false); continue; }
                bool edge = false;
                if (off)
                {
                    edge = true;
                    float cx = W / 2f, cy = H / 2f;
                    float dx = x - cx, dy = y - cy;
                    if (behind) { dx = -dx; dy = -dy; if (Mathf.Abs(dy) < 1f) dy = -1f; }
                    float sx = (cx - EDGE_MARGIN) / Mathf.Max(Mathf.Abs(dx), 1e-6f);
                    float sy = (cy - EDGE_MARGIN) / Mathf.Max(Mathf.Abs(dy), 1e-6f);
                    float k = Mathf.Min(sx, sy);
                    x = cx + dx * k;
                    y = cy + dy * k;
                    L.chev.gameObject.SetActive(true);
                    L.chev.anchoredPosition = new Vector2(dx, dy).normalized * 76f;
                    L.chev.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg - 90f);
                }
                else L.chev.gameObject.SetActive(false);
                float fadeStart = range.show - range.fade;
                float alpha = float.IsInfinity(range.show) ? 1f : Mathf.Clamp01(1f - (dist - fadeStart) / range.fade);
                L.el.gameObject.SetActive(true);
                L.grupo.alpha = alpha;
                L.el.anchoredPosition = new Vector2(x / sf, y / sf);
                L.distEl.text = L.kind == "lugar" || L.kind == "pessoa" ? "" : dist >= 1000f ? $"{dist / 1000f:F1} km" : $"{Mathf.RoundToInt(dist)} m";
                _ = edge;
            }
        }
    }
}
