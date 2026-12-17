using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  // leitura: renderizadores grandes perto do mirante (o que entra no quadro)
  var c = new Vector3(3f, 13f, -88f); var s = new System.Text.StringBuilder();
  var cols = Physics.OverlapBox(c + Vector3.up * 1.5f, new Vector3(9f, 1.4f, 7f));
  foreach (var k in cols.Select(x => x.transform.root.name + "/" + x.name + " " + x.bounds.center.ToString("F1") + " ext " + x.bounds.extents.ToString("F1")).Distinct().Take(40)) s.AppendLine(k);
  return s.ToString();
}}
