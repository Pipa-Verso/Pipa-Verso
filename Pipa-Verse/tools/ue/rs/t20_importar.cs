// 19/11/2026 (T20): importa os sons do skate (Resources/SomSkate) e põe os dois laços em PCM (sem emenda do Vorbis no laço).
using UnityEngine; using UnityEditor;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    AssetDatabase.Refresh();
    string r = "";
    foreach (var n in new[] { "skate_rolar", "skate_grind" }) {
      var ai = AssetImporter.GetAtPath("Assets/PipaVerse/Resources/SomSkate/" + n + ".wav") as AudioImporter;
      if (ai == null) { r += n + "=sem importador "; continue; }
      var s = ai.defaultSampleSettings;
      if (s.compressionFormat != AudioCompressionFormat.PCM || s.loadType != AudioClipLoadType.DecompressOnLoad) {
        s.compressionFormat = AudioCompressionFormat.PCM; s.loadType = AudioClipLoadType.DecompressOnLoad; ai.defaultSampleSettings = s; ai.forceToMono = true; ai.SaveAndReimport();
      }
      r += n + "=PCM ";
    }
    int k = Resources.LoadAll<AudioClip>("SomSkate").Length;
    var t = System.Type.GetType("PipaVerse.Audio.SomSkate, Assembly-CSharp");
    return $"{r} clipes={k} SomSkate_compilado={(t != null)} compilando={EditorApplication.isCompiling}";
  }
}
