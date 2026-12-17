// T11_icones_mapa (21/10/2026, 3ª entrega) — MODO DE EDIÇÃO. (1) Traz para Resources/IconesMapaCor os ícones do mapa já coloridos
// e recortados (gerados por tools/agentes_21-10/T11_icones_mapa/gerar_icones_cor.py) com importador de UI: sem compressão,
// sem streaming de mip, sem Read/Write. (2) Devolve Read/Write=0 às 48 texturas que a 2ª entrega tinha marcado (não precisa
// mais ler pixels no jogo). Não mexe na cena.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.IO;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "EM PLAY: nada feito";
    const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T11_icones_mapa/icones_cor";
    const string DEST = "Assets/PipaVerse/Resources/IconesMapaCor";
    string proj = Application.dataPath.Substring(0, Application.dataPath.Length - 7);   // tira "/Assets"
    Directory.CreateDirectory(proj + "/" + DEST);
    var novos = new List<string>();
    foreach (var f in Directory.GetFiles(ORIG, "*.png")) { var d = DEST + "/" + Path.GetFileName(f); File.Copy(f, proj + "/" + d, true); novos.Add(d); }
    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    int ok = 0; string s = "";
    foreach (var p in novos) {
      var imp = AssetImporter.GetAtPath(p) as TextureImporter; if (imp == null) { s += "SEM " + p + "\n"; continue; }
      imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; imp.alphaSource = TextureImporterAlphaSource.FromInput;
      imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.streamingMipmaps = false; imp.isReadable = false;
      imp.npotScale = TextureImporterNPOTScale.None; imp.wrapMode = TextureWrapMode.Clamp; imp.filterMode = FilterMode.Trilinear;
      imp.maxTextureSize = 128; imp.textureCompression = TextureImporterCompression.Uncompressed;
      foreach (var pl in new[] { "Standalone", "Android", "iPhone", "WebGL" }) { var ps = imp.GetPlatformTextureSettings(pl); if (ps.overridden) { ps.overridden = false; imp.SetPlatformTextureSettings(ps); } }
      imp.SaveAndReimport();
      var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
      if (t != null && t.width == 128 && !t.isReadable && t.format == TextureFormat.RGBA32) ok++; else s += "CONFERIR " + p + " " + (t != null ? t.format + " " + t.width : "null") + "\n";
    }
    // devolve Read/Write ao original nas 48 texturas da 2ª entrega
    var lista = new List<string>();
    foreach (var pasta in new[] { "Assets/PipaVerse/Texturas/icones", "Assets/PipaVerse/Resources/IconesMapa" })
      foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { pasta })) lista.Add(AssetDatabase.GUIDToAssetPath(g));
    foreach (var n in new[] { "loja_bikes", "loja_skate", "pista_skate", "minha_bike", "minha_casa" }) lista.Add("Assets/PipaVerse/Resources/Icones/" + n + ".png");
    int volt = 0, aindaLeg = 0;
    foreach (var p in lista) {
      var imp = AssetImporter.GetAtPath(p) as TextureImporter; if (imp == null) continue;
      if (imp.isReadable) { imp.isReadable = false; imp.SaveAndReimport(); volt++; }
    }
    foreach (var p in lista) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (t != null && t.isReadable) aindaLeg++; }
    return s + $"icones_cor={novos.Count} ok(128,RGBA32 sem compressao, sem Read/Write)={ok} | readwrite_devolvidos={volt} de {lista.Count}, ainda_legiveis={aindaLeg}";
  }
}
