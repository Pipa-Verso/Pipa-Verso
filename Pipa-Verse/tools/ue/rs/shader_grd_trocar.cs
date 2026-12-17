// 20/10/2026 (60 fps na alta): o shader do glTF (glTF-pbrMetallicRoughness, pacote glTFast) vem com DOTS Instancing DESLIGADO — os
// 46 mil objetos de .glb da cidade não entravam no desenho agrupado (GPU Resident Drawer) e cada peça virava uma chamada de desenho
// (SRPBatcher.Flush 13 ms numa direção). A cópia Assets/PipaVerse/Shaders/glTF_GRD/glTF-pbrMetallicRoughness-GRD é o MESMO grafo com
// DOTS Instancing ligado. Aqui todo .mat de Assets que usa o original passa a usar a cópia (mesmas propriedades e palavras-chave).
// ARG "contar" | "trocar" | "desfazer" (volta ao original).
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    var orig = Shader.Find("Shader Graphs/glTF-pbrMetallicRoughness");
    var novo = AssetDatabase.LoadAssetAtPath<Shader>("Assets/PipaVerse/Shaders/glTF_GRD/glTF-pbrMetallicRoughness-GRD.shadergraph");
    if (orig == null || novo == null) return $"shader faltando: orig={(orig != null)} novo={(novo != null)}";
    var de = ARG == "desfazer" ? novo : orig; var para = ARG == "desfazer" ? orig : novo; int n = 0;
    foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets" })) {
      var p = AssetDatabase.GUIDToAssetPath(g); if (!p.EndsWith(".mat")) continue;
      var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null || m.shader != de) continue;
      n++; if (ARG == "contar") continue;
      var kw = m.shaderKeywords; int fila = m.renderQueue; m.shader = para; m.shaderKeywords = kw; m.renderQueue = fila; m.enableInstancing = true; EditorUtility.SetDirty(m); }
    if (ARG != "contar") AssetDatabase.SaveAssets();
    return $"{ARG}: {n} materiais ({de.name} → {para.name})";
  } }
