// o12i: refaz o NavMesh dos bairros onde as casas foram trocadas (Praca, PracaVento, Parque) pela receita do editor (NavMeshBairros.Assar).
// Cópia dos .asset antigos em tools/agentes_2026-11-12/o12i_antes/2026-11-13/nav/ (feita fora).
using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var bt = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
  var mi = bt.GetMethod("Assar", new[] { typeof(string) });
  return (string)mi.Invoke(null, new object[] { "Praca,PracaVento,Parque" }); } }
