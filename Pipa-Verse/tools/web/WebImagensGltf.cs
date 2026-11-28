#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Web
{
    /// <summary>
    /// 05/11/2026 (agente O; Eduardo: "não deixa nada de fora dessa compressão… só toma cuidado pra não quebrar as texturas e
    /// malhas"). Comprime TODAS as texturas da build que ainda estão sem compressão ou num formato maior que o necessário.
    /// Roda só na cópia PipaVerse-Web, DEPOIS de Texturas/TexturasAvatar/SemCorteDeMip/GlbCompr e ANTES de WebMalhasIguais/Gerar.
    ///
    /// Quatro frentes, em lotes (identidade "guid:localId" em texto, memória solta a cada lote — LEI: nada de textura em massa):
    ///  A. Imagens EMBUTIDAS nos .glb/.gltf (glTFast 6.0.1 grava sem compressão: GltfImporter.cs:186-197): cópia PNG comprimida em
    ///     WebGerado/TexGltf + material-cópia em MatGltf + prefab-cópia em PrefGltf (modelo referenciado direto por campo de script).
    ///     Cobre todas as cenas da build (Build Settings + Addressables, ex. Setor_*.unity), prefabs/SO/.mat de runtime.
    ///  B. Texturas do importador (.png/.jpg/.tga/.psd/.exr…) da build: só o FORMATO muda (tamanho, sRGB, tipo, mips e wrap ficam).
    ///     Ficam marcadas (userData "PVO-formato") e o WebOtimizar.Texturas() as pula nas próximas rodadas.
    ///  C. Texturas .asset (geradas) sem compressão fora do avatar (o avatar é do TexturasAvatar): comprimidas no próprio asset.
    ///  D. Medição de tudo por grupo.
    ///
    /// Formato por tipo (Windows; WebGL igual, com DXT5 no lugar de BC7; Android não é tocado nas frentes B/C):
    ///   cor sem alfa REAL (lido pixel a pixel)  DXT1 · cor com alfa real DXT5 · normal BC5 · metal/rugosidade/ORM DXT1 (DXT5 se o alfa
    ///   é usado, ex. smoothness no alfa do URP Lit) · oclusão sozinha DXT1 (BC4 não: o URP lê a oclusão no canal G) · placa/letreiro/texto BC7 (legível) · avatar, roupa,
    ///   personagem, pipa e acessório: DXT1/DXT5, mas BC7 onde o DXT mancha (teste: PSNR &lt; 36 dB ou 1% dos pixels com erro &gt; 20/255)
    ///   · lightmap e cubemap: formato Automático comprimido (o Unity escolhe BC6H/DXT5 pelo encoding do projeto — o encoding não muda).
    /// NÃO comprime (cada um listado com o motivo em lista_imagens_gltf.txt):
    ///   UI (sprite/GUI, Image/RawImage, UI Toolkit, pastas de interface) — LEI feedback-ui-sem-streaming: só o peso é medido;
    ///   dados: canal único, Read/Write ligado (lida na CPU), filtro Point, formato float/16 bits, VAT/LUT/lookup/ruído/flow/posição
    ///   (nome ou propriedade), máscaras _M* do MultidaoVAT.shader, propriedades fora do PBR em shader próprio com textura linear,
    ///   alphamap de terreno, normal gravada em sRGB (já é lida assim; trocar mudaria o visual).
    /// Malhas: nenhuma geometria é tocada; prefab-cópia só é aceito se cada renderer tem a MESMA malha, o MESMO nº de materiais
    /// (submalhas) e cada MeshCollider a MESMA malha/convexo que o original — senão é apagado e fica o original.
    /// Relatório: tools/web/relatorio_imagens_gltf.txt; lista: tools/web/lista_imagens_gltf.txt.
    /// </summary>
    public static class WebImagensGltf
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        const string PT = "Assets/WebGerado/TexGltf", PM = "Assets/WebGerado/MatGltf", PP = "Assets/WebGerado/PrefGltf";
        /// <summary>Marca no userData do importador: o WebOtimizar.Texturas() não mexe mais no formato desta textura.</summary>
        public const string Marca = "PVO-formato";
        /// <summary>Texturas tratadas antes de salvar e soltar a memória.</summary>
        const int Lote = 32;
        const int TetoCor = 1024, TetoDadosCenario = 512, TetoDados = 1024;
        const float PsnrMin = 36f, ErroMax = 20f / 255f, FracErro = 0.01f;

        static readonly string[] PastasPerto = { "/AvatarProprio/", "/Personagens/", "/Genies", "/Acessorios/", "/PipasModelos/", "/PipaRealista", "/DigoGenies" };
        static readonly string[] PastasUi = { "/UI/", "/Interface", "/Icones", "IconesMapa", "/Resources/Mapa", "/Resources/TelaInicial", "/Cursor" };
        static readonly string[] PastasCenario = { "/Cenario/", "/Environment/" };
        static readonly string[] Legivel = { "placa", "letreiro", "logo", "texto", "letra", "cartaz", "banner", "poster", "outdoor",
            "_sign", "sign_", "signage", "label", "painel", "cardapio", "cardápio", "numero", "número", "grafite", "pichacao", "pichação", "adesivo", "etiqueta", "fonte", "font_" };
        static readonly string[] NomeDados = { "vat", "lut", "lookup", "ruido", "ruído", "noise", "flow", "_pos", "posicao", "posição", "dados", "distancia", "distância", "height", "altura", "parallax", "_data" };
        static readonly string[] PropPbr = { "_basemap", "_maintex", "_basecolor", "_bumpmap", "_normalmap", "_detailnormalmap", "_metallicglossmap", "_specglossmap",
            "_occlusionmap", "_emissionmap", "_detailalbedomap", "_detailmask", "_maskmap", "basecolortexture", "normaltexture", "metallicroughnesstexture", "occlusiontexture", "emissivetexture" };

        enum Tipo { Cor, Normal, Orm, Ao, Fora }

        /// <summary>Uma textura avaliada (só texto e números).</summary>
        class Reg { public string caminho, nome, grupo, tipo, motivo, fmtAntes, fmtDepois; public int w, h, wd, hd; public long bAntes, bDepois; public int usos; public bool muda; }

        [MenuItem("Pipa Verse/Web/2d Imagens (aplicar)")]
        public static void Aplicar() => Rodar(true);

        /// <summary>Só mede (nada é gravado): MB por grupo, hoje e depois.</summary>
        [MenuItem("Pipa Verse/Web/2d Imagens (medir)")]
        public static void Medir() => Rodar(false);

        // ================= regras =================

        static bool EhGltf(string p) => p != null && (p.EndsWith(".glb") || p.EndsWith(".gltf"));
        static bool Tem(string s, IEnumerable<string> k) { var l = s.ToLowerInvariant(); return k.Any(x => l.Contains(x.ToLowerInvariant())); }
        static bool Perto(string p) => PastasPerto.Any(p.Contains);

        static Tipo TipoDoSlot(string prop)
        {
            var s = prop.ToLowerInvariant();
            if (s.Contains("transmission") || s.Contains("sheen") || s.Contains("specular") || s.Contains("thickness") || s.Contains("iridescence")) return Tipo.Fora;
            if (s.Contains("normal") || s.Contains("bump")) return Tipo.Normal;
            if (s.Contains("metallic") || s.Contains("roughness") || s.Contains("gloss") || s.Contains("maskmap")) return Tipo.Orm;
            if (s.Contains("occlusion")) return Tipo.Ao;
            if (s.Contains("basecolor") || s.Contains("basemap") || s.Contains("maintex") || s.Contains("emiss") || s.Contains("albedo") || s.Contains("clearcoattexture")) return Tipo.Cor;
            return Tipo.Fora;
        }

        static Tipo Juntar(Tipo a, Tipo b)
        {
            if (a == b) return a;
            if ((a == Tipo.Orm && b == Tipo.Ao) || (a == Tipo.Ao && b == Tipo.Orm)) return Tipo.Orm;
            return Tipo.Fora;
        }

        static (int w, int h) Medida(int w, int h, int teto)
        {
            float s = Mathf.Min(1f, (float)teto / Mathf.Max(w, h));
            int a = Mathf.Max(4, Mathf.RoundToInt(w * s)), b = Mathf.Max(4, Mathf.RoundToInt(h * s));
            return ((a + 3) / 4 * 4, (b + 3) / 4 * 4);
        }

        static long Bytes(int w, int h, int bits, bool bloco, bool mips)
        {
            long t = 0;
            while (true)
            {
                t += bloco ? (long)((w + 3) / 4) * ((h + 3) / 4) * bits * 2 : (long)w * h * bits / 8;
                if (!mips || (w <= 1 && h <= 1)) break;
                w = Mathf.Max(1, w / 2); h = Mathf.Max(1, h / 2);
            }
            return t;
        }

        static (int bits, bool bloco) Bits(TextureFormat f)
        {
            switch (f)
            {
                case TextureFormat.DXT1: case TextureFormat.BC4: case TextureFormat.DXT1Crunched: return (4, true);
                case TextureFormat.DXT5: case TextureFormat.BC5: case TextureFormat.BC7: case TextureFormat.BC6H: case TextureFormat.DXT5Crunched: return (8, true);
                case TextureFormat.R8: case TextureFormat.Alpha8: return (8, false);
                case TextureFormat.R16: case TextureFormat.RHalf: case TextureFormat.RG16: return (16, false);
                case TextureFormat.RGBAHalf: return (64, false);
                case TextureFormat.RGBAFloat: return (128, false);
                case TextureFormat.RFloat: case TextureFormat.RGHalf: return (32, false);
                default: return (32, false); // RGBA32/ARGB32/BGRA32; RGB24 sobe como RGBA na GPU (D3D11/12)
            }
        }

        static long BytesAtual(Texture2D t) { var (b, k) = Bits(t.format); return Bytes(t.width, t.height, b, k, t.mipmapCount > 1); }

        static int BitsImp(TextureImporterFormat f) => f == TextureImporterFormat.DXT1 || f == TextureImporterFormat.BC4 ? 4 : 8;

        static bool FormatoDeDados(TextureFormat f) => f == TextureFormat.RGBAHalf || f == TextureFormat.RGBAFloat || f == TextureFormat.RHalf || f == TextureFormat.RFloat
            || f == TextureFormat.RGHalf || f == TextureFormat.RGFloat || f == TextureFormat.R16 || f == TextureFormat.RG16 || f == TextureFormat.R8 || f == TextureFormat.Alpha8 || f == TextureFormat.BC6H;

        static string Chave(Object o) => o != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string g, out long id) && !string.IsNullOrEmpty(g) ? g + ":" + id : null;
        static string Limpo(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Length > 40 ? s.Substring(0, 40) : s; }
        static void Liberar() { System.GC.Collect(); EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); }

        // ---------- leitura e teste de mancha (só fora do Play; RenderTexture temporária do editor) ----------

        static Texture2D Ler(Texture src, int w, int h, bool srgb)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            Graphics.Blit(src, rt);
            var ant = RenderTexture.active; RenderTexture.active = rt;
            var l = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb);
            l.ReadPixels(new Rect(0, 0, w, h), 0, 0); l.Apply();
            RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
            return l;
        }

        static bool AlfaReal(Texture2D leitura) { var px = leitura.GetPixels32(); for (int i = 0; i < px.Length; i++) if (px[i].a < 254) return true; return false; }

        /// <summary>true = o DXT1/DXT5 mancha esta imagem (PSNR &lt; 36 dB ou &gt; 1% dos pixels com erro &gt; 20/255) → usar BC7.</summary>
        static bool Mancha(Texture2D leitura, bool srgb, bool alfa)
        {
            var c = new Texture2D(leitura.width, leitura.height, TextureFormat.RGBA32, false, !srgb);
            c.SetPixels32(leitura.GetPixels32()); c.Apply();
            EditorUtility.CompressTexture(c, alfa ? TextureFormat.DXT5 : TextureFormat.DXT1, TextureCompressionQuality.Best);
            var volta = Ler(c, c.width, c.height, srgb);
            var a = leitura.GetPixels32(); var b = volta.GetPixels32();
            Object.DestroyImmediate(c); Object.DestroyImmediate(volta);
            double se = 0; int ruins = 0, canais = alfa ? 4 : 3;
            for (int i = 0; i < a.Length; i++)
            {
                int d0 = a[i].r - b[i].r, d1 = a[i].g - b[i].g, d2 = a[i].b - b[i].b, d3 = alfa ? a[i].a - b[i].a : 0;
                se += d0 * d0 + d1 * d1 + d2 * d2 + d3 * d3;
                int m = Mathf.Max(Mathf.Max(Mathf.Abs(d0), Mathf.Abs(d1)), Mathf.Max(Mathf.Abs(d2), Mathf.Abs(d3)));
                if (m > ErroMax * 255f) ruins++;
            }
            double mse = se / (a.Length * (double)canais);
            double psnr = mse <= 0 ? 99 : 10 * System.Math.Log10(255.0 * 255.0 / mse);
            return psnr < PsnrMin || ruins > a.Length * FracErro;
        }

        // ================= estado da rodada =================

        static bool mudar;
        static Dictionary<string, Reg> regs;
        static Dictionary<string, string> texCopia, matCopia, modCopia;
        static Dictionary<string, Dictionary<string, Tipo>> usoPorGlb;
        static HashSet<string> refUi, refSpriteMundo;       // chaves de textura (guid:id) vistas em UI / em SpriteRenderer
        static int novas, trocasRend, trocasCampo, modRecusados;
        // 06/11/2026 (agente UU): dedupe por conteúdo e reaproveitamento das texturas únicas do projeto
        static Dictionary<string, string> porHash;                // hash dos pixels + importação -> textura escolhida
        static Dictionary<string, List<string>> unicasPorNome;     // nome sem extensão (minúsculo) -> arquivos das pastas de texturas únicas
        static int lidas, dedupes, unicas;
        static readonly string[] PastasUnicas = { "Assets/PipaVerse/Texturas", "Assets/PipaVerse/Cenario/ReeloCity/Texturas" };

        /// <summary>Hash (MD5, hex) dos pixels lidos.</summary>
        static string HashPx(Texture2D leitura)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
                return System.BitConverter.ToString(md5.ComputeHash(leitura.GetRawTextureData())).Replace("-", "").ToLowerInvariant();
        }

        static string Tronco(string arquivo) { var n = Path.GetFileName(arquivo); int i = n.IndexOf('.'); return (i > 0 ? n.Substring(0, i) : n).ToLowerInvariant(); }

        /// <summary>
        /// Textura única já existente com a MESMA imagem (nome igual, tamanho de origem igual, pixels idênticos no tamanho final) e
        /// importação compatível (sRGB igual ao uso, normal = NormalMap ou linear, sem Read/Write, com mip, mesmo wrap, teto ≥ tamanho
        /// final, comprimida, não-UI). null = não há (usa a cópia única comprimida).
        /// </summary>
        static string Unica(Texture2D t, Tipo tipo, bool cor, int wd, int hd, string hp)
        {
            if (unicasPorNome == null)
            {
                unicasPorNome = new Dictionary<string, List<string>>();
                foreach (var p in AssetDatabase.FindAssets("t:Texture2D", PastasUnicas.Where(AssetDatabase.IsValidFolder).ToArray()).Select(AssetDatabase.GUIDToAssetPath).Distinct())
                {
                    var ext = Path.GetExtension(p).ToLowerInvariant(); if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") continue;
                    var tr = Tronco(p); if (!unicasPorNome.TryGetValue(tr, out var l)) unicasPorNome[tr] = l = new List<string>(); l.Add(p);
                }
            }
            if (!unicasPorNome.TryGetValue(Tronco(t.name), out var cands)) return null;
            foreach (var p in cands)
            {
                if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                if (ti.isReadable || !ti.mipmapEnabled || ti.textureShape != TextureImporterShape.Texture2D || ti.wrapMode != t.wrapMode || ti.filterMode == FilterMode.Point) continue;
                if (tipo == Tipo.Normal ? !(ti.textureType == TextureImporterType.NormalMap || (ti.textureType == TextureImporterType.Default && !ti.sRGBTexture))
                                        : (ti.textureType != TextureImporterType.Default || ti.sRGBTexture != cor)) continue;
                var st = ti.GetPlatformTextureSettings("Standalone");
                int teto = st.overridden ? st.maxTextureSize : ti.maxTextureSize;
                if (teto < Mathf.Max(wd, hd) || (st.overridden ? st.textureCompression : ti.textureCompression) == TextureImporterCompression.Uncompressed) continue;
                if (st.overridden && st.format != TextureImporterFormat.Automatic && st.format != TextureImporterFormat.DXT1 && st.format != TextureImporterFormat.DXT5
                    && st.format != TextureImporterFormat.BC5 && st.format != TextureImporterFormat.BC7 && st.format != TextureImporterFormat.BC4) continue;
                var fonte = new Texture2D(2, 2, TextureFormat.RGBA32, false, !cor);
                try
                {
                    if (!fonte.LoadImage(File.ReadAllBytes(p)) || fonte.width != t.width || fonte.height != t.height) continue;
                    var l = Ler(fonte, wd, hd, cor); var h2 = HashPx(l); Object.DestroyImmediate(l);
                    if (h2 == hp) return p;
                }
                finally { Object.DestroyImmediate(fonte); }
            }
            return null;
        }

        static Reg Registrar(string k, string caminho, string nome, string grupo, string tipo, int w, int h, string fmt, long b)
        {
            var r = new Reg { caminho = caminho, nome = nome, grupo = grupo, tipo = tipo, w = w, h = h, wd = w, hd = h, fmtAntes = fmt, fmtDepois = fmt, bAntes = b, bDepois = b, usos = 1 };
            regs[k] = r; return r;
        }

        // ================= A. imagens embutidas nos .glb/.gltf =================

        static Dictionary<string, Tipo> Uso(string glb)
        {
            if (usoPorGlb.TryGetValue(glb, out var u)) return u;
            u = new Dictionary<string, Tipo>();
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(glb).OfType<Material>())
                foreach (var prop in m.GetTexturePropertyNames())
                {
                    var t = m.GetTexture(prop); var k = Chave(t); if (k == null || !EhGltf(AssetDatabase.GetAssetPath(t))) continue;
                    var tp = TipoDoSlot(prop);
                    u[k] = u.TryGetValue(k, out var a) ? Juntar(a, tp) : tp;
                }
            return usoPorGlb[glb] = u;
        }

        static Texture2D Tex(Texture2D t, Material m)
        {
            var k = Chave(t); if (k == null) return null;
            if (texCopia.TryGetValue(k, out var pronta)) { if (regs.TryGetValue(k, out var r0)) r0.usos++; return pronta == "" || !mudar ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(pronta); }
            var glb = AssetDatabase.GetAssetPath(t);
            var tipo = Uso(glb).TryGetValue(k, out var tp) ? tp : Tipo.Fora;
            bool legivel = tipo == Tipo.Cor && Tem((m != null ? m.name : "") + " " + t.name, Legivel);
            bool perto = Perto(glb);
            string grupo = legivel ? "placas" : perto ? "avatar" : "glb";
            var reg = Registrar(k, glb, t.name, grupo, tipo.ToString(), t.width, t.height, t.format.ToString(), BytesAtual(t));
            if (tipo == Tipo.Fora) { reg.grupo = "dados_fora"; reg.motivo = "slot de extensão glTF / uso misto cor+normal (lido como dado pelo shader)"; texCopia[k] = ""; return null; }
            bool cor = tipo == Tipo.Cor;
            var (wd, hd) = Medida(t.width, t.height, legivel ? 2048 : cor || tipo == Tipo.Normal ? TetoCor : PastasCenario.Any(glb.Contains) ? TetoDadosCenario : TetoDados);
            bool usaAlfa = m != null && m.renderQueue >= 2450;
            // 06/11/2026 (agente UU, item 1 do TT: 1.407 MB de cópias — metal_pintado ×23, concreto ×19, pedra ×23, reboco ×21): a mesma
            // imagem embutida em vários .glb vira UMA textura. Chave = hash dos pixels no tamanho final + o que muda a importação (tipo,
            // sRGB, alfa usado, placa, perto, wrap, filtro). Se a imagem é idêntica a uma textura única que já existe em
            // Assets/PipaVerse/Texturas ou Cenario/ReeloCity/Texturas (mesmo nome, mesmo tamanho, pixels iguais, importação compatível),
            // o material aponta para ela; senão para uma cópia comprimida única em WebGerado/TexGltf.
            var leituraH = Ler(t, wd, hd, cor);
            string hp = HashPx(leituraH);
            string h = $"{hp}|{tipo}|{cor}|{usaAlfa}|{legivel}|{perto}|{t.wrapMode}|{t.filterMode}";
            lidas++;
            if (porHash.TryGetValue(h, out var igual))
            {
                Object.DestroyImmediate(leituraH);
                reg.wd = wd; reg.hd = hd; reg.muda = true; reg.bDepois = 0; reg.fmtDepois = "cópia idêntica"; reg.motivo = "dedupe: mesma imagem de " + igual; dedupes++;
                texCopia[k] = igual;
                if (lidas % Lote == 0) { AssetDatabase.SaveAssets(); Liberar(); }
                return mudar ? AssetDatabase.LoadAssetAtPath<Texture2D>(igual) : null;
            }
            var unica = Unica(t, tipo, cor, wd, hd, hp);
            if (unica != null)
            {
                Object.DestroyImmediate(leituraH);
                var tu = AssetDatabase.LoadAssetAtPath<Texture2D>(unica);
                reg.wd = wd; reg.hd = hd; reg.muda = true; reg.bDepois = tu != null ? BytesAtual(tu) : 0; reg.fmtDepois = (tu != null ? tu.format.ToString() : "?") + " (textura única existente)";
                reg.motivo = "aponta para " + unica; unicas++;
                porHash[h] = unica; texCopia[k] = unica;
                return mudar ? tu : null;
            }
            string arq = $"{PT}/{AssetDatabase.AssetPathToGUID(glb)}_{hp.Substring(0, 12)}_{Limpo(t.name)}.png";
            porHash[h] = arq;
            bool alfa = cor && usaAlfa, bc7 = legivel;
            if (!mudar) Object.DestroyImmediate(leituraH);
            if (mudar && !File.Exists(arq))
            {
                var leitura = leituraH;
                if (cor) alfa = usaAlfa && AlfaReal(leitura);
                if (cor && perto && !bc7) bc7 = Mancha(leitura, true, alfa);
                File.WriteAllBytes(arq, leitura.EncodeToPNG());
                Object.DestroyImmediate(leitura);
                AssetDatabase.ImportAsset(arq);
                var ti = (TextureImporter)AssetImporter.GetAtPath(arq);
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = cor; ti.mipmapEnabled = true; ti.streamingMipmaps = false; ti.isReadable = false;
                ti.alphaSource = alfa ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; ti.alphaIsTransparency = false;
                ti.wrapMode = t.wrapMode; ti.filterMode = t.filterMode; ti.anisoLevel = t.anisoLevel; ti.maxTextureSize = Mathf.Max(wd, hd);
                ti.npotScale = TextureImporterNPOTScale.None; ti.ignoreMipmapLimit = perto || legivel; ti.userData = Marca;
                ti.streamingMipmaps = !legivel && WebStreamingMip.Quer(glb, ti);   // 06/11 (UU): cenário com streaming de mip (o .glb de origem decide)
                var (fPc, fWeb, fAnd) = FormatoGlb(tipo, alfa, bc7);
                foreach (var (plat, fmt) in new[] { ("Standalone", fPc), ("WebGL", fWeb), ("Android", fAnd) })
                    ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = plat, overridden = true, maxTextureSize = Mathf.Max(wd, hd), format = fmt,
                        textureCompression = TextureImporterCompression.Compressed, compressionQuality = 100, crunchedCompression = false, resizeAlgorithm = TextureResizeAlgorithm.Mitchell });
                ti.SaveAndReimport();
                novas++;
                if (novas % Lote == 0) { AssetDatabase.SaveAssets(); Liberar(); }
            }
            else if (mudar)
            {
                Object.DestroyImmediate(leituraH);
                // já gravada numa rodada anterior: lê o formato escolhido da própria cópia
                var ti = AssetImporter.GetAtPath(arq) as TextureImporter;
                var f0 = ti != null ? ti.GetPlatformTextureSettings("Standalone").format : TextureImporterFormat.DXT1;
                bc7 = f0 == TextureImporterFormat.BC7; alfa = f0 == TextureImporterFormat.DXT5;
            }
            var (f, _, _) = FormatoGlb(tipo, alfa, bc7);
            reg.wd = wd; reg.hd = hd; reg.fmtDepois = f.ToString() + (mudar ? "" : "?"); reg.muda = true;
            reg.bDepois = Bytes(wd, hd, BitsImp(f), true, true);
            if (!mudar && perto && cor) reg.motivo = "medir: DXT; a rodada Aplicar testa a mancha e pode usar BC7 (o dobro)";
            texCopia[k] = arq;
            return mudar ? AssetDatabase.LoadAssetAtPath<Texture2D>(arq) : null;
        }

        static (TextureImporterFormat pc, TextureImporterFormat web, TextureImporterFormat android) FormatoGlb(Tipo tipo, bool alfa, bool bc7)
        {
            switch (tipo)
            {
                case Tipo.Normal: return (TextureImporterFormat.BC5, TextureImporterFormat.BC5, TextureImporterFormat.ASTC_4x4);
                case Tipo.Ao: return (TextureImporterFormat.DXT1, TextureImporterFormat.DXT1, TextureImporterFormat.ASTC_6x6); // não BC4: o URP lê a oclusão no canal G
                case Tipo.Orm: return (TextureImporterFormat.DXT1, TextureImporterFormat.DXT1, TextureImporterFormat.ASTC_6x6);
                default:
                    if (bc7) return (TextureImporterFormat.BC7, TextureImporterFormat.DXT5, TextureImporterFormat.ASTC_4x4);
                    return (alfa ? TextureImporterFormat.DXT5 : TextureImporterFormat.DXT1, alfa ? TextureImporterFormat.DXT5 : TextureImporterFormat.DXT1, TextureImporterFormat.ASTC_6x6);
            }
        }

        static Material Mat(Material m)
        {
            if (m == null) return m;
            var k = Chave(m);
            if (k != null && matCopia.TryGetValue(k, out var pronto)) return pronto.Length > 1 ? AssetDatabase.LoadAssetAtPath<Material>(pronto) : m;
            var trocas = new List<(string prop, Texture2D t)>();
            foreach (var prop in m.GetTexturePropertyNames())
            {
                var t = m.GetTexture(prop) as Texture2D;
                if (t == null || !EhGltf(AssetDatabase.GetAssetPath(t))) continue;
                var c = Tex(t, m); if (c != null) trocas.Add((prop, c));
            }
            if (!mudar || trocas.Count == 0) { if (k != null) matCopia[k] = mudar ? "" : "?"; return m; }
            string arq = $"{PM}/{(k ?? "x").Replace(':', '_')}_{Limpo(m.name)}.mat";
            var n = AssetDatabase.LoadAssetAtPath<Material>(arq);
            if (n == null)
            {
                n = new Material(m) { name = m.name };   // mesmo shader, keywords, fila e propriedades; só as texturas trocam
                foreach (var (prop, t) in trocas) n.SetTexture(prop, t);
                AssetDatabase.CreateAsset(n, arq);
            }
            if (k != null) matCopia[k] = arq;
            return n;
        }

        /// <summary>Troca materiais (mesmo nº e mesma ordem = mesmas submalhas) e registra as texturas vistas em UI / sprite de mundo.</summary>
        static bool TrocarRenderers(GameObject raiz)
        {
            bool mudou = false;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SpriteRenderer sr && sr.sprite != null) { var ks = Chave(sr.sprite.texture); if (ks != null) refSpriteMundo.Add(ks); }
                var ms = r.sharedMaterials; bool aqui = false;
                for (int i = 0; i < ms.Length; i++) { var n = Mat(ms[i]); if (n != ms[i]) { ms[i] = n; aqui = true; } }
                if (aqui && mudar) { r.sharedMaterials = ms; mudou = true; trocasRend++; }
            }
            foreach (var g in raiz.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
            {
                if (g is UnityEngine.UI.Image im && im.sprite != null) { var ki = Chave(im.sprite.texture); if (ki != null) refUi.Add(ki); }
                if (g is UnityEngine.UI.RawImage ri && ri.texture != null) { var kr = Chave(ri.texture); if (kr != null) refUi.Add(kr); }
            }
            return mudou;
        }

        /// <summary>Malhas, submalhas e colisores idênticos entre o modelo original e a cópia (nada de geometria muda).</summary>
        static bool MalhasIguais(GameObject a, GameObject b)
        {
            var ra = a.GetComponentsInChildren<Renderer>(true); var rb = b.GetComponentsInChildren<Renderer>(true);
            if (ra.Length != rb.Length) return false;
            for (int i = 0; i < ra.Length; i++)
            {
                if (ra[i].GetType() != rb[i].GetType() || ra[i].sharedMaterials.Length != rb[i].sharedMaterials.Length) return false;
                var ma = ra[i] is SkinnedMeshRenderer sa ? sa.sharedMesh : ra[i].GetComponent<MeshFilter>()?.sharedMesh;
                var mb = rb[i] is SkinnedMeshRenderer sb ? sb.sharedMesh : rb[i].GetComponent<MeshFilter>()?.sharedMesh;
                if (ma != mb) return false;
            }
            var ca = a.GetComponentsInChildren<MeshCollider>(true); var cb = b.GetComponentsInChildren<MeshCollider>(true);
            if (ca.Length != cb.Length) return false;
            for (int i = 0; i < ca.Length; i++) if (ca[i].sharedMesh != cb[i].sharedMesh || ca[i].convex != cb[i].convex) return false;
            return true;
        }

        static GameObject Modelo(GameObject g)
        {
            var k = Chave(g); if (k == null) return null;
            if (modCopia.TryGetValue(k, out var pronto)) return pronto == "" ? null : AssetDatabase.LoadAssetAtPath<GameObject>(pronto);
            if (!mudar) { foreach (var m in g.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Distinct()) Mat(m); modCopia[k] = ""; return null; }
            var inst = Object.Instantiate(g); inst.name = g.name; inst.hideFlags = HideFlags.HideAndDontSave;
            bool mudou = TrocarRenderers(inst);
            string arq = mudou ? $"{PP}/{k.Replace(':', '_')}_{Limpo(g.name)}.prefab" : "";
            if (mudou) { inst.hideFlags = HideFlags.None; PrefabUtility.SaveAsPrefabAsset(inst, arq); }
            Object.DestroyImmediate(inst);
            if (mudou)
            {
                var copia = AssetDatabase.LoadAssetAtPath<GameObject>(arq);
                if (copia == null || !MalhasIguais(g, copia)) { AssetDatabase.DeleteAsset(arq); arq = ""; modRecusados++; Debug.LogWarning("[Web] imagens: prefab-cópia recusado (malha/submalha/colisor diferente): " + AssetDatabase.GetAssetPath(g)); }
            }
            modCopia[k] = arq;
            return arq != "" ? AssetDatabase.LoadAssetAtPath<GameObject>(arq) : null;
        }

        static readonly HashSet<string> Primitivos = new HashSet<string> { "float", "int", "double", "bool", "string", "char", "UInt8", "SInt8", "UInt16", "SInt16", "UInt32", "SInt32", "UInt64", "SInt64", "Vector2", "Vector3", "Vector4", "Vector2f", "Vector3f", "Vector4f", "Quaternion", "Quaternionf", "Color", "ColorRGBA", "Matrix4x4", "Matrix4x4f", "Rect", "Rectf", "Bounds", "AnimationCurve", "Gradient", "LayerMask", "Keyframe", "byte", "long", "short" };

        /// <summary>Campos de script: material/modelo de glb → cópia; e coleta dos assets de runtime (prefab/SO) em <paramref name="raizes"/>.</summary>
        static bool TrocarCampos(Object alvo, HashSet<string> raizes)
        {
            if (alvo == null) return false;
            bool mudou = false;
            using (var so = new SerializedObject(alvo))
            {
                var it = so.GetIterator(); bool entrar = true;
                while (it.Next(entrar))
                {
                    entrar = it.propertyType == SerializedPropertyType.Generic && !(it.isArray && Primitivos.Contains(it.arrayElementType));
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.name == "m_Script") continue;
                    var o = it.objectReferenceValue;
                    if (o == null || !EditorUtility.IsPersistent(o)) continue;
                    var p = AssetDatabase.GetAssetPath(o);
                    if (!EhGltf(p))
                    {
                        if (raizes != null && !string.IsNullOrEmpty(p) && !p.EndsWith(".unity") && (o is GameObject || o is Component || (o is ScriptableObject && !(o is MonoScript)))) raizes.Add(p);
                        continue;
                    }
                    Object novo = null;
                    if (o is Material mo) { var n = Mat(mo); if (n != mo) novo = n; }
                    else if (o is GameObject go && AssetDatabase.IsMainAsset(go)) novo = Modelo(go);
                    if (novo != null && mudar) { it.objectReferenceValue = novo; mudou = true; trocasCampo++; }
                }
                if (mudou) so.ApplyModifiedPropertiesWithoutUndo();
            }
            return mudou;
        }

        // ================= B. texturas do importador =================

        static readonly Regex ReShader = new Regex(@"m_Shader: \{fileID: -?\d+, guid: ([0-9a-f]{32})");
        static readonly Regex ReTex = new Regex(@"- (\w+):\s*\r?\n\s*m_Texture: \{fileID: -?\d+, guid: ([0-9a-f]{32})");
        static readonly Regex ReGuid = new Regex(@"guid: ([0-9a-f]{32})");

        /// <summary>Uso das texturas pelos .mat da build (texto do .mat, sem carregar nada): guid → (propriedade, shader).</summary>
        static Dictionary<string, List<(string prop, string shader)>> UsoMat(IEnumerable<string> mats)
        {
            var u = new Dictionary<string, List<(string, string)>>();
            foreach (var p in mats)
            {
                string txt; try { txt = File.ReadAllText(p); } catch { continue; }
                var ms = ReShader.Match(txt); var sh = ms.Success ? AssetDatabase.GUIDToAssetPath(ms.Groups[1].Value) : "";
                if (string.IsNullOrEmpty(sh)) sh = "(embutido)";
                foreach (Match m in ReTex.Matches(txt))
                {
                    var g = m.Groups[2].Value; if (g == "00000000000000000000000000000000") continue;
                    if (!u.TryGetValue(g, out var l)) u[g] = l = new List<(string, string)>();
                    l.Add((m.Groups[1].Value, sh));
                }
            }
            return u;
        }

        static string MotivoDados(string p, TextureImporter ti, Texture2D t, List<(string prop, string shader)> uso)
        {
            if (ti.textureType == TextureImporterType.SingleChannel) return "canal único (mapa de dados, ex. lago_distancia R16)";
            if (ti.isReadable) return "Read/Write ligado: lida na CPU por script (GetPixel/GetPixels)";
            if (ti.filterMode == FilterMode.Point) return "filtro Point (lookup/tabela)";
            if (t != null && FormatoDeDados(t.format) && ti.textureType != TextureImporterType.Lightmap && ti.textureShape != TextureImporterShape.TextureCube) return "formato de dados " + t.format;
            if (Tem(Path.GetFileNameWithoutExtension(p), NomeDados)) return "nome de dado (VAT/LUT/ruído/flow/posição/altura)";
            if (uso != null)
                foreach (var (prop, sh) in uso)
                {
                    if (sh.Contains("Multidao") && Regex.IsMatch(prop, @"^_M\d+$")) return "máscara de tingimento do MultidaoVAT.shader (" + prop + ")";
                    if (Tem(prop, NomeDados)) return $"propriedade de dado {prop} ({Path.GetFileName(sh)})";
                    bool proprio = sh.StartsWith("Assets/") && !sh.Contains("gltf");
                    if (proprio && !ti.sRGBTexture && ti.textureType != TextureImporterType.NormalMap && !PropPbr.Contains(prop.ToLowerInvariant()))
                        return $"textura linear em propriedade fora do PBR de shader próprio: {prop} ({Path.GetFileName(sh)})";
                }
            return null;
        }

        static void Importador(List<string> lista, Dictionary<string, List<(string, string)>> usoMat, HashSet<string> refTerreno, HashSet<string> refUiTk)
        {
            var pendentes = new List<(TextureImporter ti, TextureImporterFormat fmt, bool semAlfa)>();
            int n = 0;
            void Gravar()
            {
                if (!mudar || pendentes.Count == 0) { pendentes.Clear(); return; }
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var (ti, fmt, semAlfa) in pendentes)
                    {
                        if (semAlfa) ti.alphaSource = TextureImporterAlphaSource.None;
                        foreach (var plat in new[] { "Standalone", "WebGL" })
                        {
                            var s = ti.GetPlatformTextureSettings(plat);
                            s.overridden = true; s.format = plat == "WebGL" && fmt == TextureImporterFormat.BC7 ? TextureImporterFormat.DXT5 : fmt;
                            s.textureCompression = TextureImporterCompression.Compressed; s.crunchedCompression = false; s.compressionQuality = 100;
                            if (s.maxTextureSize <= 0) s.maxTextureSize = ti.maxTextureSize;
                            ti.SetPlatformTextureSettings(s);
                        }
                        ti.userData = Marca;
                        ti.streamingMipmaps = WebStreamingMip.Quer(ti.assetPath, ti);   // 06/11 (UU): uma reimportação só (formato + streaming)
                        ti.SaveAndReimport();
                    }
                }
                finally { AssetDatabase.StopAssetEditing(); }
                pendentes.Clear();
            }
            foreach (var p in lista)
            {
                if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                var guid = AssetDatabase.AssetPathToGUID(p);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                usoMat.TryGetValue(guid, out var uso);
                var k = Chave(t) ?? guid;
                var st = ti.GetPlatformTextureSettings("Standalone");
                var fmtA = st.overridden ? st.format : TextureImporterFormat.Automatic;
                long bA = t != null ? BytesAtual(t) : 0;
                var reg = Registrar(k, p, Path.GetFileName(p), "mundo", ti.textureType.ToString(), t != null ? t.width : 0, t != null ? t.height : 0, t != null ? t.format.ToString() : fmtA.ToString(), bA);
                string nomeL = p.ToLowerInvariant();
                // 1. UI (LEI): fica sem compressão e sem streaming — só mede
                bool ehSprite = ti.textureType == TextureImporterType.Sprite;
                bool ui = ti.textureType == TextureImporterType.GUI || ti.textureType == TextureImporterType.Cursor || PastasUi.Any(p.Contains) || refUi.Contains(k) || refUiTk.Contains(guid)
                          || (ehSprite && !(refSpriteMundo.Contains(k) && !refUi.Contains(k)));
                if (ui) { reg.grupo = "ui_fora"; reg.motivo = "interface (LEI feedback-ui-sem-streaming)"; continue; }
                // 2. lightmap / cubemap: Automático comprimido (o encoding do projeto decide BC6H/DXT5)
                bool lm = ti.textureType == TextureImporterType.Lightmap || ti.textureType == TextureImporterType.DirectionalLightmap || ti.textureType == TextureImporterType.Shadowmask || nomeL.Contains("lightmap-");
                bool cubo = ti.textureShape == TextureImporterShape.TextureCube;
                if (lm || cubo)
                {
                    reg.grupo = lm ? "lightmap" : "cubemap";
                    if (st.textureCompression == TextureImporterCompression.Uncompressed || ti.textureCompression == TextureImporterCompression.Uncompressed || (st.overridden && st.format != TextureImporterFormat.Automatic))
                    {
                        reg.muda = true; reg.fmtDepois = "Automático comprimido";
                        if (t != null) reg.bDepois = Bytes(t.width, t.height, 8, true, t.mipmapCount > 1);
                        if (mudar)
                        {
                            foreach (var plat in new[] { "Standalone", "WebGL" })
                            { var s = ti.GetPlatformTextureSettings(plat); s.overridden = true; s.format = TextureImporterFormat.Automatic; s.textureCompression = TextureImporterCompression.Compressed; s.crunchedCompression = false; ti.SetPlatformTextureSettings(s); }
                            ti.textureCompression = TextureImporterCompression.Compressed; ti.userData = Marca; ti.SaveAndReimport();
                        }
                    }
                    continue;
                }
                // 3. dados: nunca comprimir
                if (ti.textureType == TextureImporterType.Cookie) { reg.grupo = "dados_fora"; reg.motivo = "cookie de luz (formato Automático do Texturas)"; continue; }
                var md = MotivoDados(p, ti, t, uso);
                if (md != null) { reg.grupo = "dados_fora"; reg.motivo = md; continue; }
                // 4. tipo pela propriedade do material (ou pelo tipo do importador)
                Tipo tipo = ti.textureType == TextureImporterType.NormalMap ? Tipo.Normal : Tipo.Cor;
                if (uso != null && ti.textureType != TextureImporterType.NormalMap)
                {
                    Tipo? acc = null;
                    foreach (var (prop, _) in uso) { var tp = TipoDoSlot(prop); if (tp == Tipo.Fora) continue; acc = acc == null ? tp : Juntar(acc.Value, tp); }
                    if (acc != null) tipo = acc.Value;
                    if (tipo == Tipo.Fora) tipo = Tipo.Cor; // usada em slots diferentes: trata como cor (a regra mais conservadora: guarda RGB e alfa)
                }
                if (tipo == Tipo.Normal && ti.sRGBTexture && ti.textureType != TextureImporterType.NormalMap) { reg.grupo = "dados_fora"; reg.motivo = "normal gravada em sRGB (já é lida assim; trocar mudaria o visual)"; continue; }
                bool legivel = tipo == Tipo.Cor && ti.sRGBTexture && Tem(Path.GetFileNameWithoutExtension(p), Legivel);
                bool perto = Perto(p);
                reg.grupo = legivel ? "placas" : perto ? "avatar" : refTerreno.Contains(guid) ? "terreno" : ehSprite ? "sprites_mundo" : "mundo";
                // 5. formato
                TextureImporterFormat novo; bool semAlfa = false;
                if (tipo == Tipo.Normal) novo = TextureImporterFormat.BC5;
                                else if (legivel) novo = TextureImporterFormat.BC7;
                else
                {
                    bool alfa = ti.alphaSource != TextureImporterAlphaSource.None && ti.DoesSourceTextureHaveAlpha();
                    if (alfa && t != null)
                    {
                        // alfa REAL: lê a textura (uma por vez); todo pixel ≥ 254 = alfa só no arquivo, sem uso → DXT1
                        var l = Ler(t, t.width, t.height, ti.sRGBTexture); alfa = AlfaReal(l); Object.DestroyImmediate(l);
                        semAlfa = !alfa;
                    }
                    novo = alfa ? TextureImporterFormat.DXT5 : TextureImporterFormat.DXT1;
                    if (perto && t != null && mudar)
                    {
                        // BC7 onde o DXT mancha: compara com a FONTE (png/jpg) no tamanho importado
                        var ext = Path.GetExtension(p).ToLowerInvariant();
                        if (ext == ".png" || ext == ".jpg" || ext == ".jpeg")
                        {
                            var fonte = new Texture2D(2, 2, TextureFormat.RGBA32, false, !ti.sRGBTexture);
                            if (fonte.LoadImage(File.ReadAllBytes(p)))
                            {
                                var l = Ler(fonte, t.width, t.height, ti.sRGBTexture);
                                if (Mancha(l, ti.sRGBTexture, alfa)) novo = TextureImporterFormat.BC7;
                                Object.DestroyImmediate(l);
                            }
                            Object.DestroyImmediate(fonte);
                        }
                    }
                }
                bool troca = novo != fmtA || semAlfa || st.textureCompression == TextureImporterCompression.Uncompressed || st.crunchedCompression;
                if (t != null) reg.bDepois = troca ? Bytes(t.width, t.height, BitsImp(novo), true, t.mipmapCount > 1) : bA;
                reg.fmtDepois = troca ? novo.ToString() + (semAlfa ? " (alfa do arquivo sem uso)" : "") : reg.fmtAntes;
                reg.tipo = tipo.ToString(); reg.muda = troca;
                if (troca) pendentes.Add((ti, novo, semAlfa));
                if (++n % Lote == 0) { Gravar(); AssetDatabase.SaveAssets(); Liberar(); }
            }
            Gravar(); AssetDatabase.SaveAssets(); Liberar();
        }

        // ================= C. texturas .asset (geradas) =================

        static void Geradas(List<string> lista)
        {
            bool android = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;
            int n = 0;
            foreach (var p in lista)
            {
                if (AssetDatabase.GetMainAssetTypeAtPath(p) != typeof(Texture2D)) continue;
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (t == null) continue;
                var k = Chave(t) ?? p;
                var reg = Registrar(k, p, t.name, Perto(p) ? "avatar" : "mundo", "asset", t.width, t.height, t.format.ToString(), BytesAtual(t));
                if (p.StartsWith("Assets/PipaVerse/AvatarProprio/")) { reg.motivo = "avatar: já tratado pelo TexturasAvatar (512 DXT/BC5)"; continue; }
                if (PastasUi.Any(p.Contains)) { reg.grupo = "ui_fora"; reg.motivo = "interface (LEI)"; continue; }
                string md = t.isReadable ? "Read/Write ligado (lida na CPU)" : t.filterMode == FilterMode.Point ? "filtro Point (lookup)" : FormatoDeDados(t.format) ? "formato de dados " + t.format
                          : Tem(t.name + " " + p, NomeDados) ? "nome de dado (VAT/LUT/ruído/posição)" : null;
                if (md != null) { reg.grupo = "dados_fora"; reg.motivo = md; continue; }
                var (bits, bloco) = Bits(t.format);
                if (bloco) continue;                      // já comprimida
                if (android) { reg.motivo = "Android: .asset fica para o TexturasAvatar(android)"; continue; }
                bool linear = !UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(t.graphicsFormat);
                bool normal = Tem(t.name, new[] { "normal", "_n_", "bump" }) && linear;
                var l = Ler(t, t.width, t.height, !linear);
                bool alfa = AlfaReal(l);
                bool legivel = !linear && Tem(t.name, Legivel);
                var fmt = normal ? TextureFormat.BC5 : legivel ? TextureFormat.BC7 : alfa ? TextureFormat.DXT5 : TextureFormat.DXT1;
                if (!normal && !legivel && Perto(p) && Mancha(l, !linear, alfa)) fmt = TextureFormat.BC7;
                if (legivel) reg.grupo = "placas";
                reg.fmtDepois = fmt.ToString(); reg.muda = true; reg.bDepois = Bytes(t.width, t.height, fmt == TextureFormat.DXT1 ? 4 : 8, true, t.mipmapCount > 1);
                if (mudar && t.width % 4 == 0 && t.height % 4 == 0)
                {
                    var nova = new Texture2D(t.width, t.height, TextureFormat.RGBA32, t.mipmapCount > 1, linear) { name = t.name, wrapMode = t.wrapMode, filterMode = t.filterMode, anisoLevel = t.anisoLevel };
                    nova.SetPixels32(l.GetPixels32()); nova.Apply(true, false);
                    EditorUtility.CompressTexture(nova, fmt, TextureCompressionQuality.Best);
                    EditorUtility.CopySerialized(nova, t);
                    Object.DestroyImmediate(nova);
                    using (var so = new SerializedObject(t)) { var pr = so.FindProperty("m_StreamingMipmaps"); if (pr != null) pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                    EditorUtility.SetDirty(t);
                }
                else if (mudar) { reg.muda = false; reg.fmtDepois = reg.fmtAntes; reg.bDepois = reg.bAntes; reg.motivo = "lado não múltiplo de 4 (bloco exige)"; }
                Object.DestroyImmediate(l);
                if (++n % Lote == 0) { AssetDatabase.SaveAssets(); Liberar(); }
            }
            AssetDatabase.SaveAssets(); Liberar();
        }

        // ================= rodada =================

        static void Rodar(bool aplicar)
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Web] imagens: saia do Play antes"); return; }
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty && !Application.isBatchMode)
                { Debug.LogError("[Web] imagens: há cena aberta com mudança não salva — salve ou descarte antes"); return; }
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            mudar = aplicar; regs = new Dictionary<string, Reg>(); texCopia = new Dictionary<string, string>(); matCopia = new Dictionary<string, string>();
            modCopia = new Dictionary<string, string>(); usoPorGlb = new Dictionary<string, Dictionary<string, Tipo>>(); refUi = new HashSet<string>(); refSpriteMundo = new HashSet<string>();
            novas = trocasRend = trocasCampo = modRecusados = 0;
            porHash = new Dictionary<string, string>(); unicasPorNome = null; lidas = dedupes = unicas = 0;
            if (mudar) { Directory.CreateDirectory(PT); Directory.CreateDirectory(PM); Directory.CreateDirectory(PP); }

            // 1. cenas da build e raízes de runtime (mesma coleta do WebMalhasLegiveis.cs:237-253)
            var cenas = EditorBuildSettings.scenes.Where(c => c.enabled && File.Exists(c.path)).Select(c => c.path).ToList();
            var raizes = new HashSet<string>();
            var aa = AddressableAssetSettingsDefaultObject.Settings;
            if (aa != null)
                foreach (var g in aa.groups)
                {
                    if (g == null) continue;
                    // 06/11/2026 (agente UU): os grupos de LAYOUT do WebSetoresCenas (assets usados por mais de uma cena, postos explícitos só para
                    // não duplicar nos bundles) não são carregados por código (nenhum LoadAssetAsync no jogo): só as cenas deles contam
                    bool soLayout = g.Name == "CidadeCompartilhado" || g.Name == "SetoresCompartilhados";
                    foreach (var e in g.entries)
                    {
                        var p = e.AssetPath; if (string.IsNullOrEmpty(p)) continue;
                        if (AssetDatabase.IsValidFolder(p)) { foreach (var q in AssetDatabase.FindAssets("", new[] { p }).Select(AssetDatabase.GUIDToAssetPath)) if (q.EndsWith(".unity")) cenas.Add(q); else if (!AssetDatabase.IsValidFolder(q) && !soLayout) raizes.Add(q); }
                        else if (p.EndsWith(".unity")) cenas.Add(p); else if (!soLayout) raizes.Add(p);
                    }
                }
            aa = null;
            cenas = WebTexturasGpu.Filtrar(cenas.Distinct().ToList());   // 06/11 (UU): antes da divisão, sem as cenas de setor velhas
            foreach (var p in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p.Contains("/Resources/") && !p.Contains("/Editor/") && !AssetDatabase.IsValidFolder(p))) raizes.Add(p);

            // 2. cenas: renderers (glb), UI/sprites e campos de script
            foreach (var c in cenas)
            {
                var cena = EditorSceneManager.OpenScene(c, OpenSceneMode.Single);
                bool mudou = false;
                foreach (var r in cena.GetRootGameObjects())
                {
                    mudou |= TrocarRenderers(r);
                    foreach (var mb in r.GetComponentsInChildren<MonoBehaviour>(true)) if (mb != null) mudou |= TrocarCampos(mb, raizes);
                }
                if (mudou && mudar) { EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); }
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.SaveAssets(); Liberar();

            // 3. dependências de runtime (prefabs, SO, .mat com textura de glb) em lotes
            var depRun = AssetDatabase.GetDependencies(raizes.ToArray(), true).Where(p => p.StartsWith("Assets/") && !p.StartsWith(PP) && !p.StartsWith(PM) && !p.StartsWith(PT)).Distinct().ToList();
            int nPref = 0, nSo = 0, nMat = 0, lote = 0;
            foreach (var p in depRun)
            {
                if (p.EndsWith(".prefab"))
                {
                    var raiz = PrefabUtility.LoadPrefabContents(p);
                    bool mudou = TrocarRenderers(raiz);
                    foreach (var mb in raiz.GetComponentsInChildren<MonoBehaviour>(true)) if (mb != null) mudou |= TrocarCampos(mb, null);
                    if (mudou && mudar) { PrefabUtility.SaveAsPrefabAsset(raiz, p); nPref++; }
                    PrefabUtility.UnloadPrefabContents(raiz);
                }
                else if (p.EndsWith(".mat"))
                {
                    var txt = File.ReadAllText(p); if (!ReGuid.Matches(txt).Cast<Match>().Any(m => EhGltf(AssetDatabase.GUIDToAssetPath(m.Groups[1].Value)))) continue;
                    var m0 = AssetDatabase.LoadAssetAtPath<Material>(p); if (m0 == null) continue;
                    bool mudou = false;
                    foreach (var prop in m0.GetTexturePropertyNames())
                    {
                        var t = m0.GetTexture(prop) as Texture2D;
                        if (t == null || !EhGltf(AssetDatabase.GetAssetPath(t))) continue;
                        var cpy = Tex(t, m0); if (cpy != null && mudar) { m0.SetTexture(prop, cpy); mudou = true; }
                    }
                    if (mudou) { EditorUtility.SetDirty(m0); nMat++; }
                }
                else if (p.EndsWith(".asset") && typeof(ScriptableObject).IsAssignableFrom(AssetDatabase.GetMainAssetTypeAtPath(p) ?? typeof(Object)))
                {
                    var so = AssetDatabase.LoadMainAssetAtPath(p);
                    if (TrocarCampos(so, null) && mudar) { EditorUtility.SetDirty(so); nSo++; }
                }
                else continue;
                if (++lote % 64 == 0) { AssetDatabase.SaveAssets(); Liberar(); }
            }
            AssetDatabase.SaveAssets(); Liberar();

            // 4. tudo o que vai na build (depois das trocas): texturas do importador e .asset
            var dep = AssetDatabase.GetDependencies(cenas.Concat(raizes).ToArray(), true).Where(p => p.StartsWith("Assets/")).Distinct().ToList();
            var usoMat = UsoMat(dep.Where(p => p.EndsWith(".mat")));
            var refTerreno = new HashSet<string>();
            foreach (var p in dep.Where(p => p.EndsWith(".terrainlayer"))) foreach (Match m in ReGuid.Matches(File.ReadAllText(p))) refTerreno.Add(m.Groups[1].Value);
            var refUiTk = new HashSet<string>();
            var uiTk = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && (p.EndsWith(".uxml") || p.EndsWith(".uss") || p.EndsWith(".tss"))).ToArray();
            foreach (var p in AssetDatabase.GetDependencies(uiTk, true)) refUiTk.Add(AssetDatabase.AssetPathToGUID(p));
            int nTerreno = dep.Count(p => AssetDatabase.GetMainAssetTypeAtPath(p) == typeof(TerrainData));
            Importador(dep.Where(p => !p.EndsWith(".asset") && !EhGltf(p) && !p.StartsWith(PT) && AssetImporter.GetAtPath(p) is TextureImporter).ToList(), usoMat, refTerreno, refUiTk);
            Geradas(dep.Where(p => p.EndsWith(".asset")).ToList());

            // 5. relatório por grupo
            var lista = regs.Values.ToList();
            var sb = new StringBuilder();
            sb.AppendLine($"imagens da build {(mudar ? "COMPRIMIDAS" : "(só medição)")} em {relogio.Elapsed.TotalSeconds:F0} s — cenas {cenas.Count}, raízes de runtime {raizes.Count}, TerrainData {nTerreno} (alphamaps: dados, ficam)");
            long a = lista.Sum(r => r.bAntes), d = lista.Sum(r => r.bDepois);
            sb.AppendLine($"total: {lista.Count} texturas, {a / 1048576f:F1} MB -> {d / 1048576f:F1} MB (economia {(a - d) / 1048576f:F1} MB); mudam {lista.Count(r => r.muda)}");
            sb.AppendLine($"glb: novas cópias {novas}, materiais-cópia {matCopia.Values.Count(v => v.Length > 1)}, prefabs-cópia {modCopia.Values.Count(v => v != "")} (recusados por malha diferente {modRecusados}), renderers {trocasRend}, campos {trocasCampo}, .mat {nMat}, prefabs {nPref}, SO {nSo}");
            sb.AppendLine($"dedupe (06/11, UU): imagens de glb lidas {lidas}; cópias idênticas apontadas para uma só {dedupes}; apontadas para textura única existente {unicas}; cópias únicas {porHash.Values.Distinct().Count(v => v.StartsWith(PT))}");
            sb.AppendLine("grupo | qtd | mudam | MB antes | MB depois");
            foreach (var g in lista.GroupBy(r => r.grupo).OrderByDescending(g => g.Sum(r => r.bAntes)))
                sb.AppendLine($"  {g.Key} | {g.Count()} | {g.Count(r => r.muda)} | {g.Sum(r => r.bAntes) / 1048576f:F1} | {g.Sum(r => r.bDepois) / 1048576f:F1}");
            sb.AppendLine("por formato (só as que mudam):");
            foreach (var g in lista.Where(r => r.muda).GroupBy(r => r.grupo + ": " + r.fmtAntes + " -> " + r.fmtDepois).OrderByDescending(g => g.Sum(r => r.bAntes - r.bDepois)).Take(40))
                sb.AppendLine($"  {g.Key}: {g.Count()}, {g.Sum(r => r.bAntes) / 1048576f:F1} -> {g.Sum(r => r.bDepois) / 1048576f:F1} MB");
            sb.AppendLine("fora (sem compressão), por motivo:");
            foreach (var g in lista.Where(r => r.grupo.EndsWith("_fora")).GroupBy(r => r.grupo + " — " + Regex.Replace(r.motivo ?? "", @"\(.*\)$", "").Trim()).OrderByDescending(g => g.Sum(r => r.bAntes)))
                sb.AppendLine($"  {g.Key}: {g.Count()} texturas, {g.Sum(r => r.bAntes) / 1048576f:F1} MB");
            File.WriteAllText(Rel + "relatorio_imagens_gltf.txt", sb.ToString());
            var sl = new StringBuilder("grupo\tcaminho\ttextura\ttipo\tantes\tdepois\tMB_antes\tMB_depois\tusos\tmotivo\n");
            foreach (var r in lista.OrderBy(r => r.grupo).ThenByDescending(r => r.bAntes))
                sl.AppendLine($"{r.grupo}\t{r.caminho}\t{r.nome}\t{r.tipo}\t{r.w}x{r.h} {r.fmtAntes}\t{r.wd}x{r.hd} {r.fmtDepois}\t{r.bAntes / 1048576f:F2}\t{r.bDepois / 1048576f:F2}\t{r.usos}\t{r.motivo}");
            File.WriteAllText(Rel + "lista_imagens_gltf.txt", sl.ToString());
            Debug.Log("[Web] " + sb.ToString().Split('\n')[1]);
            regs = null; texCopia = matCopia = modCopia = null; porHash = null; unicasPorNome = null; usoPorGlb = null; refUi = refSpriteMundo = null; Liberar();
        }
    }
}
#endif
