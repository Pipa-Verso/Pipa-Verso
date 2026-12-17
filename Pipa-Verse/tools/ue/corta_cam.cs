const float CORTE = -105f; var log = new System.Text.StringBuilder(); int tot = 0, nm = 0;
foreach (var raizNome in new[] { "ColisaoCamera", "Colisao", "ReeloCity" })
{
    var raiz = UnityEngine.GameObject.Find(raizNome); if (raiz == null) continue;
    foreach (var mc in raiz.GetComponentsInChildren<UnityEngine.MeshCollider>(true))
    {
        var m = mc.sharedMesh; if (m == null || mc.bounds.min.z >= CORTE || mc.gameObject.name == "Panorama") continue;
        var v = m.vertices; var w = new UnityEngine.Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = mc.transform.TransformPoint(v[i]);
        var nova = UnityEngine.Object.Instantiate(m); nova.name = m.name + "_semmorro"; int tirados = 0;
        for (int sm = 0; sm < m.subMeshCount; sm++)
        {
            var t = m.GetTriangles(sm); var fica = new System.Collections.Generic.List<int>(t.Length);
            for (int i = 0; i < t.Length; i += 3) { float zc = (w[t[i]].z + w[t[i + 1]].z + w[t[i + 2]].z) / 3f; if (zc < CORTE) { tirados++; continue; } fica.Add(t[i]); fica.Add(t[i + 1]); fica.Add(t[i + 2]); }
            nova.SetTriangles(fica, sm);
        }
        if (tirados == 0) continue;
        UnityEditor.AssetDatabase.CreateAsset(nova, "Assets/PipaVerse/Cenario/SemMorro/col_" + raizNome + "_" + mc.gameObject.name + "_" + mc.GetInstanceID() + ".asset");
        mc.sharedMesh = null; mc.sharedMesh = nova; nm++; tot += tirados;
    }
}
UnityEditor.AssetDatabase.SaveAssets();
var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
UnityEngine.Physics.SyncTransforms();
// o que ainda sobra de colisor (fora terreno) na encosta
var chao = UnityEngine.GameObject.Find("ChaoIrregular"); var cols = new System.Collections.Generic.HashSet<UnityEngine.Collider>(chao.GetComponentsInChildren<UnityEngine.Collider>(true));
var sobra = new System.Collections.Generic.Dictionary<string, int>();
for (float x = -160; x <= 160; x += 20) for (float z = -230; z <= -115; z += 20)
{
    float y = -999; foreach (var h in UnityEngine.Physics.RaycastAll(new UnityEngine.Vector3(x, 300, z), UnityEngine.Vector3.down, 600)) if (cols.Contains(h.collider) && h.point.y > y) y = h.point.y;
    foreach (var c in UnityEngine.Physics.OverlapSphere(new UnityEngine.Vector3(x, y + 2, z), 2.5f)) if (!cols.Contains(c)) sobra[c.name] = (sobra.TryGetValue(c.name, out var k) ? k : 0) + 1;
}
log.Append("colisores cortados=" + nm + " tris=" + tot + " | sobra na encosta: "); foreach (var kv in sobra) log.Append(kv.Key + "x" + kv.Value + " ");
return log.ToString();
