using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Lobby
{
    /// <summary>
    /// 12/12/2026 (T3, lobby online V4): forma da interface do lobby desenhada pela própria malha (sem textura): retângulo de cantos
    /// redondos com degradê de várias paradas, contorno, borda suave (antisserrilhado de 1 px, ou desfoque largo para sombra/halo) e
    /// cisalhamento horizontal (as inclinações do protótipo: menu −13°, botão principal −18°, perfil −4°). O clique continua sendo o
    /// retângulo do RectTransform (a ponta inclinada não conta), como o guia pede.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class FormaLobby : MaskableGraphic
    {
        /// <summary>Raio dos cantos (unidades do canvas).</summary>
        public float raio = 23f;
        /// <summary>Contorno (0 = sem).</summary>
        public float borda;
        public Color corBorda = Color.white;
        /// <summary>Borda suave por fora (1 = antisserrilhado; 12–25 = halo/sombra).</summary>
        public float suave = 1f;
        /// <summary>Cisalhamento em graus: positivo = topo para a direita (o skewX negativo do CSS).</summary>
        public float inclinacao;
        /// <summary>Sem preenchimento (só o contorno: anel de foco).</summary>
        public bool vazado;
        /// <summary>Degradê na horizontal (esquerda → direita); o padrão é de cima para baixo.</summary>
        public bool horizontal;
        /// <summary>Contorno tracejado: comprimento de cada traço (0 = contínuo). A vaga "Convidar amigos" (3 px tracejado).</summary>
        public float tracejado;
        /// <summary>Paradas do degradê (posição 0..1 do início ao fim). Vazio = cor única (<see cref="Graphic.color"/>).</summary>
        public List<Parada> paradas = new List<Parada>();

        [System.Serializable]
        public struct Parada { public float pos; public Color cor; public Parada(float p, Color c) { pos = p; cor = c; } }

        public FormaLobby Degrade(params Parada[] p) { paradas.Clear(); paradas.AddRange(p); SetVerticesDirty(); return this; }

        Color CorEm(float t)
        {
            if (paradas.Count == 0) return Color.white;
            if (t <= paradas[0].pos) return paradas[0].cor;
            for (int i = 1; i < paradas.Count; i++)
                if (t <= paradas[i].pos)
                {
                    var a = paradas[i - 1]; var b = paradas[i];
                    return Color.Lerp(a.cor, b.cor, Mathf.InverseLerp(a.pos, b.pos, t));
                }
            return paradas[paradas.Count - 1].cor;
        }

        static readonly List<Vector2> fora = new List<Vector2>(), dentro = new List<Vector2>(), halo = new List<Vector2>();
        static readonly List<float> linhas = new List<float>();
        const int SEG = 8;

        /// <summary>Contorno do retângulo <paramref name="r"/> com cantos de raio <paramref name="rr"/> (sentido horário a partir do topo-direito).</summary>
        static void Contorno(Rect r, float rr, List<Vector2> pts, int retos = 0)
        {
            pts.Clear();
            rr = Mathf.Clamp(rr, 0f, Mathf.Min(r.width, r.height) * 0.5f);
            var centros = new[] { new Vector2(r.xMax - rr, r.yMax - rr), new Vector2(r.xMax - rr, r.yMin + rr), new Vector2(r.xMin + rr, r.yMin + rr), new Vector2(r.xMin + rr, r.yMax - rr) };
            float[] ini = { 90f, 0f, -90f, -180f };
            for (int c = 0; c < 4; c++)
            {
                for (int i = 0; i <= SEG; i++)
                {
                    float a = (ini[c] - 90f * i / SEG) * Mathf.Deg2Rad;
                    pts.Add(centros[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr);
                }
                // lados retos divididos (o tracejado precisa de pontos ao longo deles)
                if (retos > 0)
                {
                    float af = (ini[c] - 90f) * Mathf.Deg2Rad;
                    var p0 = centros[c] + new Vector2(Mathf.Cos(af), Mathf.Sin(af)) * rr;
                    var cn = centros[(c + 1) % 4];
                    var p1 = cn + new Vector2(Mathf.Cos(af), Mathf.Sin(af)) * rr;
                    for (int i = 1; i <= retos; i++) pts.Add(Vector2.Lerp(p0, p1, i / (retos + 1f)));
                }
            }
        }

        Vector2 Inclinar(Vector2 p, float cy) => new Vector2(p.x + Mathf.Tan(inclinacao * Mathf.Deg2Rad) * (p.y - cy), p.y);

        Color Mult(Color c) { var k = color; return new Color(c.r * k.r, c.g * k.g, c.b * k.b, c.a * k.a); }

        Color CorPonto(Rect r, Vector2 p)
        {
            if (paradas.Count == 0) return color;
            float t = horizontal ? Mathf.InverseLerp(r.xMin, r.xMax, p.x) : Mathf.InverseLerp(r.yMax, r.yMin, p.y);
            return Mult(CorEm(t));
        }

        /// <summary>Meia largura da forma na linha <paramref name="y"/> (cantos redondos).</summary>
        static float Extensao(Rect r, float rr, float y, out float xMin, out float xMax)
        {
            xMin = r.xMin; xMax = r.xMax;
            float dy = 0f;
            if (y > r.yMax - rr) dy = y - (r.yMax - rr);
            else if (y < r.yMin + rr) dy = (r.yMin + rr) - y;
            if (dy > 0f && rr > 0f)
            {
                float dx = rr - Mathf.Sqrt(Mathf.Max(0f, rr * rr - dy * dy));
                xMin += dx; xMax -= dx;
            }
            return xMax - xMin;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            if (r.width <= 0f || r.height <= 0f) return;
            float rr = Mathf.Clamp(raio, 0f, Mathf.Min(r.width, r.height) * 0.5f);
            float cy = r.center.y;
            float b = Mathf.Max(0f, borda);
            var interno = new Rect(r.x + b, r.y + b, r.width - 2 * b, r.height - 2 * b);
            float ri = Mathf.Max(0f, rr - b);

            // ---- preenchimento em faixas (as paradas do degradê e os cantos viram linhas da malha)
            if (!vazado && interno.width > 0f && interno.height > 0f)
            {
                if (horizontal && rr <= 0.01f)
                {
                    linhas.Clear();
                    for (int i = 0; i <= 12; i++) linhas.Add(Mathf.Lerp(interno.xMin, interno.xMax, i / 12f));
                    foreach (var p in paradas) linhas.Add(Mathf.Lerp(r.xMin, r.xMax, p.pos));
                    linhas.Sort();
                    int baseIdx = vh.currentVertCount; int n = 0; float ultimo = float.NaN;
                    foreach (var x0 in linhas)
                    {
                        float x = Mathf.Clamp(x0, interno.xMin, interno.xMax);
                        if (n > 0 && Mathf.Abs(x - ultimo) < 0.01f) continue;
                        var pb = new Vector2(x, interno.yMin); var pt = new Vector2(x, interno.yMax);
                        vh.AddVert(Inclinar(pb, cy), CorPonto(r, pb), Vector2.zero);
                        vh.AddVert(Inclinar(pt, cy), CorPonto(r, pt), Vector2.zero);
                        if (n > 0) { int k = baseIdx + 2 * n; vh.AddTriangle(k - 2, k - 1, k + 1); vh.AddTriangle(k - 2, k + 1, k); }
                        n++; ultimo = x;
                    }
                }
                else
                {
                    linhas.Clear();
                    for (int i = 0; i <= 16; i++) linhas.Add(Mathf.Lerp(interno.yMin, interno.yMax, i / 16f));
                    for (int i = 0; i <= SEG; i++)
                    {
                        float a = 90f * i / SEG * Mathf.Deg2Rad;
                        linhas.Add(interno.yMax - ri + Mathf.Sin(a) * ri);
                        linhas.Add(interno.yMin + ri - Mathf.Sin(a) * ri);
                    }
                    foreach (var p in paradas) linhas.Add(Mathf.Lerp(r.yMax, r.yMin, p.pos));
                    linhas.Sort();
                    int baseIdx = vh.currentVertCount; int n = 0; float ultimo = float.NaN;
                    foreach (var y0 in linhas)
                    {
                        float y = Mathf.Clamp(y0, interno.yMin, interno.yMax);
                        if (n > 0 && Mathf.Abs(y - ultimo) < 0.01f) continue;
                        Extensao(interno, ri, y, out float x0, out float x1);
                        var pe = new Vector2(x0, y); var pd = new Vector2(x1, y);
                        vh.AddVert(Inclinar(pe, cy), CorPonto(r, pe), Vector2.zero);
                        vh.AddVert(Inclinar(pd, cy), CorPonto(r, pd), Vector2.zero);
                        if (n > 0) { int k = baseIdx + 2 * n; vh.AddTriangle(k - 2, k, k + 1); vh.AddTriangle(k - 2, k + 1, k - 1); }
                        n++; ultimo = y;
                    }
                }
            }

            // ---- contorno (anel entre o contorno interno e o externo)
            int retos = tracejado > 0f ? Mathf.CeilToInt(Mathf.Max(r.width, r.height) / Mathf.Max(1f, tracejado * 0.5f)) : 0;
            Contorno(r, rr, fora, retos);
            if (b > 0f)
            {
                Contorno(interno, ri, dentro, retos);
                var cb = Mult(corBorda);
                Anel(vh, dentro, fora, cb, cb, cy);
            }
            // ---- borda suave por fora (antisserrilhado ou halo)
            if (suave > 0f)
            {
                var exp = new Rect(r.x - suave, r.y - suave, r.width + 2 * suave, r.height + 2 * suave);
                Contorno(exp, rr + suave, halo, retos);
                Color ce = b > 0f ? Mult(corBorda) : (vazado ? Mult(corBorda) : CorPonto(r, r.center));
                var transp = ce; transp.a = 0f;
                if (b <= 0f && !vazado && paradas.Count > 0)
                {
                    // cada ponto do contorno com a cor do degradê ali
                    int baseIdx = vh.currentVertCount;
                    for (int i = 0; i < fora.Count; i++)
                    {
                        var c = CorPonto(r, fora[i]); var t = c; t.a = 0f;
                        vh.AddVert(Inclinar(fora[i], cy), c, Vector2.zero);
                        vh.AddVert(Inclinar(halo[i], cy), t, Vector2.zero);
                    }
                    Fechar(vh, baseIdx, fora.Count);
                }
                else Anel(vh, fora, halo, ce, transp, cy);
                // contorno vazado de dentro também suave
                if (vazado && b > 0f)
                {
                    var den = new Rect(interno.x + suave, interno.y + suave, interno.width - 2 * suave, interno.height - 2 * suave);
                    if (den.width > 0f && den.height > 0f) { Contorno(den, Mathf.Max(0f, ri - suave), halo, retos); Anel(vh, halo, dentro, transp, ce, cy); }
                }
            }
        }

        void Anel(VertexHelper vh, List<Vector2> a, List<Vector2> b, Color ca, Color cb, float cy)
        {
            int baseIdx = vh.currentVertCount;
            for (int i = 0; i < a.Count; i++)
            {
                vh.AddVert(Inclinar(a[i], cy), ca, Vector2.zero);
                vh.AddVert(Inclinar(b[i], cy), cb, Vector2.zero);
            }
            Fechar(vh, baseIdx, a.Count, tracejado > 0f ? a : null, tracejado);
        }

        static void Fechar(VertexHelper vh, int baseIdx, int n, List<Vector2> trilha = null, float traco = 0f)
        {
            float andado = 0f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                if (trilha != null)
                {
                    float seg = Vector2.Distance(trilha[i], trilha[j]);
                    float meio = andado + seg * 0.5f;
                    andado += seg;
                    if (Mathf.FloorToInt(meio / traco) % 2 == 1) continue;   // vão do tracejado
                }
                int a0 = baseIdx + 2 * i, a1 = a0 + 1, b0 = baseIdx + 2 * j, b1 = b0 + 1;
                vh.AddTriangle(a0, b0, b1); vh.AddTriangle(a0, b1, a1);
            }
        }
    }
}
