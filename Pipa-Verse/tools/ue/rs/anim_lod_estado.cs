// 20/10/2026: quantos Animators estão no modo por distância (desligados e avançados à mão) e com que intervalo
using System.Reflection; using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var l = Object.FindFirstObjectByType<PipaVerse.LodPersonagens>(); var f = typeof(PipaVerse.LodPersonagens).GetField("anims", BindingFlags.Instance | BindingFlags.NonPublic);
  var lista = (System.Collections.IList)f.GetValue(l); int[] c = new int[5]; int meus = 0;
  foreach (var o in lista) { var t = o.GetType(); int cada = (int)t.GetField("cada").GetValue(o); bool meu = (bool)t.GetField("meu").GetValue(o); if (cada < 5) c[cada]++; if (meu) meus++; }
  return $"animators {lista.Count}: todo quadro {c[1]}, a cada 2 {c[2]}, a cada 3 {c[3]}, a cada 4 {c[4]} (desligados por mim {meus})"; } }
