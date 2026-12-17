// [20/10/2026] R2 — SÓ LEITURA, FORA DO PLAY: grava em tools/agentes_20-10/R2/dump as malhas (mundo, recortadas por caixa) em volta da
// frente da mecânica e da G131, para montar o contexto no Blender. Formato por objeto: int nv, int nsub, nv*3 pos, nv*2 uv, por sub: int n, n*int.
// meta.json: caminho, materiais (nome, textura base, cor, tiling). Não altera a cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.IO; using System.Collections.Generic; using System.Text;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static string Esc(string s)=>s.Replace("\\","/").Replace("\"","'");
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var cul = System.Threading.Thread.CurrentThread.CurrentCulture; System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    try {
    var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R2/dump/"; Directory.CreateDirectory(dir);
    var meta = new StringBuilder("{\"objs\":["); var mats = new Dictionary<string,string>(); int nobj=0; var log=new StringBuilder();
    foreach (var (zn, mn, mx) in new[]{ ("MEC", new Vector3(-21,-1,50.5f), new Vector3(8,7,63)), ("G131", new Vector3(-50,-1,48), new Vector3(-28,7,63)) }) {
      var cx = new Bounds(); cx.SetMinMax(mn, mx);
      foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
        if (!mr.enabled || !mr.bounds.Intersects(cx)) continue; var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh;
        if (!m.isReadable) { log.Append("ilegivel "+P(mr.transform)+"; "); continue; }
        var lg = mr.GetComponentInParent<LODGroup>(); if (lg) { var lods=lg.GetLODs(); if (lods.Length>0 && !lods[0].renderers.Contains(mr)) continue; }
        var V = m.vertices; var UV = m.uv; var M = mr.transform.localToWorldMatrix; var W = V.Select(v => M.MultiplyPoint3x4(v)).ToArray();
        bool flip = M.determinant < 0;
        var subs = new List<List<int>>(); var usados = new HashSet<int>(); int tot=0;
        for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); var l = new List<int>();
          for (int i = 0; i < t.Length; i += 3) { var c = (W[t[i]] + W[t[i+1]] + W[t[i+2]]) / 3; if (!cx.Contains(c)) continue; if(flip){l.Add(t[i]); l.Add(t[i+2]); l.Add(t[i+1]);} else {l.Add(t[i]); l.Add(t[i+1]); l.Add(t[i+2]);} }
          subs.Add(l); tot+=l.Count; }
        if (tot == 0) continue;
        // compacta vértices
        var mapa = new Dictionary<int,int>(); var VV = new List<Vector3>(); var UU = new List<Vector2>();
        foreach (var l in subs) for (int i = 0; i < l.Count; i++) { if (!mapa.TryGetValue(l[i], out var k)) { k = VV.Count; mapa[l[i]] = k; VV.Add(W[l[i]]); UU.Add(UV != null && UV.Length == V.Length ? UV[l[i]] : Vector2.zero); } l[i] = k; }
        var nome = $"{zn}_{nobj:D4}"; nobj++;
        using (var w = new BinaryWriter(File.Create(dir + nome + ".bin"))) {
          w.Write(VV.Count); w.Write(subs.Count); foreach (var p in VV) { w.Write(p.x); w.Write(p.y); w.Write(p.z); } foreach (var u in UU) { w.Write(u.x); w.Write(u.y); }
          foreach (var l in subs) { w.Write(l.Count); foreach (var k in l) w.Write(k); } }
        var sm = mr.sharedMaterials; var nomesMat = new List<string>();
        for (int s = 0; s < subs.Count; s++) { var mt = s < sm.Length ? sm[s] : null; var mnm = mt ? mt.name : "null"; nomesMat.Add(mnm);
          if (mt && !mats.ContainsKey(mnm)) { Texture tx = mt.HasProperty("_BaseMap") ? mt.GetTexture("_BaseMap") : null; if (!tx && mt.HasProperty("_MainTex")) tx = mt.GetTexture("_MainTex"); if (!tx && mt.HasProperty("_MapaCor")) tx = mt.GetTexture("_MapaCor"); if (!tx && mt.HasProperty("_Grama")) tx = mt.GetTexture("_Grama"); if (!tx) foreach (var pn in mt.GetTexturePropertyNames()) { var q = mt.GetTexture(pn); if (q && (pn.ToLower().Contains("albedo")||pn.ToLower().Contains("base")||pn.ToLower().Contains("main")||pn.ToLower().Contains("diff"))) { tx = q; break; } }
            Texture nm = mt.HasProperty("_BumpMap") ? mt.GetTexture("_BumpMap") : (mt.HasProperty("_MapaNormal") ? mt.GetTexture("_MapaNormal") : null);
            Color cor = mt.HasProperty("_Cor") ? mt.GetColor("_Cor") : mt.HasProperty("_BaseColor") ? mt.GetColor("_BaseColor") : (mt.HasProperty("_Color") ? mt.GetColor("_Color") : Color.white);
            Vector2 til = mt.HasProperty("_BaseMap") ? mt.GetTextureScale("_BaseMap") : Vector2.one; Vector2 off = mt.HasProperty("_BaseMap") ? mt.GetTextureOffset("_BaseMap") : Vector2.zero;
            float sm2 = mt.HasProperty("_Smoothness") ? mt.GetFloat("_Smoothness") : 0.3f; bool transp = mt.renderQueue >= 2450;
            mats[mnm] = $"{{\"tex\":\"{(tx ? Esc(AssetDatabase.GetAssetPath(tx)) : "")}\",\"nrm\":\"{(nm ? Esc(AssetDatabase.GetAssetPath(nm)) : "")}\",\"cor\":[{cor.r:F3},{cor.g:F3},{cor.b:F3},{cor.a:F3}],\"til\":[{til.x:F4},{til.y:F4}],\"off\":[{off.x:F4},{off.y:F4}],\"smooth\":{sm2:F2},\"transp\":{(transp?"true":"false")},\"metros\":{(mt.HasProperty("_Metros")?mt.GetFloat("_Metros"):0f):F3},\"shader\":\"{Esc(mt.shader.name)}\",\"props\":\"{string.Join(" ", mt.GetTexturePropertyNames().Where(pn=>mt.GetTexture(pn)!=null))}\"}}"; } }
        meta.Append($"{{\"arq\":\"{nome}\",\"zona\":\"{zn}\",\"caminho\":\"{Esc(P(mr.transform))}\",\"mesh\":\"{Esc(m.name)}\",\"mats\":[{string.Join(",", nomesMat.Select(x => "\"" + Esc(x) + "\""))}]}},");
      }
    }
    var js = meta.ToString().TrimEnd(',') + "],\"mats\":{" + string.Join(",", mats.Select(kv => $"\"{Esc(kv.Key)}\":{kv.Value}")) + "}}";
    File.WriteAllText(dir + "meta.json", js); return $"ok {nobj} objetos, {mats.Count} materiais; {log}";
    } finally { System.Threading.Thread.CurrentThread.CurrentCulture = cul; }
  } }
