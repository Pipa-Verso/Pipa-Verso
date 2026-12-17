using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var c = typeof(PipaVerse.Demo.CapaBarbeiroGravada).GetField("completo", bf);
  var g = typeof(PipaVerse.Demo.CapaAjusteCorpo).GetNestedType("Grade", BindingFlags.NonPublic);
  var s = g != null ? g.GetField("soma", bf) : null;
  return "completo=" + (c != null) + " grade.soma=" + (s != null) + " play=" + UnityEditor.EditorApplication.isPlaying; } }
