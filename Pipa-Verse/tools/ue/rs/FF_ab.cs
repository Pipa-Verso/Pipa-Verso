// FF (05/11/2026): A/B da FilaCarga no editor. Arquivo FF_ab.txt: "1" = desligada (antes), "0" = ligada (depois)
public static class Script { public static string Run() {
  var v = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/FF_ativacao/medicoes/FF_ab.txt").Trim();
  UnityEditor.SessionState.SetString("PV_SemFilaCarga", v); return "PV_SemFilaCarga=" + v; } }
