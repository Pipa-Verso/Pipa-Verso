using UnityEngine; using UnityEngine.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sc = SceneManager.GetActiveScene(); var sb = new System.Text.StringBuilder(); sb.Append(sc.path + " | ");
  foreach (var r in sc.GetRootGameObjects()) sb.Append(r.name + "(" + r.transform.childCount + ") ");
  var d = new Dictionary<string,int>();
  foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var n = mr.name.ToLower(); if (!(n.Contains("grama")||n.Contains("grass")||n.Contains("tufo")||n.Contains("mato")||n.Contains("capim"))) continue;
    var p = mr.transform.parent ? mr.transform.parent.name : "-"; var k = System.Text.RegularExpressions.Regex.Replace(mr.name, @"[\d_\.]+$", "") + " <" + p + ">";
    d[k] = d.TryGetValue(k, out var c) ? c + 1 : 1; }
  sb.Append(" || "); foreach (var kv in d.OrderByDescending(x => x.Value).Take(40)) sb.Append(kv.Key + "=" + kv.Value + "; ");
  return sb.ToString(); } }
