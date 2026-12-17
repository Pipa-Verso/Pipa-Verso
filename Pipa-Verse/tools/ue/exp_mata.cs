// MataEncosta por instâncias: malhas únicas (locais) em mata.bin + lista de instâncias com matriz local->mundo em mata.json
var raiz = "D:/Pipa Verse/Pipa-Verse/tools/mapa_blender/";
var go = UnityEngine.GameObject.Find("MataEncosta");
var malhas = new System.Collections.Generic.Dictionary<string, UnityEngine.Mesh>(); var porContagem = new System.Collections.Generic.Dictionary<int, string>();
var inst = new Newtonsoft.Json.Linq.JArray(); int semFonte = 0; var usados = new System.Collections.Generic.HashSet<UnityEngine.Material>();
var filtros = go.GetComponentsInChildren<UnityEngine.MeshFilter>(false);
foreach (var mf in filtros) {   // primeiro: fontes conhecidas
    var src = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(mf); var m = mf.sharedMesh;
    var sm = src != null ? src.sharedMesh : (m != null && !m.name.StartsWith("Combined") ? m : null);
    if (sm == null) continue;
    string k = sm.name + "_" + sm.vertexCount; if (!malhas.ContainsKey(k)) { malhas[k] = sm; porContagem[sm.vertexCount] = k; }
}
foreach (var mf in filtros) {
    var r = mf.GetComponent<UnityEngine.MeshRenderer>(); if (r == null || !r.enabled) continue;
    var src = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(mf); var m = mf.sharedMesh;
    var sm = src != null ? src.sharedMesh : (m != null && !m.name.StartsWith("Combined") ? m : null);
    string k = null;
    if (sm != null) k = sm.name + "_" + sm.vertexCount;
    else {   // combinado sem fonte: casa pela contagem de vértices da fatia
        var usadosV = new System.Collections.Generic.HashSet<int>(); int ini = r.subMeshStartIndex;
        for (int s = 0; s < r.sharedMaterials.Length && ini + s < m.subMeshCount; s++) foreach (var i in m.GetTriangles(ini + s)) usadosV.Add(i);
        if (porContagem.ContainsKey(usadosV.Count)) k = porContagem[usadosV.Count]; else { semFonte++; continue; }
    }
    foreach (var mt in r.sharedMaterials) if (mt != null) usados.Add(mt);
    var M = mf.transform.localToWorldMatrix; var arr = new Newtonsoft.Json.Linq.JArray();
    for (int i = 0; i < 16; i++) arr.Add(M[i / 4, i % 4]);
    string caminho = mf.name; var t = mf.transform.parent; while (t != null && t.parent != null) { caminho = t.name + "/" + caminho; t = t.parent; }
    inst.Add(new Newtonsoft.Json.Linq.JObject { ["nome"] = caminho, ["malha"] = k, ["M"] = arr, ["mats"] = new Newtonsoft.Json.Linq.JArray(System.Array.ConvertAll(r.sharedMaterials, x => x != null ? x.name : "sem")) });
}
var idx = new Newtonsoft.Json.Linq.JObject();
using (var bw = new System.IO.BinaryWriter(System.IO.File.Create(raiz + "mata.bin")))
    foreach (var kv in malhas) {
        var m = kv.Value; var V = m.vertices; var UV = m.uv; bool temUV = UV != null && UV.Length == V.Length;
        var tri = new System.Collections.Generic.List<int>(); var matTri = new System.Collections.Generic.List<int>();
        for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s); tri.AddRange(T); for (int q = 0; q < T.Length / 3; q++) matTri.Add(s); }
        long pos = bw.BaseStream.Position; bw.Write(V.Length); bw.Write(tri.Count / 3); bw.Write(temUV ? 1 : 0);
        foreach (var v in V) { bw.Write(v.x); bw.Write(v.y); bw.Write(v.z); }
        if (temUV) foreach (var u in UV) { bw.Write(u.x); bw.Write(u.y); }
        for (int q = 0; q < tri.Count; q += 3) { bw.Write(tri[q]); bw.Write(tri[q + 2]); bw.Write(tri[q + 1]); }
        foreach (var s in matTri) bw.Write((byte)s);
        idx[kv.Key] = new Newtonsoft.Json.Linq.JObject { ["pos"] = pos, ["sub"] = m.subMeshCount, ["path"] = UnityEditor.AssetDatabase.GetAssetPath(m) };
    }
var cores = new Newtonsoft.Json.Linq.JObject();
foreach (var mt in usados) {
    var c = mt.HasProperty("_Cor") ? mt.GetColor("_Cor") : mt.HasProperty("_BaseColor") ? mt.GetColor("_BaseColor") : mt.HasProperty("_Color") ? mt.color : UnityEngine.Color.gray;
    string tex = null; var tx = mt.HasProperty("_MapaCor") ? mt.GetTexture("_MapaCor") : mt.HasProperty("_BaseMap") ? mt.GetTexture("_BaseMap") : mt.HasProperty("_MainTex") ? mt.mainTexture : null;
    if (tx != null) tex = UnityEditor.AssetDatabase.GetAssetPath(tx);
    cores[mt.name] = new Newtonsoft.Json.Linq.JObject { ["cor"] = new Newtonsoft.Json.Linq.JArray(c.r, c.g, c.b), ["tex"] = tex, ["shader"] = mt.shader.name };
}
System.IO.File.WriteAllText(raiz + "mata.json", new Newtonsoft.Json.Linq.JObject { ["malhas"] = idx, ["instancias"] = inst, ["materiais"] = cores }.ToString());
return "malhas=" + malhas.Count + " instancias=" + inst.Count + " semFonte=" + semFonte;
