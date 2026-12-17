// Pedido 11/12 item 7 (CQ: "a medição só chama de rua o que tem asfalto/faixa no nome do material; rua de outro material passa"):
// para cada placa do placas_transito.json, o pé e um anel de 0,35 m: material da superfície de cima achado pela SUBMALHA do colisor
// (colisor "X_colisor" → renderizador "X_LOD0"/"X"; colisor com malha de várias submalhas → material daquela submalha). Lista os
// materiais encontrados sob as placas e as placas cujo pé/anel cai em material de pista (asfalto, faixa, LN asphalt, rua, pista, via).
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  public class PlacaJ { public string codigo, modelo; public float[] pos; public float yaw; } public class ArquivoJ { public List<PlacaJ> placas; }
  static Dictionary<Mesh, int[]> ini = new Dictionary<Mesh, int[]>();
  static string Mat(RaycastHit h) { var c = h.collider; Renderer r = c.GetComponent<Renderer>();
    if (!r) { string n = c.name.EndsWith("_colisor") ? c.name.Substring(0, c.name.Length - 8) : c.name; var p = c.transform.parent; Transform t = c.transform.Find(n + "_LOD0") ?? c.transform.Find(c.name + "_LOD0"); if (!t && p) t = p.Find(n + "_LOD0") ?? p.Find(n); if (t) r = t.GetComponent<Renderer>(); if (!r) { var lg = c.GetComponentInParent<LODGroup>(); if (lg && lg.GetLODs().Length > 0 && lg.GetLODs()[0].renderers.Length > 0) r = lg.GetLODs()[0].renderers[0]; } }
    if (!r) return "?" + c.name; var mc = c as MeshCollider; int s = 0;
    if (mc && mc.sharedMesh && h.triangleIndex >= 0) { var m = mc.sharedMesh; if (!ini.TryGetValue(m, out var a)) { a = new int[m.subMeshCount]; for (int i = 0; i < a.Length; i++) a[i] = (int)m.GetSubMesh(i).indexStart / 3; ini[m] = a; } for (int i = 0; i < a.Length; i++) if (h.triangleIndex >= a[i]) s = i; }
    var ms = r.sharedMaterials; return s < ms.Length && ms[s] ? ms[s].name : "?sub" + s; }
  static bool Pista(string m) { m = m.ToLowerInvariant(); return m.Contains("asfalt") || m.Contains("asphalt") || m.Contains("faixa") || m.Contains("pista") || m.Contains("estrada"); }
  static string Topo(Vector3 p) { var hs = Physics.RaycastAll(new Vector3(p.x, 120f, p.z), Vector3.down, 240f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).Where(h => !h.collider.attachedRigidbody).OrderBy(h => h.distance).ToList();
    foreach (var h in hs) { if (h.normal.y < 0.85f) continue; return Mat(h); } return "nada"; }
  public static string Run() { Physics.SyncTransforms(); var arq = Newtonsoft.Json.JsonConvert.DeserializeObject<ArquivoJ>(System.IO.File.ReadAllText("Assets/PipaVerse/Resources/GTA4/placas_transito.json"));
    var mats = new Dictionary<string, int>(); var ruim = new StringBuilder(); int n = 0;
    foreach (var pl in arq.placas) { var c = new Vector3(pl.pos[0], 0, pl.pos[1]); var pts = new List<Vector3> { c }; for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; pts.Add(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.35f); }
      string m0 = Topo(c); mats[m0] = mats.TryGetValue(m0, out var k) ? k + 1 : 1; var pistas = pts.Select(Topo).Where(Pista).ToList();
      if (pistas.Count > 0) { n++; ruim.Append($"{pl.codigo}@({pl.pos[0]:F1},{pl.pos[1]:F1}) pé={m0} pista={pistas[0]}; "); } }
    return $"placas {arq.placas.Count}; na pista (pé ou anel 0,35 m): {n} | materiais sob o pé: {string.Join(", ", mats.OrderByDescending(x => x.Value).Select(x => x.Key + "×" + x.Value))} | {ruim}"; } }
