// 02/12/2026 (lote 01/12, item 05): APAGA as 29 texturas de TexturasGlb que eram só dos materiais do quarto do adulto
// (lista provada pelos artefatos do Library: tools/pedidos_2026-12-01/05_quarto_unico/texturas_adulto_library.txt).
// Antes de apagar, confere que nenhum asset do projeto depende delas. Cópia em 05_quarto_unico/antes/texturas_adulto/.
using UnityEditor; using System.IO; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "em Play/compilando: nada feito";
  var lista = File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/05_quarto_unico/apagar_texturas_adulto.txt")
    .Where(l => l.Trim() != "").Select(l => "Assets/" + l.Trim()).ToArray();
  int apag = 0, ja = 0; var falhou = new System.Collections.Generic.List<string>();
  foreach (var p in lista) {
    if (AssetDatabase.LoadMainAssetAtPath(p) == null) { ja++; continue; }
    if (AssetDatabase.DeleteAsset(p)) apag++; else falhou.Add(p);
  }
  AssetDatabase.Refresh();
  return $"lista={lista.Length} apagadas={apag} ja_nao_existiam={ja} falhou={falhou.Count} {string.Join(",", falhou)}";
} }
