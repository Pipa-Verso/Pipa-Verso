using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j); rig.primeiraPessoa = false; rig.pitch = 0.6f; return "olhando o céu"; } }
