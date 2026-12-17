using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var d = m.digo.transform;
  var an = d.GetComponentsInChildren<Animator>(true).Select(a => a.name + " human " + a.isHuman + " head " + (a.isHuman && a.avatar ? (a.GetBoneTransform(HumanBodyBones.Head) ? (a.GetBoneTransform(HumanBodyBones.Head).position.y - d.position.y).ToString("F2") : "null") : "-"));
  var top = d.GetComponentsInChildren<Renderer>().Where(r => r.enabled).Select(r => r.bounds.max.y - d.position.y).DefaultIfEmpty(0).Max();
  return $"digo {d.name} escala {d.lossyScale.y:F2} animators: {string.Join(" | ", an)} topo bounds {top:F2}"; } }
