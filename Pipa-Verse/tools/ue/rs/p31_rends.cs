using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(j);
  Transform h = null; foreach (var a in jog.GetComponentsInChildren<Animator>()) if (a.isHuman && a.gameObject.activeInHierarchy && a.GetBoneTransform(HumanBodyBones.Head) is Transform x) { h = x; break; }
  var sb = new System.Text.StringBuilder();
  foreach (var r in jog.GetComponentsInChildren<Renderer>(true)) { if (!r.gameObject.activeInHierarchy) continue; var b = r.bounds;
    sb.Append($"{r.name}|off={r.forceRenderingOff}|d={(h? (b.center-h.position).magnitude:0):F2}|ext={b.extents.x:F2},{b.extents.y:F2},{b.extents.z:F2}; "); }
  return sb.ToString(); } }
