// 16/10/2026: religa o CameraCinema da câmera principal
using UnityEngine;
public static class Script { public static string Run() {
  var cam = Camera.main; var c = cam.GetComponent("CameraCinema") as Behaviour; if (c == null) return "sem CameraCinema";
  c.enabled = true; return "CameraCinema religado";
} }
