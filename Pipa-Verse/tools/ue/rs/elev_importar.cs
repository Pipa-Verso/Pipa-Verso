using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions; using Newtonsoft.Json.Linq;
// Elevadores das torres do Centro (09/10, APROVADOS no Blender): copia os 12 FBX + texturas para
// Assets/PipaVerse/Environment/Centro/Elevadores, cria os materiais e remapeia. Peças da torre reaproveitam os materiais que a
// cena já usa (mesmo nome-base); o elevador do Eduardo recebe as 6 texturas dele (Albedo, AO, Metallic R/alfa, Normal, Emissive).
public static class Script {
    const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/elevador/unity/";
    const string TEX_ELEV = "D:/Pipa Verse/Pipa-Verse/Elementos Cenario/Dentro das torres/Elevator_t3_tex/";
    const string RAIZ = "Assets/PipaVerse/Environment/Centro/Elevadores";
    static string Base(string n) => Regex.Replace(n, @"\.\d+$", "");
    static Color Cor(JToken c) => new Color((float)c[0], (float)c[1], (float)c[2], 1f).gamma;   // Blender guarda linear
    static Texture2D Tex(string origem, string nome, bool normal, bool srgb) {
        string dst = RAIZ + "/Textures/" + nome;
        if (!File.Exists(dst)) { File.Copy(origem, dst); AssetDatabase.ImportAsset(dst); }
        var ti = (TextureImporter)AssetImporter.GetAtPath(dst); bool mudou = false;
        if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; mudou = true; }
        if (!normal && ti.sRGBTexture != srgb) { ti.sRGBTexture = srgb; mudou = true; }
        if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; mudou = true; }
        if (mudou) ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
    }
    static readonly string[] TORRE = { "Concreto_claro", "Parede_torre", "Laje_cobertura", "Vidro_torre", "Vidro_vitrine", "Vidro_janela", "Esquadria", "Faixa_verde", "Cupula", "Caixa" };
    public static string Run() {
        if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
        var sb = new StringBuilder();
        foreach (var p in new[] { RAIZ, RAIZ + "/Models", RAIZ + "/Materials", RAIZ + "/Textures" }) Directory.CreateDirectory(p);
        AssetDatabase.Refresh();
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        // materiais que a cena do Centro já usa, por nome-base
        var cena = new Dictionary<string, Material>();
        foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/PipaVerse/Cenario" })) {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
            if (m && !cena.ContainsKey(Base(m.name))) cena[Base(m.name)] = m;
        }
        var feitos = new Dictionary<string, Material>();   // nome-base → material criado (compartilhado pelas 12 torres)
        for (int i = 1; i <= 12; i++) {
            string T = "T" + i; var J = JObject.Parse(File.ReadAllText(ORIG + "Torre_" + T + ".json"));
            string fbx = RAIZ + "/Models/" + (string)J["fbx"]; File.Copy(ORIG + (string)J["fbx"], fbx, true); AssetDatabase.ImportAsset(fbx);
            var remap = new Dictionary<string, Material>(); int reaproveitados = 0;
            foreach (var m in J["materiais"]) {
                string nome = (string)m["nome"], b = Base(nome), tipo = (string)m["tipo"] ?? "";
                if (TORRE.Any(k => b.StartsWith(k)) && cena.TryGetValue(b, out var mc)) { remap[nome] = mc; reaproveitados++; continue; }
                if (!feitos.TryGetValue(b, out var mat)) {
                    string cam = RAIZ + "/Materials/" + b + ".mat";
                    mat = AssetDatabase.LoadAssetAtPath<Material>(cam);
                    if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, cam); }
                    mat.shader = lit;
                    foreach (var k in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_EMISSION", "_OCCLUSIONMAP", "_SURFACE_TYPE_TRANSPARENT" }) mat.DisableKeyword(k);
                    mat.SetTexture("_BaseMap", null); mat.SetTexture("_BumpMap", null); mat.SetTexture("_MetallicGlossMap", null); mat.SetTexture("_OcclusionMap", null);
                    mat.SetFloat("_Surface", 0); mat.SetOverrideTag("RenderType", "Opaque"); mat.renderQueue = -1; mat.SetFloat("_ZWrite", 1); mat.SetFloat("_SrcBlend", 1); mat.SetFloat("_DstBlend", 0);
                    mat.SetColor("_BaseColor", m["cor"] != null ? Cor(m["cor"]) : Color.white);
                    float rug = m["rug"] != null && m["rug"].Type != JTokenType.Null ? (float)m["rug"] : 0.5f; float metal = m["metal"] != null ? (float)m["metal"] : 0f;
                    mat.SetFloat("_Metallic", metal); mat.SetFloat("_Smoothness", 1f - rug);
                    if (tipo == "elevador") {
                        mat.SetColor("_BaseColor", Color.white);
                        mat.SetTexture("_BaseMap", Tex(TEX_ELEV + "elevator_Material_Albedo.png", "elevator_Albedo.png", false, true));
                        mat.SetTexture("_BumpMap", Tex(TEX_ELEV + "elevator_Material_Normal.png", "elevator_Normal.png", true, false)); mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", 1f);
                        mat.SetTexture("_MetallicGlossMap", Tex(TEX_ELEV + "elevator_Material_Metallic.png", "elevator_Metallic.png", false, false)); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                        mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_SmoothnessTextureChannel", 0);
                        mat.SetTexture("_OcclusionMap", Tex(TEX_ELEV + "elevator_Material_AO.png", "elevator_AO.png", false, false)); mat.EnableKeyword("_OCCLUSIONMAP"); mat.SetFloat("_OcclusionStrength", 1f);
                        mat.SetTexture("_EmissionMap", Tex(TEX_ELEV + "elevator_Material_Emissive.png", "elevator_Emissive.png", false, true)); mat.SetColor("_EmissionColor", Color.white); mat.EnableKeyword("_EMISSION");
                        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    } else if (tipo == "vidro") {
                        mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0); mat.SetOverrideTag("RenderType", "Transparent");
                        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                        mat.SetFloat("_ZWrite", 0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.renderQueue = 3000;
                        var c = m["cor"] != null ? Cor(m["cor"]) : Color.white; c.a = Mathf.Clamp(m["alfa"] != null ? (float)m["alfa"] : 0.2f, 0.18f, 0.6f);
                        mat.SetColor("_BaseColor", c); mat.SetFloat("_Smoothness", 0.96f); mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Cull", 0);
                    } else if (tipo == "espelho") { mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 0.98f); }
                    if (m["tex_cor"] != null && m["tex_cor"].Type != JTokenType.Null && tipo != "elevador") {
                        string arq = (string)m["tex_cor"];
                        if (File.Exists(ORIG + "tex/" + arq)) mat.SetTexture("_BaseMap", Tex(ORIG + "tex/" + arq, arq, false, true));
                    }
                    if (m["emissao"] != null) {
                        var e = m["emissao"]; mat.SetColor("_EmissionColor", new Color((float)e[0], (float)e[1], (float)e[2]).gamma * Mathf.Min(3f, (float)e[3]));
                        mat.EnableKeyword("_EMISSION"); mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    }
                    EditorUtility.SetDirty(mat); feitos[b] = mat;
                }
                remap[nome] = mat;
            }
            AssetDatabase.SaveAssets();
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            mi.bakeAxisConversion = true; mi.importLights = false; mi.importCameras = false; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
            mi.addCollider = false; mi.isReadable = false; mi.importNormals = ModelImporterNormals.Import; mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var kv in remap) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            mi.SaveAndReimport();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); int semMat = 0;
            if (go) foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) foreach (var mm in r.sharedMaterials) if (mm == null || !remap.ContainsValue(mm)) semMat++;
            sb.AppendLine($"{T}: fbx={(go ? "ok" : "FALHOU")} malhas={(go ? go.GetComponentsInChildren<MeshRenderer>().Length : 0)} materiais {remap.Count} (da cena {reaproveitados}) sem remap {semMat}");
        }
        sb.AppendLine("materiais novos: " + string.Join(", ", feitos.Keys));
        return sb.ToString();
    }
}
