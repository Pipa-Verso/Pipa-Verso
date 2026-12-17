using UnityEngine; using UnityEditor; using System.IO; using System.Text; using System.Collections.Generic; using System.Linq;
// 17/10/2026 (lojas_rodas): divide a malha do skate (Skating_Board, SkinnedMeshRenderer, mesmos ossos) em 3 submalhas para a
// personalização da Reelo Skate: 0 = shape (estampa), 1 = lixa (faces de cima do shape), 2 = trucks (as peças soltas que não são
// o shape). Material 1 = MAT_Skate_Lixa (textura de lixa, cor pela loja) e 2 = MAT_Skate_Trucks (metal). Aplica nos prefabs
// Objetos/Skate/*.prefab e nos skates da cena (Skates/*). Não mexe em mais nada. Idempotente.
public static class Script {
    const string PASTA = "Assets/PipaVerse/Objetos/Skate";
    static Mesh Dividir(Mesh orig, StringBuilder sb) {
        string cam = PASTA + "/Malhas/" + orig.name + "_3partes.asset";
        var ja = AssetDatabase.LoadAssetAtPath<Mesh>(cam); if (ja) return ja;
        var m = Object.Instantiate(orig); m.name = orig.name + "_3partes";
        var v = m.vertices; var tri = m.triangles; int nt = tri.Length / 3;
        // peças soltas por vértices compartilhados (e posições iguais, por causa das costuras de UV)
        var pai = Enumerable.Range(0, v.Length).ToArray();
        int Raiz(int i) { while (pai[i] != i) { pai[i] = pai[pai[i]]; i = pai[i]; } return i; }
        void Unir(int a, int b) { a = Raiz(a); b = Raiz(b); if (a != b) pai[a] = b; }
        var porPos = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 10000f); if (porPos.TryGetValue(k, out int j)) Unir(i, j); else porPos[k] = i; }
        for (int t = 0; t < nt; t++) { Unir(tri[t * 3], tri[t * 3 + 1]); Unir(tri[t * 3], tri[t * 3 + 2]); }
        var tam = new Dictionary<int, int>(); for (int i = 0; i < v.Length; i++) { int r = Raiz(i); tam[r] = tam.TryGetValue(r, out int c) ? c + 1 : 1; }
        int deck = tam.OrderByDescending(kv => kv.Value).First().Key;
        // eixo "para cima" do shape: o mais fino da caixa do shape, com o sinal do lado oposto aos trucks
        Bounds bd = new Bounds(), bt = new Bounds(); bool okd = false, okt = false;
        for (int i = 0; i < v.Length; i++) { if (Raiz(i) == deck) { if (!okd) { bd = new Bounds(v[i], Vector3.zero); okd = true; } else bd.Encapsulate(v[i]); } else { if (!okt) { bt = new Bounds(v[i], Vector3.zero); okt = true; } else bt.Encapsulate(v[i]); } }
        var s = bd.size; int ax = s.x < s.y ? (s.x < s.z ? 0 : 2) : (s.y < s.z ? 1 : 2);
        var cima = Vector3.zero; cima[ax] = Mathf.Sign(bd.center[ax] - bt.center[ax]); if (cima == Vector3.zero) cima[ax] = 1f;
        var shape = new List<int>(); var lixa = new List<int>(); var trucks = new List<int>();
        for (int t = 0; t < nt; t++) {
            int a = tri[t * 3], b = tri[t * 3 + 1], c = tri[t * 3 + 2];
            if (Raiz(a) != deck) { trucks.AddRange(new[] { a, b, c }); continue; }
            var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]).normalized;
            float alt = Vector3.Dot((v[a] + v[b] + v[c]) / 3f - bd.center, cima);
            if (Vector3.Dot(n, cima) > 0.55f && alt > 0f) lixa.AddRange(new[] { a, b, c }); else shape.AddRange(new[] { a, b, c });
        }
        m.subMeshCount = 3; m.SetTriangles(shape, 0); m.SetTriangles(lixa, 1); m.SetTriangles(trucks, 2); m.RecalculateBounds();
        Directory.CreateDirectory(PASTA + "/Malhas"); AssetDatabase.CreateAsset(m, cam);
        sb.AppendLine($"  malha {orig.name}: shape {shape.Count / 3} tri, lixa {lixa.Count / 3}, trucks {trucks.Count / 3} (eixo {ax}, cima {cima})");
        return m;
    }
    static Material Mat(string nome, System.Action<Material> f) {
        string cam = PASTA + "/Materials/" + nome + ".mat"; Directory.CreateDirectory(PASTA + "/Materials");
        var m = AssetDatabase.LoadAssetAtPath<Material>(cam);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, cam); }
        f(m); EditorUtility.SetDirty(m); return m;
    }
    static void Aplicar(SkinnedMeshRenderer r, Material lixa, Material trucks, StringBuilder sb) {
        var orig = r.sharedMesh; if (!orig) return;
        if (orig.name.EndsWith("_3partes")) { sb.AppendLine("  já dividido: " + r.transform.root.name); return; }
        var m = Dividir(orig, sb); r.sharedMesh = m;
        var mats = r.sharedMaterials; r.sharedMaterials = new[] { mats.Length > 0 ? mats[0] : null, lixa, trucks };
        sb.AppendLine("  aplicado: " + r.transform.root.name);
    }
    public static string Run() {
        if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
        var sb = new StringBuilder();
        var tLixa = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PipaVerse/Resources/Skate/lixa.png");
        var lixa = Mat("MAT_Skate_Lixa", m => { m.SetTexture("_BaseMap", tLixa); m.SetTextureScale("_BaseMap", new Vector2(6, 6)); m.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.13f)); m.SetFloat("_Smoothness", 0.05f); m.SetFloat("_Metallic", 0f); });
        var trucks = Mat("MAT_Skate_Trucks", m => { m.SetColor("_BaseColor", new Color(0.72f, 0.73f, 0.75f)); m.SetFloat("_Metallic", 0.9f); m.SetFloat("_Smoothness", 0.55f); });
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { PASTA })) {
            string p = AssetDatabase.GUIDToAssetPath(g);
            var raiz = PrefabUtility.LoadPrefabContents(p);
            foreach (var r in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name == "Skating_Board") Aplicar(r, lixa, trucks, sb);
            PrefabUtility.SaveAsPrefabAsset(raiz, p); PrefabUtility.UnloadPrefabContents(raiz);
        }
        var cena = GameObject.Find("Skates");
        if (cena) foreach (var r in cena.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name == "Skating_Board") Aplicar(r, lixa, trucks, sb);
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return sb.ToString();
    }
}
