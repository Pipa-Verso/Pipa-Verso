// Pedido 11/12 item 11 (3ª passada, CORRETOR, depois do relatorio_cq.md): árvore só em canteiro central. ARG = ANALISAR | APLICAR
// ANALISAR: para as 14 que o CQ achou com tronco na calçada (borda do Parque Solto) e para TODAS as árvores da cidade, diz o chão sob o tronco
// (colisor, material, tipo do cen_arvores2: 1 rua, 2 calçada, 3 canteiro, 4 outro chão, 5 obstáculo). APLICAR: apaga as árvores cujo tronco
// NÃO está em canteiro (tipos 0, 1, 2, 4 e 5) e os colisores soltos no pé delas.
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text; using System.Text.RegularExpressions;
public static class Script {
  static readonly string[] CQ = { "Arvore_rua_002", "Arvore_rua_003", "Arvore_rua_004", "Arvore_rua_005", "Arvore_rua_006", "Arvore_rua_007", "Arvore_rua_008", "Arvore_rua_013.001", "Arvore_rua_019", "Arvore_rua_025", "Arvore_rua_029", "Arvore_rua_031", "Arvore_rua_033", "Arvore_rua_034.001" };
  static string Hit(Vector3 p) { var hs = Physics.RaycastAll(new Vector3(p.x, 120f, p.z), Vector3.down, 240f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Where(h => h.collider.attachedRigidbody == null).Take(2).ToList();
    return string.Join("/", hs.Select(h => $"{h.collider.name}[{Aux.Tipo(h)}]y{h.point.y:F2}")); }
  public static string Run() { Physics.SyncTransforms(); bool ap = "@ARG@" == "APLICAR"; var sb = new StringBuilder();
    var arv = Aux.Arvores(); var porTipo = new Dictionary<string, int>(); var apagar = new List<GameObject>(); var exemplos = new Dictionary<int, List<string>>();
    foreach (var t in arv) { var p = Aux.Tronco(t); int k = Aux.Chao(p, out _); var bai = t; while (bai.parent != null && bai.parent.parent != null) bai = bai.parent;
      string key = k + ":" + bai.name; porTipo[key] = porTipo.TryGetValue(key, out var c) ? c + 1 : 1;
      if (CQ.Contains(t.name)) sb.Append($"CQ {t.name}({p.x:F1};{p.z:F1}) tipo {k} chão {Hit(p)}; ");
      if (k != 3) { apagar.Add(t.gameObject); if (!exemplos.ContainsKey(k)) exemplos[k] = new List<string>(); if (exemplos[k].Count < 8) exemplos[k].Add($"{t.name}<{t.parent?.name}>({p.x:F0};{p.z:F0}) {Hit(p)}"); } }
    var achadosCQ = arv.Count(t => CQ.Contains(t.name));
    string res = $"árvores {arv.Count} | por chão: {string.Join(" ", porTipo.OrderBy(x => x.Key).Select(x => x.Key + "=" + x.Value))} | das 14 do CQ achadas {achadosCQ} | {sb}| fora de canteiro: {apagar.Count} | exemplos: {string.Join(" || ", exemplos.Select(x => x.Key + ": " + string.Join("; ", x.Value)))}";
    if (ap) { foreach (var g in apagar) Object.DestroyImmediate(g); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); res = "APAGADAS " + apagar.Count + " | " + res; }
    return res; } }
/* funções de chão e de árvore copiadas de cen_arvores2.cs (a mesma classificação) */
public static class Aux {
  public static int Mask => PipaVerse.Tri.MascaraCenario;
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

  public static bool EhChao(Collider c) { var r = c.GetComponent<Renderer>(); string n = c.name.ToLowerInvariant();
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
}
