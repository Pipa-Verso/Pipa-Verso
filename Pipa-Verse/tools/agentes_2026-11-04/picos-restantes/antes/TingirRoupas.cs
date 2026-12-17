using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Acabamento dos avatares Genies: tecido de verdade nas roupas e pele/cabelo
    /// sem brilho de plástico (26/09/2026: o Eduardo achou os moradores
    /// "bonequinhos, plastificados", com roupas que não pareciam tecido).
    ///
    /// Cada peça de roupa é um material URP/Lit próprio. A textura se chama
    /// "&lt;id&gt;.&lt;categoria&gt;-&lt;nº&gt;-&lt;nome&gt;...", o que diz a categoria e dá pistas do
    /// tecido. Para cada peça:
    ///  • cor (opcional) da imagem de referência, mantendo o claro/escuro da textura;
    ///  • trama do tecido (malha, moletom, tricô, jeans, sarja, lona, lã, couro)
    ///    na cor e no relevo (normal map), na escala real da peça (medida na malha);
    ///  • acabamento fosco (sem mapa metálico, lisura baixa por tecido);
    ///  • textura em 1024 (a Genies manda 512 no LOD baixo, o que borrava tudo).
    /// O cálculo dos pixels roda em outra thread; as texturas ficam comprimidas (DXT).
    ///
    /// Especificação: "chave=#hex", "chave=#hex!" (mantém brancos: sola, cadarço),
    /// "chave=#hex@tecido" ou "chave=@tecido". Chaves: categoria exata ("shirt",
    /// "jacket") ou grupo "top", "baixo", "pe", "cabeca", "oculos".
    /// </summary>
    public class TingirRoupas : MonoBehaviour
    {
        class Tinta { public string chave; public Color cor, corBranco; public bool temCor, manterBrancos, temCorBranco; public string tecido; }

        static readonly Dictionary<string, string[]> Grupos = new Dictionary<string, string[]>
        {
            { "top", new[] { "short", "polo", "shirt", "hoodie", "jacket", "sweater", "dress", "underwearTop", "tops", "top" } },
            { "baixo", new[] { "pants", "shorts", "skirt", "bottoms", "underwearBottom" } },
            { "pe", new[] { "shoes", "shoe", "boots" } },
            { "cabeca", new[] { "hat", "cap" } },
            { "oculos", new[] { "glasses" } },
        };

        // lisura (smoothness) de cada tecido: tudo fosco, couro um pouco mais
        static readonly Dictionary<string, float> Lisura = new Dictionary<string, float>
        {
            { "malha", 0.12f }, { "moletom", 0.07f }, { "trico", 0.05f }, { "jeans", 0.14f },
            { "sarja", 0.13f }, { "lona", 0.12f }, { "la", 0.06f }, { "couro", 0.34f }, { "xadrez", 0.1f },
        };

        const int Lado = 1024;
        const float BrilhoPele = 0.45f, BrilhoCabelo = 0.55f;

        class Resultado { public Texture2D albedo, normal; public bool pronto, falhou; }
        static readonly Dictionary<string, Resultado> cache = new Dictionary<string, Resultado>();
        static readonly Dictionary<string, Texture2D> cacheFosco = new Dictionary<string, Texture2D>();
        static readonly Dictionary<Mesh, float[]> cacheEscala = new Dictionary<Mesh, float[]>();
        static readonly HashSet<Texture> feitas = new HashSet<Texture>();
        static Texture2D pretoLiso;

        class Peca { public Material mat, orig; public Texture albedo0, normal0; public string feita, fazendo; public float mpp; }

        /// <summary>Tela de criação/barbearia aberta: o avatar do jogador fica com os materiais originais da Genies.</summary>
        public static bool CriacaoAberta;
        /// <summary>Este é o avatar do jogador (suspende com a tela de criação).</summary>
        public bool doJogador;

        readonly List<Tinta> tintas = new List<Tinta>();
        readonly Dictionary<Material, Peca> pecas = new Dictionary<Material, Peca>();
        readonly Dictionary<Material, Material> foscos = new Dictionary<Material, Material>(); // nosso → original
        float proxima;

        public void Configurar(IEnumerable<string> specs)
        {
            tintas.Clear();
            if (specs != null)
                foreach (var s in specs)
                {
                    if (string.IsNullOrEmpty(s)) continue;
                    var p = s.Split('=');
                    if (p.Length != 2) continue;
                    var v = p[1].Trim();
                    var t = new Tinta { chave = p[0].Trim() };
                    int arroba = v.IndexOf('@');
                    if (arroba >= 0) { t.tecido = v.Substring(arroba + 1).Trim().ToLowerInvariant(); v = v.Substring(0, arroba).Trim(); }
                    // "#cor!#cor2": as partes brancas (camiseta por baixo, sola) ganham a segunda cor
                    int ex = v.IndexOf('!');
                    t.manterBrancos = ex >= 0;
                    if (ex >= 0 && ex + 1 < v.Length && ColorUtility.TryParseHtmlString(v.Substring(ex + 1), out var c2)) { t.corBranco = c2; t.temCorBranco = true; }
                    var v1 = ex >= 0 ? v.Substring(0, ex) : v;
                    if (v1.Length > 0 && ColorUtility.TryParseHtmlString(v1, out var c)) { t.cor = c; t.temCor = true; }
                    tintas.Add(t);
                }
            foreach (var p in pecas.Values) p.feita = null; // refaz com as cores novas
            proxima = 0f;
        }

        /// <summary>Categoria da peça pelo nome da textura: "b22a...f2.shirt-0013-tieCropTop_..." → "shirt".</summary>
        public static string Categoria(string nomeTextura)
        {
            if (string.IsNullOrEmpty(nomeTextura)) return "";
            int i = nomeTextura.IndexOf('.');
            var r = i >= 0 ? nomeTextura.Substring(i + 1) : nomeTextura;
            int j = r.IndexOf('-');
            return j > 0 ? r.Substring(0, j) : r;
        }

        Tinta Achar(string categoria)
        {
            if (string.IsNullOrEmpty(categoria)) return null;
            foreach (var t in tintas) if (string.Equals(t.chave, categoria, System.StringComparison.OrdinalIgnoreCase)) return t;
            foreach (var t in tintas)
                if (Grupos.TryGetValue(t.chave, out var g))
                    foreach (var c in g) if (string.Equals(c, categoria, System.StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        /// <summary>Tecido provável pela categoria e pelo nome da peça.</summary>
        static string TecidoPadrao(string categoria, string nome)
        {
            var n = nome.ToLowerInvariant();
            bool Tem(params string[] k) { foreach (var x in k) if (n.Contains(x)) return true; return false; }
            switch (categoria)
            {
                case "glasses": case "earrings": return null; // metal e lente: sem tecido
                case "hoodie": case "sweater": return Tem("knit", "sweater", "cable", "cardigan") ? "trico" : "moletom";
                case "jacket": return Tem("leather", "biker") ? "couro" : Tem("denim", "jean") ? "jeans" : "moletom";
                case "pants": case "shorts": return Tem("denim", "jean") ? "jeans" : Tem("sweat", "jogger", "lounge") ? "moletom" : "sarja";
                case "skirt": return Tem("denim", "jean") ? "jeans" : "la";
                case "shoes": return Tem("boot", "docs", "leather", "loafer", "uggs", "suede", "dress") ? "couro" : "lona";
                case "hat": case "cap": return "sarja";
                case "shirt": case "short": case "polo": return Tem("button", "plaid", "flannel", "oxford", "polo") ? "lona" : "malha";
                default: return "malha";
            }
        }

        void OnEnable() => proxima = 0f;

        /// <summary>
        /// Peças novas no avatar (20/10/2026, AvatarMontado.Remontado): acaba já neste quadro, senão o cabelo/roupa novo
        /// ficava até 1 s com o material de vinil e depois "piscava" para o fosco. Os foscos das peças que saíram são soltos.
        /// </summary>
        public void Refazer()
        {
            proxima = 0f;
            var vivos = new HashSet<Material>();
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m != null) vivos.Add(m);
            foreach (var m in new List<Material>(foscos.Keys)) if (m == null || !vivos.Contains(m)) { foscos.Remove(m); if (m != null) Destroy(m); }
        }

        // desligado (tela de criação aberta: a Genies muda cor e roupa ao vivo nos materiais dela): volta os originais
        void OnDisable() => Restaurar();

        void Restaurar()
        {
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var ms = r.sharedMaterials;
                bool mudou = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    if (pecas.TryGetValue(ms[i], out var p) && p.orig != null) { ms[i] = p.orig; mudou = true; }
                    else if (foscos.TryGetValue(ms[i], out var o) && o != null) { ms[i] = o; mudou = true; }
                }
                if (mudou) r.sharedMaterials = ms;
            }
            foreach (var p in pecas.Values) { p.fazendo = null; if (p.mat != null) Destroy(p.mat); }
            foreach (var m in foscos.Keys) if (m != null) Destroy(m);
            pecas.Clear();
            foscos.Clear();
        }

        void LateUpdate()
        {
            if (doJogador && CriacaoAberta) { if (pecas.Count > 0 || foscos.Count > 0) Restaurar(); proxima = 0f; return; }
            if (Time.unscaledTime < proxima) return;
            proxima = Time.unscaledTime + 1f;
            Aplicar();
        }

        void Aplicar()
        {
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var ms = r.sharedMaterials;
                bool mudou = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i];
                    if (m == null || m.shader == null) continue;
                    var sh = m.shader.name;
                    // pele e cabelo: tira o brilho de vinil
                    if (sh.Contains("MegaSkin") || sh.Contains("MegaHair") || sh.Contains("MegaFlair"))
                    {
                        if (foscos.ContainsKey(m)) continue;
                        var nova = new Material(m) { name = m.name + "_fosco" };
                        Foscar(nova, sh.Contains("MegaSkin") ? BrilhoPele : BrilhoCabelo);
                        foscos[nova] = m;
                        ms[i] = nova; mudou = true;
                        continue;
                    }
                    if (!m.HasProperty("_BaseMap")) continue;
                    if (!pecas.TryGetValue(m, out var peca))
                    {
                        var a0 = m.GetTexture("_BaseMap");
                        if (a0 == null || feitas.Contains(a0)) continue;
                        var nova = new Material(m) { name = m.name + "_tecido" };
                        peca = new Peca { mat = nova, orig = m, albedo0 = a0, normal0 = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null, mpp = MetrosPorPixel(r.sharedMesh, i) };
                        pecas[nova] = peca;
                        ms[i] = nova; mudou = true;
                    }
                    Processar(peca);
                }
                if (mudou) r.sharedMaterials = ms;
            }
        }

        void Processar(Peca p)
        {
            var cat = Categoria(p.albedo0.name);
            var tinta = Achar(cat);
            var tecido = tinta != null && !string.IsNullOrEmpty(tinta.tecido) ? tinta.tecido : TecidoPadrao(cat, p.albedo0.name);
            if (tecido == null && (tinta == null || !tinta.temCor)) return;
            if (tecido != null && !Lisura.ContainsKey(tecido)) tecido = "malha";
            var chave = p.albedo0.GetInstanceID() + "|" + (tinta != null && tinta.temCor ? ColorUtility.ToHtmlStringRGB(tinta.cor) + (tinta.manterBrancos ? "!" : "") + (tinta.temCorBranco ? ColorUtility.ToHtmlStringRGB(tinta.corBranco) : "") : "-") + "|" + tecido;
            if (p.feita == chave || p.fazendo == chave) return;
            p.fazendo = chave;
            StartCoroutine(Fazer(p, chave, tinta, tecido));
        }

        // 20/10/2026 (60 fps): ler a textura da placa (ReadPixels) e comprimir (Compress) custam 5–10 ms cada; com vários NPCs
        // aparecendo juntos isso somava 46 ms num quadro (travada andando pela cidade). Agora no máximo UMA operação pesada por quadro.
        static int quadroPesado = -1;
        static bool VezDoQuadro() { if (quadroPesado == Time.frameCount) return false; quadroPesado = Time.frameCount; return true; }

        IEnumerator Fazer(Peca p, string chave, Tinta tinta, string tecido)
        {
            if (!cache.TryGetValue(chave, out var res))
            {
                res = new Resultado();
                cache[chave] = res;
                // leitura na GPU (as texturas da Genies não são legíveis na CPU), já em 1024
                // 09/10/2026: o nome é guardado antes — durante o cálculo o Genies pode descartar a textura original (avatar refeito)
                // e ler p.albedo0.name depois disparava NullReference em série
                string nomeAlb = p.albedo0 != null ? p.albedo0.name : "?";
                if (p.albedo0 == null) { res.falhou = true; res.pronto = true; yield break; }   // textura já descartada
                while (!VezDoQuadro()) yield return null;
                if (p.albedo0 == null) { res.falhou = true; res.pronto = true; yield break; }   // descartada enquanto esperava a vez
                var alb = Ler(p.albedo0, false);
                Color32[] nrm = null;
                if (p.normal0 != null && tecido != null) { yield return null; while (!VezDoQuadro()) yield return null; if (p.normal0 != null) nrm = Ler(p.normal0, true); }
                Color32[] saiA = null, saiN = null;
                Color cor = tinta != null && tinta.temCor ? tinta.cor : Color.white;
                bool pintar = tinta != null && tinta.temCor, brancos = tinta != null && tinta.manterBrancos;
                Color? corBranco = tinta != null && tinta.temCorBranco ? tinta.corBranco : (Color?)null;
                float mpp = p.mpp;
                var tarefa = Rodar(() => Calcular(alb, nrm, pintar, cor, brancos, corBranco, tecido, mpp, out saiA, out saiN));
                while (!tarefa.IsCompleted) yield return null;
                if (tarefa.IsFaulted || saiA == null) { res.falhou = true; res.pronto = true; Debug.LogWarning("Tecido: falhou " + nomeAlb + " " + tarefa.Exception?.GetBaseException().Message); }
                else
                {
                    while (!VezDoQuadro()) yield return null;
                    res.albedo = Criar(saiA, false, "tecido_" + nomeAlb);
                    if (saiN != null) { yield return null; while (!VezDoQuadro()) yield return null; res.normal = Criar(saiN, true, "tecido_n_" + nomeAlb); }
                    res.pronto = true;
                }
            }
            while (!res.pronto) yield return null;
            if (p.fazendo != chave || p.mat == null) yield break; // outra configuração pediu outra coisa
            p.fazendo = null;
            if (res.falhou) yield break;
            var m = p.mat;
            m.SetTexture("_BaseMap", res.albedo);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", res.albedo);
            m.SetColor("_BaseColor", Color.white);
            if (res.normal != null && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", res.normal); m.SetFloat("_BumpScale", 1f); }
            if (tecido != null)
            {
                // fosco: sem metal; a lisura vem do tecido (mapa preto = metal 0, lisura via _Smoothness)
                if (m.HasProperty("_MetallicGlossMap")) m.SetTexture("_MetallicGlossMap", PretoLiso());
                m.SetFloat("_Metallic", 0f);
                float s = Lisura[tecido];
                m.SetFloat("_Smoothness", s);
                if (m.HasProperty("_GlossMapScale")) m.SetFloat("_GlossMapScale", s);
                if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 1f);
            }
            p.feita = chave;
        }

        // ------------------------------------------------------------ leitura, escala e criação
        static Color32[] Ler(Texture src, bool dados)
        {
            // a leitura mantém os bytes: sRGB→sRGB para cor; para dados, o espaço da própria textura
            bool srgb = !dados || (src is Texture2D t2 && t2.isDataSRGB);
            var rt = RenderTexture.GetTemporary(Lado, Lado, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            var antes = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var tmp = new Texture2D(Lado, Lado, TextureFormat.RGBA32, false, !srgb);
            tmp.ReadPixels(new Rect(0, 0, Lado, Lado), 0, 0, false);
            RenderTexture.active = antes;
            RenderTexture.ReleaseTemporary(rt);
            var px = tmp.GetPixels32();
            Destroy(tmp);
            return px;
        }

        static Texture2D Criar(Color32[] px, bool normal, string nome)
        {
            var t = new Texture2D(Lado, Lado, TextureFormat.RGBA32, true, normal) { name = nome, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels32(px);
            t.Apply(true, false);
            t.Compress(false); // DXT rápido: 4× menos memória (placa integrada) sem travar o quadro
            t.Apply(false, true);
            feitas.Add(t);
            return t;
        }

        static Texture2D PretoLiso()
        {
            if (pretoLiso != null) return pretoLiso;
            pretoLiso = new Texture2D(4, 4, TextureFormat.RGBA32, false, true) { name = "metal0_lisura1" };
            var c = new Color32[16];
            for (int i = 0; i < 16; i++) c[i] = new Color32(0, 0, 0, 255);
            pretoLiso.SetPixels32(c);
            pretoLiso.Apply(false, true);
            return pretoLiso;
        }

        /// <summary>Tamanho real de um pixel (m) numa textura de <see cref="Lado"/>: área no mundo ÷ área em UV da submalha.</summary>
        static float MetrosPorPixel(Mesh mesh, int sub)
        {
            const float Padrao = 1.4f / Lado;
            if (mesh == null || !mesh.isReadable || sub >= mesh.subMeshCount) return Padrao;
            if (!cacheEscala.TryGetValue(mesh, out var porSub))
            {
                porSub = new float[mesh.subMeshCount];
                var vs = mesh.vertices;
                var uv = mesh.uv;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    porSub[s] = Padrao;
                    if (uv == null || uv.Length != vs.Length) continue;
                    var tri = mesh.GetTriangles(s);
                    double aw = 0, au = 0;
                    for (int k = 0; k + 2 < tri.Length; k += 3)
                    {
                        int a = tri[k], b = tri[k + 1], c = tri[k + 2];
                        aw += Vector3.Cross(vs[b] - vs[a], vs[c] - vs[a]).magnitude * 0.5;
                        var d1 = uv[b] - uv[a]; var d2 = uv[c] - uv[a];
                        au += Mathf.Abs(d1.x * d2.y - d1.y * d2.x) * 0.5;
                    }
                    if (aw > 1e-6 && au > 1e-6) porSub[s] = Mathf.Clamp((float)System.Math.Sqrt(aw / au) / Lado, 0.0002f, 0.01f);
                }
                cacheEscala[mesh] = porSub;
            }
            return porSub[sub];
        }

        /// <summary>Pele e cabelo: mesma textura de metal/lisura com a lisura (alfa) reduzida.</summary>
        static void Foscar(Material m, float fator)
        {
            if (!m.HasProperty("_MetallicSmoothness")) return;
            var src = m.GetTexture("_MetallicSmoothness");
            if (src == null) return;
            var chave = src.GetInstanceID() + "|" + fator;
            if (!cacheFosco.TryGetValue(chave, out var t) || t == null)
            {
                bool srgb = src is Texture2D s2 && s2.isDataSRGB;
                int w = Mathf.Min(src.width, 1024), h = Mathf.Min(src.height, 1024);
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
                var antes = RenderTexture.active;
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                t = new Texture2D(w, h, TextureFormat.RGBA32, true, !srgb) { name = "fosco_" + src.name };
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                RenderTexture.active = antes;
                RenderTexture.ReleaseTemporary(rt);
                var px = t.GetPixels32();
                for (int i = 0; i < px.Length; i++) px[i].a = (byte)(px[i].a * fator);
                t.SetPixels32(px);
                t.Apply(true, false);
                t.Compress(false);
                t.Apply(false, true);
                cacheFosco[chave] = t;
            }
            m.SetTexture("_MetallicSmoothness", t);
        }

        // ------------------------------------------------------------ cálculo (outra thread: sem API do Unity)
        static void Calcular(Color32[] alb, Color32[] nrm, bool pintar, Color alvo, bool brancos, Color? corBranco, string tecido, float mpp,
                             out Color32[] saiA, out Color32[] saiN)
        {
            int n = alb.Length;
            saiA = new Color32[n];
            saiN = null;

            // claridade típica da peça (mediana dos opacos; com "!", só da parte colorida)
            float M = 0.5f;
            if (pintar)
            {
                var hist = new int[256]; var histC = new int[256];
                int tot = 0, totC = 0;
                for (int i = 0; i < n; i++)
                {
                    var p = alb[i];
                    if (p.a <= 128) continue;
                    int l = Lum(p); hist[l]++; tot++;
                    if (!Branco(l / 255f, Sat(p))) { histC[l]++; totC++; }
                }
                var hs = brancos && totC > tot / 10 ? histC : hist;
                int alvoN = (brancos && totC > tot / 10 ? totC : tot) / 2, acum = 0, med = 0;
                for (; med < 255; med++) { acum += hs[med]; if (acum >= alvoN) break; }
                M = Mathf.Max(med, 12) / 255f;
            }

            var altura = tecido != null ? new float[n] : null;
            for (int y = 0; y < Lado; y++)
            {
                float v = y * mpp;
                for (int x = 0; x < Lado; x++)
                {
                    int i = y * Lado + x;
                    var p = alb[i];
                    float r = p.r / 255f, g = p.g / 255f, b = p.b / 255f;
                    float l = Lum(p) / 255f;
                    bool fica = brancos && Branco(l, Sat(p)) && l > M + 0.15f;
                    float uu = x * mpp;
                    if (pintar && !fica && p.a > 0)
                    {
                        // cor da imagem com o claro/escuro da textura original (costuras, dobras, sombras)
                        var cor = tecido == "xadrez" ? Xadrez(uu, v, alvo) : alvo;
                        float f = l / M;
                        if (f <= 1f) { r = cor.r * f; g = cor.g * f; b = cor.b * f; }
                        else { float k = Mathf.Clamp01((f - 1f) * 0.35f); r = cor.r + (1f - cor.r) * k; g = cor.g + (1f - cor.g) * k; b = cor.b + (1f - cor.b) * k; }
                    }
                    else if (fica && corBranco.HasValue && p.a > 0)
                    {
                        // camiseta por baixo da camisa aberta, com a cor da imagem
                        var cb = corBranco.Value;
                        float f = Mathf.Clamp(l / 0.88f, 0f, 1.1f);
                        r = cb.r * f; g = cb.g * f; b = cb.b * f;
                    }
                    if (tecido != null && p.a > 0)
                    {
                        float u = x * mpp;
                        Trama(tecido, u, v, x, y, mpp, out float h, out float mod, out float branco);
                        altura[i] = h;
                        r *= mod; g *= mod; b *= mod;
                        if (branco > 0f) { r += (0.92f - r) * branco; g += (0.93f - g) * branco; b += (0.96f - b) * branco; }
                    }
                    saiA[i] = new Color32(B(r), B(g), B(b), p.a);
                }
            }

            if (tecido == null || nrm == null) return;
            float forca = Forca(tecido);
            saiN = new Color32[n];
            for (int y = 0; y < Lado; y++)
                for (int x = 0; x < Lado; x++)
                {
                    int i = y * Lado + x;
                    var q = nrm[i];
                    // normal original (RGB ou AG, como o URP desempacota)
                    float nx = (q.a < 250 ? q.a : q.r) / 255f * 2f - 1f, ny = q.g / 255f * 2f - 1f;
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx - ny * ny));
                    // relevo da trama
                    int xa = (x + Lado - 1) % Lado, xb = (x + 1) % Lado, ya = (y + Lado - 1) % Lado, yb = (y + 1) % Lado;
                    float dx = (altura[y * Lado + xb] - altura[y * Lado + xa]) * forca;
                    float dy = (altura[yb * Lado + x] - altura[ya * Lado + x]) * forca;
                    // mistura "whiteout": soma as inclinações
                    float fx = nx - dx, fy = ny - dy, fz = nz;
                    float inv = 1f / Mathf.Sqrt(fx * fx + fy * fy + fz * fz);
                    saiN[i] = new Color32(B(fx * inv * 0.5f + 0.5f), B(fy * inv * 0.5f + 0.5f), B(fz * inv * 0.5f + 0.5f), 255);
                }
        }

        /// <summary>Xadrez de flanela (camisa do morador da imagem): base, faixas vinho e fios creme, 7 cm.</summary>
        static Color Xadrez(float u, float v, Color baseCor)
        {
            const float P = 0.07f;
            float Faixa(float x, float centro, float largura) { float d = Mathf.Abs(Frac(x / P) - centro); d = Mathf.Min(d, 1f - d); return d < largura ? 1f : 0f; }
            var vinho = new Color(0.55f, 0.22f, 0.14f);
            var creme = new Color(0.82f, 0.74f, 0.55f);
            var escuro = baseCor * 0.55f;
            float vu = Faixa(u, 0.25f, 0.09f), vv = Faixa(v, 0.25f, 0.09f);
            float cu = Faixa(u, 0.62f, 0.012f), cv = Faixa(v, 0.62f, 0.012f);
            float eu = Faixa(u, 0.8f, 0.05f), ev = Faixa(v, 0.8f, 0.05f);
            var c = baseCor;
            // cruzamentos ficam mais escuros (fios sobrepostos), como numa flanela de verdade
            c = Color.Lerp(c, escuro, 0.5f * (eu + ev));
            c = Color.Lerp(c, vinho, 0.55f * vu + 0.55f * vv);
            c = Color.Lerp(c, creme, 0.8f * Mathf.Max(cu, cv));
            return c;
        }

        static float Forca(string t)
        {
            switch (t)
            {
                case "trico": return 2.2f;
                case "jeans": return 1.2f;
                case "couro": return 1.0f;
                case "lona": return 0.9f;
                case "sarja": return 0.8f;
                case "malha": return 0.7f;
                case "la": return 0.7f;
                default: return 0.5f;
            }
        }

        /// <summary>
        /// Trama do tecido no ponto (u, v) em metros da peça: altura (relevo), fator na cor
        /// e quanto clareia (fios brancos do jeans, felpa).
        /// </summary>
        static void Trama(string t, float u, float v, int px, int py, float mpp, out float h, out float mod, out float branco)
        {
            // fio mais fino que ~5 px vira listra falsa na textura: some suavemente
            float Aa(float periodo) => Mathf.Clamp01((periodo / mpp - 2f) / 3f);
            float fibra = Hash(px, py) - 0.5f;                        // fio a fio
            float mancha = Ruido(u / 0.03f, v / 0.03f) - 0.5f;        // variação de tingimento
            branco = 0f;
            switch (t)
            {
                case "trico":
                {
                    // canelado vertical (7 mm) com os pontos em "V" (5 mm)
                    float pr = 0.007f, pv = 0.005f;
                    float cu = Frac(u / pr);
                    float nerv = Mathf.Lerp(0.6f, Mathf.Abs(Mathf.Sin(cu * Mathf.PI)), Aa(pr));
                    float ponto = Mathf.Lerp(0.5f, 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (v / pv + 1.4f * Mathf.Abs(cu - 0.5f))), Aa(pv));
                    h = nerv * (0.55f + 0.45f * ponto);
                    mod = 0.74f + 0.36f * h + 0.05f * fibra + 0.05f * mancha;
                    branco = Mathf.Max(0f, fibra) * 0.05f; // felpa da lã
                    break;
                }
                case "jeans":
                {
                    // sarja diagonal (2 mm), fios brancos da trama e riscas verticais (fio irregular)
                    float pt = 0.002f;
                    float tw = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (u * 0.8f + v) / pt) * Aa(pt);
                    float risca = Ruido(u / 0.0035f, v / 0.09f) - 0.5f;
                    h = tw;
                    mod = 0.84f + 0.2f * tw + 0.1f * risca + 0.04f * mancha;
                    branco = Mathf.Clamp01((Hash(px * 7 + 3, py * 5 + 1) - 0.8f) * 2.5f) * 0.35f + Mathf.Max(0f, risca) * 0.12f;
                    break;
                }
                case "sarja":
                case "xadrez":
                {
                    float pt = 0.0016f;
                    float tw = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (u * 0.9f + v) / pt) * Aa(pt);
                    h = tw * 0.8f + 0.2f * (fibra + 0.5f);
                    mod = 0.93f + 0.1f * tw + 0.05f * fibra + 0.05f * mancha;
                    break;
                }
                case "lona":
                {
                    // tela (fio sobre fio), 1,6 mm
                    float p = 0.0016f;
                    float a = Mathf.Sin(2f * Mathf.PI * u / p) * Aa(p), c = Mathf.Sin(2f * Mathf.PI * v / p) * Aa(p);
                    h = 0.5f + 0.25f * (a + c) * (0.8f + 0.2f * fibra);
                    mod = 0.92f + 0.12f * h + 0.05f * fibra + 0.05f * mancha;
                    break;
                }
                case "moletom":
                {
                    // felpa: grão fino e macio
                    float g = Ruido(u / 0.0012f, v / 0.0012f);
                    h = g * 0.7f + 0.3f * (fibra + 0.5f);
                    mod = 0.93f + 0.1f * g + 0.06f * fibra + 0.05f * mancha;
                    branco = Mathf.Max(0f, fibra) * 0.04f;
                    break;
                }
                case "la":
                {
                    float g = Ruido(u / 0.0025f, v / 0.0025f);
                    h = g * 0.6f + 0.4f * (fibra + 0.5f);
                    mod = 0.9f + 0.14f * g + 0.06f * fibra + 0.05f * mancha;
                    break;
                }
                case "couro":
                {
                    // granulado do couro (2,5 mm)
                    float g = Ruido(u / 0.0025f, v / 0.0025f);
                    h = g * g;
                    mod = 0.94f + 0.1f * g + 0.03f * fibra + 0.04f * mancha;
                    break;
                }
                default: // malha de camiseta
                {
                    // colunas finas da malha (2,5 mm) com textura de algodão
                    float pw = 0.0025f;
                    float col = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * u / pw) * Aa(pw);
                    float lin = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * v / (pw * 0.85f)) * Aa(pw * 0.85f);
                    h = col * lin * 0.8f + 0.2f * (fibra + 0.5f);
                    mod = 0.94f + 0.08f * h + 0.06f * fibra + 0.06f * mancha;
                    break;
                }
            }
        }

        static float Frac(float x) => x - Mathf.Floor(x);

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Ruído suave (valor interpolado) com período 1.</summary>
        static float Ruido(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static bool Branco(float l, float sat) => l > 0.7f && sat < 0.14f;
        static float Sat(Color32 p) => (Mathf.Max(p.r, Mathf.Max(p.g, p.b)) - Mathf.Min(p.r, Mathf.Min(p.g, p.b))) / 255f;
        static int Lum(Color32 p) => (p.r * 77 + p.g * 150 + p.b * 29) >> 8;
        static byte B(float v) => (byte)(Mathf.Clamp01(v) * 255f + 0.5f);
            /// <summary>Cálculo fora do quadro; na Web (sem threads, 26/10/2026) roda na hora, no próprio quadro.</summary>
#if UNITY_WEBGL && !UNITY_EDITOR
        static Task Rodar(System.Action a) { try { a(); return Task.CompletedTask; } catch (System.Exception e) { return Task.FromException(e); } }
#else
        static Task Rodar(System.Action a) => Task.Run(a);
#endif
}
}
