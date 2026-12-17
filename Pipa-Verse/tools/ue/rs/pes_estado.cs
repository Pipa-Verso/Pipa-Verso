using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() { var bf = BindingFlags.NonPublic | BindingFlags.Instance; var sb = new System.Text.StringBuilder();
  foreach (var p in Object.FindObjectsByType<PipaVerse.Avatares.PesNoChaoNpc>(FindObjectsInactive.Include, FindObjectsSortMode.None).Take(60)) {
    var anim = typeof(PipaVerse.Avatares.PesNoChaoNpc).GetField("anim", bf).GetValue(p) as Animator; float sola = (float)typeof(PipaVerse.Avatares.PesNoChaoNpc).GetField("solaPe", bf).GetValue(p);
    if (!(p.name.StartsWith("Pedestre") || p.name.Contains("Morador da cidade 0") || p.name.Contains("oficina"))) continue;
    sb.Append($"{p.name} enabled={p.enabled} ativo={p.isActiveAndEnabled} anim={(anim ? anim.name : "null")} sola={sola:F3} ajuste={p.Ajuste:F3} residuo={p.Residuo:F3} | "); }
  return sb.ToString(); } }
