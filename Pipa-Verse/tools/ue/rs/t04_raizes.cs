using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); sb.AppendLine(sc.path);
  foreach (var r in sc.GetRootGameObjects()) {
    sb.AppendLine($"{r.name} act={r.activeSelf} filhos={r.transform.childCount}");
    if (r.name.Contains("Vila") || r.name=="ReeloCity" || r.name.Contains("Cidade"))
      foreach (Transform c in r.transform) sb.AppendLine($"   {c.name} act={c.gameObject.activeSelf} filhos={c.childCount}");
  }
  return sb.ToString();
}}
