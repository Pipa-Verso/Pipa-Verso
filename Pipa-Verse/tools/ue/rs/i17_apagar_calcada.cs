// Item 17 (02/12/2026): APAGA da fonte Cenas/ReeloCity.unity as 13 árvores LIGADAS de calçada do Centro cuja copa entra ≥ 1 m em
// prédio (lista: tools/pedidos_2026-12-02/17_arvore_predio/apagar_calcada.txt, achada por copa.py na cena do disco).
// Modo pelo marcador @MODO@ (simular | aplicar). Apaga com Undo.DestroyObjectImmediate (nunca desliga). Só fora do Play.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text;
public static class Script {
  const string MODO = "@MODO@";
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string LISTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/17_arvore_predio/apagar_calcada.txt";
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(CENA);
    if (!cena.IsValid() || !cena.isLoaded) {
      if (EditorSceneManager.GetActiveScene().isDirty) return "ERRO: ReeloCity não aberta e há cena com alteração não salva (não abro por cima)";
      cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Single);
    }
    var alvos = System.IO.File.ReadAllLines(LISTA).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
    var todos = cena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();
    var sb = new StringBuilder($"modo {MODO}; alvos {alvos.Count}\n"); int achou = 0, apagou = 0;
    foreach (var a in alvos) {
      var ts = todos.Where(t => t != null && Caminho(t) == a).ToList();
      if (ts.Count != 1) { sb.Append($"  {a}: {ts.Count} objetos com esse caminho — NÃO apago\n"); continue; }
      var g = ts[0].gameObject; achou++;
      sb.Append($"  {a}: ativo={g.activeInHierarchy} pos={g.transform.position:F2} filhos={g.transform.childCount}");
      if (MODO == "aplicar") { Undo.DestroyObjectImmediate(g); apagou++; sb.Append(" -> APAGADO"); }
      sb.Append("\n");
    }
    if (MODO == "aplicar" && apagou > 0) { EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena); sb.Append($"cena salva: {ok}\n"); }
    return sb.Append($"achados {achou}, apagados {apagou}").ToString();
  }
}
