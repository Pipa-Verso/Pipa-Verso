using UnityEngine; using UnityEditor;
public static class Script { public static string Run() { string s = "";
  foreach (var n in new[] { "hud_coin", "hud_rubi", "hud_vida", "hud_retrato_moldura" }) {
    var t = Resources.Load<Texture2D>("Hud/" + n); var ti = (TextureImporter)AssetImporter.GetAtPath("Assets/PipaVerse/Resources/Hud/" + n + ".png");
    var p = ti.GetDefaultPlatformTextureSettings(); var w = ti.GetPlatformTextureSettings("Standalone");
    s += $"{n}: carregada {t?.width}x{t?.height} | max {ti.maxTextureSize} padrão {p.maxTextureSize}/{p.format}/{p.textureCompression} standalone {(w.overridden ? w.maxTextureSize + "/" + w.format : "-")} mip {ti.mipmapEnabled} streaming {ti.streamingMipmaps} tipo {ti.textureType} | ";
  } return s; } }
