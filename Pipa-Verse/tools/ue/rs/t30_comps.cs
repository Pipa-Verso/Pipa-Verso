using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (var n in "@ARG@".Split('|')) { var g = GameObject.Find(n); if (!g) { sb.Append("NAO " + n + " ; "); continue; }
    sb.Append(n.Substring(n.LastIndexOf('/') + 1) + ": " + string.Join(",", g.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m).Select(m => m.GetType().Name + "@" + m.name).Distinct().Take(12)) + " ; "); }
  return sb.ToString(); } }
