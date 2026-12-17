// 12/12/2026 (T7, Eduardo: "tudo o que tiver de capítulo é pra tirar fora"): APAGA os objetos de capítulo das cenas e grava.
// ReeloCity.unity: Cap1_PistasVento (Pracinha, com as Folhas_Secas), Cap2_Cartaz_Campeonato, Cap2_Resenha_Lanche.
// Setores gerados: Perto_-1_1 (os dois Cap2_*) e Perto_-1_-1 (Folhas_Secas, cópia do Cap1_PistasVento).
// Só fora do Play e com a trava do Unity. Abre a cena aditiva se não estiver aberta, apaga, grava, fecha o que abriu.
using System.Collections.Generic; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;
public static class Script {
  static readonly (string cena, string[] nomes)[] Alvos = {
    ("Assets/PipaVerse/Cenas/ReeloCity.unity", new[] { "Cap1_PistasVento", "Cap2_Cartaz_Campeonato", "Cap2_Resenha_Lanche" }),
    ("Assets/PipaVerse/Gerado/Cidade/Setores/Perto_-1_1.unity", new[] { "Cap2_Cartaz_Campeonato", "Cap2_Resenha_Lanche" }),
    ("Assets/PipaVerse/Gerado/Cidade/Setores/Perto_-1_-1.unity", new[] { "Folhas_Secas" }),
  };
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "em Play/compilando: nao";
    var r = "";
    foreach (var (cena, nomes) in Alvos) {
      var s = SceneManager.GetSceneByPath(cena); bool abri = false;
      if (!s.isLoaded) { s = EditorSceneManager.OpenScene(cena, OpenSceneMode.Additive); abri = true; }
      int n = 0; var faltou = new List<string>();
      foreach (var nome in nomes) {
        var achados = new List<GameObject>();
        foreach (var raiz in s.GetRootGameObjects()) foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) if (t.name == nome) achados.Add(t.gameObject);
        if (achados.Count != 1) { faltou.Add($"{nome}x{achados.Count}"); continue; }
        Object.DestroyImmediate(achados[0]); n++;
      }
      if (n > 0) EditorSceneManager.SaveScene(s);
      if (abri) EditorSceneManager.CloseScene(s, true);
      r += $"{System.IO.Path.GetFileName(cena)}: apagados {n}{(faltou.Count > 0 ? " FALTOU " + string.Join(",", faltou) : "")} | ";
    }
    return r; } }
