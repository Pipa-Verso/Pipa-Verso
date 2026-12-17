using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  int n = 0; var t = PipaVerse.Pipa.Todas; for (int i = 0; i < t.Count; i++) if (t[i].state == PipaVerse.EstadoPipa.Voando) n++;
  var tc = Object.FindFirstObjectByType<PipaVerse.Demo.TelaCarregando>();
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var mis = j == null ? null : typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
  var pl = mis == null ? "?" : typeof(PipaVerse.Demo.Missao).GetField("planejandoCeu", F).GetValue(mis).ToString();
  return $"voando={n} total={t.Count} presas={PipaVerse.PipasEnroscadas.Quantas} carregando={(tc != null && tc.isActiveAndEnabled)} planejandoCeu={pl} mem={System.GC.GetTotalMemory(false)/1048576}MB";
} }
