// T1 (Play): põe o jogador em x;y;z e a câmera do jogo em yaw;pitch(graus, negativo = olhar p/ baixo);distância — para print da calçada
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; float F(int i) => float.Parse(a[i], ci);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", B).GetValue(j); var r = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", B).GetValue(j);
  var p = new Vector3(F(0), F(1), F(2)); if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 10f)) p.y = h.point.y + 0.05f;
  jog.Teleportar(p); r.yaw = F(3) * Mathf.Deg2Rad; r.pitch = F(4) * Mathf.Deg2Rad; r.distancia = F(5);
  return "jogador " + jog.Posicao + " chão " + (h.collider ? h.collider.name : "-") + " câmera " + r.camera.transform.position; } }
