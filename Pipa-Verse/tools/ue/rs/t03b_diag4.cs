using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10 T03 (2a tentativa): só leitura. Topo das escadas x patamar; grupos dos objetos flutuando; material do buraco do obj5.
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  o.AppendLine("== topo/pé das escadas: perfil no eixo z, no centro x ==");
  foreach (var nm in new[] { "Escada_1461", "Escada_1462", "Escada_1464", "Escada_1465" }) {
    var g = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Mapa_EscadasBlender/" + nm); var b = g.GetComponent<Renderer>().bounds; var l = nm + ":";
    for (float z = b.min.z - 1.5f; z <= b.max.z + 1.51f; z += 0.25f) { if (Physics.Raycast(new Vector3(b.center.x, b.max.y + 1f, z), Vector3.down, out var h, b.size.y + 4f, ~0, QueryTriggerInteraction.Ignore)) l += " " + z.ToString("F2") + "=" + h.point.y.ToString("F3") + "(" + h.collider.name.Substring(0, Mathf.Min(5, h.collider.name.Length)) + ")"; else l += " " + z.ToString("F2") + "=--"; }
    o.AppendLine(l); }
  o.AppendLine("== Casa_C14xx_Pedras e vizinhos das escadas (pos, base) ==");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var n = P(r.transform); if (!(n.Contains("Casa_C14") && n.Contains("Pedras")) && !n.Contains("Casa_C234_Pedras")) continue; var b = r.bounds;
    o.AppendLine(n + " min=" + b.min.ToString("F3") + " max=" + b.max.ToString("F3") + " pos=" + r.transform.position.ToString("F3")); }
  o.AppendLine("== grupos ==");
  foreach (var nome in new[] { "Bicicletas/BMX_Preta_mirante", "Bicicletas/BMX_Azul_inicio", "Skates/Skate_BMX_Azul_inicio", "ReeloCityBairros/Bairro_Vila/Cap1_PistasVento/Varal_Vento", "ReeloCityBairros/Bairro_Vila/Cap1_PistasVento/Folhas_Secas" }) {
    var g = GameObject.Find(nome); if (!g) { o.AppendLine("sem " + nome); continue; }
    o.AppendLine(nome + " pos=" + g.transform.position.ToString("F3") + " static=" + g.isStatic + " comps=" + string.Join(",", g.GetComponents<Component>().Select(c => c.GetType().Name)) + " rb=" + g.GetComponentsInChildren<Rigidbody>().Length);
    foreach (Transform c in g.transform) { var rs = c.GetComponentsInChildren<Renderer>(); string bb = ""; if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); bb = " min=" + b.min.ToString("F3") + " max=" + b.max.ToString("F3"); }
      o.AppendLine("   " + c.name + " pos=" + c.position.ToString("F3") + " comps=" + string.Join(",", c.GetComponents<Component>().Select(k => k.GetType().Name)) + bb); } }
  // scripts que posicionam essas coisas em tempo de jogo
  o.AppendLine("== material do buraco obj5 (vizinhos) ==");
  var mats = new Dictionary<string,int>();
  for (float x = 64.5f; x <= 66.2f; x += 0.1f) for (float z = 73.0f; z <= 74.1f; z += 0.1f) {
    if (!Physics.Raycast(new Vector3(x, 3f, z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore)) continue; if (h.point.y < 0.1f) continue;
    var mc = h.collider as MeshCollider; var mr = h.collider.GetComponent<MeshRenderer>(); string mn = "?";
    if (mc && mr && mc.sharedMesh && mc.sharedMesh.isReadable && h.triangleIndex >= 0) { var m = mc.sharedMesh; int t = h.triangleIndex * 3; int idx = -1;
      for (int s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); if (t >= d.indexStart && t < d.indexStart + d.indexCount) { idx = s; break; } }
      if (idx >= 0 && idx < mr.sharedMaterials.Length) mn = mr.sharedMaterials[idx].name; }
    else if (mr) mn = mr.sharedMaterial ? mr.sharedMaterial.name : "null";
    var k = h.collider.name + ":" + mn + " y=" + h.point.y.ToString("F3"); mats[k] = (mats.TryGetValue(k, out var cc) ? cc : 0) + 1; }
  foreach (var kv in mats) o.AppendLine(kv.Key + " x" + kv.Value);
  // objetos perto do buraco (poste?)
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var b = r.bounds; if (b.max.x < 64.5f || b.min.x > 66.3f || b.max.z < 73.0f || b.min.z > 74.1f || b.size.x > 30 || b.size.z > 30) continue;
    o.AppendLine("perto: " + P(r.transform) + " min=" + b.min.ToString("F2") + " max=" + b.max.ToString("F2")); }
  return o.ToString(); }}
