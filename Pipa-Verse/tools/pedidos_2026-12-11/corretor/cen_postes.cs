using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  static int Mask => PipaVerse.Tri.MascaraCenario;
  // 0 nada, 1 rua, 2 calçada, 3 canteiro, 4 outro chão, 5 obstáculo (prédio etc.)
  public static int Chao(Vector3 p, out float y) {
    y = 0; var hs = Physics.RaycastAll(new Vector3(p.x, 120f, p.z), Vector3.down, 240f, Mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
    var l = hs.Where(h => h.collider.attachedRigidbody == null).ToList();
    for (int i = 0; i < l.Count; i++) { int t = Tipo(l[i]); if (t == 5 && l.Skip(i + 1).Any(o => o.point.y < l[i].point.y - 2.9f)) continue; y = l[i].point.y; return t; }
    return 0; }
  static Dictionary<Mesh, int[]> cacheSub = new Dictionary<Mesh, int[]>();
  public static int Tipo(RaycastHit h) {
    string n = h.collider.name; string mat = null;
    var mc = h.collider as MeshCollider; var r = h.collider.GetComponent<Renderer>();
    if (r == null) { var lod0 = h.collider.transform.Find(h.collider.name + "_LOD0"); if (lod0 != null) r = lod0.GetComponent<Renderer>(); }
    if (mc != null && mc.sharedMesh != null && r != null && h.triangleIndex >= 0) {
      var m = mc.sharedMesh; var mf = r.GetComponent<MeshFilter>();
      if (!cacheSub.TryGetValue(m, out var ini)) { ini = new int[m.subMeshCount]; for (int i = 0; i < m.subMeshCount; i++) ini[i] = (int)m.GetSubMesh(i).indexStart / 3; cacheSub[m] = ini; }
      if (mf != null && mf.sharedMesh == m || r.sharedMaterials.Length == m.subMeshCount) {
        int s = 0; for (int i = 0; i < ini.Length; i++) if (h.triangleIndex >= ini[i]) s = i;
        if (s < r.sharedMaterials.Length && r.sharedMaterials[s] != null) mat = r.sharedMaterials[s].name; } }
    string k = (mat ?? n).ToLowerInvariant(), nn = n.ToLowerInvariant();
    if (k.Contains("asfalto") || k.Contains("faixa")) return 1;
    if (k.Contains("grama_canteiro")) return 3;
    if (k.Contains("calcada") || k.Contains("meio_fio") || k.Contains("passeio") || nn.Contains("calcada") || nn == "guia") return 2;
    if (mat == null && (nn.StartsWith("asfalto"))) return 1;
    if (nn.Contains("canteiro") || nn.Contains("ilhas")) return 3;
    if (h.normal.y < 0.85f) return 5;
    if (nn.Contains("chao") || nn.Contains("lote") || nn.Contains("quadra") || nn.Contains("praca") || nn.Contains("preench") || nn.Contains("grama") || nn.Contains("terreno") || nn.Contains("patamar") || nn.Contains("morro")) return 4;
    return 5; }
  static bool EhChao(Collider c) { var r = c.GetComponent<Renderer>(); string n = c.name.ToLowerInvariant();
    return n.Contains("asfalto") || n.Contains("calcada") || n.Contains("canteiro") || n.Contains("ilhas") || n.Contains("chao") || n.Contains("lote") || n.Contains("quadra") || n.Contains("preench") || n.Contains("grama") || n == "guia" || n.Contains("rua") || n.Contains("lod") || n.Contains("patamar") || n.Contains("morro") || n.Contains("praca_piso"); }

  public static string Run() { Physics.SyncTransforms(); var c=new Dictionary<int,int>(); var sb=new StringBuilder();
    var ps = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(t=>t.name.StartsWith("RE0812_Poste")).ToList();
    foreach (var t in ps) { var r=t.GetComponentsInChildren<Renderer>(); if(r.Length==0) continue; Bounds b=r[0].bounds; foreach(var q in r) b.Encapsulate(q.bounds);
      // pé = ponto mais baixo; usa a posição do transform
      var haste=r[0]; var mf=haste.GetComponent<MeshFilter>(); Vector3 p=haste.bounds.center; p.y=0;
      if (mf&&mf.sharedMesh&&mf.sharedMesh.isReadable){ var vs=mf.sharedMesh.vertices.Select(v=>haste.transform.TransformPoint(v)).ToList(); float mn=vs.Min(v=>v.y); var pe=vs.Where(v=>v.y<mn+0.3f).ToList(); p=new Vector3(pe.Average(v=>v.x),0,pe.Average(v=>v.z)); }
      int k=Chao(p,out float y); c[k]=c.TryGetValue(k,out var v)?v+1:1; if(k==1||k==5||k==0) sb.Append($"{t.name}/{haste.name}({p.x:F1},{p.z:F1})k={k} "); }
    return "postes="+ps.Count+" "+string.Join(" ",c.Select(x=>x.Key+"="+x.Value))+" | "+sb; } }
