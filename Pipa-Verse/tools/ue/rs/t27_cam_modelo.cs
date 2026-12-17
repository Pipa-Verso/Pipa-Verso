// t27: câmera do jogador (CameraRig) em "yaw;pitch;dist" (rad, rad, m); a mira continua do jogo (sem câmera temporária)
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(j);
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture;
  rig.yaw = float.Parse(a[0], ci); rig.pitch = float.Parse(a[1], ci); if (a.Length > 2) rig.distancia = float.Parse(a[2], ci);
  return $"yaw={rig.yaw} pitch={rig.pitch} dist={rig.distancia} cam={Camera.main.transform.position}"; } }
