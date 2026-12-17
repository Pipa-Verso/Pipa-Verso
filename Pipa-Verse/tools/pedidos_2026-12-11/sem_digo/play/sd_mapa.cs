// 11/12/2026: abre o mapa (lista de missões) para a foto
using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var gps = typeof(Jogo).GetField("gps", F).GetValue(j); var ms = gps.GetType().GetMethods(F); string r = "";
  foreach (var m in ms) if ((m.Name == "AbrirMapa" || m.Name == "MostrarMapa" || m.Name == "Abrir" || m.Name == "Alternar") && m.GetParameters().Length == 0) { m.Invoke(gps, null); r = m.Name; break; }
  if (r == "") foreach (var m in ms) if (m.Name.ToLower().Contains("mapa")) r += m.Name + "(" + m.GetParameters().Length + ") ";
  return "mapa: " + r; } }
