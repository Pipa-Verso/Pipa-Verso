// 20/10/2026: vira a câmera do jogo para um ângulo (graus) e a mantém
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var r = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(j); r.yaw = @ARG@f * Mathf.Deg2Rad; return "yaw @ARG@ | câmera " + r.camera.transform.position + " olhando " + r.camera.transform.forward; } }
