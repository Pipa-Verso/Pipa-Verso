#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using PipaVerse.AvatarProprio;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Web
{
    /// <summary>
    /// Versão Web (26–27/10/2026, Eduardo: "rodar em qualquer computador e na web… usando apenas 2 GB de RAM"). Roda SÓ na cópia
    /// PipaVerse-Web; o projeto do Windows não é tocado. Ordem: Configurar → Texturas → TexturasAvatar → Animacoes → Audio →
    /// Malhas → Compilar. Cada passo grava o relatório em tools/web/relatorio_*.txt.
    /// </summary>
    public static class WebOtimizar
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        static readonly string[] NaoReduzir = { "Multidao", "VAT", "Vat", "LUT", "Lut", "Fonte", "Font", "TextMesh Pro", "Cursor" };
        // 27/10/2026 (plano do Eduardo, pilar 1): interface/logo/telas/céu/fotos 2048 (intactas), cenário e personagens 1024
        static readonly string[] Max2048 = { "Resources/Mapa", "Resources/TelaInicial", "Resources/Prologo", "/UI/", "Hall/Fotos", "Fotos", "Interface", "Icones", "Logo", "logo", "Ceu", "ceu", "Sky", "sky" };

        static void Log(string arq, string txt) { File.WriteAllText(Rel + arq, txt); Debug.Log("[Web] " + txt.Split('\n')[0]); }

        static int Limite(string p) => NaoReduzir.Any(p.Contains) || Max2048.Any(p.Contains) ? 2048 : 1024;

        /// <summary>Todas as texturas do importador: na Web até 1024 (cenário/personagem) / 2048 (interface, céu, fotos); DXT1/DXT5/BC5 puros, SEM Crunch (manchas), sem streaming.</summary>
        [MenuItem("Pipa Verse/Web/1 Texturas")]
        public static void Texturas()
        {
            int n = 0;
            var caminhos = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.EndsWith(".asset")).Distinct().ToList();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var p in caminhos)
                {
                    if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                    // 05/11/2026 (agente O): formato já escolhido por tipo pelo WebImagensGltf (alfa real, BC7 legível, BC5) — não desfazer
                    if (!string.IsNullOrEmpty(ti.userData) && ti.userData.Contains(WebImagensGltf.Marca)) continue;
                    int lim = Limite(p);
                    bool ui = ti.textureType == TextureImporterType.Sprite || ti.textureType == TextureImporterType.GUI;
                    bool especial = ti.textureType == TextureImporterType.Lightmap || ti.textureType == TextureImporterType.Cookie;
                    // canal único = mapa de dados (ex.: lago_distancia, distância à água em 16 bits lida por pixel): fica como no original (R16)
                    if (ti.textureType == TextureImporterType.SingleChannel) continue;
                    bool canal = false;
                    bool normal = ti.textureType == TextureImporterType.NormalMap, alfa = ti.DoesSourceTextureHaveAlpha();
                    int max = Mathf.Min(lim, ti.maxTextureSize > 0 ? ti.maxTextureSize : lim);
                    // 06/11/2026 (agente UU): streaming de mip SÓ no cenário (WebStreamingMip.Quer); interface/personagens/dados sem streaming
                    bool querStream = !ui && ti.streamingMipmaps;   // o WebStreamingMip (depois da divisão) decide o resto, pelos bundles
                    bool muda = ti.streamingMipmaps != querStream;
                    // compressão em blocos exige lado múltiplo de 4 (lago_distancia 947 px ficava RGB24): leva à potência de 2 mais próxima
                    ti.GetSourceTextureWidthAndHeight(out int lw, out int lh);
                    if (!ui && (lw % 4 != 0 || lh % 4 != 0) && ti.npotScale == TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.ToNearest; muda = true; }
                    // 28/10/2026: as mesmas resoluções nas três versões otimizadas; Windows e Web em DXT/BC5, Android (celular) em ASTC
                    foreach (var (plat, fmt) in new[] {
                        ("Standalone", canal ? TextureImporterFormat.BC4 : normal ? TextureImporterFormat.BC5 : alfa ? TextureImporterFormat.DXT5 : TextureImporterFormat.DXT1),
                        ("WebGL", canal ? TextureImporterFormat.BC4 : normal ? TextureImporterFormat.BC5 : alfa ? TextureImporterFormat.DXT5 : TextureImporterFormat.DXT1),
                        ("Android", canal ? TextureImporterFormat.EAC_R : normal ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6) })
                    {
                        var w = ti.GetPlatformTextureSettings(plat);
                        var novo = new TextureImporterPlatformSettings
                        {
                            name = plat, overridden = true, maxTextureSize = max,
                            // LEI (feedback-ui-sem-streaming): interface sem compressão nem streaming
                            format = ui || especial ? TextureImporterFormat.Automatic : fmt, textureCompression = ui ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed,
                            compressionQuality = 100, crunchedCompression = false, resizeAlgorithm = TextureResizeAlgorithm.Mitchell
                        };
                        if (!w.overridden || w.maxTextureSize != novo.maxTextureSize || w.format != novo.format || w.crunchedCompression) { ti.SetPlatformTextureSettings(novo); muda = true; }
                    }
                    if (!muda) continue;
                    ti.streamingMipmaps = querStream;
                    ti.SaveAndReimport(); n++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Log("relatorio_texturas.txt", $"texturas ajustadas (Windows DXT, Android ASTC, Web DXT): {n} de {caminhos.Count}");
        }

        /// <summary>
        /// Texturas .asset do catálogo próprio (roupa, cabelo, corpo; 2048 BC7): 512 na Web (plano do Eduardo, 27/10/2026), cor em
        /// DXT1/DXT5 e normal em BC5. Sem cópia de CPU (o tingimento lê pela GPU). As malhas e os dois catálogos ficam como estão.
        /// </summary>
        [MenuItem("Pipa Verse/Web/2 Texturas do avatar")]
        public static void TexturasAvatar() => TexturasAvatar(false);

        /// <summary>Android (28/10/2026): as mesmas texturas do avatar em ASTC (celular não lê DXT). Rodar com os originais recopiados.</summary>
        public static void TexturasAvatarAndroid() => TexturasAvatar(true);

        static void TexturasAvatar(bool android)
        {
            const int Alvo = 512;
            long antes = 0, depois = 0; int n = 0;
            var lista = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/AvatarProprio" })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".asset")).Distinct().ToList();
            foreach (var p in lista)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (t == null) continue;
                antes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
                bool normal = t.format == TextureFormat.BC5 || p.Contains("Normal") || p.Contains("normal");
                bool jaAstc = t.format == TextureFormat.ASTC_4x4 || t.format == TextureFormat.ASTC_6x6;
                if (Mathf.Max(t.width, t.height) > Alvo || t.format == TextureFormat.BC7 || t.format == TextureFormat.RGBA32 || (android && !jaAstc && Mathf.Max(t.width, t.height) > 4) || (!android && jaAstc))
                {
                    bool linear = GraphicsFormatLinear(t);
                    float s = Mathf.Min(1f, (float)Alvo / Mathf.Max(t.width, t.height));
                    int w = Mathf.Max(4, Mathf.RoundToInt(t.width * s)), h = Mathf.Max(4, Mathf.RoundToInt(t.height * s));
                    var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                    Graphics.Blit(t, rt);
                    var ant = RenderTexture.active; RenderTexture.active = rt;
                    var nova = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { name = t.name, wrapMode = t.wrapMode, filterMode = t.filterMode, anisoLevel = t.anisoLevel };
                    nova.ReadPixels(new Rect(0, 0, w, h), 0, 0); nova.Apply(true, false);
                    RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
                    bool alfa = t.format == TextureFormat.BC7 || t.format == TextureFormat.DXT5 || t.format == TextureFormat.RGBA32;
                    var fmtT = android ? (normal ? TextureFormat.ASTC_4x4 : TextureFormat.ASTC_6x6) : normal ? TextureFormat.BC5 : alfa ? TextureFormat.DXT5 : TextureFormat.DXT1;
                    EditorUtility.CompressTexture(nova, fmtT, TextureCompressionQuality.Best);
                    EditorUtility.CopySerialized(nova, t);
                    Object.DestroyImmediate(nova);
                    n++;
                }
                using (var so = new SerializedObject(t))
                {
                    var prLeg = so.FindProperty("m_IsReadable"); if (prLeg != null) prLeg.boolValue = false;
                    var prStr = so.FindProperty("m_StreamingMipmaps"); if (prStr != null) prStr.boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(t);
                depois += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
                if (n % 50 == 0) { AssetDatabase.SaveAssets(); Resources.UnloadUnusedAssets(); EditorUtility.UnloadUnusedAssetsImmediate(); }
            }
            AssetDatabase.SaveAssets();
            Log("relatorio_texturas_avatar.txt", $"texturas .asset do avatar a {Alvo} ({(android ? "ASTC, Android" : "DXT/BC5")}): {n} de {lista.Count}; memória {antes / 1048576f:F0} MB -> {depois / 1048576f:F0} MB");
        }

        static void UnificarCatalogoAvatar()
        {
            var alta = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset");
            if (alta == null) return;
            var idsCorpoBase = new HashSet<string> { MontadorAvatar.IdMasculino, MontadorAvatar.IdBaseFeminina };
            var malhasCorpoBase = new HashSet<Mesh>();
            int pecasTrocadas = 0;

            foreach (var e in alta.entradas)
            {
                var pa = AssetDatabase.LoadAssetAtPath<PecaAvatar>("Assets/PipaVerse/Resources/" + e.caminho + ".asset");
                if (pa == null) continue;
                if (idsCorpoBase.Contains(e.id))
                {
                    foreach (var pt in pa.partes.Concat(pa.partesMasculino))
                        if (pt.malha != null) malhasCorpoBase.Add(pt.malha);
                    continue;
                }
                var camBaixo = "Assets/PipaVerse/Resources/" + e.caminho.Replace("AvatarProprio/Pecas/", "AvatarProprio/Baixo/Pecas/") + ".asset";
                var pb = AssetDatabase.LoadAssetAtPath<PecaAvatar>(camBaixo);
                if (pb == null) continue;
                bool mudou = false;
                for (int k = 0; k < pa.partes.Count && k < pb.partes.Count; k++)
                {
                    if (pb.partes[k].malha != null && pa.partes[k].malha != pb.partes[k].malha)
                    {
                        var pt = pa.partes[k]; pt.malha = pb.partes[k].malha; pa.partes[k] = pt; mudou = true;
                    }
                }
                for (int k = 0; k < pa.partesMasculino.Count && k < pb.partesMasculino.Count; k++)
                {
                    if (pb.partesMasculino[k].malha != null && pa.partesMasculino[k].malha != pb.partesMasculino[k].malha)
                    {
                        var pt = pa.partesMasculino[k]; pt.malha = pb.partesMasculino[k].malha; pa.partesMasculino[k] = pt; mudou = true;
                    }
                }
                if (mudou) { EditorUtility.SetDirty(pa); pecasTrocadas++; }
            }

            // Desliga m_IsReadable em todas as malhas de roupa/cabelo (mantém legíveis apenas as malhas de corpo base)
            var todasMalhasAvatar = AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/PipaVerse/AvatarProprio" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToList();
            foreach (var mp in todasMalhasAvatar)
            {
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
                if (m == null) continue;
                bool precisaLegivel = malhasCorpoBase.Contains(m);
                using (var so = new SerializedObject(m))
                {
                    var pr = so.FindProperty("m_IsReadable");
                    if (pr != null && pr.boolValue != precisaLegivel)
                    {
                        pr.boolValue = precisaLegivel;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(m);
                    }
                }
            }

            // Remove a pasta duplicada Resources/AvatarProprio/Baixo (CatalogoAvatar.Carregar(true) cai automaticamente no principal)
            if (AssetDatabase.IsValidFolder("Assets/PipaVerse/Resources/AvatarProprio/Baixo"))
            {
                AssetDatabase.DeleteAsset("Assets/PipaVerse/Resources/AvatarProprio/Baixo");
            }
            if (AssetDatabase.IsValidFolder("Assets/PipaVerse/AvatarProprio/Baixo/Texturas"))
            {
                AssetDatabase.DeleteAsset("Assets/PipaVerse/AvatarProprio/Baixo/Texturas");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Web] catálogo do avatar unificado: {pecasTrocadas} peças apontadas para malhas leves; malhas de corpo base legíveis: {malhasCorpoBase.Count}");
        }

        /// <summary>
        /// Texturas embutidas nos .glb (27/10/2026): o glTFast as importa SEM compressão (carro a 1024 = 43 MB). Cada material de .glb
        /// usado na cena ou num prefab de Resources ganha uma cópia em Assets/WebGerado/MatGlb com as mesmas texturas em DXT (cor em
        /// sRGB, dados — normal, metal/rugosidade, oclusão — em linear, com a MESMA codificação de antes: o shader lê igual).
        /// </summary>
        [MenuItem("Pipa Verse/Web/2c Texturas dos glb")]
        public static void GlbCompr()
        {
            const string PT = "Assets/WebGerado/TexGlb", PM = "Assets/WebGerado/MatGlb";
            Directory.CreateDirectory(PT); Directory.CreateDirectory(PM);
            var mats = new Dictionary<Material, Material>(); var texs = new Dictionary<Texture, Texture2D>();
            int trocas = 0;
            Texture2D Tex(Texture t, bool cor)
            {
                if (texs.TryGetValue(t, out var pronta)) return pronta;
                string arq = $"{PT}/{AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(t))}_{Limpo(t.name)}_{t.GetInstanceID() & 0xffff:x4}.png";
                if (!File.Exists(arq))
                {
                    int w = Mathf.Min(t.width, 1024), h = Mathf.Max(1, Mathf.RoundToInt(t.height * (float)w / t.width));
                    var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, cor ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
                    Graphics.Blit(t, rt);
                    var ant = RenderTexture.active; RenderTexture.active = rt;
                    var leitura = new Texture2D(w, h, TextureFormat.RGBA32, false, !cor);
                    leitura.ReadPixels(new Rect(0, 0, w, h), 0, 0); leitura.Apply();
                    RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
                    File.WriteAllBytes(arq, leitura.EncodeToPNG());
                    Object.DestroyImmediate(leitura);
                    AssetDatabase.ImportAsset(arq);
                    var ti = (TextureImporter)AssetImporter.GetAtPath(arq);
                    ti.sRGBTexture = cor; ti.mipmapEnabled = true; ti.isReadable = false;
                    ti.wrapMode = t.wrapMode; ti.filterMode = t.filterMode; ti.maxTextureSize = 1024;
                    ti.streamingMipmaps = WebStreamingMip.Quer(AssetDatabase.GetAssetPath(t), ti);   // 06/11 (UU): o .glb de origem decide
                    bool alfa = ti.DoesSourceTextureHaveAlpha();
                    foreach (var (plat, fmt) in new[] { ("WebGL", alfa ? TextureImporterFormat.DXT5 : TextureImporterFormat.DXT1), ("Standalone", alfa ? TextureImporterFormat.DXT5 : TextureImporterFormat.DXT1), ("Android", TextureImporterFormat.ASTC_6x6) })
                        ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = plat, overridden = true, maxTextureSize = 1024, format = fmt, textureCompression = TextureImporterCompression.Compressed, compressionQuality = 100, crunchedCompression = false });
                    ti.SaveAndReimport();
                }
                return texs[t] = AssetDatabase.LoadAssetAtPath<Texture2D>(arq);
            }
            Material Mat(Material m)
            {
                if (m == null || !AssetDatabase.GetAssetPath(m).EndsWith(".glb")) return m;
                if (mats.TryGetValue(m, out var pronto)) return pronto;
                string arq = $"{PM}/{AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m))}_{Limpo(m.name)}.mat";
                var n = AssetDatabase.LoadAssetAtPath<Material>(arq);
                if (n == null)
                {
                    n = new Material(m) { name = m.name };
                // T31 (23/11/2026): material de .glb importado com o shader Built-In do glTFast não é desenhado pelo URP (só a sombra):
                // a cópia usa o Shader Graph URP do glTFast, o mesmo das outras cópias.
                if (n.shader != null && n.shader.name.StartsWith("glTF/") && !n.shader.name.Contains("shadergraph") &&
                    AssetDatabase.GetAssetPath(n.shader).Contains("/Built-In/"))
                    n.shader = AssetDatabase.LoadAssetAtPath<Shader>(
                        "Packages/com.unity.cloud.gltfast/Runtime/Shader/glTF-pbrMetallicRoughness.shadergraph");
                    foreach (var prop in m.GetTexturePropertyNames())
                    {
                        var t = m.GetTexture(prop);
                        if (t == null || !AssetDatabase.GetAssetPath(t).EndsWith(".glb")) continue;
                        bool cor = prop.Contains("Base") || prop.Contains("Main") || prop.Contains("Emiss") || prop == "baseColorTexture" || prop == "emissiveTexture";
                        n.SetTexture(prop, Tex(t, cor));
                    }
                    AssetDatabase.CreateAsset(n, arq);
                }
                return mats[m] = n;
            }
            bool TrocarEm(GameObject raiz)
            {
                bool mudou = false;
                foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = r.sharedMaterials; bool aqui = false;
                    for (int i = 0; i < ms.Length; i++) { var n = Mat(ms[i]); if (n != ms[i]) { ms[i] = n; aqui = true; } }
                    if (aqui) { r.sharedMaterials = ms; mudou = true; trocas++; }
                }
                return mudou;
            }
            var cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
            foreach (var r in cena.GetRootGameObjects()) TrocarEm(r);
            EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
            int pref = 0;
            foreach (var p in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(x => x.Contains("/Resources/")))
            {
                var raiz = PrefabUtility.LoadPrefabContents(p);
                if (TrocarEm(raiz)) { PrefabUtility.SaveAsPrefabAsset(raiz, p); pref++; }
                PrefabUtility.UnloadPrefabContents(raiz);
            }
            AssetDatabase.SaveAssets();
            Log("relatorio_glb.txt", $"materiais de .glb trocados por cópia com textura DXT: {mats.Count} materiais, {texs.Count} texturas, {trocas} renderizadores, {pref} prefabs de Resources");
        }

        static string Limpo(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Length > 50 ? s.Substring(0, 50) : s; }

        static bool GraphicsFormatLinear(Texture2D t) => !UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(t.graphicsFormat);

        /// <summary>Comprime os clipes de animação dos animais (Onça e cachorros: 75 MB -> ~6 MB).</summary>
        [MenuItem("Pipa Verse/Web/2b Animacoes de animais")]
        public static void Animacoes()
        {
            int n = 0;
            var pastas = new[] { "Assets/PipaVerse/Animais", "Assets/Bublisher" };
            var existentes = pastas.Where(AssetDatabase.IsValidFolder).ToArray();
            if (existentes.Length == 0) return;
            foreach (var g in AssetDatabase.FindAssets("t:Model", existentes))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (!(AssetImporter.GetAtPath(p) is ModelImporter mi)) continue;
                if (mi.animationCompression != ModelImporterAnimationCompression.Optimal || !mi.removeConstantScaleCurves || mi.isReadable)
                {
                    mi.isReadable = false;
                    mi.resampleCurves = true;
                    mi.removeConstantScaleCurves = true;
                    mi.animationCompression = ModelImporterAnimationCompression.Optimal;
                    mi.animationRotationError = 1.0f;
                    mi.animationPositionError = 1.0f;
                    mi.animationScaleError = 1.0f;
                    mi.SaveAndReimport();
                    n++;
                }
            }
            Debug.Log($"[Web] animações de animais comprimidas: {n}");
        }

        /// <summary>Áudio: na Web o navegador guarda o som decodificado (PCM). Mono, 22 kHz e sem pré-carga nos longos.</summary>
        [MenuItem("Pipa Verse/Web/3 Audio")]
        public static void Audio()
        {
            int n = 0;
            var lista = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToList();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var p in lista)
                {
                    if (!(AssetImporter.GetAtPath(p) is AudioImporter ai)) continue;
                    var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                    float dur = c ? c.length : 0;
                    var w = ai.GetOverrideSampleSettings("WebGL");
                    bool preload = dur <= 3f;
                    var loadType = dur > 12f ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                    if (ai.forceToMono && ai.loadInBackground && ai.ContainsSampleSettingsOverride("WebGL") && w.sampleRateOverride == 22050 && w.preloadAudioData == preload && w.loadType == loadType)
                        continue;
                    ai.forceToMono = true;
                    ai.loadInBackground = true;
                    var ss = ai.defaultSampleSettings;
                    ss.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate; ss.sampleRateOverride = 22050;
                    ss.compressionFormat = AudioCompressionFormat.AAC; ss.quality = 0.4f;
                    ss.preloadAudioData = preload;
                    ss.loadType = loadType;
                    ai.SetOverrideSampleSettings("WebGL", ss);
                    var sa = ss; sa.compressionFormat = AudioCompressionFormat.Vorbis; sa.quality = 0.5f;   // Android: Vorbis, mono, 22 kHz
                    ai.SetOverrideSampleSettings("Android", sa);
                    ai.SaveAndReimport(); n++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Log("relatorio_audio.txt", $"áudios ajustados: {n}");
        }

        /// <summary>Configurações do player Web: WebGL 2, Brotli com descompressão no navegador, memória até 2 GB, sem lote estático.</summary>
        [MenuItem("Pipa Verse/Web/5 Configurar")]
        public static void Configurar()
        {
            var alvo = NamedBuildTarget.WebGL;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetScriptingBackend(alvo, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(alvo, ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCodeGeneration(alvo, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetIl2CppCompilerConfiguration(alvo, Il2CppCompilerConfiguration.Release);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.showDiagnostics = true;
            PlayerSettings.stripUnusedMeshComponents = true;
            PlayerSettings.bakeCollisionMeshes = true;
            PlayerSettings.mipStripping = true;
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.WebGL, false);
            PlayerSettings.SetDynamicBatchingForPlatform(BuildTarget.WebGL, false);
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.runInBackground = true;
            var psObj = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            var vc = psObj.FindProperty("VertexChannelCompressionMask");
            if (vc != null) { vc.intValue = 4094; psObj.ApplyModifiedPropertiesWithoutUndo(); }
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.DXT;
            PlayerSettings.GetScriptingDefineSymbols(alvo, out var defs);
            var l = defs.ToList(); if (!l.Contains("GENIES_SDK")) l.Add("GENIES_SDK"); l.Remove("GENIES_PACOTE");
            PlayerSettings.SetScriptingDefineSymbols(alvo, l.ToArray());
            AssetDatabase.SaveAssets();
            Log("relatorio_config.txt", "configuração Web aplicada: WebGL2, IL2CPP tamanho, Brotli+fallback, memória 256→2048 MB, sem lote estático, compressão de vértices");
        }

        /// <summary>Compila para ..\PipaVerse-Web\Build\Web.</summary>
        [MenuItem("Pipa Verse/Web/6 Compilar")]
        public static void Compilar()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            var cenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var op = new BuildPlayerOptions { scenes = cenas, target = BuildTarget.WebGL, locationPathName = "Build/Web", options = BuildOptions.None };
            var r = BuildPipeline.BuildPlayer(op);
            var sb = new StringBuilder();
            sb.AppendLine($"resultado {r.summary.result}  erros {r.summary.totalErrors}  tamanho {r.summary.totalSize / 1048576f:F0} MB  tempo {r.summary.totalTime}");
            foreach (var f in r.GetFiles().OrderByDescending(f => f.size).Take(15)) sb.AppendLine($"{f.size / 1048576f:F1} MB  {f.path}");
            Log("relatorio_build.txt", sb.ToString());
            WebRelatorio.Ler();
            if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// Tudo na ordem do plano de 27/10/2026 (linha de comando: -executeMethod PipaVerse.Web.WebOtimizar.Tudo): texturas (pilar 1),
        /// cirurgia de polígonos (pilar 2), corte por camada e colisão decorativa (pilares 3 e 4), medição e build.
        /// </summary>
        /// <summary>
        /// Android (28/10/2026, Eduardo: "rodar em qualquer computador e celular Android"): ARM64, IL2CPP, Vulkan + OpenGL ES 3,
        /// Android 9 (API 28) para cima (AndroidHelper requer API 28), texturas ASTC, sem lote estático (memória do celular). APK em Build/Android.
        /// </summary>
        public static void ConfigurarAndroid()
        {
            var alvo = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(alvo, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel28;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetManagedStrippingLevel(alvo, ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCompilerConfiguration(alvo, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.Android, false);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.splitApplicationBinary = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.GetScriptingDefineSymbols(alvo, out var defs);
            var l = defs.ToList(); foreach (var d in new[] { "GENIES_SDK", "PV_OTIMIZADO" }) if (!l.Contains(d)) l.Add(d); l.Remove("GENIES_PACOTE");
            PlayerSettings.SetScriptingDefineSymbols(alvo, l.ToArray());
            AssetDatabase.SaveAssets();
            Log("relatorio_config_android.txt", "Android: ARM64, IL2CPP, Vulkan+GLES3, API 26+, ASTC, paisagem, sem lote estático, PV_OTIMIZADO");
        }

        static void Relatar(string arq, BuildReport r)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"resultado {r.summary.result}  erros {r.summary.totalErrors}  tamanho {r.summary.totalSize / 1048576f:F0} MB  tempo {r.summary.totalTime}");
            foreach (var f in r.GetFiles().OrderByDescending(f => f.size).Take(12)) sb.AppendLine($"{f.size / 1048576f:F1} MB  {f.path}");
            if (r.summary.result != BuildResult.Succeeded)
                foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) sb.AppendLine("ERRO: " + m.content.Split((char)10)[0]);
            Log(arq, sb.ToString());
            WebRelatorio.Ler();
        }

        /// <summary>
        /// 28/10/2026: o .gltf lê o .bin e as texturas de arquivos ao lado, que o Unity NÃO trata como dependência — o import que
        /// ficou quebrado (sem o .bin) fica em cache. Reimporta todos e confere que cada um virou um modelo com malha.
        /// </summary>
        public static void ReimportarGltf()
        {
            var lista = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p.EndsWith(".gltf")).ToList();
            foreach (var p in lista) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
            var ruins = lista.Where(p => { var g = AssetDatabase.LoadAssetAtPath<GameObject>(p); return g == null || (g.GetComponentsInChildren<MeshFilter>(true).Length == 0 && g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length == 0); }).ToList();
            Log("relatorio_gltf.txt", $"gltf reimportados: {lista.Count}; sem modelo/malha: {ruins.Count}" + System.Environment.NewLine + string.Join(System.Environment.NewLine, ruins));
            if (ruins.Count > 0) throw new BuildFailedException($"{ruins.Count} .gltf sem malha depois de reimportar (ver relatorio_gltf.txt)");
        }

        /// <summary>Windows otimizado: o mesmo fluxo de sempre (BuildWindows.Gerar, com a checagem da LEI) na cena otimizada. Sai em Build/Windows.</summary>
        /// <summary>
        /// 04/11/2026: na placa fraca o PcFraco corta as texturas do CENÁRIO pela metade (globalTextureMipmapLimit 1). Quem fica nítido
        /// (ignoreMipmapLimit): interface (BuildWindows.InterfaceSemLimiteDeMip), personagens (avatar, Digo, NPCs, Genies) e pipas —
        /// são vistos de perto e já vêm reduzidos (avatar 512).
        /// </summary>
        public static void SemCorteDeMip()
        {
            PipaVerse.EditorTools.BuildWindows.InterfaceSemLimiteDeMip();
            string[] perto = { "Assets/PipaVerse/AvatarProprio", "Assets/PipaVerse/Personagens", "Assets/Genies", "Assets/PipaVerse/PipasModelos",
                               "Assets/PipaVerse/PipaRealistaFonte", "Assets/PipaVerse/Resources/PipaRealista", "Assets/PipaVerse/Resources/DigoGenies",
                               "Assets/PipaVerse/Resources/DigoGenies2", "Assets/PipaVerse/Resources/AvatarProprio", "Assets/PipaVerse/Acessorios" };
            int imp = 0, ass = 0;
            foreach (var p in AssetDatabase.FindAssets("t:Texture2D", perto.Where(AssetDatabase.IsValidFolder).ToArray()).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                if (AssetImporter.GetAtPath(p) is TextureImporter ti) { if (!ti.ignoreMipmapLimit) { ti.ignoreMipmapLimit = true; ti.SaveAndReimport(); imp++; } continue; }
                if (!p.EndsWith(".asset")) continue;
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (t == null) continue;
                using (var so = new SerializedObject(t))
                {
                    var pr = so.FindProperty("m_IgnoreMipmapLimit"); if (pr == null || pr.boolValue) continue;
                    pr.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(t); ass++;
                }
            }
            AssetDatabase.SaveAssets();
            Log("relatorio_sem_corte_mip.txt", $"sem corte de mip: {imp} texturas importadas + {ass} texturas .asset (personagens, pipas, interface)");
        }

        public static void Windows()
        {
            int codigo = 0;
            // 03/11/2026: na build, log/aviso sem pilha (cada aviso repetido gravava a pilha inteira no Player.log -> travadas);
            // erro e exceção continuam com a pilha dos scripts para o diagnóstico
            PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Error, StackTraceLogType.ScriptOnly);
            PlayerSettings.SetStackTraceLogType(LogType.Exception, StackTraceLogType.ScriptOnly);
            // 06/11/2026 (agente QQ, streaming de verdade; ordem do Eduardo: "carregar 50 metros da cidade apenas no campo de visão"): a
            // ReeloCity volta a ser a do principal (a divisão de antes a esvaziou), células de 50 m com os PESADOS dentro (versão distante
            // inteira deles), uma cena Addressables por célula com o visual e os colisores, a cidade como cena Addressables
            try
            {
                WebSetoresCenas.RestaurarCena();
                ReimportarGltf(); Texturas(); TexturasAvatar(false); SemCorteDeMip(); GlbCompr(); WebMalhasIguais.Aplicar(); WebCirurgia.Aplicar(); WebCorte.Aplicar(); WebLod.Aplicar();
                WebTexturasGpu.AntesDaDivisao();   // 06/11/2026 (agente UU, combinado com o QQ): imagens dos glb (dedupe+compressão) e malhas de glb sem Read/Write, gravados na ReeloCity
                WebSetores.PESADO = int.MaxValue; WebSetores.CELULA = 50f; WebSetores.REF_DIST = 150f;   // anel longe a partir de 150 m (médio 50–150 m é o LOD do próprio modelo)
                Log("relatorio_setores_cenas_plano.txt", WebSetoresCenas.Planejar());
                WebSetores.GerarV6(false);
                var div = WebSetoresCenas.Dividir(true);
                if (div.StartsWith("ERRO")) throw new BuildFailedException("cenas de setor: " + div);
                PipaVerse.EditorTools.BuildWindows.CidadeEnderecavel = true;
                WebTexturasGpu.DepoisDaDivisao();   // 06/11/2026 (agente UU): streaming de mip em toda textura de cenário dos bundles
                WebMalhasLegiveis.Aplicar(); PipaVerse.EditorTools.BuildWindows.Gerar(); Log("relatorio_build_windows.txt", "resultado Succeeded (BuildWindows.Gerar) — ver o tamanho em Build/Windows");
            }
            catch (System.Exception e) { Log("relatorio_build_windows.txt", "resultado Failed: " + e.Message + System.Environment.NewLine + e.StackTrace); codigo = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(codigo);
        }

        /// <summary>
        /// 06/11/2026 (agente QQ): só a parte das cenas de setor + build, sobre a ReeloCity da cópia que JÁ passou pelos passos do
        /// <see cref="Windows"/> até o WebLod (gravada por eles). Para repetir a divisão sem refazer 35 min de passos anteriores.
        /// </summary>
        public static void WindowsSoSetores()
        {
            int codigo = 0;
            try
            {
                WebSetores.PESADO = int.MaxValue; WebSetores.CELULA = 50f; WebSetores.REF_DIST = 150f;
                Log("relatorio_setores_cenas_plano.txt", WebSetoresCenas.Planejar());
                WebSetores.GerarV6(false);
                var div = WebSetoresCenas.Dividir(true);
                if (div.StartsWith("ERRO")) throw new BuildFailedException("cenas de setor: " + div);
                PipaVerse.EditorTools.BuildWindows.CidadeEnderecavel = true;
                WebMalhasLegiveis.Aplicar(); PipaVerse.EditorTools.BuildWindows.Gerar(); Log("relatorio_build_windows.txt", "resultado Succeeded (BuildWindows.Gerar, só setores) — ver o tamanho em Build/Windows");
            }
            catch (System.Exception e) { Log("relatorio_build_windows.txt", "resultado Failed: " + e.Message + System.Environment.NewLine + e.StackTrace); codigo = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(codigo);
        }

        /// <summary>06/11/2026 (agente QQ): cenas de setor já geradas; só registra de novo no Addressables e faz a build.</summary>
        public static void WindowsSoBuild()
        {
            int codigo = 0;
            try
            {
                Log("relatorio_setores_registro.txt", WebSetoresCenas.RegistrarDeNovo());
                Log("relatorio_pipas.txt", "prefabs de pipa: " + WebCirurgia.SoPipas());
                PipaVerse.EditorTools.BuildWindows.CidadeEnderecavel = true;
                PipaVerse.EditorTools.BuildWindows.Gerar(); Log("relatorio_build_windows.txt", "resultado Succeeded (BuildWindows.Gerar, só registro + build)");
            }
            catch (System.Exception e) { Log("relatorio_build_windows.txt", "resultado Failed: " + e.Message + System.Environment.NewLine + e.StackTrace); codigo = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(codigo);
        }

        /// <summary>
        /// 06/11/2026 (agente QQ): só o conteúdo Addressables (registro + bundles) e a cópia para o Build/Windows já pronto — o código do
        /// jogo não muda. Corrige a build em que a ReeloCity saiu do catálogo (ver BuildWindows.CenaAbertura).
        /// </summary>
        public static void SoConteudo()
        {
            int codigo = 0;
            try
            {
                Log("relatorio_setores_registro.txt", WebSetoresCenas.RegistrarDeNovo());
                UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.BuildPlayerContent(out var res);
                if (res != null && !string.IsNullOrEmpty(res.Error)) throw new System.Exception("Addressables: " + res.Error);
                string de = "Library/com.unity.addressables/aa/Windows", para = "Build/Windows/PipaVerse_Data/StreamingAssets/aa";
                if (Directory.Exists(para)) Directory.Delete(para, true);
                foreach (var f in Directory.GetFiles(de, "*", SearchOption.AllDirectories))
                {
                    var alvo = Path.Combine(para, f.Substring(de.Length + 1)); Directory.CreateDirectory(Path.GetDirectoryName(alvo)); File.Copy(f, alvo, true);
                }
                Log("relatorio_build_windows.txt", "resultado Succeeded (só conteúdo Addressables copiado para Build/Windows)");
            }
            catch (System.Exception e) { Log("relatorio_build_windows.txt", "resultado Failed: " + e.Message + System.Environment.NewLine + e.StackTrace); codigo = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(codigo);
        }

        /// <summary>Android otimizado: texturas ASTC (avatar a partir dos originais recopiados por tools/web/sincronizar.py --avatar), áudio, APK.</summary>
        public static void Android()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            ConfigurarAndroid(); Texturas(); TexturasAvatar(true); Audio();
            Directory.CreateDirectory("Build/Android");
            var cenas = EditorBuildSettings.scenes.Where(c => c.enabled).Select(c => c.path).ToArray();
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = cenas, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, locationPathName = "Build/Android/PipaVerse.apk", options = BuildOptions.None });
            Relatar("relatorio_build_android.txt", r);
            if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        public static void Tudo() { Configurar(); Texturas(); TexturasAvatar(); Animacoes(); Audio(); GlbCompr(); WebCirurgia.Aplicar(); WebCorte.Aplicar(); WebMalhas.Medir(); Compilar(); }
    }
}
#endif
