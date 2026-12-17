// O12G — SÓ LÊ: bairros do NavMeshBairros e em qual cai cada ponto (mansões e centro).
using UnityEngine; using System.Collections.Generic; using System.Linq;
public static class Script { public static string Run() {
  var bt = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
  var dic = (Dictionary<string, (Vector3 centro, Vector2 meia)>)bt.GetField("Bairros").GetValue(null);
  var pts = new[] { new Vector3(718, 0, 520), new Vector3(783, 0, 525), new Vector3(849, 0, 528), new Vector3(597, 0, -76), new Vector3(371, 0, 371), new Vector3(54, 0, 278), new Vector3(-209, 0, 233) };
  return string.Join(" | ", dic.Select(k => $"{k.Key} c={k.Value.centro} m={k.Value.meia}")) + " || " + string.Join(" ; ", pts.Select(p => p + "→" + string.Join(",", dic.Where(k => Mathf.Abs(p.x - k.Value.centro.x) <= k.Value.meia.x && Mathf.Abs(p.z - k.Value.centro.z) <= k.Value.meia.y).Select(k => k.Key))));
} }
