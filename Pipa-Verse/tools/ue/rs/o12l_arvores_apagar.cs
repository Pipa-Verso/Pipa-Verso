// O12L (15/11): apaga as árvores DESLIGADAS (com colisor) que ficam dentro de prédio LP_ (Arvore_Rua_Centro_Praca_042/043 no
// Q4_041 e Arvore_Rua_Centro_Parque_N_050 no Q26_083): desligadas não aparecem, mas o gerador de setores punha o colisor delas
// ligado no núcleo. Não grava a cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var lps = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_")).Select(l => l.GetComponentInChildren<BoxCollider>(true)).Where(b => b != null).ToList();
    var sb = new StringBuilder(); int n = 0;
    var alvos = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(c => !c.gameObject.activeInHierarchy && c.GetComponentInParent<LODGroup>(true) == null).Select(c => c.gameObject).Distinct().ToList();
    foreach (var g in alvos) {
      var p = g.transform.position; var b = lps.FirstOrDefault(x => x.bounds.Contains(new Vector3(p.x, x.bounds.center.y, p.z)));
      if (b == null) continue;
      sb.Append($"apagado {g.name} {p:F2} (desligado, dentro de {b.name})\n"); Undo.DestroyObjectImmediate(g); n++;
    }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/arvores_apagadas.txt", sb.ToString());
    return $"apagados {n}\n" + sb;
  }
}
