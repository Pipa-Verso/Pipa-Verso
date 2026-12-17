// 20/10/2026 (Eduardo: "os olhos do Digo ficam bugados, parece um zumbi"): texturas de PERSONAGEM sempre inteiras na placa (sem
// streaming de mip). Com toda a cidade disputando o orçamento de streaming, o rosto de perto podia cair para um mip pequeno e os
// olhos borravam. Personagens: Assets/PipaVerse/Personagens, AvatarProprio e Resources/AvatarProprio. ARG "contar" | "aplicar".
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    var pastas = new[] { "Assets/PipaVerse/Personagens", "Assets/PipaVerse/AvatarProprio", "Assets/PipaVerse/Resources/AvatarProprio", "Assets/PipaVerse/AvataresOffline" }.Where(AssetDatabase.IsValidFolder).ToArray();
    var lista = AssetDatabase.FindAssets("t:Texture2D", pastas).Select(AssetDatabase.GUIDToAssetPath).Select(p => AssetImporter.GetAtPath(p) as TextureImporter).Where(t => t != null && t.streamingMipmaps).ToList();
    if (ARG == "contar") return $"{lista.Count} texturas de personagem com streaming: " + string.Join(", ", lista.Take(12).Select(t => System.IO.Path.GetFileName(t.assetPath)));
    AssetDatabase.StartAssetEditing();
    try { foreach (var t in lista) { t.streamingMipmaps = false; t.SaveAndReimport(); } } finally { AssetDatabase.StopAssetEditing(); }
    return $"streaming desligado em {lista.Count} texturas de personagem";
  } }
