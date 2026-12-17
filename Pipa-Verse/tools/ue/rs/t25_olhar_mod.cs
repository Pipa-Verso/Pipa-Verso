// t25 (12/11): em Play, põe o jogador em X;Y;Z, câmera 3ª pessoa com yaw (graus, 0 = norte −Z) e pitch, segura 25 s. ARG = "x;y;z;yaw;pitch"
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture;
  var p = new Vector3(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci)); float yaw = float.Parse(a[3], ci) * Mathf.Deg2Rad, pit = float.Parse(a[4], ci);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
  if (Physics.Raycast(p + Vector3.up * 50f, Vector3.down, out var h, 80f)) p.y = h.point.y;
  jog.Teleportar(p);
  IEnumerator R() { for (float t = 0; t < 25f; t += Time.unscaledDeltaTime) { rig.yaw = yaw; rig.pitch = pit; yield return null; } }
  j.StartCoroutine(R()); return $"jogador {jog.Posicao} yaw={yaw:F2}";
} }
