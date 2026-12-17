// CQ 11/12: medições da cidade (ARG = placas | arvores | postes). Só lê; nada grava.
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
  static string P(Vector3 v) => $"({v.x:F1},{v.z:F1})";
  static IEnumerable<Transform> Todos() => Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  public static string Run() { Physics.SyncTransforms(); string a = "@ARG@"; var sb = new StringBuilder();
    sb.Append($"cenas={string.Join(",", Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Select(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name))} play={Application.isPlaying} | ");
    if (a == "placas") {
      // 1) json
      var txt = System.IO.File.ReadAllText("Assets/PipaVerse/Resources/GTA4/placas_transito.json");
      var js = Newtonsoft.Json.Linq.JObject.Parse(txt)["placas"]; int n = 0, peRua = 0, perto = 0; var lst = new StringBuilder();
      foreach (var p in js) { n++; var v = new Vector3((float)p["pos"][0], 0, (float)p["pos"][1]); int t = Chao(v, out _);
        bool anel = false; for (int i = 0; i < 12; i++) { float an = i * Mathf.PI / 6; if (Chao(v + new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)) * 0.12f, out _) == 1) anel = true; }
        if (t == 1 || anel) { peRua++; if (lst.Length < 1500) lst.Append($"{p["codigo"]}{P(v)} t={t}; "); }
        else if (t != 2 && t != 3) { perto++; if (lst.Length < 1500) lst.Append($"[fora calçada t={t}]{p["codigo"]}{P(v)}; "); } }
      sb.Append($"JSON: {n} placas, pé no asfalto={peRua}, pé fora de calçada/canteiro={perto}. {lst} | ");
      // 2) objetos de placa na cena (qualquer fonte)
      var rx = new Regex(@"placa|^R-\d|^A-\d|sinal|pare\b|^stop|sign", RegexOptions.IgnoreCase);
      var objs = Todos().Where(t => rx.IsMatch(t.name) && t.GetComponentInChildren<Renderer>() != null && (t.parent == null || !rx.IsMatch(t.parent.name))).ToList();
      int on = 0; var l2 = new StringBuilder(); var nomes = new Dictionary<string,int>();
      foreach (var t in objs) { string k = Regex.Replace(t.name, @"[\d_\.\(\) ]+$", ""); nomes[k] = nomes.TryGetValue(k, out var c) ? c + 1 : 1;
        int ti = Chao(t.position, out _); if (ti == 1) { on++; if (l2.Length < 1500) l2.Append($"{t.name}{P(t.position)} pai={t.parent?.name}; "); } }
      sb.Append($"CENA: {objs.Count} objetos tipo placa ({string.Join(",", nomes.OrderByDescending(x => x.Value).Take(15).Select(x => x.Key + "=" + x.Value))}); com o pé no asfalto={on}: {l2}");
    } else if (a == "arvores") {
      var rx = new Regex("arvore|árvore|tree|palmeira|palm", RegexOptions.IgnoreCase);
      var ts = Todos().Where(t => rx.IsMatch(t.name) && t.GetComponentInChildren<Renderer>() != null && (t.parent == null || !rx.IsMatch(t.parent.name))).ToList();
      var cont = new int[6]; var l = new StringBuilder();
      foreach (var t in ts) { int ti = Chao(t.position, out _); cont[ti]++; if ((ti == 1 || ti == 2) && l.Length < 2500) l.Append($"{t.name}{P(t.position)} {(ti==1?"RUA":"CALÇADA")}; "); }
      sb.Append($"árvores={ts.Count}: nada={cont[0]} rua={cont[1]} calçada={cont[2]} canteiro={cont[3]} outro chão={cont[4]} obstáculo={cont[5]} | {l}");
    } else if (a == "postes") {
      var ps = Todos().Where(t => (t.name.StartsWith("RE0812_Poste") || Regex.IsMatch(t.name, "^poste", RegexOptions.IgnoreCase)) && t.GetComponentInChildren<Renderer>() != null && (t.parent == null || !t.parent.name.ToLower().StartsWith("poste") && !t.parent.name.StartsWith("RE0812_Poste"))).ToList();
      var cont = new int[6]; var l = new StringBuilder(); var pos = ps.Select(t => t.position).ToList();
      foreach (var t in ps) { int ti = Chao(t.position, out _); cont[ti]++; if (ti == 1 && l.Length < 1500) l.Append($"{t.name}{P(t.position)} RUA; "); }
      int par3 = 0, par8 = 0; var lc = new StringBuilder(); var nn = new List<float>();
      for (int i = 0; i < pos.Count; i++) { float m = 1e9f; for (int j = 0; j < pos.Count; j++) if (i != j) { float d = Vector2.Distance(new Vector2(pos[i].x, pos[i].z), new Vector2(pos[j].x, pos[j].z)); m = Mathf.Min(m, d); if (j > i) { if (d < 3f) { par3++; if (lc.Length < 1500) lc.Append($"{ps[i].name}~{ps[j].name} {d:F1}m{P(pos[i])}; "); } if (d < 8f) par8++; } } nn.Add(m); }
      nn.Sort(); string q(float f) => nn.Count == 0 ? "-" : nn[Mathf.Clamp((int)(f * nn.Count), 0, nn.Count - 1)].ToString("F1");
      sb.Append($"postes={ps.Count}: rua={cont[1]} calçada={cont[2]} canteiro={cont[3]} outro={cont[4]} obst={cont[5]} nada={cont[0]} | pares<3m={par3} pares<8m={par8} | vizinho mais perto: mín {q(0)} p10 {q(0.1f)} med {q(0.5f)} p90 {q(0.9f)} máx {q(0.999f)} | {l} | aglomerados: {lc}");
    }
    return sb.ToString(); } }
