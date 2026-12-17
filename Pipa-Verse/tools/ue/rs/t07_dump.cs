using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) {
    sb.AppendLine($"{r.name} filhos={r.transform.childCount} ativo={r.activeSelf}");
    if (r.name == "ReeloCityBairros") foreach (Transform t in r.transform) { sb.AppendLine($"  {t.name} {t.childCount}"); if (t.name=="CasasNovas") foreach (Transform u in t) { var rs=u.GetComponentsInChildren<Renderer>(); var b = rs.Length>0? rs.Select(x=>x.bounds).Aggregate((x,y)=>{x.Encapsulate(y);return x;}) : new Bounds(); sb.AppendLine($"    {u.name} {u.childCount} min={b.min} max={b.max}"); } }
  }
  return sb.ToString();
}}
