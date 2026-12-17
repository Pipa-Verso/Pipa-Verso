// OO: reimporta os 4 JSON do braço (depois de trocar no disco)
using UnityEditor; public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  foreach (var n in new[] { "pose_segurar_foto", "foto_na_mao_quadros", "pose_pegar_foto_chao", "pegar_foto_chao_quadros" })
    AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/" + n + ".json", ImportAssetOptions.ForceUpdate);
  return "reimportados"; } }
