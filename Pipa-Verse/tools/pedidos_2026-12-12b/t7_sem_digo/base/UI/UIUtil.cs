using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// Fábrica de elementos de interface (UGUI) com o visual minimalista do
    /// jogo: painéis de vidro escuro, texto fino, um só tom de destaque.
    /// </summary>
    public static class UIUtil
    {
        public static readonly Color Fg = new Color(0.949f, 0.957f, 0.969f);
        public static readonly Color Muted = new Color(0.949f, 0.957f, 0.969f, 0.62f);
        public static readonly Color Glass = new Color(0.047f, 0.055f, 0.071f, 0.5f);
        public static readonly Color GlassStrong = new Color(0.047f, 0.055f, 0.071f, 0.78f);
        public static readonly Color Line = new Color(1f, 1f, 1f, 0.1f);
        public static readonly Color Accent = new Color(1f, 0.82f, 0.4f);
        public static readonly Color Good = new Color(0.49f, 1f, 0.77f);
        public static readonly Color Bad = new Color(1f, 0.56f, 0.64f);
        public static readonly Color KiteColor = new Color(0.49f, 0.94f, 1f);
        public static readonly Color RivalColor = new Color(1f, 0.48f, 0.54f);

        static Font fonte;
        public static Font Fonte
        {
            get
            {
                if (fonte == null)
                {
                    fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return fonte;
            }
        }

        public static Sprite sprCirculo;

        public static RectTransform Painel(Transform parent, string name, Color cor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = cor;
            img.raycastTarget = false;
            return (RectTransform)go.transform;
        }

        public static RectTransform Vazio(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Text Texto(Transform parent, string name, string texto, int tamanho, Color cor, TextAnchor ancora = TextAnchor.MiddleLeft, FontStyle estilo = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Fonte;
            t.fontSize = tamanho;
            t.color = cor;
            t.text = texto;
            t.alignment = ancora;
            t.fontStyle = estilo;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Image Imagem(Transform parent, string name, Sprite sprite, Color cor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = cor;
            img.raycastTarget = false;
            return img;
        }

        public static Button Botao(Transform parent, string name, string rotulo, System.Action onClick, float w = 120, float h = 34)
        {
            var rt = Painel(parent, name, new Color(0.1f, 0.12f, 0.16f, 0.92f));
            rt.sizeDelta = new Vector2(w, h);
            var img = rt.GetComponent<Image>();
            img.raycastTarget = true;
            var borda = rt.gameObject.AddComponent<Outline>();
            borda.effectColor = new Color(1f, 1f, 1f, 0.18f);
            borda.effectDistance = new Vector2(1f, -1f);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cores = b.colors;
            cores.highlightedColor = new Color(1, 1, 1, 0.85f);
            cores.pressedColor = Accent;
            b.colors = cores;
            b.onClick.AddListener(() => onClick());
            var t = Texto(rt, "rotulo", rotulo, 14, Fg, TextAnchor.MiddleCenter);
            Esticar(t.rectTransform);
            return b;
        }

        public static void Esticar(RectTransform rt, float margem = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margem, margem);
            rt.offsetMax = new Vector2(-margem, -margem);
        }

        public static void Ancorar(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static Sprite Circulo()
        {
            if (sprCirculo != null) return sprCirculo;
            var tex = Resources.Load<Texture2D>("icones/circulo");
            if (tex == null) tex = Disco(256, 0f);
            sprCirculo = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, FilaCarga.EntradaComoAntes ? SpriteMeshType.Tight : SpriteMeshType.FullRect);   // 06/11 JJ: sem TraceShape (mesma imagem na UI)
            return sprCirculo;
        }

        static Sprite sprAnel;
        /// <summary>Aro com bordas suaves (espessura relativa ao raio), para contornar o minimapa.</summary>
        public static Sprite Anel()
        {
            if (sprAnel != null) return sprAnel;
            var tex = Disco(512, 0.07f);
            sprAnel = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, FilaCarga.EntradaComoAntes ? SpriteMeshType.Tight : SpriteMeshType.FullRect);   // 06/11 JJ: sem TraceShape
            return sprAnel;
        }

        /// <summary>
        /// Disco (ou aro, se furo &gt; 0) branco com borda antisserrilhada (cobertura analítica
        /// de ~1,2 px) e mipmaps, para ficar liso em qualquer tamanho de tela.
        /// </summary>
        static Texture2D Disco(int n, float furo)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            var px = new Color32[n * n];
            float c = (n - 1) * 0.5f, r = n * 0.5f - 1.5f, ri = r * (1f - furo);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = Mathf.Clamp01((r - d) / 1.2f + 0.5f);
                    if (furo > 0f) a *= Mathf.Clamp01((d - ri) / 1.2f + 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }

        // 05/11/2026 (agente FF): FullRect — o padrão (Tight) traçava o contorno de cada ícone (SpriteMeshGenerator, ~150 ms no editor
        // para os 61 ícones do Jogo.Start, no quadro da ativação). A Image da UI desenha o retângulo do sprite (useSpriteMesh desligado
        // em todo o projeto), então o visual é o mesmo.
        public static Sprite SpriteDe(Texture2D tex) => Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }

    /// <summary>Linha poligonal desenhada na interface (rota do mapa, linha da pipa).</summary>
    public class LinhaUI : MaskableGraphic
    {
        public readonly System.Collections.Generic.List<Vector2> pontos = new System.Collections.Generic.List<Vector2>();
        public float espessura = 2f;
        public float tracejado = 0f; // 0 = contínua

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 0; i + 1 < pontos.Count; i++)
            {
                var a = pontos[i];
                var b = pontos[i + 1];
                if (tracejado > 0f)
                {
                    var d = b - a;
                    float len = d.magnitude;
                    var dir = d / Mathf.Max(len, 1e-5f);
                    for (float s = 0f; s < len; s += tracejado * 2f)
                    {
                        float e = Mathf.Min(len, s + tracejado);
                        Segmento(vh, a + dir * s, a + dir * e);
                    }
                }
                else Segmento(vh, a, b);
            }
        }

        void Segmento(VertexHelper vh, Vector2 a, Vector2 b)
        {
            var d = (b - a).normalized;
            var n = new Vector2(-d.y, d.x) * (espessura * 0.5f);
            int i = vh.currentVertCount;
            vh.AddVert(a - n, color, Vector2.zero);
            vh.AddVert(a + n, color, Vector2.zero);
            vh.AddVert(b + n, color, Vector2.zero);
            vh.AddVert(b - n, color, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
