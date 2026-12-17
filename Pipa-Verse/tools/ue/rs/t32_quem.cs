using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var F = BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
  var t = typeof(PipaVerse.Jogo); string r = "";
  foreach (var n in new[]{"DirTeste","CorrerTeste","PularTeste"}) { var f = t.GetField(n,F); var p = t.GetProperty(n,F); object v = f!=null? f.GetValue(f.IsStatic?null:Object.FindFirstObjectByType<PipaVerse.Jogo>()) : p!=null? p.GetValue(null): "?"; r += $"{n}={v} "; }
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sp = typeof(PipaVerse.Jogador).GetField("speed",F);
  r += $"speed={sp?.GetValue(j)} pos={j.transform.position:F2} autoSync={Physics.autoSyncTransforms}";
  return r;
} }
