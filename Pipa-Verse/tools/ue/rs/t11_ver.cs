// T11 (20/10/2026) em Play: põe o jogador em x;z (chão por raio) e vira a câmera para a direção dx;dz com pitch. ARG: x;z;dx;dz;pitch
using UnityEngine; using System.Reflection; using System.Globalization;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(';'); float F(int i) => float.Parse(a[i], CultureInfo.InvariantCulture);
  var p = new Vector3(F(0), 0, F(1)); if (Physics.Raycast(p + Vector3.up * 60, Vector3.down, out var h, 120f, PipaVerse.Tri.MascaraCenario)) p.y = h.point.y + 0.05f;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.Teleportar(p);
  var dirv = new Vector3(F(2), 0, F(3)); j.facing = PipaVerse.Tri.YawDe(dirv); j.transform.rotation = PipaVerse.Tri.Rot(j.facing);
  var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
  rig.GetType().GetField("pitch").SetValue(rig, F(4)); rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(F(2), -F(3)));
  return "jogador em " + p;
} }
