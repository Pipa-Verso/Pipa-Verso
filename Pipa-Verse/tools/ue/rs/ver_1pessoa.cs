using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var rig = j.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public).GetValue(j);
  return "primeiraPessoa=" + rig.GetType().GetField("primeiraPessoa").GetValue(rig); } }
