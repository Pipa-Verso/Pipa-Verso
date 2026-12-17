// T14 20/10: em Play — jogador em px;py;pz virado para (dx,dz) e câmera do jogo (CameraRig) atrás dele com pitch (rad, <0 = olha p/ baixo) e distância
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; float f(int i)=>float.Parse(a[i],ci);
  var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.Teleportar(new Vector3(f(0), f(1), f(2)));
  float dx = f(3), dz = f(4); j.facing = Mathf.Atan2(-dx, dz); rig.yaw = Mathf.Atan2(dx, -dz); rig.pitch = f(5); rig.distancia = f(6);
  var cc = Camera.main.GetComponent("CameraCinema") as Behaviour; if (cc) cc.enabled = true;
  return "jog " + j.Posicao + " yaw " + rig.yaw + " cam " + Camera.main.transform.position; } }
