// t35 12/11: onde ficam as peças de guarda-corpo/cerca branca (agrupado por caminho dos pais)
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => { var n = r.name.ToLower(); return n.StartsWith("painel_") || n.StartsWith("capa_") || n.StartsWith("dente_") || n.StartsWith("cerca_") || n.Contains("guarda") || n.Contains("balaus") || n.Contains("mureta"); }).ToList();
  string Path(Transform t, int k){ var l=new List<string>(); while(t!=null){l.Add(t.name); t=t.parent;} l.Reverse(); return string.Join("/", l.Take(k)); }
  var g = rs.GroupBy(r => Path(r.transform.parent, 4));
  return $"cena={sc.path} play={Application.isPlaying} n={rs.Count} || " + string.Join(" | ", g.OrderByDescending(x=>x.Count()).Take(60).Select(x => { var b=x.First().bounds; foreach(var r in x) b.Encapsulate(r.bounds); return $"{x.Key} [{x.Count()}] min{b.min:F0} max{b.max:F0} nomes:{string.Join(",", x.Select(r=>r.name).Distinct().Take(6))}"; }));
} }
