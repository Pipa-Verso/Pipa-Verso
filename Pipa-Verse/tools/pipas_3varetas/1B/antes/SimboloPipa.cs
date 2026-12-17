using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Missão 2.3 "A assinatura" (roteiro APROVADO pelo Eduardo em 17/10/2026): o símbolo da pipa é feito de RECORTES DE PAPEL DE SEDA
    /// colados na frente do papel (até 3: círculo, estrela, raio, meia-lua, coração, triângulo, losango, faixa; cor, tamanho,
    /// posição e giro). Na malha: a superfície da frente do papel é copiada só onde há recorte, 0,7 mm à frente (segue as rugas e
    /// as imperfeições da pipa), com uma textura gerada aqui no mesmo mapa (UV) do papel e recortada pela transparência.
    /// Guardado como texto: "forma|RRGGBB|tamanho_m|u|v|giro;..." (u e v no mapa do papel: u para a direita de quem olha a frente,
    /// v para o bico).
    /// </summary>
    public static class SimboloPipa
    {
        // 05/11/2026 (agente H, RAM do menu depois do reinício): medido na build de 05/11 (memoria_menu_2), o menu leve depois de
        // voltar da cidade ainda tinha 871 MB alocados pela Unity (o 1º menu: 135) — 415 texturas (206 MB) e 1186 malhas (153 MB),
        // quase todas de pipas, carros e materiais guardados em dicionários estáticos (o UnloadUnusedAssets não solta o que um
        // estático segura). Ao sair da cidade este cache é zerado; na próxima carga ele se refaz sozinho (carga preguiçosa).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegistrarSoltar() => CargaCidade.AoSair("SimboloPipa", () =>
        {
            if (Application.isPlaying) foreach (var m in materiais.Values) if (m != null) Object.Destroy(m);   // feitos com NovoMaterial
            materiais.Clear();
        });

        public static readonly string[] Formas = { "circulo", "estrela", "raio", "meialua", "coracao", "triangulo", "losango", "faixa" };
        public static readonly string[] NomesFormas = { "Círculo", "Estrela", "Raio", "Meia-lua", "Coração", "Triângulo", "Losango", "Faixa" };
        public const int MaxRecortes = 3;
        const int TEX = 512;
        static readonly CultureInfo ci = CultureInfo.InvariantCulture;

        public class Recorte
        {
            public string forma = "estrela";
            public Color cor = Color.yellow;
            /// <summary>Tamanho (m): o recorte cabe num quadrado deste lado.</summary>
            public float tam = 0.16f;
            public float u = 0.5f, v = 0.55f, giro;
        }

        // ------------------------------------------------------------ texto
        public static List<Recorte> Ler(string s)
        {
            var l = new List<Recorte>();
            if (string.IsNullOrEmpty(s)) return l;
            foreach (var parte in s.Split(';'))
            {
                var c = parte.Split('|');
                if (c.Length < 6) continue;
                var r = new Recorte { forma = c[0] };
                ColorUtility.TryParseHtmlString("#" + c[1], out r.cor);
                float.TryParse(c[2], NumberStyles.Float, ci, out r.tam);
                float.TryParse(c[3], NumberStyles.Float, ci, out r.u);
                float.TryParse(c[4], NumberStyles.Float, ci, out r.v);
                float.TryParse(c[5], NumberStyles.Float, ci, out r.giro);
                l.Add(r);
                if (l.Count >= MaxRecortes) break;
            }
            return l;
        }

        public static string Escrever(List<Recorte> l)
        {
            var sb = new StringBuilder();
            foreach (var r in l)
            {
                if (sb.Length > 0) sb.Append(';');
                sb.Append(r.forma).Append('|').Append(ColorUtility.ToHtmlStringRGB(r.cor)).Append('|')
                  .Append(r.tam.ToString("0.000", ci)).Append('|').Append(r.u.ToString("0.000", ci)).Append('|')
                  .Append(r.v.ToString("0.000", ci)).Append('|').Append(r.giro.ToString("0", ci));
            }
            return sb.ToString();
        }

        /// <summary>Largura e altura (m) do mapa do papel de cada formato (o mesmo do gerador: largura + 2 cm, altura + 2 cm).</summary>
        public static Vector2 Mapa(string modelo)
        {
            string f = string.IsNullOrEmpty(modelo) ? "classica" : modelo.Split('_')[0];
            return f switch { "comprida" => new Vector2(0.48f, 0.74f), "raia" => new Vector2(0.54f, 0.66f), _ => new Vector2(0.54f, 0.64f) };
        }

        // ------------------------------------------------------------ formas (contorno com raio 1, centro na origem)
        static readonly Dictionary<string, Vector2[]> contornos = new Dictionary<string, Vector2[]>();
        static Vector2[] Contorno(string forma)
        {
            if (contornos.TryGetValue(forma, out var c)) return c;
            var p = new List<Vector2>();
            switch (forma)
            {
                case "estrela":
                    for (int k = 0; k < 10; k++) { float a = Mathf.PI / 2f + k * Mathf.PI / 5f; float r = k % 2 == 0 ? 1f : 0.42f; p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
                    break;
                case "raio":
                    p.AddRange(new[] { new Vector2(-0.2f, 1f), new Vector2(0.5f, 1f), new Vector2(0.12f, 0.22f), new Vector2(0.55f, 0.22f),
                                       new Vector2(-0.35f, -1f), new Vector2(-0.06f, -0.12f), new Vector2(-0.5f, -0.12f) });
                    break;
                case "meialua":
                    for (int k = 0; k <= 40; k++) { float a = Mathf.Deg2Rad * (60f + k * 240f / 40f); p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a))); }
                    var c2 = new Vector2(0.48f, 0f); float r2 = 0.86f;
                    for (int k = 40; k >= 0; k--)
                    {
                        float a = Mathf.Deg2Rad * (95f + k * 170f / 40f);
                        var q = c2 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r2;
                        if (q.magnitude < 1f) p.Add(q);
                    }
                    break;
                case "coracao":
                    for (int k = 0; k < 48; k++)
                    {
                        float t = k * Mathf.PI * 2f / 48f, s = Mathf.Sin(t);
                        p.Add(new Vector2(16f * s * s * s, 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t)) / 17f + new Vector2(0f, 0.15f));
                    }
                    break;
                case "triangulo": p.AddRange(new[] { new Vector2(0f, 1f), new Vector2(0.87f, -0.5f), new Vector2(-0.87f, -0.5f) }); break;
                case "losango": p.AddRange(new[] { new Vector2(0f, 1f), new Vector2(0.62f, 0f), new Vector2(0f, -1f), new Vector2(-0.62f, 0f) }); break;
                case "faixa": p.AddRange(new[] { new Vector2(-1f, -0.24f), new Vector2(1f, -0.24f), new Vector2(1f, 0.24f), new Vector2(-1f, 0.24f) }); break;
                default:
                    for (int k = 0; k < 48; k++) { float a = k * Mathf.PI * 2f / 48f; p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a))); }
                    break;
            }
            c = p.ToArray(); contornos[forma] = c;
            return c;
        }

        static bool Dentro(Vector2[] poly, Vector2 q)
        {
            bool d = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > q.y) != (poly[j].y > q.y) && q.x < (poly[j].x - poly[i].x) * (q.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) d = !d;
            return d;
        }

        // ------------------------------------------------------------ textura (mapa do papel)
        static readonly Dictionary<string, Texture2D> texturas = new Dictionary<string, Texture2D>();

        /// <summary>Textura dos recortes no mapa do papel: cor de cada recorte (com o grão da seda) e transparência fora deles.</summary>
        public static Texture2D Textura(string simbolo, string modelo)
        {
            string chave = simbolo + "@" + Mapa(modelo);
            if (texturas.TryGetValue(chave, out var t) && t != null) return t;
            t = Gerar(simbolo, modelo);
            texturas[chave] = t;
            return t;
        }

        static Texture2D texTemp; static Material matTemp;

        static Texture2D Gerar(string simbolo, string modelo)
        {
            var mapa = Mapa(modelo);
            var px = new Color32[TEX * TEX];
            var lista = Ler(simbolo);
            foreach (var r in lista)
            {
                var poly = Contorno(r.forma);
                float raio = r.tam * 0.5f;
                float cs = Mathf.Cos(-r.giro * Mathf.Deg2Rad), sn = Mathf.Sin(-r.giro * Mathf.Deg2Rad);
                // caixa do recorte em pixels
                int u0 = Mathf.Clamp(Mathf.FloorToInt((r.u - raio * 1.45f / mapa.x) * TEX), 0, TEX - 1), u1 = Mathf.Clamp(Mathf.CeilToInt((r.u + raio * 1.45f / mapa.x) * TEX), 0, TEX - 1);
                int v0 = Mathf.Clamp(Mathf.FloorToInt((r.v - raio * 1.45f / mapa.y) * TEX), 0, TEX - 1), v1 = Mathf.Clamp(Mathf.CeilToInt((r.v + raio * 1.45f / mapa.y) * TEX), 0, TEX - 1);
                for (int y = v0; y <= v1; y++)
                    for (int x = u0; x <= u1; x++)
                    {
                        int cobre = 0;
                        for (int sy = 0; sy < 2; sy++)
                            for (int sx = 0; sx < 2; sx++)
                            {
                                // metros a partir do centro do recorte, girados para o desenho da forma
                                float mx = ((x + 0.25f + sx * 0.5f) / TEX - r.u) * mapa.x, my = ((y + 0.25f + sy * 0.5f) / TEX - r.v) * mapa.y;
                                var q = new Vector2(mx * cs - my * sn, mx * sn + my * cs) / raio;
                                if (q.sqrMagnitude <= 1.2f && Dentro(poly, q)) cobre++;
                            }
                        if (cobre == 0) continue;
                        // grão da seda: leve variação de tom (fibra), igual em todos os recortes da mesma cor
                        uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                        float grao = 0.95f + 0.05f * ((h & 1023) / 1023f);
                        var c = r.cor * grao; c.a = 1f;
                        var novo = (Color32)c;
                        novo.a = (byte)(cobre * 255 / 4);
                        var antes = px[y * TEX + x];
                        // o recorte de cima cobre o de baixo
                        float k = novo.a / 255f;
                        px[y * TEX + x] = new Color32((byte)Mathf.Lerp(antes.r, novo.r, k), (byte)Mathf.Lerp(antes.g, novo.g, k), (byte)Mathf.Lerp(antes.b, novo.b, k),
                                                      (byte)Mathf.Max(antes.a, novo.a));
                    }
            }
            var t = new Texture2D(TEX, TEX, TextureFormat.RGBA32, true) { name = "simbolo_pipa", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        static readonly Dictionary<Texture2D, Material> materiais = new Dictionary<Texture2D, Material>();
        static Material MaterialRecorte(Texture2D tex)
        {
            if (materiais.TryGetValue(tex, out var m) && m != null) return m;
            m = NovoMaterial(tex);
            materiais[tex] = m;
            return m;
        }

        static Material NovoMaterial(Texture2D tex)
        {
            var m = new Material(PipaRealista.Seda(Color.white)) { name = "Pipa_simbolo" };
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", Color.white * 0.22f);   // seda translúcida acende na cor, igual ao papel da pipa
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            return m;
        }

        // ------------------------------------------------------------ malha
        /// <summary>
        /// Cola os recortes na pipa montada (<see cref="PipaRealista.Construir"/> ou <see cref="PipaRealista.Montagem"/>): cada grupo de
        /// folhas ("Vela") ganha um filho "Simbolo" (a LOD2, longe no céu, fica sem). Troca o símbolo que já houver.
        /// </summary>
        public static void Aplicar(GameObject pipa, string simbolo, string modelo, bool temporario = false)
        {
            if (pipa == null) return;
            foreach (var mf in pipa.GetComponentsInChildren<MeshFilter>(true))
                if (mf.name == "Simbolo") Object.Destroy(mf.gameObject);
            var lista = Ler(simbolo);
            if (lista.Count == 0) return;
            Texture2D tex; Material mat;
            if (temporario)
            {
                // editor: cada ajuste gera uma textura nova; a anterior é apagada (não acumula memória)
                if (texTemp != null) { Object.Destroy(texTemp); Object.Destroy(matTemp); }
                tex = texTemp = Gerar(simbolo, modelo); mat = matTemp = NovoMaterial(tex);
            }
            else { tex = Textura(simbolo, modelo); mat = MaterialRecorte(tex); }
            // caixa dos recortes no mapa (só os triângulos dela são copiados)
            var mapa = Mapa(modelo);
            float uMin = 1f, uMax = 0f, vMin = 1f, vMax = 0f;
            foreach (var r in lista)
            {
                float du = r.tam * 0.75f / mapa.x, dv = r.tam * 0.75f / mapa.y;
                uMin = Mathf.Min(uMin, r.u - du); uMax = Mathf.Max(uMax, r.u + du); vMin = Mathf.Min(vMin, r.v - dv); vMax = Mathf.Max(vMax, r.v + dv);
            }
            var grupos = new Dictionary<Transform, List<MeshFilter>>();
            foreach (var mf in pipa.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.name != "Vela" || mf.sharedMesh == null) continue;
                var pai = mf.transform.parent;
                if (pai != null && pai.name == "LOD2") continue;
                if (!grupos.TryGetValue(pai, out var l)) grupos[pai] = l = new List<MeshFilter>();
                l.Add(mf);
            }
            var lg = pipa.GetComponentInChildren<LODGroup>();
            var lods = lg != null ? lg.GetLODs() : null;
            foreach (var kv in grupos)
            {
                var malha = Copiar(kv.Value, kv.Key, uMin, uMax, vMin, vMax);
                if (malha == null) continue;
                var o = new GameObject("Simbolo") { layer = kv.Key.gameObject.layer };
                o.transform.SetParent(kv.Key, false);
                o.AddComponent<MeshFilter>().sharedMesh = malha;
                var mr = o.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                if (lods != null)
                    for (int i = 0; i < lods.Length; i++)
                        if (kv.Key.name == "LOD" + i)
                        {
                            var rs = new List<Renderer>(lods[i].renderers); rs.RemoveAll(x => x == null); rs.Add(mr);
                            lods[i].renderers = rs.ToArray();
                        }
            }
            if (lg != null) { lg.SetLODs(lods); lg.RecalculateBounds(); }
        }

        /// <summary>Superfície da FRENTE das folhas (normal para +Z do modelo) dentro da caixa do símbolo, 0,7 mm à frente.</summary>
        static Mesh Copiar(List<MeshFilter> folhas, Transform pai, float uMin, float uMax, float vMin, float vMax)
        {
            var vs = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            foreach (var mf in folhas)
            {
                var m = mf.sharedMesh;
                var mv = m.vertices; var mu = m.uv; var mn = m.normals; var mt = m.triangles;
                if (mu == null || mu.Length != mv.Length) continue;
                // folha → espaço do pai (são irmãos: em geral a mesma transformação)
                var M = pai.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var mapa = new Dictionary<int, int>();
                for (int i = 0; i < mt.Length; i += 3)
                {
                    int a = mt[i], b = mt[i + 1], c = mt[i + 2];
                    // só a frente: normal das pontas para +Z (o papel tem espessura: a face de trás aponta para −Z)
                    if (mn == null || mn.Length != mv.Length || mn[a].z + mn[b].z + mn[c].z <= 0.3f) continue;
                    float tu0 = Mathf.Min(mu[a].x, Mathf.Min(mu[b].x, mu[c].x)), tu1 = Mathf.Max(mu[a].x, Mathf.Max(mu[b].x, mu[c].x));
                    float tv0 = Mathf.Min(mu[a].y, Mathf.Min(mu[b].y, mu[c].y)), tv1 = Mathf.Max(mu[a].y, Mathf.Max(mu[b].y, mu[c].y));
                    if (tu1 < uMin || tu0 > uMax || tv1 < vMin || tv0 > vMax) continue;
                    foreach (var k in new[] { a, b, c })
                    {
                        if (!mapa.TryGetValue(k, out int novo))
                        {
                            novo = vs.Count; mapa[k] = novo;
                            var nk = mn != null && mn.Length == mv.Length ? mn[k] : Vector3.forward;
                            if (nk.z < 0f) nk = -nk;
                            vs.Add(M.MultiplyPoint3x4(mv[k] + nk * 0.0007f)); uv.Add(mu[k]);   // por cima da mancha de cola (0,5 mm): o recorte cobre a cola
                        }
                        tri.Add(novo);
                    }
                }
            }
            if (tri.Count == 0) return null;
            var r = new Mesh { name = "simbolo_recortes" };
            if (vs.Count > 65000) r.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            r.SetVertices(vs); r.SetUVs(0, uv); r.SetTriangles(tri, 0);
            r.RecalculateNormals(); r.RecalculateTangents(); r.RecalculateBounds();
            return r;
        }
    }
}
