const float CORTE = -105f;   // além disso (z menor) é o morro de casas no fim do mapa; a cidade termina em z = -100
var log = new System.Text.StringBuilder();
var pasta = "Assets/PipaVerse/Cenario/SemMorro"; if (!UnityEditor.AssetDatabase.IsValidFolder(pasta)) UnityEditor.AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario", "SemMorro");
int malhas = 0, trisTirados = 0;
foreach (var mf in UnityEngine.GameObject.Find("ReeloCity").GetComponentsInChildren<UnityEngine.MeshFilter>(true))
{
    var m = mf.sharedMesh; if (m == null || mf.name == "Panorama") continue;
    var r = mf.GetComponent<UnityEngine.Renderer>(); if (r == null || r.bounds.min.z >= CORTE) continue;
    var v = m.vertices; var w = new UnityEngine.Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = mf.transform.TransformPoint(v[i]);
    var nova = UnityEngine.Object.Instantiate(m); nova.name = m.name + "_semmorro"; int tirados = 0;
    for (int sm = 0; sm < m.subMeshCount; sm++)
    {
        var t = m.GetTriangles(sm); var fica = new System.Collections.Generic.List<int>(t.Length);
        for (int i = 0; i < t.Length; i += 3)
        {
            float zc = (w[t[i]].z + w[t[i + 1]].z + w[t[i + 2]].z) / 3f;
            if (zc < CORTE) { tirados++; continue; }
            fica.Add(t[i]); fica.Add(t[i + 1]); fica.Add(t[i + 2]);
        }
        nova.SetTriangles(fica, sm);
    }
    if (tirados == 0) continue;
    nova.RecalculateBounds();
    UnityEditor.AssetDatabase.CreateAsset(nova, pasta + "/" + mf.name + ".asset");
    mf.sharedMesh = nova; var mc = mf.GetComponent<UnityEngine.MeshCollider>(); if (mc) mc.sharedMesh = nova;
    malhas++; trisTirados += tirados;
}
log.Append("malhas cortadas=" + malhas + " triângulos tirados=" + trisTirados + " | ");
int objs = 0;
foreach (var raiz in new[] { "ModelosCenario", "Vasos", "ChaoIrregular", "Colisao", "ColisaoCamera", "Moradores" })
{
    var g = UnityEngine.GameObject.Find(raiz); if (g == null) continue; var apagar = new System.Collections.Generic.List<UnityEngine.GameObject>();
    foreach (UnityEngine.Transform c in g.transform)
    {
        UnityEngine.Bounds b; var rs = c.GetComponentsInChildren<UnityEngine.Renderer>(true); var cs = c.GetComponentsInChildren<UnityEngine.Collider>(true);
        if (rs.Length > 0) { b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds); }
        else if (cs.Length > 0) { b = cs[0].bounds; foreach (var x in cs) b.Encapsulate(x.bounds); }
        else continue;
        if (b.max.z < CORTE) apagar.Add(c.gameObject);
    }
    foreach (var a in apagar) UnityEngine.Object.DestroyImmediate(a);
    log.Append(raiz + " apagados=" + apagar.Count + " | "); objs += apagar.Count;
}
UnityEditor.AssetDatabase.SaveAssets();
var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
return log.ToString();
