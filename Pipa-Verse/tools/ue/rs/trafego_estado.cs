using UnityEditor; using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!EditorApplication.isPlaying) return "nao esta em play";
  var t = GameObject.Find("TrafegoCidade"); if (t == null) return "sem TrafegoCidade (t=" + Time.time + ")";
  var s = new System.Text.StringBuilder($"t={Time.time:F1}s fps~{1f / Time.smoothDeltaTime:F0}\n");
  foreach (var m in t.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c.GetType().Name == "Motorista")) {
    var tr = m.transform; var f = m.GetType().GetField("v"); var fs = m.GetType().GetField("s");
    float y = tr.position.y; float chao = Physics.Raycast(tr.position + Vector3.up * 0.4f, Vector3.down, out var h, 3f, ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12)), QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
    var rodas = tr.GetComponent("VeiculoRodas");
    s.Append($"{tr.name}: pos {tr.position} rumo {tr.eulerAngles.y:F0} incl {tr.eulerAngles.x:F1} v={(float)f.GetValue(m) * 3.6f:F0}km/h s={(float)fs.GetValue(m):F0} ativo={tr.GetComponentInChildren<Renderer>()?.enabled}\n");
  }
  return s.ToString(); } }
