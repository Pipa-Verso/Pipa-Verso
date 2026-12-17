// [07/10/2026] Fachada de escritório (Poliigon_BuildingFacadeOffice_11934) em torres/prédios altos do Centro (Eduardo: "como a
// textura já tem tudo o que esses prédios precisam pode deixar apenas os blocos com a textura"). Escolhidos: torres de fachada
// bege/cinza (T1, T4, T5, T6, T10, T11, T12; vidro e redonda ficam) e prédios com 30 m ou mais. Em cada um: o Corpo vira bloco
// com a textura (paredes refeitas: térreo = faixa de lojas da textura, 4,5 m; cada andar = uma faixa de andar, 3,2 m; 24 m de
// largura por repetição), e janelas, lojas, toldos, sacadas, marquises e aberturas são desligados (escada de mão e caixa d'água
// ficam). Desfazer: fachada_desfazer.json. Só fora do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string T = "Assets/PipaVerse/Texturas/Novas/"; const string MAT = T + "Fachada_escritorio.mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(MAT);
    if (!mat) {
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Fachada_escritorio" };
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "fachada_cor.jpg")); mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "fachada_normal.png"));
        mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_Smoothness", 0.12f); mat.SetFloat("_Metallic", 0f); mat.enableInstancing = true;
        AssetDatabase.CreateAsset(mat, MAT);
    }
    var centro = GameObject.Find("ReeloCityBairros/Bairro_Centro").transform;
    var torres = new[] { "T1_", "T4_", "T5_", "T6_", "T10_", "T11_", "T12_" };
    var dados = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/centro/centro_dados.json"));
    var altos = new HashSet<string>(((JArray)dados["predios"]).Where(p => (float)p["altura"] >= 30f && ((string)p["nome"]).StartsWith("Predio_")).Select(p => (string)p["nome"]));
    var escolhidos = centro.Cast<Transform>().Where(t => t.gameObject.activeSelf && ((t.name.StartsWith("Torre_") && torres.Any(x => t.name.Contains(x))) || altos.Contains(t.name))).ToList();
    var desf = new JObject(); int n = 0; var nomes = new List<string>();
    const float HT = 4.5f, HA = 3.2f, LARG = 24f, VG = 0.336f, VA = (1f - VG) / 5f;
    if (!AssetDatabase.IsValidFolder("Assets/PipaVerse/Cenario/ReeloCity/Fachadas")) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity", "Fachadas");
    foreach (var p in escolhidos) {
        if (p.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("Batentes"))) continue;    // loja com interior: fica
        var corpo = p.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.StartsWith("Corpo")); if (!corpo) continue;
        var mf = corpo.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var W = corpo.transform.localToWorldMatrix; var Wi = corpo.transform.worldToLocalMatrix;
        var V = m.vertices.Select(v => W.MultiplyPoint3x4(v)).ToArray(); var tris = m.triangles;
        float y0 = V.Min(v => v.y), y1 = V.Max(v => v.y);
        // paredes: triângulos com normal horizontal agrupados por plano (normal arredondada + distância)
        var paredes = new Dictionary<(int, int, int), List<int>>(); var outros = new List<int>();
        for (int k = 0; k < tris.Length; k += 3) {
            var a = V[tris[k]]; var b = V[tris[k + 1]]; var c = V[tris[k + 2]]; var nr = Vector3.Cross(b - a, c - a); if (nr.sqrMagnitude < 1e-8f) continue; nr.Normalize();
            if (Mathf.Abs(nr.y) > 0.3f) { outros.Add(k); continue; }
            var nh = new Vector3(nr.x, 0, nr.z).normalized; var key = (Mathf.RoundToInt(nh.x * 20), Mathf.RoundToInt(nh.z * 20), Mathf.RoundToInt(Vector3.Dot(a, nh) * 2));
            if (!paredes.ContainsKey(key)) paredes[key] = new List<int>(); paredes[key].Add(k);
        }
        if (paredes.Count > 12) continue;                                   // fachada curva: fica como está
        var NV = new List<Vector3>(); var NUV = new List<Vector2>(); var TP = new List<int>(); var TO = new List<int>();
        foreach (var kv in paredes) {
            var nh = new Vector3(kv.Key.Item1 / 20f, 0, kv.Key.Item2 / 20f).normalized; var tg = Vector3.Cross(Vector3.up, nh);
            var pts = kv.Value.SelectMany(k => new[] { V[tris[k]], V[tris[k + 1]], V[tris[k + 2]] }).ToList();
            float u0 = pts.Min(q => Vector3.Dot(q, tg)), u1 = pts.Max(q => Vector3.Dot(q, tg)); float d = Vector3.Dot(pts[0], nh);
            float fy0 = pts.Min(q => q.y), fy1 = pts.Max(q => q.y);
            Vector3 P(float u, float y) => tg * u + nh * d + Vector3.up * y;
            void Quad(float ya, float yb, float va, float vb) {
                int b = NV.Count; NV.Add(P(u0, ya)); NV.Add(P(u1, ya)); NV.Add(P(u1, yb)); NV.Add(P(u0, yb));
                float ua = u0 / LARG, ub = u1 / LARG; NUV.Add(new Vector2(ua, va)); NUV.Add(new Vector2(ub, va)); NUV.Add(new Vector2(ub, vb)); NUV.Add(new Vector2(ua, vb));
                TP.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            float y = fy0; float yt = Mathf.Min(fy1, fy0 + HT); if (yt > y) { Quad(y, yt, 0, VG * (yt - y) / HT); y = yt; }
            int andar = 0;
            while (y < fy1 - 0.05f) { float yb = Mathf.Min(fy1, y + HA); int faixa = 1 + andar % 4; float va = VG + VA * faixa; Quad(y, yb, va, va + VA * (yb - y) / HA); y = yb; andar++; }
        }
        // confere o sentido das faces (normal para fora)
        for (int k = 0; k < TP.Count; k += 6) {
            var a = NV[TP[k]]; var b = NV[TP[k + 1]]; var c = NV[TP[k + 2]]; var nr = Vector3.Cross(b - a, c - a); var centroP = corpo.bounds.center; var meio = (a + b + c) / 3f;
            if (Vector3.Dot(nr, meio - centroP) < 0) for (int q = 0; q < 6; q += 3) { var t = TP[k + q + 1]; TP[k + q + 1] = TP[k + q + 2]; TP[k + q + 2] = t; }
        }
        foreach (var k in outros) { for (int q = 0; q < 3; q++) { TO.Add(NV.Count); NV.Add(V[tris[k + q]]); NUV.Add(new Vector2(V[tris[k + q]].x / 8f, V[tris[k + q]].z / 8f)); } }
        var nova = new Mesh { name = m.name + "_fachada", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        nova.SetVertices(NV.Select(v => Wi.MultiplyPoint3x4(v)).ToList()); nova.SetUVs(0, NUV); nova.subMeshCount = 2; nova.SetTriangles(TP, 0); nova.SetTriangles(TO, 1);
        nova.RecalculateNormals(); nova.RecalculateTangents(); nova.RecalculateBounds();
        var arq = "Assets/PipaVerse/Cenario/ReeloCity/Fachadas/" + p.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(nova, arq);
        var laje = corpo.sharedMaterials.Length > 1 ? corpo.sharedMaterials[corpo.sharedMaterials.Length - 1] : corpo.sharedMaterials[0];
        var o = new JObject { ["mesh"] = AssetDatabase.GetAssetPath(m) + "#" + m.name, ["mats"] = new JArray(corpo.sharedMaterials.Select(x => AssetDatabase.GetAssetPath(x) + "#" + x.name)) };
        mf.sharedMesh = nova; corpo.sharedMaterials = new[] { mat, laje }; var mc = corpo.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = nova;
        var desl = new JArray();
        foreach (var c in p.GetComponentsInChildren<Transform>(true).Where(t => t.parent == p || t.parent == corpo.transform))
            if (System.Text.RegularExpressions.Regex.IsMatch(c.name, "^(Janelas|Terreo_lojas|Toldos|Sacadas|Marquise|Vitrines|Faixa|Bandas|Letreiro|Aberturas_LOD|Porta|Vaso)") && c.gameObject.activeSelf) { c.gameObject.SetActive(false); desl.Add(c.name); }
        o["desligados"] = desl; desf[p.name] = o; n++; nomes.Add(p.name);
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/fachada_desfazer.json", desf.ToString());
    AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(centro.gameObject.scene);
    return $"prédios com fachada de escritório: {n} ({string.Join(", ", nomes)})";
} }
