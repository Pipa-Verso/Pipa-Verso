using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var c = jog.GetComponentsInChildren<MonoBehaviour>().First(m => m.GetType().Name == "CorpoAtivo");
  var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; string s = "";
  foreach (var f in c.GetType().GetFields(F)) { var v = f.GetValue(c); if (v is bool || v is float || v is int || v is string || v is System.Enum || v is Vector3) s += $"{f.Name}={v}; "; }
  foreach (var p in c.GetType().GetProperties(F)) { try { var v = p.GetValue(c); if (v is bool || v is System.Enum) s += $"[{p.Name}={v}] "; } catch {} }
  return s; } }
