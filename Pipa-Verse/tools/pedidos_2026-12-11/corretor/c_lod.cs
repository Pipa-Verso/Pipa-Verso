// ARG "nome|n": força o LOD n (−1 = normal) em todos os LODGroup com esse nome; só em memória (Play)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var a = "@ARG@".Split('|'); int n = int.Parse(a[1]); var l = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g => g.name == a[0]).ToList();
  string s = ""; foreach (var g in l) { g.ForceLOD(n); s += g.name + " lods=" + g.lodCount + " " + string.Join(",", g.GetLODs().Select(x => x.screenRelativeTransitionHeight.ToString("0.000"))) + "; "; } return "grupos " + l.Count + ": " + s; } }
