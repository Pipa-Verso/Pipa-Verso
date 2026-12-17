// T14 20/10: em Play — jogador em px;py;pz (virado p/ yaw) e câmera principal fixa em cx;cy;cz;pitch;yaw (CameraCinema desligado; religar com camera_prender.cs)
using UnityEngine;
public static class Script { public static string Run() {
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; float f(int i)=>float.Parse(a[i],ci);
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); jog.Teleportar(new Vector3(f(0),f(1),f(2)));
  var c = Camera.main; var cc = c.GetComponent("CameraCinema") as Behaviour; if (cc) cc.enabled = false;
  c.transform.position = new Vector3(f(3),f(4),f(5)); c.transform.rotation = Quaternion.Euler(f(6),f(7),0);
  return "jog " + jog.Posicao + " cam " + c.transform.position; } }
