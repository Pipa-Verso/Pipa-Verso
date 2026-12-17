using UnityEngine;
public static class Script { public static string Run() { return "ok play=" + Application.isPlaying + " compilando=" + UnityEditor.EditorApplication.isCompiling; } }
