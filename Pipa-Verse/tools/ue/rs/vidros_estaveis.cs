// 03/11/2026 (vídeo "Brilho dos vidros"): vidro dos prédios estourado/piscando. Corrige todos os .mat de vidro de construção
// (metal 0, lisura ≤ 0,75 no URP/Lit sem realce do sol, rugosidade ≥ 0,40 no glTF). Lógica em Assets/PipaVerse/Editor/VidrosEstaveis.cs.
// Só medir: troque true por false.
using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play (material alterado em Play não fica salvo)";
  return PipaVerse.Editor.VidrosEstaveis.Rodar(true);
} }
