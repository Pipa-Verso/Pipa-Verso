using UnityEngine; using System.Reflection;
public static class Script { public static string Run() { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = j.GetType().GetField("rig", F).GetValue(j); var fy = rig.GetType().GetField("yaw", F);
  fy.SetValue(rig, (float)fy.GetValue(rig) + 0.35f); Camera.main.fieldOfView = 60f; return "girou"; } }
