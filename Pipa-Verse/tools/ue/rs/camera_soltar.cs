// 16/10/2026: em Play, desliga o CameraCinema da câmera principal (estado em memória; religar com camera_prender.cs)
using UnityEngine;
public static class Script { public static string Run() {
  var cam = Camera.main; var c = cam.GetComponent("CameraCinema") as Behaviour; if (c == null) return "sem CameraCinema";
  c.enabled = false; return "CameraCinema desligado";
} }
