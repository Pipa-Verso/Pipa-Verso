// T2: o que está na frente do jogador (raios a 0,3/0,8/1,4 m de altura, 2 m)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var f = PipaVerse.Tri.Rot(j.facing) * Vector3.forward; string r = $"pos={j.transform.position} facing={f} ";
  foreach (var h in new[] { 0.3f, 0.8f, 1.4f }) { var o = j.transform.position + Vector3.up * h;
    var hs = Physics.RaycastAll(o, f, 2f, ~0, QueryTriggerInteraction.Ignore).Where(x => !x.collider.transform.IsChildOf(j.transform)).OrderBy(x => x.distance).Take(2);
    r += $"| h{h}: " + string.Join(",", hs.Select(x => $"{x.collider.name}@{x.distance:F2}(rb={(x.collider.attachedRigidbody ? x.collider.attachedRigidbody.name : "-")})")); }
  return r; } }
