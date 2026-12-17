// 03/12/2026 (ep. 6): as rabiolas de fitas voltavam para os laços porque o import do Rabiola_Fitas(.fbx/_Inteira) veio SEM Read/Write
// (o .meta era um stub de 6 linhas com isReadable: 1 que o Unity nunca aplicou). Fora do Play: liga Read/Write pelo ModelImporter,
// marca sujo e reimporta, para o Unity regravar o .meta completo; confere isReadable das malhas carregadas depois.
using UnityEngine; using UnityEditor; using System.Text;
public static class Script {
  public static string Run() {
    if (Application.isPlaying) return "no Play: não mexe em import";
    var sb = new StringBuilder();
    foreach (var p in new[] { "Assets/PipaVerse/Resources/Pipa/Rabiola_Fitas.fbx", "Assets/PipaVerse/Resources/Pipa/Rabiola_Fitas_Inteira.fbx" }) {
      var imp = AssetImporter.GetAtPath(p) as ModelImporter;
      if (imp == null) { sb.Append($"{p}: sem ModelImporter; "); continue; }
      bool antes = imp.isReadable;
      imp.isReadable = false; imp.isReadable = true; EditorUtility.SetDirty(imp); imp.SaveAndReimport();
      int ok = 0, nao = 0;
      foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p)) if (o is Mesh m) { if (m.isReadable) ok++; else nao++; }
      sb.Append($"{System.IO.Path.GetFileName(p)}: importer antes={antes}; malhas legíveis {ok}, sem leitura {nao}; ");
    }
    return sb.ToString();
  }
}
