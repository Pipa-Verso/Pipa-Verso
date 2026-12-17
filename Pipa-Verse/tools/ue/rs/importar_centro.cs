// [Centro Reelo, 05/10/2026] Importa tools/centro/unity/centro.bin + centro.json (tools/centro/exportar_centro_unity.py)
// numa cena PROPRIA: Assets/PipaVerse/Cenas/Centro_Reelo.unity (aberta em modo aditivo e fechada no fim; a cena ativa nao muda).
// Malhas/materiais em Assets/PipaVerse/Cenario/Centro. Raiz "CentroReelo" com a mesma hierarquia do Blender.
// Roda via: bash tools/rs.sh importar_centro.cs 900
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Collections.Generic; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script {
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/centro/unity/";
    const string ASSETS = "Assets/PipaVerse/Cenario/Centro/";
    const string CENA = "Assets/PipaVerse/Cenas/Centro_Reelo.unity";
    static string Limpo(string s) { var sb = new System.Text.StringBuilder(); foreach (var c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.' ? c : '_'); return sb.ToString(); }
    static Color Cor(JToken t) { var a = (JArray)t; return new Color((float)a[0], (float)a[1], (float)a[2], a.Count > 3 ? (float)a[3] : 1f); }
    static readonly string[] COLISAO_NOME = { "Corpo", "Marquise", "EscadaLaje", "Piso", "Divisorias", "Telhado", "CasaMaquinas", "Balcao_base", "Bancada_base", "Bancada_tampo", "Armario", "Mesa", "Tatame", "Sacadas", "Terreo_lojas" };
    static readonly HashSet<string> COLISAO_COL = new HashSet<string> { "Chao", "Ruas", "Calcadas", "Canteiros" };
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: editor em Play; sair do Play antes de importar.";
        var log = new System.Text.StringBuilder(); var t0 = System.Diagnostics.Stopwatch.StartNew();
        var J = JObject.Parse(System.IO.File.ReadAllText(PASTA + "centro.json"));
        foreach (var d in new[] { "Materiais", "Malhas", "Dados" }) System.IO.Directory.CreateDirectory(ASSETS + d);
        AssetDatabase.Refresh();
        // ---------- materiais (URP Lit; textura x tinta; normal vizinha *_normal; alfa recortado nas folhas)
        var mats = new Dictionary<string, Material>(); var urp = Shader.Find("Universal Render Pipeline/Lit"); int novos = 0;
        foreach (var kv in (JObject)J["materiais"]) {
            var info = (JObject)kv.Value; var nome = kv.Key;
            string caminho = ASSETS + "Materiais/" + Limpo(nome) + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho); bool criar = m == null;
            if (criar) m = new Material(urp) { name = nome };
            var cor = info["cor"] != null ? Cor(info["cor"]) : Color.gray; var corG = new Color(cor.r, cor.g, cor.b, 1f).gamma;
            float alpha = info["alpha"] != null ? (float)info["alpha"] : 1f;
            string img = info["img"] != null ? (string)info["img"] : null;
            Texture2D tex = img != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(img) : null;
            m.SetColor("_BaseColor", new Color(corG.r, corG.g, corG.b, alpha)); m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Smoothness", 1f - (info["rough"] != null ? (float)info["rough"] : 0.8f)); m.SetFloat("_Metallic", info["metal"] != null ? (float)info["metal"] : 0f);
            if (img != null && img.Contains("_cor.")) {
                string nimg = img.Replace("_cor.", "_normal.");
                var imp = AssetImporter.GetAtPath(nimg) as TextureImporter;
                if (imp != null) {
                    if (imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                    m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nimg)); m.EnableKeyword("_NORMALMAP");
                }
            }
            m.SetFloat("_Cull", 0f);
            if (info["alpha_tex"] != null && (bool)info["alpha_tex"]) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); }
            if (alpha < 0.999f) {
                float a = Mathf.Max(alpha, 0.2f); m.SetColor("_BaseColor", new Color(corG.r, corG.g, corG.b, a));
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
            }
            if (criar) { AssetDatabase.CreateAsset(m, caminho); novos++; } else EditorUtility.SetDirty(m);
            mats[nome] = m;
        }
        log.AppendLine($"materiais: {mats.Count} (novos {novos})");
        // ---------- malhas (um .asset por colecao)
        var malhas = new Dictionary<string, Mesh>(); var grupoDe = new Dictionary<string, string>();
        foreach (var o in (JArray)J["objetos"]) if ((string)o["modo"] == "mesh") { var me = (string)o["me"]; if (!grupoDe.ContainsKey(me)) grupoDe[me] = (string)o["col"] ?? "Raiz"; }
        var porGrupo = new Dictionary<string, List<Mesh>>(); long tris = 0;
        using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(PASTA + "centro.bin"))) {
            foreach (var kv in (JObject)J["malhas"]) {
                var info = (JObject)kv.Value; br.BaseStream.Seek((long)info["pos"], System.IO.SeekOrigin.Begin);
                int nv = br.ReadInt32(), nt = br.ReadInt32(), nmat = br.ReadInt32(), temUV = br.ReadInt32();
                var V = new Vector3[nv]; var N = new Vector3[nv]; var UV = new Vector2[nv];
                for (int i = 0; i < nv; i++) { V[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()); N[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()); UV[i] = new Vector2(br.ReadSingle(), br.ReadSingle()); }
                var T = new int[nt * 3]; for (int i = 0; i < nt * 3; i++) T[i] = br.ReadInt32();
                var cont = new int[nmat]; for (int i = 0; i < nmat; i++) cont[i] = br.ReadInt32();
                var mesh = new Mesh { name = kv.Key, indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(V); mesh.SetNormals(N); if (temUV == 1) mesh.SetUVs(0, UV);
                mesh.subMeshCount = nmat; int ini = 0;
                for (int s = 0; s < nmat; s++) { var sub = new int[cont[s] * 3]; System.Array.Copy(T, ini * 3, sub, 0, cont[s] * 3); mesh.SetTriangles(sub, s, false); ini += cont[s]; }
                mesh.RecalculateBounds(); if (temUV == 1) mesh.RecalculateTangents();
                malhas[kv.Key] = mesh; tris += nt;
                string g = grupoDe.ContainsKey(kv.Key) ? grupoDe[kv.Key] : "Raiz"; if (!porGrupo.ContainsKey(g)) porGrupo[g] = new List<Mesh>(); porGrupo[g].Add(mesh);
            }
        }
        AssetDatabase.StartAssetEditing();
        try {
            foreach (var kv in porGrupo) {
                string caminho = ASSETS + "Malhas/" + Limpo(kv.Key) + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Object>(caminho) != null) AssetDatabase.DeleteAsset(caminho);
                AssetDatabase.CreateAsset(kv.Value[0], caminho); for (int i = 1; i < kv.Value.Count; i++) AssetDatabase.AddObjectToAsset(kv.Value[i], caminho);
            }
        } finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.SaveAssets();
        log.AppendLine($"malhas: {malhas.Count}, tris {tris}, assets {porGrupo.Count} ({t0.Elapsed.TotalSeconds:F0}s)");
        // ---------- cena propria (aditiva): a cena ativa do editor nao muda
        var ativa = SceneManager.GetActiveScene();
        Scene cena;
        if (System.IO.File.Exists(CENA)) cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Additive);
        else {
            cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(cena);
            var sol = new GameObject("Sol"); var l = sol.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.3f; l.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            var cam = new GameObject("Camera_vista"); cam.AddComponent<Camera>(); cam.tag = "MainCamera"; cam.transform.position = new Vector3(0, 140, -330); cam.transform.LookAt(new Vector3(0, 10, -10));
        }
        SceneManager.SetActiveScene(cena);
        foreach (var r in cena.GetRootGameObjects()) if (r.name == "CentroReelo") Object.DestroyImmediate(r);
        var raiz = new GameObject("CentroReelo"); raiz.isStatic = true;
        var gos = new Dictionary<string, GameObject>(); var mundo = new Dictionary<string, Matrix4x4>(); int nMesh = 0, nMC = 0, nCap = 0;
        foreach (var o in (JArray)J["objetos"]) {
            string modo = (string)o["modo"]; if (modo != "mesh" && modo != "empty") continue;
            string nome = (string)o["n"]; string pai = o["p"] != null && o["p"].Type != JTokenType.Null ? (string)o["p"] : null;
            var mw = (JArray)o["mw"]; var W = new Matrix4x4();
            for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) W[r, c] = (float)mw[r][c];
            var go = new GameObject(nome); Transform tp = raiz.transform; Matrix4x4 Wp = Matrix4x4.identity;
            if (pai != null && gos.ContainsKey(pai)) { tp = gos[pai].transform; Wp = mundo[pai]; }
            go.transform.SetParent(tp, false);
            var L = Wp.inverse * W; go.transform.localPosition = L.GetColumn(3); go.transform.localRotation = L.rotation; go.transform.localScale = L.lossyScale;
            gos[nome] = go; mundo[nome] = W; go.isStatic = true;
            var props = o["props"] as JObject;
            if (props != null) foreach (var p in props) if (p.Key == "escada_mao" || p.Key == "escada_laje" || p.Key == "interior" || p.Key == "planta") { /* dados ficam no JSON de Dados */ }
            if (modo != "mesh") continue;
            string col = (string)o["col"] ?? "";
            var mesh = malhas[(string)o["me"]]; go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); var nomesMat = ((JArray)J["malhas"][(string)o["me"]]["mats"]).Select(x => (string)x).ToArray();
            mr.sharedMaterials = nomesMat.Select(n => mats.ContainsKey(n) ? mats[n] : mats.Values.First()).ToArray(); nMesh++;
            string baseNome = nome.Split('.')[0];
            if (COLISAO_COL.Contains(col) || COLISAO_NOME.Contains(baseNome)) { go.AddComponent<MeshCollider>().sharedMesh = mesh; nMC++; }
            else if (mesh.name.StartsWith("PosteGLB") || mesh.name.StartsWith("CaixaGLB") || mesh.name.StartsWith("ArvGLB") || baseNome == "Vaso" || mesh.name.StartsWith("EscadaMao")) {
                var b = mesh.bounds; var cc = go.AddComponent<CapsuleCollider>(); cc.center = b.center; cc.height = b.size.y;
                float sx = Mathf.Max(0.01f, go.transform.lossyScale.x);
                cc.radius = mesh.name.StartsWith("CaixaGLB") ? Mathf.Max(b.extents.x, b.extents.z) : mesh.name.StartsWith("EscadaMao") ? 0.05f : (mesh.name.StartsWith("ArvGLB") ? 0.3f : 0.18f) / sx;
                if (mesh.name.StartsWith("EscadaMao")) Object.DestroyImmediate(cc); else nCap++;          // escada de agarrar: interacao vem do JSON, sem colisor
            }
        }
        log.AppendLine($"objetos: malhas {nMesh}; MeshCollider {nMC}; capsulas {nCap} ({t0.Elapsed.TotalSeconds:F0}s)");
        EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena, CENA);
        if (ativa.IsValid() && ativa != cena) { SceneManager.SetActiveScene(ativa); EditorSceneManager.CloseScene(cena, true); }
        log.AppendLine($"cena salva em {CENA} ({t0.Elapsed.TotalSeconds:F0}s)");
        return log.ToString();
    }
}
