// 20/10/2026 (LEI: otimizar antes de compilar) — passo 2: texturas da cena que NÃO vêm de .glb (arquivos .png/.jpg/.tga com
// TextureImporter). Toda textura usada por um renderer da cena fica com compressão de placa de vídeo, mips, streaming de mip e lado
// máximo LIM (personagens 2048: rosto de perto; cenário 1024). Só mexe no que está acima disso; não toca em UI (UI não tem
// renderer). ARG: "medir" = só conta; "aplicar" = muda os importadores (reimporta).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  static int Limite(string p) => p.Contains("/Personagens/") || p.Contains("/AvatarProprio/") || p.Contains("/digo") ? 2048 : 1024;
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var texs = new HashSet<Texture>();
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
      foreach (var m in r.sharedMaterials) { if (m == null) continue; foreach (var n in m.GetTexturePropertyNames()) { var t = m.GetTexture(n); if (t != null) texs.Add(t); } }
    var mudar = new List<(TextureImporter ti, string p, int lim, bool comp)>(); long antes = 0, depois = 0;
    foreach (var t in texs) {
      var p = AssetDatabase.GetAssetPath(t); if (string.IsNullOrEmpty(p) || p.EndsWith(".glb")) continue;
      if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
      int lim = Limite(p); bool grande = Mathf.Max(t.width, t.height) > lim; bool semComp = ti.textureCompression == TextureImporterCompression.Uncompressed;
      bool semStream = !ti.streamingMipmaps || !ti.mipmapEnabled;
      if (!grande && !semComp && !semStream) continue;
      float bpp = semComp ? 32 : 8; antes += (long)(t.width * (long)t.height * bpp / 8 * 4 / 3);
      int lado = Mathf.Min(lim, Mathf.Max(t.width, t.height)); float esc = lado / (float)Mathf.Max(t.width, t.height);
      depois += (long)(t.width * esc * t.height * esc * 1 * 4 / 3);
      mudar.Add((ti, p, lim, semComp)); }
    if (ARG == "medir") return $"{mudar.Count} texturas a ajustar: {antes / 1048576} MB → ~{depois / 1048576} MB | " + string.Join(" ", mudar.Take(25).Select(x => System.IO.Path.GetFileName(x.p)));
    AssetDatabase.StartAssetEditing();
    try {
      foreach (var (ti, p, lim, comp) in mudar) {
        ti.maxTextureSize = Mathf.Min(ti.maxTextureSize, lim);
        if (ti.textureCompression == TextureImporterCompression.Uncompressed) ti.textureCompression = TextureImporterCompression.Compressed;
        ti.mipmapEnabled = true; ti.streamingMipmaps = true;
        // os ajustes por plataforma (Standalone) mandam mais que o padrão: limita lá também
        var ps = ti.GetPlatformTextureSettings("Standalone");
        if (ps.overridden) { ps.maxTextureSize = Mathf.Min(ps.maxTextureSize, lim); if (ps.textureCompression == TextureImporterCompression.Uncompressed) ps.textureCompression = TextureImporterCompression.Compressed;
          if (ps.format == TextureImporterFormat.RGBA32 || ps.format == TextureImporterFormat.RGB24 || ps.format == TextureImporterFormat.ARGB32) ps.format = TextureImporterFormat.Automatic; ti.SetPlatformTextureSettings(ps); }
        ti.SaveAndReimport(); }
    } finally { AssetDatabase.StopAssetEditing(); }
    return $"ajustadas {mudar.Count} texturas: {antes / 1048576} MB → ~{depois / 1048576} MB";
  }
}
