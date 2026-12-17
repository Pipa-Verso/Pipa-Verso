// [08/10/2026] Eduardo #4 ("textura bugada, uma sobrepondo a outra" na parede): z-fighting VERTICAL. Raios horizontais a cada 1 m
// em X e em Z, nas alturas 1, 2,5, 4,5, 7 e 11 m, nos dois sentidos. Par = dois objetos diferentes (com render) acertados a < 3 mm
// um do outro, faces paralelas. Saída: tools/malha/unity/paredes_zfight.json.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  Physics.SyncTransforms();
  var pares = new Dictionary<string, (int n, Vector3 ex)>();
  void Raio(Vector3 o, Vector3 d, float L) {
    var hs = Physics.RaycastAll(o, d, L, ~0, QueryTriggerInteraction.Ignore).Where(h => { var r = h.collider.GetComponent<Renderer>(); return r && r.enabled && Mathf.Abs(h.normal.y) < 0.3f; }).OrderBy(h => h.distance).ToArray();
    for (int i = 0; i + 1 < hs.Length; i++) { var a = hs[i]; var b = hs[i + 1];
      if (a.collider == b.collider || b.distance - a.distance > 0.003f || Vector3.Dot(a.normal, b.normal) < 0.95f) continue;
      var k = string.Join(" x ", new[] { Nome(a.collider.transform), Nome(b.collider.transform) }.OrderBy(s => s));
      pares[k] = pares.TryGetValue(k, out var v) ? (v.n + 1, v.ex) : (1, a.point); } }
  foreach (var y in new[] { 1f, 2.5f, 4.5f, 7f, 11f }) {
    for (float x = -230.37f; x < 1040; x += 1f) { Raio(new Vector3(x, y, -160), Vector3.forward, 760); Raio(new Vector3(x, y, 600), Vector3.back, 760); }
    for (float z = -150.37f; z < 580; z += 1f) { Raio(new Vector3(-240, y, z), Vector3.right, 1290); Raio(new Vector3(1050, y, z), Vector3.left, 1290); } }
  var L2 = pares.OrderByDescending(kv => kv.Value.n).ToList();
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/paredes_zfight.json", new Newtonsoft.Json.Linq.JArray(L2.Select(kv => new Newtonsoft.Json.Linq.JArray(kv.Key, kv.Value.n, kv.Value.ex.x, kv.Value.ex.y, kv.Value.ex.z))).ToString());
  return $"paredes coincidentes: {L2.Count} pares, {L2.Sum(kv => kv.Value.n)} acertos | " + string.Join(" | ", L2.Take(25).Select(kv => $"{kv.Key} {kv.Value.n} @({kv.Value.ex.x:F0},{kv.Value.ex.y:F0},{kv.Value.ex.z:F0})"));
}
static string Nome(Transform t) { var s = t.name; if (t.parent) { s = t.parent.name + "/" + s; if (t.parent.parent) s = t.parent.parent.name + "/" + s; } return s; } }
