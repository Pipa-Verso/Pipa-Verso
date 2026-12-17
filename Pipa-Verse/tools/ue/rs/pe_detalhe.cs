using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder(); var cam = Camera.main.transform.position;
  foreach (var av in Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).Where(a => a.Raiz && a.AnimatorVisivel && a.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.enabled)).OrderBy(a => (a.Raiz.position - cam).sqrMagnitude).Take(6)) {
    var a = av.AnimatorVisivel; string s = $"{av.name} @{(av.Raiz.position - cam).magnitude:F0}m:";
    foreach (var b in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes }) { var t = a.GetBoneTransform(b); if (!t) continue;
      var hs = Physics.RaycastAll(t.position + Vector3.up * 1.2f, Vector3.down, 3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance); float c = hs.Any() ? hs.First().point.y : float.NaN;
      s += $" {b}={(t.position.y - c) * 100:F1}cm"; }
    // ponto mais baixo da malha do pé (vértices da SMR seria caro): menor y das caixas dos renderers
    var mn = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled).Min(r => r.bounds.min.y);
    var hs2 = Physics.RaycastAll(av.Raiz.position + Vector3.up * 1.2f, Vector3.down, 3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
    s += $" caixa-min={(mn - (hs2.Any() ? hs2.First().point.y : 0)) * 100:F1}cm"; sb.Append(s + " | "); }
  return sb.ToString(); } }
