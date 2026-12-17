// HH (05/11/2026): A/B da carga da cidade. Arquivo HH_ab.txt: "1" = Single (antes), "0" = aditiva (depois). Fila sempre ligada.
public static class Script { public static string Run() {
  var v = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/HH_aditivo/medicoes/HH_ab.txt").Trim();
  UnityEditor.SessionState.SetString("PV_CidadeSingle", v); UnityEditor.SessionState.SetString("PV_SemFilaCarga", "0");
  return "PV_CidadeSingle=" + v; } }
