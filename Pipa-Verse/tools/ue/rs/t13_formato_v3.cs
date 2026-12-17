// T13 v3: força DXT1 (BC1) nas 7 fotos do Hall (2048x1400, múltiplo de 4): no automático o Unity deixou RGB24 por não ser potência de 2
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO: fora do Play";
  var sb = new System.Text.StringBuilder(); long tot = 0;
  for (int i = 0; i < 7; i++) {
    var p = $"Assets/PipaVerse/Cenario/Hall/Fotos/foto_equipe_{i}.png"; var imp = (TextureImporter)AssetImporter.GetAtPath(p);
    foreach (var plat in new[] { "Standalone" }) {
      var s = imp.GetPlatformTextureSettings(plat); s.overridden = true; s.format = TextureImporterFormat.DXT1; s.maxTextureSize = 2048; s.textureCompression = TextureImporterCompression.Compressed; imp.SetPlatformTextureSettings(s); }
    imp.SaveAndReimport();
    var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); long m = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); tot += m;
    sb.Append($"foto_equipe_{i}: {t.width}x{t.height} {t.format} mips={t.mipmapCount} memória={m / 1024f / 1024f:F2} MB\n");
  }
  sb.Append($"total {tot / 1024f / 1024f:F1} MB\n"); return sb.ToString();
}}
