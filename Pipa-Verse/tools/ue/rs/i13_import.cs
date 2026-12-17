// item 13: reimporta só o ícone novo do Digo e confere as opções
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() { const string p = "Assets/PipaVerse/Resources/IconesMapaCor/digo__pessoa.png";
  AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); var ti = (TextureImporter)AssetImporter.GetAtPath(p);
  var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
  return $"mip={ti.mipmapEnabled} stream={ti.streamingMipmaps} comp={ti.textureCompression} fmt={t.format} {t.width}x{t.height} mips={t.mipmapCount}"; } }
