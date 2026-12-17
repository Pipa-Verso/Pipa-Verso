using UnityEngine; using UnityEditor; using System.IO; using System.Text; using System.Collections.Generic; using Newtonsoft.Json.Linq;
// Passo 1 das fachadas (07/10): copia FBX + texturas para Assets/PipaVerse/Environment/Shops, cria os materiais URP Lit a partir do
// JSON exportado do Blender e remapeia os materiais do FBX para eles. Não mexe na cena.
public static class Script {
    const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/fachadas/";
    const string RAIZ = "Assets/PipaVerse/Environment/Shops";
    static Texture2D Tex(string arq, bool normal, bool srgb) {
        string dst = RAIZ + "/Shared/Textures/" + arq;
        if (!File.Exists(dst)) { File.Copy(ORIG + "texturas/" + arq, dst); AssetDatabase.ImportAsset(dst); }
        var ti = (TextureImporter)AssetImporter.GetAtPath(dst); bool mudou = false;
        if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; mudou = true; }
        if (!normal && ti.sRGBTexture != srgb) { ti.sRGBTexture = srgb; mudou = true; }
        if (ti.maxTextureSize != 1024) { ti.maxTextureSize = 1024; mudou = true; }
        if (mudou) ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
    }
    static Color Cor(JToken c) => new Color((float)c[0], (float)c[1], (float)c[2], 1f).gamma;   // Blender guarda linear
    public static string Run() {
        if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
        var sb = new StringBuilder();
        foreach (var p in new[] { RAIZ, RAIZ + "/Shared", RAIZ + "/Shared/Textures", RAIZ + "/Shared/MalhasCortadas" }) Directory.CreateDirectory(p);
        AssetDatabase.Refresh();
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var loja in new[] { "ReeloPipas", "ReeloWear", "BarbeariaDaQuebrada" }) {
            var J = JObject.Parse(File.ReadAllText(ORIG + "unity/" + loja + ".json"));
            string L = RAIZ + "/" + loja;
            foreach (var s in new[] { "", "/Models", "/Materials", "/Textures", "/Prefabs" }) Directory.CreateDirectory(L + s);
            string fbx = L + "/Models/" + (string)J["fbx"];
            File.Copy(ORIG + "unity/" + (string)J["fbx"], fbx, true);
            AssetDatabase.Refresh();
            var mats = new Dictionary<string, Material>();
            foreach (var m in J["materiais"]) {
                string nome = (string)m["nome"], tipo = (string)m["tipo"]; string cam = L + "/Materials/" + nome + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(cam);
                if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, cam); }
                mat.shader = lit; mat.SetColor("_BaseColor", Cor(m["cor"]));
                float rug = m["rug"] != null && m["rug"].Type != JTokenType.Null ? (float)m["rug"] : 0.5f;
                float metal = (float)m["metal"];
                mat.SetTexture("_BaseMap", null); mat.SetTexture("_BumpMap", null); mat.SetTexture("_MetallicGlossMap", null);
                mat.DisableKeyword("_NORMALMAP"); mat.DisableKeyword("_METALLICSPECGLOSSMAP"); mat.DisableKeyword("_EMISSION");
                mat.SetFloat("_Surface", 0); mat.SetOverrideTag("RenderType", "Opaque"); mat.renderQueue = -1; mat.SetFloat("_ZWrite", 1);
                mat.SetFloat("_SrcBlend", 1); mat.SetFloat("_DstBlend", 0); mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                switch (tipo) {
                    case "acm": mat.SetFloat("_Metallic", 0.25f); mat.SetFloat("_Smoothness", 0.84f); break;   // ACM brilhoso
                    case "reboco": case "aluminio":
                        mat.SetTexture("_BaseMap", Tex(tipo + "_cor.png", false, true));
                        mat.SetTexture("_BumpMap", Tex(tipo + "_normal.png", true, false)); mat.EnableKeyword("_NORMALMAP");
                        mat.SetFloat("_BumpScale", tipo == "reboco" ? 0.9f : 0.4f);
                        mat.SetTexture("_MetallicGlossMap", Tex(tipo + "_metalsmooth.png", false, false)); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                        mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_Metallic", 1f); break;
                    case "vidro":
                        mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0); mat.SetOverrideTag("RenderType", "Transparent");
                        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                        mat.SetFloat("_ZWrite", 0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.renderQueue = 3000;
                        var c = Cor(m["cor"]); c.a = 0.2f; mat.SetColor("_BaseColor", c); mat.SetFloat("_Smoothness", 0.96f); mat.SetFloat("_Metallic", 0f);
                        mat.SetFloat("_Cull", 0); break;
                    case "espelho": mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 0.98f); break;
                    case "cromo": mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 0.9f); break;
                    default: mat.SetFloat("_Metallic", metal); mat.SetFloat("_Smoothness", 1f - rug); break;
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
            mi.addCollider = false; mi.isReadable = false; mi.importNormals = ModelImporterNormals.Import; mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var kv in mats) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            mi.SaveAndReimport();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            sb.AppendLine($"{loja}: {mats.Count} materiais, fbx={(go ? "ok" : "FALHOU")}");
            if (go) foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) {
                var b = r.GetComponent<MeshFilter>().sharedMesh.bounds; int semMat = 0; foreach (var mm in r.sharedMaterials) if (mm == null || !mats.ContainsValue(mm)) semMat++;
                sb.AppendLine($"   {r.name}: local centro {b.center} tam {b.size} rotRaiz {r.transform.localEulerAngles} mats {r.sharedMaterials.Length} sem_remap {semMat}");
            }
        }
        return sb.ToString();
    }
}
