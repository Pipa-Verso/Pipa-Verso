// [08/10/2026] Eduardo #3: vasos (PlantaGLB_*) instanciados e soltos em cima de canteiro de terra (só lê; raio em lote).
using UnityEngine; using UnityEditor; using Unity.Collections; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var pts = new List<Vector3>();
  foreach (var ai in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) {
    if (ai.Dados == null || ai.Pecas == null) continue; var b = ai.Dados.bytes; int q = 0;
    for (int k = 0; k < ai.Pecas.Length && q + 4 <= b.Length; k++) { int n = System.BitConverter.ToInt32(b, q); q += 4; bool vaso = ai.Pecas[k].Perto != null && ai.Pecas[k].Perto.name.StartsWith("PlantaGLB");
      if (vaso) for (int i = 0; i < n; i++) pts.Add(new Vector3(System.BitConverter.ToSingle(b, q + i * 64 + 12), System.BitConverter.ToSingle(b, q + i * 64 + 28), System.BitConverter.ToSingle(b, q + i * 64 + 44)));
      q += n * 64; } }
  int inst = pts.Count;
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("PlantaGLB")) pts.Add(mf.transform.position);
  var cmds = new NativeArray<RaycastCommand>(pts.Count, Allocator.TempJob); var res = new NativeArray<RaycastHit>(pts.Count, Allocator.TempJob);
  var qp = new QueryParameters(~0, false, QueryTriggerInteraction.Ignore, false);
  for (int i = 0; i < pts.Count; i++) cmds[i] = new RaycastCommand(pts[i] + Vector3.up * 0.4f, Vector3.down, qp, 1.2f);
  RaycastCommand.ScheduleBatch(cmds, res, 64, 1).Complete();
  var porCant = new Dictionary<string, List<Vector3>>(); var cache = new Dictionary<Collider, bool>();
  for (int i = 0; i < pts.Count; i++) { var c = res[i].collider; if (!c) continue;
    if (!cache.TryGetValue(c, out var ok)) { var n = c.name.ToLower(); var r = c.GetComponent<Renderer>(); var mats = r ? string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name.ToLower())) : "";
      ok = n.Contains("canteiro") || n.Contains("jardineira") || mats.Contains("terra") || mats.Contains("solo"); cache[c] = ok; }
    if (!ok) continue; var k = (c.transform.parent ? c.transform.parent.name + "/" : "") + c.name; if (!porCant.TryGetValue(k, out var l)) porCant[k] = l = new List<Vector3>(); l.Add(pts[i]); }
  cmds.Dispose(); res.Dispose();
  return $"vasos {pts.Count} ({inst} instanciados); em canteiro: {porCant.Sum(kv => kv.Value.Count)} em {porCant.Count} canteiros | " + string.Join(" | ", porCant.OrderByDescending(kv => kv.Value.Count).Take(30).Select(kv => $"{kv.Key} {kv.Value.Count} @({kv.Value[0].x:F0},{kv.Value[0].z:F0})"));
} }
