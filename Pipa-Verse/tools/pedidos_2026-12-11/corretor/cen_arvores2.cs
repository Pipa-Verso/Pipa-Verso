// Pedido 11/12 item 11 (2ª passada, CORRETOR): TODA árvore com o tronco em calçada sai, também as longe da guia (calçadões largos). ARG = ANALISAR | APLICAR (apaga as árvores cujo tronco está em calçada)
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text; using System.Text.RegularExpressions;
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
  public static List<Transform> Arvores() {
    var rx = new Regex("arvore|árvore|tree|palmeira|palm", RegexOptions.IgnoreCase);
    var ts = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(t => rx.IsMatch(t.name) && !t.name.ToLowerInvariant().Contains("street") && t.GetComponentInChildren<Renderer>() != null).ToList();
    var set = new HashSet<Transform>(ts);
    return ts.Where(t => { var p = t.parent; while (p != null) { if (set.Contains(p)) return false; p = p.parent; } return !t.name.StartsWith("Arvores_") && !t.name.Contains("Mansao") ; }).ToList(); }
  public static Vector3 Tronco(Transform t) {
    // tronco = centro xz dos renderers cujo material é de tronco/casca; senão centro da caixa
    var rs = t.GetComponentsInChildren<Renderer>(); Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    return new Vector3(b.center.x, b.min.y, b.center.z); }
  public static string Run() {
    Physics.SyncTransforms(); bool aplicar = "@ARG@" == "APLICAR";
    var arv = Arvores(); var cont = new Dictionary<string, int>(); var lista = new StringBuilder(); var apagar = new List<GameObject>();
    foreach (var t in arv) { var p = Tronco(t); int k = Chao(p, out float y);
      string raiz = t.root.name; var bai = t; while (bai.parent != null && bai.parent.parent != null) bai = bai.parent; 
      string key = k + ":" + bai.name; cont[key] = cont.TryGetValue(key, out var c) ? c + 1 : 1;
      bool rua = false; if (k == 2) for (float rr = 1f; rr <= 4.5f && !rua; rr += 0.5f) for (int i = 0; i < 24 && !rua; i++) { float a = i * Mathf.PI / 12f; if (Chao(p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rr, out _) == 1) rua = true; }
      if (k == 2 && !rua) { key = "2longe:" + bai.name; cont[key] = cont.TryGetValue(key, out var c2) ? c2 + 1 : 1; }
      if (k == 2) { apagar.Add(t.gameObject); if (lista.Length < 6000) lista.Append($"{t.name}<{t.parent?.name}>({p.x:F0},{p.z:F0}) "); } }
    // colisores soltos no pé de cada árvore a apagar (cápsulas antigas em outros grupos)
    var colSoltos = new List<GameObject>(); var nomesCol = new Dictionary<string,int>();
    foreach (var g in apagar) { var p = Tronco(g.transform); var cs = Physics.OverlapCapsule(new Vector3(p.x, p.y + 0.5f, p.z), new Vector3(p.x, p.y + 2.5f, p.z), 0.6f, ~0, QueryTriggerInteraction.Collide);
      foreach (var c in cs) { if (c.transform.IsChildOf(g.transform)) continue; if (EhChao(c)) continue; if (c is CapsuleCollider || c.name.ToLowerInvariant().Contains("arvore") || c.name.ToLowerInvariant().Contains("tronco")) { var key = c.name + "<" + (c.transform.parent ? c.transform.parent.name : "-") + ">" + c.GetType().Name; nomesCol[key] = nomesCol.TryGetValue(key, out var q) ? q + 1 : 1; if (c is CapsuleCollider && c.GetComponent<Renderer>() == null && c.transform.childCount == 0) colSoltos.Add(c.gameObject); } } }
    string res = "colisoresNoPe=" + colSoltos.Count + " [" + string.Join(" ", nomesCol.Select(x => x.Key + "=" + x.Value)) + "] | arvores=" + arv.Count + " | " + string.Join(" ", cont.OrderBy(x => x.Key).Select(x => x.Key + "=" + x.Value)) + " | NA CALCADA " + apagar.Count + ": " + lista;
    if (aplicar) { foreach (var g in apagar) Object.DestroyImmediate(g); foreach (var g in colSoltos.Distinct()) if (g != null) Object.DestroyImmediate(g);
      UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
      res = "APAGADAS " + apagar.Count + " | " + res; }
    return res; } }
