// Fase 4: que arquivos do pacote Genies os nossos avatares ainda usam (shaders, subgrafos, texturas)? Lista em
// tools/ue/genies_dependencias.txt — esses são MOVIDOS (com o .meta, mesmo GUID) para Assets antes de tirar o pacote.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var raizes = new List<string> { "Assets/PipaVerse/Resources/AvatarProprio", "Assets/PipaVerse/AvatarProprio", "Assets/PipaVerse/Scripts", "Assets/PipaVerse/Cenas", "Assets/PipaVerse/Resources" };
  var assets = AssetDatabase.FindAssets("", raizes.Where(AssetDatabase.IsValidFolder).ToArray()).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToArray();
  var deps = AssetDatabase.GetDependencies(assets, true).Where(p => p.StartsWith("Packages/com.genies")).Distinct().OrderBy(p => p).ToList();
  // quem puxa cada uma (só para conferência)
  var quem = new Dictionary<string, string>();
  foreach (var a in assets) foreach (var d in AssetDatabase.GetDependencies(a, false)) if (d.StartsWith("Packages/com.genies") && !quem.ContainsKey(d)) quem[d] = a;
  System.IO.File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/ue/genies_dependencias.txt", deps.Select(d => d + "\t<- " + (quem.TryGetValue(d, out var q) ? q : "(indireta)")));
  return $"{assets.Length} assets nossos; {deps.Count} dependências no pacote Genies";
} }
