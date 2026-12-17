using UnityEditor;
public static class Script { public static string Run() { var t = System.Type.GetType("PipaVerse.MotoristaVeiculo, Assembly-CSharp"); return $"compilando={EditorApplication.isCompiling} MotoristaVeiculo={(t != null)}"; } }
