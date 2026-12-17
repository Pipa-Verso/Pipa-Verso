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
        // 08/12/2026 (pente fino de design): medidas da pílula em unidades do canvas (1280×720). A pílula acompanha o texto
        // (bolinha · nome · distância) e, presa na borda, fica INTEIRA dentro da tela, com a seta no vão entre ela e a borda
        const float PILULA_A = 26f, TEXTO_X = 22f, ENTRE = 8f, FOLGA_DIR = 12f;
        /// <summary>Vão mínimo entre a pílula e a borda da tela (a seta de "fora da tela" fica nele).</summary>
        const float MARGEM_TELA = 20f;
        /// <summary>Folga entre a pílula da rota e os cartões do HUD que ela contorna.</summary>
        const float FOLGA_HUD = 8f;
        /// <summary>
        /// 08/12/2026 (pente fino de design): cartões do HUD (filhos do canvas, pelo nome) que a pílula da rota/pipa contorna — ela
        /// ficava por baixo do cartão do avatar/vida/moedas, do minimapa, da distância e dos botões Q/E/R/T.
        /// </summary>
        static readonly string[] HUD_EVITAR = { "status/moldura", "status/vida", "status/coin", "status/rubi", "wind", "minimapa_aro",
            "distanciaRota", "kite", "manobras/vaga1", "manobras/vaga2", "manobras/vaga3", "manobras/vaga4", "manobras/aviso_trocar",
            "hint", "prompt", "toast", "toque/botoes" };
        /// <summary>08/12/2026: cartões do alto do meio (InstrucaoEnredo, ObjetivoPassos) que a pílula fixa "Sua pipa" deixa em cima.</summary>
        static readonly string[] CARTOES_ALTO = { "instrucao_enredo", "objetivo_passos/cartao" };
        readonly RectTransform[] hudRt = new RectTransform[HUD_EVITAR.Length];
        readonly List<Rect> hudRects = new List<Rect>();
        static readonly Vector3[] cantos = new Vector3[4];
        float proximaBuscaHud;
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
            UIUtil.Ancorar(t.rectTransform, new Vector2(0, 0.5f), new Vector2(TEXTO_X, 0), new Vector2(80, 24));
            var d = Pv.Texto(el, "d", "", 12, Pv.Mudo, TextAnchor.MiddleRight);
            UIUtil.Ancorar(d.rectTransform, new Vector2(1, 0.5f), new Vector2(-FOLGA_DIR, 0), new Vector2(50, 24));
            // 08/12/2026 (pente fino de design): uma linha só; a largura da pílula vem do texto (Medir), não mais 140 fixos
            t.horizontalOverflow = HorizontalWrapMode.Overflow; d.horizontalOverflow = HorizontalWrapMode.Overflow;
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
            Medir(L);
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
                    Distancia(L, dist >= 1000f ? $"{dist / 1000f:F1} km" : $"{Mathf.RoundToInt(dist)} m");
                    // 08/12/2026 (pente fino de design): o cartão de instrução/passos do alto agora começa em −71 (abaixo do Rubi) — com
                    // ele aberto, a pílula desce para 8 un. abaixo dele em vez de ficar escondida atrás
                    float yPipa = -69f;
                    for (int c = 0; c < CARTOES_ALTO.Length; c++)
                    {
                        var cartao = L.el.parent != null ? canvas.transform.Find(CARTOES_ALTO[c]) as RectTransform : null;
                        if (cartao == null || !cartao.gameObject.activeInHierarchy) continue;
                        var pai = (RectTransform)L.el.parent;
                        cartao.GetWorldCorners(cantos);
                        float baixo = pai.InverseTransformPoint(cantos[0]).y - pai.rect.yMax;   // borda de baixo, medida do topo (negativa)
                        yPipa = Mathf.Min(yPipa, baixo - FOLGA_HUD);
                    }
                    UIUtil.Ancorar(L.el, new Vector2(0.5f, 1f), new Vector2(3f, yPipa), new Vector2(L.el.sizeDelta.x, PILULA_A));   // 08/12/2026: largura medida (Medir)
                    L.chev.gameObject.SetActive(false);
                    L.grupo.alpha = 1f;
                    L.el.gameObject.SetActive(true);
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
                // 08/12/2026 (pente fino de design): tudo em unidades do canvas. Antes o CENTRO da pílula ia a 34 px da borda e
                // metade dela (70 un.) ficava fora da tela ("a  26 m" na borda esquerda); agora a pílula inteira fica a
                // MARGEM_TELA da borda e contorna os cartões do HUD
                Distancia(L, L.kind == "lugar" || L.kind == "pessoa" ? "" : dist >= 1000f ? $"{dist / 1000f:F1} km" : $"{Mathf.RoundToInt(dist)} m");
                var tela = root.rect.size;
                var meio = L.el.sizeDelta * 0.5f;
                float minX = MARGEM_TELA + meio.x, maxX = Mathf.Max(minX, tela.x - MARGEM_TELA - meio.x);
                float minY = MARGEM_TELA + meio.y, maxY = Mathf.Max(minY, tela.y - MARGEM_TELA - meio.y);
                float px = x / sf, py = y / sf;
                var dir = Vector2.zero;
                if (off)
                {
                    float cx = tela.x / 2f, cy = tela.y / 2f;
                    float dx = px - cx, dy = py - cy;
                    if (behind) { dx = -dx; dy = -dy; if (Mathf.Abs(dy) < 1f) dy = -1f; }
                    float sx = (maxX - cx) / Mathf.Max(Mathf.Abs(dx), 1e-6f);
                    float sy = (maxY - cy) / Mathf.Max(Mathf.Abs(dy), 1e-6f);
                    float k = Mathf.Max(0f, Mathf.Min(sx, sy));
                    px = cx + dx * k;
                    py = cy + dy * k;
                    dir = new Vector2(dx, dy).normalized;
                }
                var pos = new Vector2(Mathf.Clamp(px, minX, maxX), Mathf.Clamp(py, minY, maxY));
                if (sticky) pos = ContornarHud(pos, meio, minX, maxX, minY, maxY);
                if (off)
                {
                    // a seta fica no vão entre a pílula e a borda (10 un. além da borda da pílula), apontando para o destino
                    float ax = Mathf.Abs(dir.x) > 1e-4f ? (meio.x + 10f) / Mathf.Abs(dir.x) : float.MaxValue;
                    float ay = Mathf.Abs(dir.y) > 1e-4f ? (meio.y + 10f) / Mathf.Abs(dir.y) : float.MaxValue;
                    L.chev.gameObject.SetActive(true);
                    L.chev.anchoredPosition = dir * Mathf.Min(ax, ay);
                    L.chev.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
                }
                else L.chev.gameObject.SetActive(false);
                float fadeStart = range.show - range.fade;
                float alpha = float.IsInfinity(range.show) ? 1f : Mathf.Clamp01(1f - (dist - fadeStart) / range.fade);
                L.el.gameObject.SetActive(true);
                L.grupo.alpha = alpha;
                L.el.anchoredPosition = pos;
            }
        }

        /// <summary>
        /// 08/12/2026 (pente fino de design): a pílula acompanha o texto. Com 140 fixos, "D · Digo" ficava encostado à esquerda com
        /// meia pílula vazia, "Rota" e "26 m" ficavam separados por um buraco e "C · Dona Cida" (≈ 85 un. numa caixa de 80) quebrava
        /// em 2 linhas por cima e por baixo da pílula. Largura = bolinha + nome (+ 8 + distância) + 12.
        /// </summary>
        static void Medir(Rotulo L)
        {
            float tw = Mathf.Ceil(L.textEl.preferredWidth);
            bool temDist = !string.IsNullOrEmpty(L.distEl.text);
            float dw = temDist ? Mathf.Ceil(L.distEl.preferredWidth) : 0f;
            L.textEl.rectTransform.sizeDelta = new Vector2(tw + 4f, 24f);
            L.distEl.rectTransform.sizeDelta = new Vector2(dw + 4f, 24f);
            L.el.sizeDelta = new Vector2(TEXTO_X + tw + (temDist ? ENTRE + dw : 0f) + FOLGA_DIR, PILULA_A);
        }

        /// <summary>Troca o texto da distância e remede a pílula só quando ele muda (os algarismos têm a mesma largura: não treme).</summary>
        static void Distancia(Rotulo L, string s)
        {
            if (L.distEl.text == s) return;
            L.distEl.text = s;
            Medir(L);
        }

        /// <summary>
        /// 08/12/2026 (pente fino de design): se a pílula cai em cima de um cartão do HUD (minimapa, botões Q/E/R/T, cartão do
        /// avatar…), ela sai pelo lado livre mais perto, sem sair da tela. Os retângulos são lidos do próprio HUD (só os ativos).
        /// </summary>
        Vector2 ContornarHud(Vector2 p, Vector2 meio, float minX, float maxX, float minY, float maxY)
        {
            LerHud();
            for (int volta = 0; volta < 4; volta++)
            {
                bool mexeu = false;
                foreach (var r in hudRects)
                {
                    if (p.x + meio.x <= r.xMin || p.x - meio.x >= r.xMax || p.y + meio.y <= r.yMin || p.y - meio.y >= r.yMax) continue;
                    var melhor = p; float md = float.MaxValue;
                    for (int k = 0; k < 4; k++)
                    {
                        var q = k == 0 ? new Vector2(r.xMin - meio.x, p.y) : k == 1 ? new Vector2(r.xMax + meio.x, p.y)
                              : k == 2 ? new Vector2(p.x, r.yMin - meio.y) : new Vector2(p.x, r.yMax + meio.y);
                        if (q.x < minX || q.x > maxX || q.y < minY || q.y > maxY) continue;
                        float d = (q - p).sqrMagnitude; if (d < md) { md = d; melhor = q; }
                    }
                    if (md < float.MaxValue) { p = melhor; mexeu = true; }
                }
                if (!mexeu) break;
            }
            return p;
        }

        /// <summary>Retângulos (canto de baixo à esquerda = 0,0, unidades do canvas, já com a folga) dos cartões do HUD visíveis.</summary>
        void LerHud()
        {
            hudRects.Clear();
            bool buscar = Time.unscaledTime >= proximaBuscaHud;   // quem ainda não existe (barra de manobras) é procurado 1×/s
            if (buscar) proximaBuscaHud = Time.unscaledTime + 1f;
            var min = root.rect.min;
            for (int i = 0; i < HUD_EVITAR.Length; i++)
            {
                if (hudRt[i] == null && buscar) hudRt[i] = canvas.transform.Find(HUD_EVITAR[i]) as RectTransform;
                var rt = hudRt[i];
                if (rt == null || !rt.gameObject.activeInHierarchy) continue;
                rt.GetWorldCorners(cantos);
                Vector2 a = root.InverseTransformPoint(cantos[0]), b = root.InverseTransformPoint(cantos[2]);
                hudRects.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - min.x - FOLGA_HUD, Mathf.Min(a.y, b.y) - min.y - FOLGA_HUD,
                                             Mathf.Max(a.x, b.x) - min.x + FOLGA_HUD, Mathf.Max(a.y, b.y) - min.y + FOLGA_HUD));
            }
        }
    }
}
