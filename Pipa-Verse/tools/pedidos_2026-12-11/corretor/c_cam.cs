// ARG = "x;y;z;yawGraus;pitch;dist" — põe o jogador em x,y,z e a câmera do jogo (rig) olhando na direção yaw (0 = −z), pitch (rad), distância
using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; float P(int i) => float.Parse(a[i], ci);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
  var pos = new Vector3(P(0), P(1), P(2));
  if (P(1) < -50f) { if (Physics.Raycast(new Vector3(pos.x, 200f, pos.z), Vector3.down, out var h, 400f)) pos.y = h.point.y + 0.05f; else pos.y = 1f; }
  jog.Teleportar(pos);
  float yaw = P(3) * Mathf.Deg2Rad; jog.Virar(yaw);
  rig.GetType().GetField("yaw", F).SetValue(rig, yaw); rig.GetType().GetField("pitch", F).SetValue(rig, P(4)); rig.GetType().GetField("distancia", F).SetValue(rig, P(5));
  return $"jogador {jog.Posicao} yaw {P(3)} pitch {P(4)} dist {P(5)}"; } }
