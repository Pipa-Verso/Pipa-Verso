using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var t = System.Type.GetType("PipaVerse.Skate, Assembly-CSharp"); var p = System.Type.GetType("PipaVerse.Pedalar, Assembly-CSharp"); var r = System.Type.GetType("PipaVerse.RampaSuperficie, Assembly-CSharp");
  return $"skate.NaRampa={(t?.GetProperty("NaRampa") != null)} pedalar.NaRampa={(p?.GetProperty("NaRampa") != null)} RampaSuperficie={(r != null)} pe={(r?.GetField("ENTRA_PE_NY") != null)} vert={(r?.GetMethod("RotVert") != null)} compilando={EditorApplication.isCompiling}"; } }
