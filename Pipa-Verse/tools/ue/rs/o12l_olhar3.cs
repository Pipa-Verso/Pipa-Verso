// O12L (15/11): só lê. Chão em linhas transversais nos postes 0005/0006/0500/0501 e postes do vão 0461_0542.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  static string Topo(float x, float z) {
    var h = Physics.RaycastAll(new Vector3(x, 60, z), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore).OrderBy(q => q.distance).FirstOrDefault();
    return h.collider ? h.collider.name.Substring(0, Mathf.Min(14, h.collider.name.Length)) + "@" + h.point.y.ToString("F2") : "-";
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms(); var sb = new StringBuilder();
    foreach (var z in new[] { 215.23f, 249.22f }) { sb.Append($"z={z}: "); for (float x = -226; x <= -194; x += 1) sb.Append($"{x}:{Topo(x, z)} "); sb.Append("\n"); }
    foreach (var z in new[] { 421.45f, 451.37f }) { sb.Append($"z={z}: "); for (float x = 202; x <= 220; x += 1) sb.Append($"{x}:{Topo(x, z)} "); sb.Append("\n"); }
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica");
    foreach (var t in rede.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Poste_RE_0461" || t.name == "Poste_RE_0542" || t.name == "Poste_RE_0004" || t.name == "Poste_RE_0007" || t.name == "Poste_RE_0105" || t.name == "Poste_RE_0106" || t.name == "Poste_RE_0453" || t.name == "Poste_RE_0760"))
      sb.Append($"{t.name} {t.position:F2} chão {Topo(t.position.x, t.position.z)}\n");
    foreach (var mf in rede.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.StartsWith("Fios_RE_0461") || m.name.Contains("_0542") || m.name.StartsWith("Ramal_RE_0005") || m.name.StartsWith("Ramal_RE_0006") || m.name.StartsWith("Ramal_RE_0500") || m.name.StartsWith("Ramal_RE_0501"))) {
      var w = mf.sharedMesh.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray(); sb.Append($"{mf.name} {w.Aggregate(Vector3.Min):F1}..{w.Aggregate(Vector3.Max):F1}\n"); }
    return sb.ToString();
  }
}
