// Exporta SÓ o chão do mapa atual para o Blender (mesmo formato do exp_mapa.cs): tools/mapa_blender/chao.bin + chao.json
var raiz = "D:/Pipa Verse/Pipa-Verse/tools/mapa_blender/"; System.IO.Directory.CreateDirectory(raiz);
var lista = new System.Collections.Generic.List<UnityEngine.MeshFilter>();
var ci = UnityEngine.GameObject.Find("ChaoIrregular");
foreach (var mf in ci.GetComponentsInChildren<UnityEngine.MeshFilter>(false)) lista.Add(mf);
var rc = UnityEngine.GameObject.Find("ReeloCity");
foreach (var mf in rc.GetComponentsInChildren<UnityEngine.MeshFilter>(false))
    if (mf.name == "inst24_1_tri_pedra_fff4e0_1_1_n" || mf.name == "obj15_9372b9" || mf.name == "obj18_1c2241") lista.Add(mf);
var indice = new Newtonsoft.Json.Linq.JArray(); long totalTris = 0; var vazios = new System.Collections.Generic.List<string>(); var usados = new System.Collections.Generic.HashSet<UnityEngine.Material>();
using (var bw = new System.IO.BinaryWriter(System.IO.File.Create(raiz + "chao.bin")))
{
    foreach (var mf in lista)
    {
        var r = mf.GetComponent<UnityEngine.MeshRenderer>(); var m = mf.sharedMesh;
        if (r == null || !r.enabled || m == null) continue;
        var V = m.vertices; if (V == null || V.Length == 0) { vazios.Add(mf.name + "(leg=" + m.isReadable + ")"); continue; }
        var UV = m.uv; bool temUV = UV != null && UV.Length == V.Length;
        bool combinado = m.name.StartsWith("Combined Mesh"); int ini = combinado ? r.subMeshStartIndex : 0;
        int nSub = combinado ? r.sharedMaterials.Length : m.subMeshCount;
        var mats = new Newtonsoft.Json.Linq.JArray(); var tri = new System.Collections.Generic.List<int>(); var matTri = new System.Collections.Generic.List<int>();
        for (int s = 0; s < nSub; s++)
        {
            var T = m.GetTriangles(ini + s); var mt = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null; if (mt != null) usados.Add(mt);
            mats.Add(mt != null ? mt.name : "sem"); tri.AddRange(T); for (int k = 0; k < T.Length / 3; k++) matTri.Add(s);
        }
        // compacta: só os vértices usados por este objeto
        var mapa = new System.Collections.Generic.Dictionary<int, int>(); var ordem = new System.Collections.Generic.List<int>();
        for (int k = 0; k < tri.Count; k++) { int i = tri[k]; int j; if (!mapa.TryGetValue(i, out j)) { j = ordem.Count; mapa[i] = j; ordem.Add(i); } tri[k] = j; }
        var W = new UnityEngine.Vector3[ordem.Count]; var bmin = new UnityEngine.Vector3(1e9f, 1e9f, 1e9f); var bmax = -bmin;
        for (int k = 0; k < ordem.Count; k++) { var w = combinado ? V[ordem[k]] : mf.transform.TransformPoint(V[ordem[k]]); W[k] = w; bmin = UnityEngine.Vector3.Min(bmin, w); bmax = UnityEngine.Vector3.Max(bmax, w); }
        if ((bmin - r.bounds.min).magnitude > 0.5f || (bmax - r.bounds.max).magnitude > 0.5f) vazios.Add(mf.name + "(caixa difere " + bmin + bmax + " vs " + r.bounds.min + r.bounds.max + ")");
        long pos = bw.BaseStream.Position;
        bw.Write(W.Length); bw.Write(tri.Count / 3); bw.Write(temUV ? 1 : 0);
        foreach (var w in W) { bw.Write(w.x); bw.Write(w.y); bw.Write(w.z); }
        if (temUV) foreach (var i in ordem) { bw.Write(UV[i].x); bw.Write(UV[i].y); }
        bool inverte = !combinado && mf.transform.lossyScale.x * mf.transform.lossyScale.y * mf.transform.lossyScale.z < 0;
        for (int k = 0; k < tri.Count; k += 3) { bw.Write(tri[k]); bw.Write(inverte ? tri[k + 1] : tri[k + 2]); bw.Write(inverte ? tri[k + 2] : tri[k + 1]); }
        foreach (var s in matTri) bw.Write((byte)s);
        string caminho = mf.name; var t = mf.transform.parent; string rn = "";
        while (t != null) { if (t.parent == null) { rn = t.name; break; } caminho = t.name + "/" + caminho; t = t.parent; }
        indice.Add(new Newtonsoft.Json.Linq.JObject { ["raiz"] = rn, ["nome"] = caminho, ["pos"] = pos, ["mats"] = mats });
        totalTris += tri.Count / 3;
    }
}
var cores = new Newtonsoft.Json.Linq.JObject();
foreach (var mt in usados)
{
    var c = mt.HasProperty("_Cor") ? mt.GetColor("_Cor") : mt.HasProperty("_BaseColor") ? mt.GetColor("_BaseColor") : mt.HasProperty("_Color") ? mt.color : UnityEngine.Color.gray;
    string tex = null; var tx = mt.HasProperty("_MapaCor") ? mt.GetTexture("_MapaCor") : mt.HasProperty("_BaseMap") ? mt.GetTexture("_BaseMap") : mt.HasProperty("_MainTex") ? mt.mainTexture : null;
    if (tx != null) tex = UnityEditor.AssetDatabase.GetAssetPath(tx);
    cores[mt.name] = new Newtonsoft.Json.Linq.JObject { ["cor"] = new Newtonsoft.Json.Linq.JArray(c.r, c.g, c.b), ["tex"] = tex, ["shader"] = mt.shader.name };
}
System.IO.File.WriteAllText(raiz + "chao.json", new Newtonsoft.Json.Linq.JObject { ["objetos"] = indice, ["materiais"] = cores }.ToString());
return "objetos=" + indice.Count + " tris=" + totalTris + " vazios=" + string.Join(",", vazios);
