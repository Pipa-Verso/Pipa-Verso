// 16/10/2026: dispara o menu do teste medido do atropelamento 40 km/h (em Play); resultado em Logs/teste_atropelamento_*.txt
public static class Script { public static string Run() {
  if (!UnityEngine.Application.isPlaying) return "fora do Play";
  return "menu=" + UnityEditor.EditorApplication.ExecuteMenuItem("Pipa Verse/GTA4/Corpo Ativo/Teste medido: atropelamento 40 km/h"); } }
