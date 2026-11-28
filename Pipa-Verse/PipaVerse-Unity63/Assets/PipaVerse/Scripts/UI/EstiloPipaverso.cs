using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// Visual "Pipaverso" (pipaverso_ui_completa.html do Eduardo, 07/10): papel creme com borda leve, cantos bem
    /// redondos, sombra sólida embaixo (efeito de peça), botões gordinhos laranja/verde/roxo/branco, tinta #26253a,
    /// títulos na Lilita One (Resources/Fontes, licença OFL). Fábrica de peças UGUI no mesmo espírito do UIUtil.
    /// </summary>
    public static class Pv
    {
        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        public static readonly Color Tinta = H("#26253a"), Papel = H("#fffaf0"), Creme = H("#ffeab1"), Laranja = H("#ff9d45"),
            Verde = H("#63cf79"), Roxo = H("#9373e6"), Amarelo = H("#ffd95f"), Azul = H("#5a93ea"), Rosa = H("#ef7cae"),
            Vermelho = H("#ef6666"), Mudo = H("#646074"), Rotulo = H("#7d7688"), Trilho = H("#e6ddcf"), Tracejado = H("#eadfce");
        public static readonly Color Sombra = new Color(0.149f, 0.145f, 0.227f, 0.13f);   // #26253a ~13 %
        public static readonly Color Borda = new Color(0.149f, 0.145f, 0.227f, 0.07f);

        static Font titulo;
        /// <summary>Fonte dos títulos e botões (Lilita One); cai para a fonte padrão se faltar.</summary>
        public static Font Titulo => titulo != null ? titulo : (titulo = Resources.Load<Font>("Fontes/LilitaOne-Regular") ?? UIUtil.Fonte);

        // ------------------------------------------------ canto redondo (9 fatias, borda antisserrilhada)
        const int TEX = 128, R = 48;
        static Sprite redondo;
        public static Sprite Redondo()
        {
            if (redondo != null) return redondo;
            var tex = new Texture2D(TEX, TEX, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[TEX * TEX];
            for (int y = 0; y < TEX; y++)
                for (int x = 0; x < TEX; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, R, TEX - R), cy = Mathf.Clamp(y + 0.5f, R, TEX - R);
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float a = Mathf.Clamp01(R - d + 0.5f);
                    px[y * TEX + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            redondo = Sprite.Create(tex, new Rect(0, 0, TEX, TEX), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
            return redondo;
        }

        /// <summary>Imagem com cantos de <paramref name="raio"/> unidades de tela.</summary>
        public static Image Arredondado(Transform pai, string nome, Color cor, float raio)
        {
            var go = new GameObject(nome, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(pai, false);
            var img = go.GetComponent<Image>();
            img.sprite = Redondo(); img.type = Image.Type.Sliced; img.color = cor; img.raycastTarget = false;
            img.pixelsPerUnitMultiplier = R / Mathf.Max(1f, raio);
            return img;
        }

        /// <summary>Cartão de papel: sombra sólida 6 un. abaixo, borda leve e o papel por cima. Devolve o papel (onde vai o conteúdo).</summary>
        public static RectTransform Cartao(Transform pai, string nome, Color? cor = null, float raio = 22f, float sombra = 6f)
        {
            var raiz = UIUtil.Vazio(pai, nome);
            var s = Arredondado(raiz, "sombra", Sombra, raio); UIUtil.Esticar(s.rectTransform); s.rectTransform.offsetMin += new Vector2(0, -sombra); s.rectTransform.offsetMax += new Vector2(0, -sombra);
            var b = Arredondado(raiz, "borda", Borda, raio + 3f); UIUtil.Esticar(b.rectTransform); b.rectTransform.offsetMin -= new Vector2(3, 3); b.rectTransform.offsetMax += new Vector2(3, 3);
            var p = Arredondado(raiz, "papel", cor ?? Papel, raio); UIUtil.Esticar(p.rectTransform);
            p.raycastTarget = true;   // o cartão segura os cliques (não passam para trás)
            return raiz;
        }

        public static Text Texto(Transform pai, string nome, string texto, int tamanho, Color cor, TextAnchor ancora = TextAnchor.MiddleLeft, bool titulo = false)
        {
            var t = UIUtil.Texto(pai, nome, texto, tamanho, cor, ancora, titulo ? FontStyle.Normal : FontStyle.Bold);
            if (titulo) t.font = Titulo;
            t.supportRichText = true;
            return t;
        }

        /// <summary>Rótulo pequeno em caixa alta e espaçado (o "eyebrow" do HTML).</summary>
        public static Text Sobretitulo(Transform pai, string texto, Color? cor = null)
        {
            var t = UIUtil.Texto(pai, "sobretitulo", Espacar(texto.ToUpperInvariant()), 11, cor ?? Rotulo, TextAnchor.MiddleLeft, FontStyle.Bold);
            return t;
        }
        static string Espacar(string s) { var sb = new System.Text.StringBuilder(); foreach (var c in s) { sb.Append(c); if (c != ' ') sb.Append(' '); } return sb.ToString(); }

        /// <summary>
        /// Botão gordinho: sombra sólida embaixo, face colorida que afunda ao apertar e cresce um pouco sob o mouse,
        /// rótulo na Lilita One (branco nos coloridos, tinta no branco).
        /// </summary>
        public static Button Botao(Transform pai, string nome, string rotulo, Color cor, System.Action aoClicar, float w = 280, float h = 54, int fonte = 24)
        {
            var raiz = (RectTransform)UIUtil.Vazio(pai, nome); raiz.sizeDelta = new Vector2(w, h);
            float raio = Mathf.Min(16f, h * 0.32f);
            var sombra = Arredondado(raiz, "sombra", new Color(Tinta.r * 0.6f + cor.r * 0.4f, Tinta.g * 0.6f + cor.g * 0.4f, Tinta.b * 0.6f + cor.b * 0.4f, 0.35f), raio);
            UIUtil.Esticar(sombra.rectTransform); sombra.rectTransform.offsetMin += new Vector2(0, -5); sombra.rectTransform.offsetMax += new Vector2(0, -5);
            var face = Arredondado(raiz, "face", cor, raio); UIUtil.Esticar(face.rectTransform); face.raycastTarget = true;
            bool claro = cor.r + cor.g + cor.b > 2.6f;
            var t = Texto(face.rectTransform, "rotulo", rotulo, fonte, claro ? Tinta : Color.white, TextAnchor.MiddleCenter, true);
            UIUtil.Esticar(t.rectTransform, 4);
            // 19/10/2026: o rótulo cabe sempre dentro do botão (botões estreitos da loja na cena): a letra encolhe até 10
            t.rectTransform.offsetMin = new Vector2(10, 4); t.rectTransform.offsetMax = new Vector2(-10, -4);
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 10; t.resizeTextMaxSize = fonte;
            if (!claro) { var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.18f); sh.effectDistance = new Vector2(0, -2); }
            var b = raiz.gameObject.AddComponent<Button>();
            b.targetGraphic = face;
            var cores = b.colors; cores.normalColor = Color.white; cores.highlightedColor = new Color(1.06f, 1.06f, 1.06f); cores.pressedColor = new Color(0.92f, 0.92f, 0.92f); cores.selectedColor = Color.white; cores.fadeDuration = 0.08f;
            cores.disabledColor = new Color(0.82f, 0.82f, 0.82f, 1f);   // 19/10/2026: opaco; o padrão (alfa 0,5) deixava a sombra aparecer por trás, parecendo dois botões
            b.colors = cores;
            b.onClick.AddListener(() => aoClicar?.Invoke());
            raiz.gameObject.AddComponent<BotaoFofo>().face = face.rectTransform;
            return b;
        }

        /// <summary>Barra de progresso: trilho creme-escuro arredondado e preenchimento verde (0..1 por <see cref="BarraPv.Valor"/>).</summary>
        public static BarraPv Barra(Transform pai, string nome, float w, float h, Color? cor = null)
        {
            var raiz = (RectTransform)UIUtil.Vazio(pai, nome); raiz.sizeDelta = new Vector2(w, h);
            var tr = Arredondado(raiz, "trilho", Trilho, h * 0.5f); UIUtil.Esticar(tr.rectTransform);
            var fill = Arredondado(tr.rectTransform, "cheio", cor ?? Verde, h * 0.5f);
            fill.rectTransform.anchorMin = new Vector2(0, 0); fill.rectTransform.anchorMax = new Vector2(0, 1); fill.rectTransform.pivot = new Vector2(0, 0.5f);
            fill.rectTransform.anchoredPosition = Vector2.zero; fill.rectTransform.sizeDelta = new Vector2(h, 0);
            var brilho = Arredondado(fill.rectTransform, "brilho", new Color(1, 1, 1, 0.28f), h * 0.25f);
            brilho.rectTransform.anchorMin = new Vector2(0, 0.55f); brilho.rectTransform.anchorMax = new Vector2(1, 0.85f);
            brilho.rectTransform.offsetMin = new Vector2(h * 0.3f, 0); brilho.rectTransform.offsetMax = new Vector2(-h * 0.3f, 0);
            var b = raiz.gameObject.AddComponent<BarraPv>(); b.cheio = fill.rectTransform; b.largura = w; b.altura = h;
            return b;
        }

        /// <summary>Cartão de papel já ancorado (âncora = pivô), para os painéis do HUD.</summary>
        public static RectTransform CartaoEm(Transform pai, string nome, Vector2 ancora, Vector2 pos, Vector2 tam, Color? cor = null, float raio = 18f, float sombra = 4f)
        {
            var c = Cartao(pai, nome, cor, raio, sombra);
            UIUtil.Ancorar(c, ancora, pos, tam);
            return c;
        }

        /// <summary>Pílula escura (tinta) com texto creme: avisos de tecla ("E entrar...").</summary>
        public static RectTransform PilulaTinta(Transform pai, string nome, Vector2 ancora, Vector2 pos, Vector2 tam, out Text texto, int fonte = 15)
        {
            var raiz = UIUtil.Vazio(pai, nome); UIUtil.Ancorar(raiz, ancora, pos, tam);
            var s = Arredondado(raiz, "sombra", Sombra, tam.y * 0.5f); UIUtil.Esticar(s.rectTransform); s.rectTransform.offsetMin += new Vector2(0, -3); s.rectTransform.offsetMax += new Vector2(0, -3);
            var f = Arredondado(raiz, "face", new Color(Tinta.r, Tinta.g, Tinta.b, 0.92f), tam.y * 0.5f); UIUtil.Esticar(f.rectTransform);
            texto = Texto(raiz, "t", "", fonte, Papel, TextAnchor.MiddleCenter); UIUtil.Esticar(texto.rectTransform, 8);
            return raiz;
        }

        /// <summary>Verde para texto sobre o papel (mais escuro que o do botão, para ler bem).</summary>
        public static readonly Color VerdeTexto = H("#3a9a52");

        /// <summary>Linha tracejada horizontal (separador das linhas de configuração).</summary>
        public static void LinhaTracejada(Transform pai, float y, float w)
        {
            var linha = UIUtil.Vazio(pai, "tracejado");
            UIUtil.Ancorar(linha, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(w, 2));
            for (float x = -w * 0.5f; x < w * 0.5f; x += 10f)
            {
                var d = UIUtil.Painel(linha, "t", Tracejado); d.anchorMin = d.anchorMax = new Vector2(0.5f, 0.5f);
                d.anchoredPosition = new Vector2(x + 3f, 0); d.sizeDelta = new Vector2(6, 2);
            }
        }
    }

    /// <summary>Preenchimento da barra de progresso.</summary>
    public class BarraPv : MonoBehaviour
    {
        public RectTransform cheio; public float largura, altura;
        float valor;
        public float Valor
        {
            get => valor;
            set { valor = Mathf.Clamp01(value); if (cheio) cheio.sizeDelta = new Vector2(Mathf.Lerp(altura, largura, valor), 0); }
        }
    }

    /// <summary>Botão que afunda ao apertar (a face desce sobre a sombra) e cresce 3 % sob o mouse.</summary>
    public class BotaoFofo : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public RectTransform face;
        bool dentro, apertado;
        public void OnPointerDown(PointerEventData e) { apertado = true; Aplicar(); }
        public void OnPointerUp(PointerEventData e) { apertado = false; Aplicar(); }
        public void OnPointerEnter(PointerEventData e) { dentro = true; Aplicar(); }
        public void OnPointerExit(PointerEventData e) { dentro = false; apertado = false; Aplicar(); }
        void OnDisable() { dentro = apertado = false; Aplicar(); }
        void Aplicar()
        {
            if (face == null) return;
            face.anchoredPosition = new Vector2(0, apertado ? -3f : 0f);
            transform.localScale = Vector3.one * (dentro && !apertado ? 1.03f : 1f);
        }
    }
}
