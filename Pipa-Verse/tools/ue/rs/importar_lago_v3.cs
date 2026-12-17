// [05/10/2026] Lago v3 (aprovado no Blender): troca no mapa (ReeloCityBairros) Chao_grama_cidade, Chao_lago, Chao_lago_margem, Lago_agua,
// Riacho_agua, Pedras_lago e cria Leito_riacho; chao com o shader PipaVerse/TerrenoMistura (cor por vertice), agua com PipaVerse/AguaLago.
// Le tools/uniao/unity/lago3.bin/json (tools/lago/exportar_lago_v3.py). Vertices ja em coordenadas de mundo -> objetos com transform identidade.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/uniao/unity/";
    const string TEX = "Assets/PipaVerse/Texturas/";
    static Texture2D Tex(string nome, bool normal) {
        string p = TEX + nome; var imp = AssetImporter.GetAtPath(p) as TextureImporter;
        if (imp != null) {
            bool mud = false;
            if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; mud = true; }
            if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; mud = true; }
            if (imp.anisoLevel < 8) { imp.anisoLevel = 8; mud = true; }
            if (mud) imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        AssetDatabase.Refresh(); var log = new System.Text.StringBuilder();
        var sh = Shader.Find("PipaVerse/TerrenoMistura"); if (sh == null) return "ERRO: shader PipaVerse/TerrenoMistura nao compilou";
        string mp = "Assets/PipaVerse/Agua/TerrenoMistura.mat"; var terreno = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (terreno == null) { terreno = new Material(sh) { name = "TerrenoMistura" }; AssetDatabase.CreateAsset(terreno, mp); }
        terreno.shader = sh;
        terreno.SetTexture("_Grama", Tex("grama_cor.jpg", false)); terreno.SetTexture("_GramaN", Tex("grama_normal.jpg", true));
        terreno.SetTexture("_Terra", Tex("terra_cor.jpg", false)); terreno.SetTexture("_TerraN", Tex("terra_normal.jpg", true));
        terreno.SetTexture("_Areia", Tex("areia_cor.jpg", false)); terreno.SetTexture("_AreiaN", Tex("areia_normal.jpg", true));
        terreno.SetTexture("_Cascalho", Tex("cascalho_cor.jpg", false)); terreno.SetTexture("_CascalhoN", Tex("cascalho_normal.jpg", true));
        EditorUtility.SetDirty(terreno);
        var agua = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Agua/AguaLago.mat");
        var pedra = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Pedra_rocha.mat");
        if (agua == null || pedra == null) return "ERRO: falta AguaLago.mat ou Pedra_rocha.mat";
        var J = JObject.Parse(System.IO.File.ReadAllText(PASTA + "lago3.json"));
        var malhas = new Dictionary<string, Mesh>();
        using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(PASTA + "lago3.bin"))) {
            foreach (var kv in (JObject)J["malhas"]) {
                br.BaseStream.Seek((long)kv.Value["pos"], System.IO.SeekOrigin.Begin);
                int nv = br.ReadInt32(), nt = br.ReadInt32(), nmat = br.ReadInt32(), fl = br.ReadInt32();
                bool uv = (fl & 1) != 0, cor = (fl & 2) != 0; int st = cor ? 48 : 32;
                var buf = br.ReadBytes(nv * st); var V = new Vector3[nv]; var N = new Vector3[nv]; var UV = new Vector2[nv]; var C = cor ? new Color[nv] : null;
                for (int i = 0, p = 0; i < nv; i++, p += st) {
                    V[i] = new Vector3(System.BitConverter.ToSingle(buf, p), System.BitConverter.ToSingle(buf, p + 4), System.BitConverter.ToSingle(buf, p + 8));
                    N[i] = new Vector3(System.BitConverter.ToSingle(buf, p + 12), System.BitConverter.ToSingle(buf, p + 16), System.BitConverter.ToSingle(buf, p + 20));
                    UV[i] = new Vector2(System.BitConverter.ToSingle(buf, p + 24), System.BitConverter.ToSingle(buf, p + 28));
                    if (cor) C[i] = new Color(System.BitConverter.ToSingle(buf, p + 32), System.BitConverter.ToSingle(buf, p + 36), System.BitConverter.ToSingle(buf, p + 40), 1f);
                }
                var tb = br.ReadBytes(nt * 12); var T = new int[nt * 3]; System.Buffer.BlockCopy(tb, 0, T, 0, tb.Length);
                var cont = new int[nmat]; for (int i = 0; i < nmat; i++) cont[i] = br.ReadInt32();
                var m = new Mesh { name = kv.Key + "_v3", indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(V); m.SetNormals(N); if (uv) m.SetUVs(0, UV); if (cor) m.SetColors(C);
                m.subMeshCount = nmat; int ini = 0;
                for (int s = 0; s < nmat; s++) { var sub = new int[cont[s] * 3]; System.Array.Copy(T, ini * 3, sub, 0, cont[s] * 3); m.SetTriangles(sub, s, false); ini += cont[s]; }
                m.RecalculateBounds(); if (uv) m.RecalculateTangents(); malhas[kv.Key] = m;
            }
        }
        string arq = "Assets/PipaVerse/Cenario/ReeloCity/Malhas/Lago_v3.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(arq) != null) AssetDatabase.DeleteAsset(arq);
        var lista = malhas.Values.ToList(); AssetDatabase.CreateAsset(lista[0], arq); for (int i = 1; i < lista.Count; i++) AssetDatabase.AddObjectToAsset(lista[i], arq);
        AssetDatabase.SaveAssets();
        var raiz = GameObject.Find("ReeloCityBairros");
        foreach (var velho in raiz.GetComponentsInChildren<Transform>(true).Where(x => x.name == "Leito_riacho").ToList()) { Object.DestroyImmediate(velho.gameObject); log.Append("Leito_riacho antigo apagado; "); }
        var todos = raiz.GetComponentsInChildren<Transform>(true);
        var paiLago = todos.First(t => t.name == "Chao_lago").parent;
        foreach (var kv in malhas) {
            string n = kv.Key; var t = todos.FirstOrDefault(x => x.name == n); GameObject go;
            if (t == null) { go = new GameObject(n); go.transform.SetParent(paiLago, false); go.AddComponent<MeshFilter>(); go.AddComponent<MeshRenderer>(); GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic); }
            else go = t.gameObject;
            go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            go.GetComponent<MeshFilter>().sharedMesh = kv.Value;
            bool eAgua = n.Contains("agua"); var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterials = Enumerable.Repeat(eAgua ? agua : n == "Pedras_lago" ? pedra : terreno, kv.Value.subMeshCount).ToArray();
            mr.shadowCastingMode = eAgua ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            var mc = go.GetComponent<MeshCollider>();
            if (eAgua) { if (mc != null) Object.DestroyImmediate(mc); }
            else { if (mc == null) mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = kv.Value; }
            log.Append($"{n}{(t == null ? " (novo)" : "")} tris={kv.Value.triangles.Length / 3}{(kv.Value.colors.Length > 0 ? " com cor" : "")}; ");
        }
        EditorSceneManager.MarkSceneDirty(raiz.scene); EditorSceneManager.SaveScene(raiz.scene);
        return log + "cena salva";
    }
}
