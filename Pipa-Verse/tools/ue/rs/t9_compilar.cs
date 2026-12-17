// 18/11/2026 (T9): importa a música e o script novos e pede compilação (fora do Play)
using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    AssetDatabase.Refresh();
    var imp = AssetImporter.GetAtPath("Assets/PipaVerse/Resources/Musica/Cutscene_BossaNova.ogg") as AudioImporter;
    string a = imp == null ? "SEM importador da música" : $"musica loadType={imp.defaultSampleSettings.loadType} formato={imp.defaultSampleSettings.compressionFormat} q={imp.defaultSampleSettings.quality} mono={imp.forceToMono} preload={imp.defaultSampleSettings.preloadAudioData}";
    var clip = AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>("Assets/PipaVerse/Resources/Musica/Cutscene_BossaNova.ogg");
    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
    return a + (clip ? $" | clip {clip.length:F1}s {clip.channels}ch {clip.frequency}Hz" : " | sem clip") + " | compilação pedida";
} }
