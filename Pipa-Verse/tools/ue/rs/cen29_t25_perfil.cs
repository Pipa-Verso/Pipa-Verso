// 29/10/2026 (cenário T25): SÓ LEITURA — perfis de altura com o MATERIAL de cada ponto (submalha do triângulo) nos pontos suspeitos do gore
using UnityEngine; using System.Text; using System.Linq;
public static class Script {
  static string Mat(RaycastHit h) {
    var mc = h.collider as MeshCollider; if (mc == null || mc.sharedMesh == null) return h.collider.name;
    var m = mc.sharedMesh; int ti = h.triangleIndex; if (ti < 0) return h.collider.name; int acc = 0;
    for (int s = 0; s < m.subMeshCount; s++) { int n = (int)m.GetSubMesh(s).indexCount / 3; if (ti < acc + n) { var r = mc.GetComponentInChildren<MeshRenderer>(); var lod = mc.transform.parent ? mc.transform.parent.GetComponentInChildren<MeshRenderer>() : null; var mr = r ?? lod; return mc.name + ":s" + s + (mr && s < mr.sharedMaterials.Length && mr.sharedMaterials[s] ? "(" + mr.sharedMaterials[s].name + ")" : ""); } acc += n; }
    return mc.name;
  }
  static void Linha(StringBuilder sb, string nome, Vector3 a, Vector3 b, float passo) {
    sb.Append("== " + nome + ": "); string ult = ""; float yu = -99; float L = (b - a).magnitude; var d = (b - a) / L;
    for (float t = 0; t <= L + 1e-4f; t += passo) { var p = a + d * t;
      if (!Physics.Raycast(new Vector3(p.x, 12f, p.z), Vector3.down, out var h, 20f, ~0, QueryTriggerInteraction.Ignore)) { sb.Append($"[{t:F2} nada] "); continue; }
      var q = Mat(h); if (q != ult || Mathf.Abs(h.point.y - yu) > 0.008f) { sb.Append($"[{t:F2} {q} y={h.point.y:F3} n={h.normal.y:F2}] "); ult = q; yu = h.point.y; } }
    sb.AppendLine();
  }
  public static string Run() {
    var sb = new StringBuilder();
    foreach (float x in new[] { 71.5f, 72.4f, 73.0f }) Linha(sb, $"travessia x={x} (z 307->311,5)", new Vector3(x, 0, 307f), new Vector3(x, 0, 311.5f), 0.02f);
    foreach (float z in new[] { 309.2f, 309.8f }) Linha(sb, $"travessia z={z} (x 69->76)", new Vector3(69f, 0, z), new Vector3(76f, 0, z), 0.02f);
    foreach (float x in new[] { 70.8f, 71.5f, 73.0f }) Linha(sb, $"calçada alta x={x} (z 317->321)", new Vector3(x, 0, 317f), new Vector3(x, 0, 321f), 0.02f);
    foreach (float x in new[] { 90.0f, 91.0f, 92.0f, 93.0f }) Linha(sb, $"nariz x={x} (z 308,5->311,5)", new Vector3(x, 0, 308.5f), new Vector3(x, 0, 311.5f), 0.02f);
    Linha(sb, "ilha ao longo z=310,3 (x 76->95)", new Vector3(76f, 0, 310.3f), new Vector3(95f, 0, 310.3f), 0.05f);
    return sb.ToString();
  }
}
