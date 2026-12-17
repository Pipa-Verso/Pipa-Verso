using UnityEngine; using System.Reflection; using PipaVerse;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<Jogo>(); var rig = typeof(Jogo).GetField("rig", F).GetValue(j);
  var m = rig.GetType().GetField("primeiraPessoa", F); var p = rig.GetType().GetProperty("primeiraPessoa", F);
  object antes = m != null ? m.GetValue(rig) : p.GetValue(rig);
  if (m != null) m.SetValue(rig, false); else p.SetValue(rig, false);
  return "primeiraPessoa antes=" + antes + " agora=false (" + rig.GetType().Name + ")"; } }
