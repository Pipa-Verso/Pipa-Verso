using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var d = ((PipaVerse.Demo.Missao)T.GetField("missao", F).GetValue(j)).digo;
  if (d == null) return "sem digo";
  var p = d.personagem; var v = d.agente != null ? d.agente.velocity : Vector3.zero;
  string s = $"pos={d.transform.position} vel={new Vector2(v.x, v.z).magnitude:F2} indo={d.Andando} trava={d.travaAnim} anim={(p ? p.Animacao : "-")} pEnabled={(p ? p.enabled : false)} navOn={(d.agente ? d.agente.isOnNavMesh : false)} ";
  foreach (var a in d.GetComponentsInChildren<Animator>(true)) s += $"| {a.name} ativo={a.gameObject.activeInHierarchy} en={a.enabled} human={a.isHuman} ctl={(a.runtimeAnimatorController ? a.runtimeAnimatorController.name : "-")} ";
  foreach (var c in d.GetComponents<MonoBehaviour>()) s += "#" + c.GetType().Name + (c.enabled ? "" : "(off)");
  return s.Replace("\"", "'"); } }
