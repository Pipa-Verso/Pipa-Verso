using UnityEditor;
// 18/11/2026 (T5): o carretel antigo (Acessorios/carretel, "ninguém usa") foi substituído pelos carretéis de quebrada → apagado.
// Cópia em tools/pedidos_2026-11-18/t5/antes/Acessorios_carretel_apagado. O campo Jogo.prefabCarretel fica sem uso (referência vazia nas cenas).
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  bool ok = AssetDatabase.DeleteAsset("Assets/PipaVerse/Acessorios/carretel");
  return "apagado=" + ok; } }
