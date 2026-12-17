// O12L (15/11): colisores órfãos. ARG "listar" (só lê) | "apagar" (apaga os órfãos achados; não grava a cena).
// Órfão = objeto "<base>_colisor" (só colisor, sem renderer) cujo <base> não existe mais na cena, ou colisor de árvore/palmeira
// (sem renderer) a menos de 1 m de uma das 50 árvores apagadas pelo O12G (div_arvores.txt) ou dentro de um prédio LP_.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const string ARG = "listar";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    var nomes = new HashSet<string>(todos.Select(t => t.name));
    var sb = new StringBuilder(); var orf = new List<GameObject>();
    // posições das 50 árvores apagadas
    var apagadas = new List<Vector3>();
    foreach (var l in System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/div_arvores.txt")) {
      if (!l.Contains("APAGADA")) continue; int a = l.IndexOf("real ("), b = l.IndexOf(")", a);
      var p = l.Substring(a + 6, b - a - 6).Split(','); apagadas.Add(new Vector3(float.Parse(p[0], CultureInfo.InvariantCulture), 0, float.Parse(p[2], CultureInfo.InvariantCulture))); }
    var lps = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_")).Select(l => l.GetComponentInChildren<BoxCollider>(true)).Where(b => b != null).ToList();
    Physics.SyncTransforms();
    int nColisor = 0;
    foreach (var t in todos) {
      var go = t.gameObject; if (go.GetComponent<Renderer>() != null) continue;
      var cols = go.GetComponents<Collider>(); if (cols.Length == 0) continue;
      string motivo = null;
      if (t.name.EndsWith("_colisor")) { nColisor++; var b = t.name.Substring(0, t.name.Length - 8); if (!nomes.Contains(b) && t.GetComponentsInChildren<Renderer>(true).Length == 0) motivo = "base '" + b + "' não existe"; }
      var low = t.name.ToLowerInvariant();
      if (motivo == null && (low.Contains("arvore") || low.Contains("palmeira") || low.Contains("tree")) && t.GetComponentsInChildren<Renderer>(true).Length == 0) {
        var p = t.position; p.y = 0;
        if (apagadas.Any(q => (q - p).magnitude < 1f)) motivo = "no lugar de árvore apagada pelo O12G";
        foreach (var bc in lps) { var c = bc.bounds; if (c.Contains(new Vector3(t.position.x, c.center.y, t.position.z))) { motivo = (motivo ?? "") + " dentro de " + bc.name; break; } }
      }
      if (motivo == null) continue;
      orf.Add(go);
      sb.Append($"{Caminho(t)} pos={t.position:F2} {string.Join(",", cols.Select(c => c.GetType().Name))} :: {motivo}\n");
    }
    if (ARG == "apagar") { foreach (var g in orf) Undo.DestroyObjectImmediate(g); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); }
    System.IO.File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/orfaos_{ARG}.txt", sb.ToString());
    return $"{ARG}: objetos _colisor {nColisor}; órfãos {orf.Count}\n" + sb;
  }
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
}
