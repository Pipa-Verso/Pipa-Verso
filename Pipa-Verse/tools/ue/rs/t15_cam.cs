// T15 20/10: em Play, põe a câmera principal (CameraCinema já desligado por camera_soltar.cs) em x;y;z;pitch;yaw
using UnityEngine;
public static class Script { public static string Run() {
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; float f(int i)=>float.Parse(a[i],ci);
  var c = Camera.main; c.transform.position = new Vector3(f(0),f(1),f(2)); c.transform.rotation = Quaternion.Euler(f(3),f(4),0); return "cam " + c.transform.position; } }
