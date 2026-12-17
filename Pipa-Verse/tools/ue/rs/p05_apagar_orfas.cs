// P05 (24/11): apaga as 16 malhas do P05 que o passo G substituiu (lista tools/pedidos_2026-11-23/p05_postes_fios/orfas_P05.txt);
// confere antes que nenhuma cena aberta usa a malha. Fora do Play, com a trava.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var lista = System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/orfas_P05.txt").Where(l => l.Trim().Length > 0).ToList();
    var usadas = new System.Collections.Generic.HashSet<Mesh>(Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(m => m.sharedMesh).Where(m => m));
    int ap = 0, uso = 0;
    foreach (var l in lista) { var p = "Assets/PipaVerse/" + l.Trim().Replace("\\", "/"); var m = AssetDatabase.LoadAssetAtPath<Mesh>(p);
      if (m == null) continue; if (usadas.Contains(m)) { uso++; continue; } if (AssetDatabase.DeleteAsset(p)) ap++; }
    return $"apagadas {ap} de {lista.Count} (em uso, mantidas: {uso})";
  }
}
