// [20/10/2026 T5] Leitura: posição/chão de algumas casas da LajeNova_mais (para os prints)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var g = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/LajeNova_mais");
  return string.Join(" | ", g.Cast<Transform>().Where((t,i) => i % 12 == 0).Select(t => { var rs=t.GetComponentsInChildren<Renderer>(); var b=rs[0].bounds; foreach(var r in rs) b.Encapsulate(r.bounds); var f = t.rotation*new Vector3(0,0,-1); return $"{t.name.Substring(12,3)} c=({b.center.x:F0};{b.min.y:F1};{b.center.z:F0}) frente=({f.x:F2},{f.z:F2})"; }));
} }
