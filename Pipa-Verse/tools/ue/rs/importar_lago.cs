// [05/10/2026] Lago v2 aprovado: troca no mapa (ReeloCityBairros) as malhas de Chao_grama_cidade, Chao_lago, Lago_agua, Riacho_agua e Pedras_lago,
// cria Chao_lago_margem (margem polar lisa), materiais novos (Areia_margem, Pedra_rocha) e a agua com o shader PipaVerse/AguaLago
// (so o visual; a fisica da agua fica em tools/agua_unity_pendente ate o Eduardo autorizar). Le tools/uniao/unity/lago.bin/json.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/uniao/unity/";
    const string ASSETS = "Assets/PipaVerse/Cenario/ReeloCity/";
    static string Limpo(string s) { var sb = new System.Text.StringBuilder(); foreach (var c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.' ? c : '_'); return sb.ToString(); }
    static Color Cor(JToken t) { var a = (JArray)t; return new Color((float)a[0], (float)a[1], (float)a[2], a.Count > 3 ? (float)a[3] : 1f); }
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var log = new System.Text.StringBuilder(); AssetDatabase.Refresh();
        var J = JObject.Parse(System.IO.File.ReadAllText(PASTA + "lago.json"));
        // ---- materiais do terreno/pedras (URP Lit, mesma regra do importar_reelo.cs)
        var urp = Shader.Find("Universal Render Pipeline/Lit"); var mats = new Dictionary<string, Material>();
        foreach (var kv in (JObject)J["materiais"]) {
            if (kv.Key == "Agua_lago_real") continue;
            var info = (JObject)kv.Value; string cam = ASSETS + "Materiais/" + Limpo(kv.Key) + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(cam); bool novo = m == null; if (novo) m = new Material(urp) { name = kv.Key };
            var cor = Cor(info["cor"]); var g = new Color(cor.r, cor.g, cor.b, 1f).gamma; m.SetColor("_BaseColor", g);
            if (info["img"] != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>((string)info["img"]));
            if (info["normal"] != null) {
                var imp = AssetImporter.GetAtPath((string)info["normal"]) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>((string)info["normal"])); m.EnableKeyword("_NORMALMAP");
            }
            m.SetFloat("_Smoothness", Mathf.Clamp01(1f - (info["rough"] != null ? (float)info["rough"] : 0.8f)) * 0.8f); m.enableInstancing = true;
            if (novo) AssetDatabase.CreateAsset(m, cam); else EditorUtility.SetDirty(m);
            mats[kv.Key] = m; log.Append($"mat {kv.Key}{(novo ? " (novo)" : "")}; ");
        }
        // ---- agua
        var ni = AssetImporter.GetAtPath("Assets/PipaVerse/Agua/Texturas/AguaNormal.png") as TextureImporter;
        if (ni != null && ni.textureType != TextureImporterType.NormalMap) { ni.textureType = TextureImporterType.NormalMap; ni.wrapMode = TextureWrapMode.Repeat; ni.SaveAndReimport(); }
        var sh = Shader.Find("PipaVerse/AguaLago"); if (sh == null) return "ERRO: shader PipaVerse/AguaLago nao compilou";
        var agua = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Agua/AguaLago.mat");
        if (agua == null) { agua = new Material(sh) { name = "AguaLago" }; AssetDatabase.CreateAsset(agua, "Assets/PipaVerse/Agua/AguaLago.mat"); }
        agua.shader = sh; agua.SetTexture("_MapaNormal", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PipaVerse/Agua/Texturas/AguaNormal.png")); EditorUtility.SetDirty(agua);
        mats["Agua_lago_real"] = agua;
        // ---- malhas
        var malhas = new Dictionary<string, Mesh>();
        using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(PASTA + "lago.bin"))) {
            foreach (var kv in (JObject)J["malhas"]) {
                var info = (JObject)kv.Value; br.BaseStream.Seek((long)info["pos"], System.IO.SeekOrigin.Begin);
                int nv = br.ReadInt32(), nt = br.ReadInt32(), nmat = br.ReadInt32(), temUV = br.ReadInt32();
                var buf = br.ReadBytes(nv * 32); var V = new Vector3[nv]; var N = new Vector3[nv]; var UV = new Vector2[nv];
                for (int i = 0, p = 0; i < nv; i++, p += 32) {
                    V[i] = new Vector3(System.BitConverter.ToSingle(buf, p), System.BitConverter.ToSingle(buf, p + 4), System.BitConverter.ToSingle(buf, p + 8));
                    N[i] = new Vector3(System.BitConverter.ToSingle(buf, p + 12), System.BitConverter.ToSingle(buf, p + 16), System.BitConverter.ToSingle(buf, p + 20));
                    UV[i] = new Vector2(System.BitConverter.ToSingle(buf, p + 24), System.BitConverter.ToSingle(buf, p + 28));
                }
                var tb = br.ReadBytes(nt * 12); var T = new int[nt * 3]; System.Buffer.BlockCopy(tb, 0, T, 0, tb.Length);
                var cont = new int[nmat]; for (int i = 0; i < nmat; i++) cont[i] = br.ReadInt32();
                var mesh = new Mesh { name = kv.Key + "_v2", indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(V); mesh.SetNormals(N); if (temUV == 1) mesh.SetUVs(0, UV);
                mesh.subMeshCount = nmat; int ini = 0;
                for (int s = 0; s < nmat; s++) { var sub = new int[cont[s] * 3]; System.Array.Copy(T, ini * 3, sub, 0, cont[s] * 3); mesh.SetTriangles(sub, s, false); ini += cont[s]; }
                mesh.RecalculateBounds(); if (temUV == 1) mesh.RecalculateTangents();
                malhas[kv.Key] = mesh;
            }
        }
        string arq = ASSETS + "Malhas/Lago_v2.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(arq) != null) AssetDatabase.DeleteAsset(arq);
        var lista = malhas.Values.ToList(); AssetDatabase.CreateAsset(lista[0], arq); for (int i = 1; i < lista.Count; i++) AssetDatabase.AddObjectToAsset(lista[i], arq);
        AssetDatabase.SaveAssets();
        // ---- objetos
        var raiz = GameObject.Find("ReeloCityBairros"); var todos = raiz.GetComponentsInChildren<Transform>(true);
        var paiLago = todos.First(t => t.name == "Chao_lago").parent;
        foreach (var o in (JArray)J["objetos"]) {
            string n = (string)o["n"], me = (string)o["me"]; var t = todos.FirstOrDefault(x => x.name == n);
            GameObject go;
            if (t == null) {
                go = new GameObject(n); go.transform.SetParent(paiLago, false);
                var mw = (JArray)o["mw"]; var W = new Matrix4x4(); for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) W[r, c] = (float)mw[r][c];
                go.transform.position = W.GetColumn(3); go.transform.rotation = W.rotation; go.transform.localScale = W.lossyScale;
                go.AddComponent<MeshFilter>(); go.AddComponent<MeshRenderer>();
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);
            } else go = t.gameObject;
            var mesh = malhas[me]; go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var nomes = ((JArray)J["malhas"][me]["mats"]).Select(x => (string)x).ToArray();
            go.GetComponent<MeshRenderer>().sharedMaterials = nomes.Select(x => mats.ContainsKey(x) ? mats[x] : AssetDatabase.LoadAssetAtPath<Material>(ASSETS + "Materiais/" + Limpo(x) + ".mat")).ToArray();
            var mc = go.GetComponent<MeshCollider>();
            bool aguaObj = n.Contains("agua");
            if (aguaObj) { if (mc != null) Object.DestroyImmediate(mc); go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            else { if (mc == null) mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh; }
            log.Append($"{n}{(t == null ? " (novo)" : "")} tris={mesh.triangles.Length / 3}; ");
        }
        EditorSceneManager.MarkSceneDirty(raiz.scene); EditorSceneManager.SaveScene(raiz.scene);
        return log + " cena salva";
    }
}
