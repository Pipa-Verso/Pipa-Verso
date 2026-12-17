// o12e 12/11/2026: reimporta só os .mat da lista (editados por texto) — o material carregado é recarregado do disco, nada mais é carregado.
using UnityEditor; using System.IO;
public static class Script { public static string Run() { int n = 0; var L = File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12e_materiais/reimportar.txt");
  AssetDatabase.StartAssetEditing(); try { foreach (var l in L) { var p = l.Split('\t')[0]; if (p.EndsWith(".mat")) { AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); n++; } } } finally { AssetDatabase.StopAssetEditing(); }
  return "reimportados " + n; } }
