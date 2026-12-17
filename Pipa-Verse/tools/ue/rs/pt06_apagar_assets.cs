// pt06 (06/12): apaga do projeto as malhas .asset que só serviam aos postes/fios que saíram e que ninguém mais cita
// (lista tools/pedidos_2026-12-06/postes_todos/orfaos.txt, feita por orfaos.sh; cópias em postes_todos/antes/assets/). Fora do Play.
using UnityEditor; using System.IO; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/postes_todos/";
  var lista = File.ReadAllLines(D + (File.Exists(D + "pt06_lista_apagar.txt") ? File.ReadAllText(D + "pt06_lista_apagar.txt").Trim() : "orfaos.txt")).Where(l => l.Trim().Length > 0 && l.EndsWith(".asset")).ToList();
  var falhas = new List<string>(); int ok = 0;
  AssetDatabase.StartAssetEditing();
  try { foreach (var p in lista) { if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), p))) continue; if (File.Exists(D + "antes/assets/" + p) && AssetDatabase.DeleteAsset(p)) ok++; else falhas.Add(p); } }
  finally { AssetDatabase.StopAssetEditing(); }
  // pastas que ficaram vazias (I06, I08...): só se vazias de verdade
  int pastas = 0;
  foreach (var dir in lista.Select(Path.GetDirectoryName).Distinct()) { var full = Path.Combine(Directory.GetCurrentDirectory(), dir); if (Directory.Exists(full) && !Directory.EnumerateFileSystemEntries(full).Any() && AssetDatabase.DeleteAsset(dir.Replace('\\', '/'))) pastas++; }
  File.AppendAllText(D + "pt06_apagar_assets.txt", $"apagados {ok} de {lista.Count}, pastas vazias apagadas {pastas}, falhas {falhas.Count}\n" + string.Join("\n", falhas));
  return $"apagados {ok} de {lista.Count}, pastas {pastas}, falhas {falhas.Count}";
} }
