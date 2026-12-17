// JJ (06/11/2026): A/B da entrada na cidade. medicoes/ab.txt: "1" = como antes (-entrada-antes), "0" = depois. Cidade aditiva, fila ligada.
public static class Script { public static string Run() {
  var v = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/JJ_entrada/medicoes/ab.txt").Trim();
  UnityEditor.SessionState.SetString("PV_EntradaAntes", v); UnityEditor.SessionState.SetString("PV_SemFilaCarga", "0"); UnityEditor.SessionState.SetString("PV_CidadeSingle", "0");
  return "PV_EntradaAntes=" + v; } }
