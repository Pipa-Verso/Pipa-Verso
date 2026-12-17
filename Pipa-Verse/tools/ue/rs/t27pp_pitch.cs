// T27 (23/11): TESTE — põe o pitch da câmera (graus, ARG) e tira foto; só com a pipa fora do ar (sem foco)
using UnityEngine; using System.Reflection; using PipaVerse;
public static class Script { const string ARG = "@ARG@"; public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var rig = (CameraRig)typeof(Jogo).GetField("rig", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(j);
  rig.pitch = float.Parse(ARG.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture) * Mathf.Deg2Rad; return "pitch " + rig.pitch; } }
