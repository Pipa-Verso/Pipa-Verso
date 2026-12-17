// 18/11/2026 (T14): o tipo novo compilou?
public static class Script { public static string Run() { var t = System.Type.GetType("PipaVerse.Mundo.PecasDaSala, Assembly-CSharp"); var m = typeof(PipaVerse.CameraInterior).GetMethod("Recalcular"); return $"PecasDaSala={(t != null)} Recalcular={(m != null)}"; } }
