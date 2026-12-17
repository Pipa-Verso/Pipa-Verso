// Nos materiais da qualidade baixa, troca cada textura ALTA (Assets/PipaVerse/AvatarProprio/Texturas) por uma cópia com 1/4 da
// resolução (2048 -> 512, a mesma proporção lod0 -> lod2 do Genies), no mesmo formato (BC7/BC5/DXT), salva em Baixo/Texturas.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  const string alta = "Assets/PipaVerse/AvatarProprio/Texturas/";
  const string destino = "Assets/PipaVerse/AvatarProprio/Baixo/Texturas/";
  var feitas = new Dictionary<Texture2D, Texture2D>(); int mats = 0;
  foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/PipaVerse/AvatarProprio/Baixo/Materiais" })) {
    var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); bool mudou = false;
    foreach (var p in m.GetTexturePropertyNames()) {
      if (!(m.GetTexture(p) is Texture2D t)) continue;
      var caminho = AssetDatabase.GetAssetPath(t);
      if (!caminho.StartsWith(alta) || caminho.Contains("/Pacote/") || t.width <= 128) continue;
      if (!feitas.TryGetValue(t, out var menor)) {
        var nome = destino + t.name + "_baixa.asset";
        menor = AssetDatabase.LoadAssetAtPath<Texture2D>(nome);
        if (!menor) {
          int w = Mathf.Max(64, t.width / 4), h = Mathf.Max(64, t.height / 4);
          bool linear = !GraphicsFormatUtility_IsSRGB(t);
          var px = t.GetPixels(0);                                   // o editor descomprime BC7/BC5/DXT na CPU
          var src = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false, linear); src.SetPixels(px); src.Apply(false);
          var rt = new Color[w * h];
          for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) rt[y * w + x] = src.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h);
          Object.DestroyImmediate(src);
          menor = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { name = t.name + "_baixa", wrapMode = t.wrapMode, filterMode = t.filterMode, anisoLevel = t.anisoLevel };
          menor.SetPixels(rt); menor.Apply(true);
          EditorUtility.CompressTexture(menor, t.format, TextureCompressionQuality.Best);
          AssetDatabase.CreateAsset(menor, nome);
        }
        feitas[t] = menor;
      }
      m.SetTexture(p, menor); mudou = true;
    }
    if (mudou) { EditorUtility.SetDirty(m); mats++; }
  }
  AssetDatabase.SaveAssets();
  return $"{feitas.Count} texturas reduzidas, {mats} materiais da qualidade baixa atualizados";
}
  static bool GraphicsFormatUtility_IsSRGB(Texture2D t) => UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(t.graphicsFormat);
}
