// Importa tools/mapa_blender/mapa.bin + mapa.json (exportar_unity_blender.py) para a cena ReeloCity (03/10/2026).
// Cria malhas e materiais como assets em Assets/PipaVerse/Cenario/MapaBlender, monta a raiz "CenarioBlender" com a MESMA
// hierarquia/nomes do Blender (Cidade_original > Casa_G* > pecas...), poe colisores (chao: MeshCollider; postes/caixas/vasos: capsula).
// Nao mexe no resto da cena (isso e o integrar_mapa.cs). Roda via tools/rs.sh importar_mapa.cs 900
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script {
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/mapa_blender/";
    const string ASSETS = "Assets/PipaVerse/Cenario/MapaBlender/";
    static string Limpo(string s) { var sb = new System.Text.StringBuilder(); foreach (var c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.' ? c : '_'); return sb.ToString(); }
    static Color Cor(JToken t) { var a = (JArray)t; return new Color((float)a[0], (float)a[1], (float)a[2], a.Count > 3 ? (float)a[3] : 1f); }
    public static string Run() {
        var log = new System.Text.StringBuilder(); var t0 = System.Diagnostics.Stopwatch.StartNew();
        var J = JObject.Parse(System.IO.File.ReadAllText(PASTA + "mapa.json"));
        System.IO.Directory.CreateDirectory(ASSETS + "Materiais"); System.IO.Directory.CreateDirectory(ASSETS + "Malhas"); System.IO.Directory.CreateDirectory(ASSETS + "Malhas/Casas");
        AssetDatabase.Refresh();
        // ---------- materiais
        var mats = new Dictionary<string, Material>(); var urp = Shader.Find("Universal Render Pipeline/Lit"); var tri = Shader.Find("PipaVerse/Triplanar"); int novos = 0, reusados = 0;
        // materiais que so existem dentro de modelos importados (reelo_city.gltf: marcas de parede, grafites): pega dos renderers da cena antiga
        var naCena = new Dictionary<string, Material>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { if (r.transform.root.name == "CenarioBlender") continue; foreach (var m0 in r.sharedMaterials) if (m0 != null && !naCena.ContainsKey(m0.name) && AssetDatabase.GetAssetPath(m0).EndsWith(".gltf")) naCena[m0.name] = m0; }
        foreach (var kv in (JObject)J["materiais"]) {
            var info = (JObject)kv.Value; var nome = kv.Key; Material m = null;
            if (info["unity"] != null && info["unity"].Type != JTokenType.Null) m = AssetDatabase.LoadAssetAtPath<Material>((string)info["unity"]);
            if (m == null && naCena.ContainsKey(nome)) m = naCena[nome];
            if (m != null) { mats[nome] = m; reusados++; continue; }
            string caminho = ASSETS + "Materiais/" + Limpo(nome) + ".mat"; m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null) {
                var cor = info["cor"] != null ? Cor(info["cor"]) : Color.gray; var corG = new Color(cor.r, cor.g, cor.b, 1f).gamma; float alpha = info["alpha"] != null ? (float)info["alpha"] : 1f;
                Texture2D tex = info["img"] != null ? AssetDatabase.LoadAssetAtPath<Texture2D>((string)info["img"]) : null;
                bool caixa = tex != null && info["proj"] != null && (string)info["proj"] == "BOX" && tri != null;
                m = new Material(caixa ? tri : urp); m.name = nome;
                if (caixa) { m.SetColor("_Cor", corG); m.SetTexture("_MapaCor", tex); m.SetFloat("_Metros", info["escala"] != null ? (float)info["escala"] : 3f); m.SetFloat("_Rugosidade", info["rough"] != null ? (float)info["rough"] : 0.9f); }
                else {
                    m.SetColor("_BaseColor", new Color(corG.r, corG.g, corG.b, alpha)); if (tex != null) m.SetTexture("_BaseMap", tex);
                    m.SetFloat("_Smoothness", 1f - (info["rough"] != null ? (float)info["rough"] : 0.8f)); m.SetFloat("_Metallic", info["metal"] != null ? (float)info["metal"] : 0f);
                    m.SetFloat("_Cull", 0f);   // dupla face: lonas, folhas, fios finos
                    if (info["alpha_tex"] != null && (bool)info["alpha_tex"]) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); }
                    if (alpha < 0.999f) {
                        float a = Mathf.Max(alpha, 0.2f); m.SetColor("_BaseColor", new Color(corG.r, corG.g, corG.b, a));
                        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetOverrideTag("RenderType", "Transparent");
                        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
                        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
                    }
                }
                AssetDatabase.CreateAsset(m, caminho); novos++;
            }
            mats[nome] = m;
        }
        log.AppendLine($"materiais: reusados {reusados}, novos {novos}");
        // ---------- malhas
        var malhas = new Dictionary<string, Mesh>(); var grupoDe = new Dictionary<string, string>();
        foreach (var o in (JArray)J["objetos"]) if ((string)o["modo"] == "mesh") { var me = (string)o["me"]; if (!grupoDe.ContainsKey(me)) grupoDe[me] = (string)o["col"] ?? "Raiz"; }
        var porGrupo = new Dictionary<string, List<Mesh>>(); long tris = 0;
        using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(PASTA + "mapa.bin"))) {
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
        log.AppendLine($"malhas: {malhas.Count}, tris {tris} ({t0.Elapsed.TotalSeconds:F0}s)");
        AssetDatabase.StartAssetEditing();
        try {
            foreach (var kv in porGrupo) {
                string caminho = ASSETS + "Malhas/" + (kv.Key.StartsWith("Casa_") ? "Casas/" : "") + Limpo(kv.Key) + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Object>(caminho) != null) AssetDatabase.DeleteAsset(caminho);
                AssetDatabase.CreateAsset(kv.Value[0], caminho); for (int i = 1; i < kv.Value.Count; i++) AssetDatabase.AddObjectToAsset(kv.Value[i], caminho);
            }
        } finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.SaveAssets();
        log.AppendLine($"assets de malha: {porGrupo.Count} ({t0.Elapsed.TotalSeconds:F0}s)");
        // ---------- hierarquia
        var velho = GameObject.Find("CenarioBlender"); if (velho != null) Object.DestroyImmediate(velho);
        var raiz = new GameObject("CenarioBlender"); raiz.isStatic = true;
        var gos = new Dictionary<string, GameObject>(); var mundo = new Dictionary<string, Matrix4x4>(); int nMesh = 0, nEmpty = 0, nMC = 0, nCap = 0;
        var colChao = new HashSet<string> { "Mapa_ChaoIrregular", "Morro", "Patamares_pedra", "Grama", "Asfalto", "Calcada", "Terra", "Campinho", "Quadra", "Mapa_EscadasBlender" };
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
            string col = (string)o["col"] ?? "";
            if (modo == "mesh") {
                var mesh = malhas[(string)o["me"]]; go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); var nomesMat = ((JArray)J["malhas"][(string)o["me"]]["mats"]).Select(x => (string)x).ToArray();
                mr.sharedMaterials = nomesMat.Select(n => mats.ContainsKey(n) ? mats[n] : mats.Values.First()).ToArray(); nMesh++;
                if (colChao.Contains(col) || nome.StartsWith("Degrau_") || nome.StartsWith("Casa_C")) { go.AddComponent<MeshCollider>().sharedMesh = mesh; nMC++; }
                else if (nome.StartsWith("Poste_") || mesh.name.StartsWith("PosteGLB")) { var b = mesh.bounds; var cc = go.AddComponent<CapsuleCollider>(); cc.center = b.center; cc.radius = 0.18f / Mathf.Max(0.01f, go.transform.lossyScale.x); cc.height = b.size.y; nCap++; }
                else if (mesh.name.StartsWith("CaixaGLB")) { var b = mesh.bounds; var cc = go.AddComponent<CapsuleCollider>(); cc.center = b.center; cc.radius = Mathf.Max(b.extents.x, b.extents.z); cc.height = b.size.y; nCap++; }
            } else nEmpty++;
        }
        // vasos: capsula no Empty do vaso (planta como filho)
        foreach (var kv in gos) {
            if (!kv.Key.StartsWith("Vaso_") || kv.Value.GetComponent<MeshFilter>() != null) continue;
            var rs = kv.Value.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var cc = kv.Value.AddComponent<CapsuleCollider>(); var tr = kv.Value.transform; cc.center = tr.InverseTransformPoint(b.center); float esc = Mathf.Max(0.01f, tr.lossyScale.x);
            cc.radius = Mathf.Min(0.6f, Mathf.Max(b.extents.x, b.extents.z) * 0.6f) / esc; cc.height = b.size.y / esc; nCap++;
        }
        log.AppendLine($"objetos: malhas {nMesh}, vazios {nEmpty}; MeshCollider {nMC}, capsulas {nCap} ({t0.Elapsed.TotalSeconds:F0}s)");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        log.AppendLine($"cena salva ({t0.Elapsed.TotalSeconds:F0}s)");
        return log.ToString();
    }
}
