using UnityEngine; using UnityEditor; using System.IO; using System.Text; using System.Collections.Generic; using Newtonsoft.Json.Linq;
// 17/10/2026 (lojas_rodas): passo 1 da Reelo Bikes, Reelo Skate e pista de skate aprovadas — copia FBX + texturas de
// tools/lojas_rodas/unity_export para Assets/PipaVerse/Environment/{Shops,SkateParks}/<alvo>, cria materiais URP Lit pelo JSON
// (cor, mapa de cor, normal, metal+suavidade, vidro, decalque com recorte, emissão) e remapeia os do FBX. Não mexe na cena.
public static class Script {
    const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/lojas_rodas/unity_export/";
    const string TEXD = "Assets/PipaVerse/Environment/Shops/Shared/Textures/Rodas";
    static Texture2D Tex(string arq, string modo) {
        if (string.IsNullOrEmpty(arq)) return null;
        string dst = TEXD + "/" + arq;
        if (!File.Exists(dst)) { File.Copy(ORIG + "Textures/" + arq, dst); AssetDatabase.ImportAsset(dst); }
        var ti = (TextureImporter)AssetImporter.GetAtPath(dst); bool mudou = false;
        if (modo == "normal" && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; mudou = true; }
        bool srgb = modo == "cor";
        if (modo != "normal" && ti.sRGBTexture != srgb) { ti.sRGBTexture = srgb; mudou = true; }
        if (modo == "cor" && !ti.alphaIsTransparency && arq.Contains("Pixacoes")) { ti.alphaIsTransparency = true; mudou = true; }
        if (ti.maxTextureSize != 1024) { ti.maxTextureSize = 1024; mudou = true; }
        if (ti.streamingMipmaps != true) { ti.streamingMipmaps = true; mudou = true; }
        if (mudou) ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
    }
    static Color Cor(JToken c) => c == null ? Color.white : new Color((float)c[0], (float)c[1], (float)c[2], 1f).gamma;   // Blender guarda linear
    static string S(JToken m, string k) => m[k] != null && m[k].Type != JTokenType.Null ? (string)m[k] : null;

    public static string Run() {
        if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
        var sb = new StringBuilder();
        Directory.CreateDirectory(TEXD); AssetDatabase.Refresh();
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var alvo in new[] { "ReeloBikes", "ReeloSkate", "ReeloBikes_Centro", "ReeloSkate_Centro", "PISTA_SkateReelo" }) {
            var J = JObject.Parse(File.ReadAllText(ORIG + alvo + ".json"));
            bool pista = (bool)J["pista"];
            string L = (pista ? "Assets/PipaVerse/Environment/SkateParks/" : "Assets/PipaVerse/Environment/Shops/") + alvo;
            foreach (var s in new[] { "", "/Models", "/Materials", "/Prefabs" }) Directory.CreateDirectory(L + s);
            string fbx = L + "/Models/" + (string)J["fbx"];
            File.Copy(ORIG + (string)J["fbx"], fbx, true);
            AssetDatabase.Refresh();
            var mats = new Dictionary<string, Material>();
            foreach (var m in J["materiais"]) {
                string nome = (string)m["nome"], tipo = S(m, "tipo") ?? "liso";
                string arqMat = nome.Replace("/", "_").Replace(":", "_");
                string cam = L + "/Materials/" + arqMat + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(cam);
                if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, cam); }
                mat.shader = lit;
                foreach (var k in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_EMISSION", "_SURFACE_TYPE_TRANSPARENT", "_ALPHATEST_ON" }) mat.DisableKeyword(k);
                mat.SetFloat("_Surface", 0); mat.SetOverrideTag("RenderType", "Opaque"); mat.renderQueue = -1; mat.SetFloat("_ZWrite", 1);
                mat.SetFloat("_SrcBlend", 1); mat.SetFloat("_DstBlend", 0); mat.SetFloat("_AlphaClip", 0); mat.SetFloat("_Cull", 2);
                var cor = Cor(m["cor"]);
                mat.SetColor("_BaseColor", cor);
                var tCor = Tex(S(m, "tex_cor"), "cor"); var tN = Tex(S(m, "tex_normal"), "normal"); var tMs = Tex(S(m, "tex_ms"), "dados");
                mat.SetTexture("_BaseMap", tCor);
                mat.SetTexture("_BumpMap", tN); if (tN) { mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", 1f); }
                mat.SetTexture("_MetallicGlossMap", tMs);
                float rug = m["rug"] != null && m["rug"].Type != JTokenType.Null ? (float)m["rug"] : 0.5f;
                float metal = m["metal"] != null && m["metal"].Type != JTokenType.Null ? (float)m["metal"] : 0f;
                if (tMs) { mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_Metallic", 1f); }
                else { mat.SetFloat("_Metallic", metal); mat.SetFloat("_Smoothness", 1f - rug); }
                switch (tipo) {
                    case "acm": mat.SetFloat("_Metallic", 0.25f); mat.SetFloat("_Smoothness", 0.84f); break;   // ACM brilhoso (regra das lojas)
                    case "vidro":
                        mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0); mat.SetOverrideTag("RenderType", "Transparent");
                        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                        mat.SetFloat("_ZWrite", 0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.renderQueue = 3000;
                        cor.a = 0.2f; mat.SetColor("_BaseColor", cor); mat.SetFloat("_Smoothness", 0.96f); mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Cull", 0); break;
                    case "espelho": mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 0.98f); break;
                    case "decalque":
                        mat.SetFloat("_AlphaClip", 1); mat.SetFloat("_Cutoff", 0.4f); mat.EnableKeyword("_ALPHATEST_ON"); mat.renderQueue = 2450;
                        mat.SetFloat("_Smoothness", 0.15f); mat.SetFloat("_Metallic", 0f); break;
                }
                if (m["emissao"] != null) {
                    var e = m["emissao"]; var ec = new Color((float)e[0], (float)e[1], (float)e[2]).gamma * Mathf.Min(3f, (float)e[3]);
                    mat.SetColor("_EmissionColor", ec); mat.EnableKeyword("_EMISSION"); mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                EditorUtility.SetDirty(mat); mats[nome] = mat;
            }
            AssetDatabase.SaveAssets();
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            mi.bakeAxisConversion = true; mi.importLights = false; mi.importCameras = false; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
            mi.addCollider = false; mi.isReadable = pista; mi.importNormals = ModelImporterNormals.Import; mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var kv in mats) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            mi.SaveAndReimport();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            sb.AppendLine($"{alvo}: {mats.Count} materiais, fbx={(go ? "ok" : "FALHOU")}");
            if (go) foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) {
                var mf = r.GetComponent<MeshFilter>(); var b = mf.sharedMesh.bounds; int semMat = 0;
                foreach (var mm in r.sharedMaterials) if (mm == null || !mats.ContainsValue(mm)) semMat++;
                sb.AppendLine($"   {r.name}: tri {mf.sharedMesh.triangles.Length / 3} centro {b.center} tam {b.size} mats {r.sharedMaterials.Length} sem_remap {semMat}");
            }
        }
        return sb.ToString();
    }
}
