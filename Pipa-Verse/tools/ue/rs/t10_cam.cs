// [20/10 T10] Em Play: orienta a câmera do jogo (CameraRig do Jogo) — @ARG@ = yaw;pitch;primeiraPessoa(0/1);distancia. Não cria câmera.
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(j);
  rig.yaw = float.Parse(a[0], ci); rig.pitch = float.Parse(a[1], ci); rig.primeiraPessoa = a[2] == "1"; rig.distancia = float.Parse(a[3], ci);
  return $"cam yaw {rig.yaw} pitch {rig.pitch} fp {rig.primeiraPessoa} pos {rig.camera.transform.position}"; } }
