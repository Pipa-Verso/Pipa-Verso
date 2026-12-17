// Pedido 11/12 item 11 (postes): para os postes da rede 0812 com o pé no asfalto, acha o ponto de CALÇADA mais perto (passo 0,25 m, até 12 m)
// com o anel de 0,5 m todo fora do asfalto, a guia a <= 1,2 m (junto da guia) e nada encostando no poste (cápsula 0,2 m até 9 m).
// ARG = lista "i:x:z;..." ; devolve "i:xnovo:znovo:pe;..." (só mede; não grava nada)
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text; using System.Globalization;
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

  static bool Bom(Vector3 p, out float y) {
    int t = Chao(p, out y); if (t != 2) return false;
    for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; if (Chao(p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.5f, out _) == 1) return false; }
    bool perto = false; for (int i = 0; i < 16 && !perto; i++) { float a = i * Mathf.PI / 8f; if (Chao(p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.2f, out _) == 1) perto = true; }
    if (!perto) return false;
    var b = new Vector3(p.x, y, p.z);
    var cs = Physics.OverlapCapsule(b + Vector3.up * 0.3f, b + Vector3.up * 9f, 0.2f, ~0, QueryTriggerInteraction.Ignore).Where(c => !EhChao(c) && !c.name.StartsWith("RE0812_") && c.attachedRigidbody == null).ToArray();
    return cs.Length == 0; }
  public static string Run() { Physics.SyncTransforms(); var sb = new StringBuilder(); var ci = CultureInfo.InvariantCulture;
    foreach (var it in "@ARG@".Split(';')) { var q = it.Split(':'); float x = float.Parse(q[1], ci), z = float.Parse(q[2], ci);
      Vector3 o = new Vector3(x, 0, z); Vector3 best = o; float by = 0; bool achou = false;
      for (float r = 0.25f; r <= 12f && !achou; r += 0.25f) { int n = Mathf.Max(8, Mathf.CeilToInt(2 * Mathf.PI * r / 0.25f)); float md = 1e9f;
        for (int k = 0; k < n; k++) { float a = k * 2 * Mathf.PI / n; var p = o + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r; if (Bom(p, out float y)) { achou = true; best = p; by = y; break; } } }
      sb.Append(q[0] + ":" + (achou ? best.x.ToString("0.00", ci) + ":" + best.z.ToString("0.00", ci) + ":" + by.ToString("0.000", ci) + ":" + Vector3.Distance(o, best).ToString("0.00", ci) : "SEM") + ";"); }
    return sb.ToString(); } }
