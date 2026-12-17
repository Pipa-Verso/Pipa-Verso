// [07/10/2026] Converte as peças soltas (Janela_asset/Porta_asset/Vaso_asset dos prédios e Janela/Porta/Vaso das casas novas) em
// dados de instância do AberturasInstanciadas (uma malha por asset na memória). Gera a versão simplificada (LOD longe) de cada
// asset uma vez. Apaga as peças soltas. Só fora do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string F = "Assets/PipaVerse/Cenario/ReeloCity/Aberturas/";
    var cidade = GameObject.Find("ReeloCityBairros");
    // 2ª leva (07/10): janelas e vasos dos assets já existentes em todos os bairros (Vila, Laje Nova, Centro, Parque): só janela e
    // vaso — portas podem ser de interação e ficam como objeto
    var pecas = cidade.GetComponentsInChildren<MeshRenderer>(true).Where(r => { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || r.GetComponent<Collider>()) return false;
        var n = mf.sharedMesh.name; return (n.StartsWith("AbGLB_janela") || n.StartsWith("PlantaGLB_")) && r.transform.parent && r.transform.parent.name != "AberturasInstanciadas"; }).ToList();
    var validas = pecas.Where(r => r.transform.parent && r.transform.parent.gameObject.activeInHierarchy && !r.transform.parent.name.StartsWith("Balcao") && r.gameObject.activeSelf).ToList();
    var grupos = validas.GroupBy(r => r.GetComponent<MeshFilter>().sharedMesh.GetInstanceID() + "|" + string.Join(",", r.sharedMaterials.Select(m => m ? m.GetInstanceID() : 0))).ToList();
    var lista = new List<(Mesh perto, Mesh longe, Material[] mats, bool soPerto, List<Matrix4x4> ms)>();
    foreach (var g in grupos) {
        var r0 = g.First(); var mesh = r0.GetComponent<MeshFilter>().sharedMesh; bool vaso = mesh.name.StartsWith("PlantaGLB_");
        foreach (var m in r0.sharedMaterials) if (m && !m.enableInstancing) { m.enableInstancing = true; EditorUtility.SetDirty(m); }
        Mesh longe = null;
        if (!vaso) {
            var arq = F + "Longe_" + mesh.name.Replace(".", "_") + ".asset"; longe = AssetDatabase.LoadAssetAtPath<Mesh>(arq);
            if (!longe) { longe = Simplificar(mesh, Mathf.Max(0.04f, mesh.bounds.size.magnitude / 14f)); longe.name = mesh.name + "_longe"; AssetDatabase.CreateAsset(longe, arq); }
        }
        lista.Add((mesh, longe, r0.sharedMaterials, vaso, g.Select(r => r.transform.localToWorldMatrix).ToList()));
    }
    var dados = F + "aberturas_instancias_2.bytes";
    using (var bw = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.GetFullPath(dados))))
        foreach (var it in lista) { bw.Write(it.ms.Count); foreach (var m in it.ms) for (int k = 0; k < 16; k++) bw.Write(m[k / 4, k % 4]); }
    AssetDatabase.ImportAsset(dados);
    var velho = cidade.transform.Find("AberturasInstanciadas_2"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var go = new GameObject("AberturasInstanciadas_2"); go.transform.SetParent(cidade.transform, false);
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.AberturasInstanciadas")).First(t => t != null);
    var comp = go.AddComponent(tipo); var so = new SerializedObject(comp); var pp = so.FindProperty("Pecas"); pp.arraySize = lista.Count;
    for (int i = 0; i < lista.Count; i++) { var e = pp.GetArrayElementAtIndex(i); e.FindPropertyRelative("Perto").objectReferenceValue = lista[i].perto; e.FindPropertyRelative("Longe").objectReferenceValue = lista[i].longe;
        var mm = e.FindPropertyRelative("Materiais"); mm.arraySize = lista[i].mats.Length; for (int k = 0; k < lista[i].mats.Length; k++) mm.GetArrayElementAtIndex(k).objectReferenceValue = lista[i].mats[k];
        e.FindPropertyRelative("SoPerto").boolValue = lista[i].soPerto; }
    so.FindProperty("Dados").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(dados); so.ApplyModifiedProperties();
    foreach (var r in validas) { if (r.transform.childCount == 0) Object.DestroyImmediate(r.gameObject); else Object.DestroyImmediate(r); }
    AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cidade.scene);
    return $"peças {validas.Count} (descartadas {pecas.Count - validas.Count} em prédio desligado/balcão) em {lista.Count} tipos: " + string.Join(", ", lista.Select(l => l.perto.name + "=" + l.ms.Count));
}
static Mesh Simplificar(Mesh m, float c) {
    var V = m.vertices; var mapa = new Dictionary<Vector3Int, int>(); var soma = new List<Vector3>(); var cont = new List<int>(); var idx = new int[V.Length];
    for (int i = 0; i < V.Length; i++) { var k = new Vector3Int(Mathf.FloorToInt(V[i].x / c), Mathf.FloorToInt(V[i].y / c), Mathf.FloorToInt(V[i].z / c));
        if (!mapa.TryGetValue(k, out var j)) { j = soma.Count; mapa[k] = j; soma.Add(Vector3.zero); cont.Add(0); } soma[j] += V[i]; cont[j]++; idx[i] = j; }
    var uv = m.uv; var uvs = new Vector2[soma.Count]; if (uv != null && uv.Length == V.Length) for (int i = 0; i < V.Length; i++) uvs[idx[i]] = uv[i];
    var o = new Mesh(); o.SetVertices(soma.Select((s, i) => s / cont[i]).ToList()); o.uv = uvs; o.subMeshCount = m.subMeshCount;
    for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s); var nt = new List<int>();
        for (int k = 0; k < T.Length; k += 3) { int a = idx[T[k]], b = idx[T[k + 1]], d = idx[T[k + 2]]; if (a == b || b == d || a == d) continue; nt.Add(a); nt.Add(b); nt.Add(d); }
        o.SetTriangles(nt, s); }
    o.RecalculateNormals(); o.RecalculateBounds(); return o;
}
}
