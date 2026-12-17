// 06/12/2026: fecha o editor do Unity63 depois que o relay devolve a resposta (delayCall), sem salvar nada novo.
using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  EditorApplication.delayCall += () => EditorApplication.Exit(0);
  return "saindo";
} }
