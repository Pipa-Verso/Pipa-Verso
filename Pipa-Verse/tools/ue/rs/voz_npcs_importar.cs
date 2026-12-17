using UnityEditor; using UnityEngine; using System.Linq;
// 15/10: falas dos moradores (ElevenLabs) em Resources/VozNpcs — mono, Vorbis comprimido na memória, carrega em segundo plano
public static class Script { public static string Run() {
    AssetDatabase.Refresh();
    var guias = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/PipaVerse/Resources/VozNpcs" });
    int mudou = 0;
    AssetDatabase.StartAssetEditing();
    try {
        foreach (var g in guias) {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var imp = AssetImporter.GetAtPath(p) as AudioImporter; if (imp == null) continue;
            var s = imp.defaultSampleSettings;
            if (imp.forceToMono && imp.loadInBackground && s.loadType == AudioClipLoadType.CompressedInMemory && s.compressionFormat == AudioCompressionFormat.Vorbis && Mathf.Approximately(s.quality, 0.5f)) continue;
            s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.5f;
            s.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
            imp.defaultSampleSettings = s; imp.forceToMono = true; imp.loadInBackground = true;
            imp.SaveAndReimport(); mudou++;
        }
    } finally { AssetDatabase.StopAssetEditing(); }
    var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/PipaVerse/Resources/VozNpcs/vozes.json");
    return $"{guias.Length} áudios, {mudou} reimportados, vozes.json {(json != null ? json.text.Length + " letras" : "FALTANDO")}";
} }
