// [07/10/2026] Desempenho (Eduardo: "o jogo tá travando bastante no play"; medido: as janelas/portas/vasos dos assets custavam
// ~40 ms por quadro — 25 mil objetos de 2500 triângulos). Para cada grupo Aberturas_LOD (prédio ou casa): junta todas as peças
// numa malha só por material (LOD0) + uma versão simplificada por agrupamento de vértices (LOD1), apaga as peças soltas e
// refaz o LODGroup: LOD0 até 18 % da tela, LOD1 até 3 % (prédios com janela procedural atrás: até 8 %). Malhas em
// Cenario/ReeloCity/Aberturas/Combinadas_<lote>.asset. Em lotes de 300 grupos (tools/malha/unity/combinar_ini.txt).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string P = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/"; const int LOTE = 60;
    int ini = int.Parse(System.IO.File.ReadAllText(P + "combinar_ini.txt").Trim());
    var cidade = GameObject.Find("ReeloCityBairros");
    var grupos = cidade.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Aberturas_LOD").OrderBy(t => Cam(t)).ToList();
    var arq = $"Assets/PipaVerse/Cenario/ReeloCity/Aberturas/Combinadas_{ini:00000}.asset";
    if (AssetDatabase.LoadMainAssetAtPath(arq)) AssetDatabase.DeleteAsset(arq);
    Mesh primeiro = null; int feitos = 0, pecas = 0; long triAntes = 0, tri0 = 0, tri1 = 0;
    var simplCache = new Dictionary<Mesh, Mesh>();
    for (int gi = ini; gi < Mathf.Min(grupos.Count, ini + LOTE); gi++) {
        var g = grupos[gi]; if (g.Find("LOD0")) continue;
        var mfs = g.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh).ToList(); if (mfs.Count == 0) continue;
        bool casa = g.parent.name.StartsWith("Casa_Nova");
        // por material: lista de (malha, submalha, matriz relativa ao grupo)
        var porMat = new Dictionary<Material, List<CombineInstance>>(); var porMat1 = new Dictionary<Material, List<CombineInstance>>();
        var W = g.worldToLocalMatrix;
        foreach (var f in mfs) {
            var mr = f.GetComponent<MeshRenderer>(); var m = f.sharedMesh; var M = W * f.transform.localToWorldMatrix; triAntes += m.triangles.Length / 3; pecas++;
            if (!simplCache.TryGetValue(m, out var ms)) { ms = Simplificar(m, Mathf.Max(0.05f, m.bounds.size.magnitude / 18f)); simplCache[m] = ms; }
            for (int s = 0; s < m.subMeshCount && s < mr.sharedMaterials.Length; s++) {
                var mat = mr.sharedMaterials[s]; if (!mat) continue;
                if (!porMat.ContainsKey(mat)) { porMat[mat] = new List<CombineInstance>(); porMat1[mat] = new List<CombineInstance>(); }
                porMat[mat].Add(new CombineInstance { mesh = m, subMeshIndex = s, transform = M });
                if (!f.name.StartsWith("Vaso") && ms.GetTriangles(s).Length > 0) porMat1[mat].Add(new CombineInstance { mesh = ms, subMeshIndex = s, transform = M });
            }
        }
        Mesh Junta(Dictionary<Material, List<CombineInstance>> d, string nome, out Material[] mats) {
            // montagem manual (CombineMeshes derrubou o Unity): vértice/normal/uv no espaço do grupo, uma submalha por material
            var V = new List<Vector3>(); var N = new List<Vector3>(); var UV = new List<Vector2>(); var subs = new List<List<int>>(); var ms = new List<Material>();
            foreach (var kv in d) {
                if (kv.Value.Count == 0) continue; var T = new List<int>();
                foreach (var ci in kv.Value) {
                    var mm = ci.mesh; var vv = mm.vertices; var nn = mm.normals; var uu = mm.uv; var M = ci.transform; int b = V.Count;
                    var tri = mm.GetTriangles(ci.subMeshIndex); var usados = new Dictionary<int, int>();
                    foreach (var t in tri) {
                        if (!usados.TryGetValue(t, out var nt)) { nt = V.Count; usados[t] = nt; V.Add(M.MultiplyPoint3x4(vv[t]));
                            N.Add(nn != null && nn.Length == vv.Length ? M.MultiplyVector(nn[t]).normalized : Vector3.up); UV.Add(uu != null && uu.Length == vv.Length ? uu[t] : Vector2.zero); }
                        T.Add(nt);
                    }
                }
                subs.Add(T); ms.Add(kv.Key);
            }
            var r = new Mesh { name = nome, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            r.SetVertices(V); r.SetNormals(N); r.SetUVs(0, UV); r.subMeshCount = subs.Count; for (int k = 0; k < subs.Count; k++) r.SetTriangles(subs[k], k, false);
            r.RecalculateBounds(); mats = ms.ToArray(); return r;
        }
        var m0 = Junta(porMat, Cam(g).Replace("ReeloCityBairros/", "") + "_LOD0", out var mats0); var m1 = Junta(porMat1, Cam(g).Replace("ReeloCityBairros/", "") + "_LOD1", out var mats1);
        if (!primeiro) { AssetDatabase.CreateAsset(m0, arq); primeiro = m0; } else AssetDatabase.AddObjectToAsset(m0, arq);
        AssetDatabase.AddObjectToAsset(m1, arq);
        tri0 += m0.triangles.Length / 3; tri1 += m1.triangles.Length / 3;
        foreach (var f in mfs) Object.DestroyImmediate(f.gameObject);
        var go0 = new GameObject("LOD0"); go0.transform.SetParent(g, false); go0.AddComponent<MeshFilter>().sharedMesh = m0; var r0 = go0.AddComponent<MeshRenderer>(); r0.sharedMaterials = mats0;
        var go1 = new GameObject("LOD1"); go1.transform.SetParent(g, false); go1.AddComponent<MeshFilter>().sharedMesh = m1; var r1 = go1.AddComponent<MeshRenderer>(); r1.sharedMaterials = mats1;
        r1.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var lod = g.GetComponent<LODGroup>() ?? g.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(0.18f, new Renderer[] { r0 }), new LOD(casa ? 0.03f : 0.08f, new Renderer[] { r1 }) }); lod.RecalculateBounds();
        feitos++;
    }
    foreach (var m in simplCache.Values) Object.DestroyImmediate(m);
    AssetDatabase.SaveAssets();
    int prox = ini + LOTE; System.IO.File.WriteAllText(P + "combinar_ini.txt", prox < grupos.Count ? prox.ToString() : "FIM");
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cidade.scene);
    return $"grupos {ini}..{Mathf.Min(grupos.Count, ini + LOTE) - 1} de {grupos.Count}: {feitos} combinados, {pecas} peças -> 2 objetos cada; tris {triAntes} -> LOD0 {tri0} / LOD1 {tri1}";
}
static Mesh Simplificar(Mesh m, float c) {
    var V = m.vertices; var mapa = new Dictionary<Vector3Int, int>(); var soma = new List<Vector3>(); var cont = new List<int>(); var idx = new int[V.Length];
    for (int i = 0; i < V.Length; i++) { var k = new Vector3Int(Mathf.FloorToInt(V[i].x / c), Mathf.FloorToInt(V[i].y / c), Mathf.FloorToInt(V[i].z / c));
        if (!mapa.TryGetValue(k, out var j)) { j = soma.Count; mapa[k] = j; soma.Add(Vector3.zero); cont.Add(0); } soma[j] += V[i]; cont[j]++; idx[i] = j; }
    var uv = m.uv; var uvs = new Vector2[soma.Count]; if (uv != null && uv.Length == V.Length) for (int i = 0; i < V.Length; i++) uvs[idx[i]] = uv[i];
    var o = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; o.SetVertices(soma.Select((s, i) => s / cont[i]).ToList()); o.uv = uvs; o.subMeshCount = m.subMeshCount;
    for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s); var nt = new List<int>(); var vis = new HashSet<long>();
        for (int k = 0; k < T.Length; k += 3) { int a = idx[T[k]], b = idx[T[k + 1]], d = idx[T[k + 2]]; if (a == b || b == d || a == d) continue;
            int lo = Mathf.Min(a, Mathf.Min(b, d)), hi = Mathf.Max(a, Mathf.Max(b, d)); long key = ((long)lo * 1000003L + (a + b + d)) * 1000003L + hi; if (!vis.Add(key)) continue; nt.Add(a); nt.Add(b); nt.Add(d); }
        o.SetTriangles(nt, s); }
    o.RecalculateNormals(); o.RecalculateBounds(); return o;
}
static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
