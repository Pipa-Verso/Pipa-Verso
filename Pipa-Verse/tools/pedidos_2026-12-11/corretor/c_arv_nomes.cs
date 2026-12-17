// Pedido 11/12 item 11 (investigação): acha pelo nome (ativos e inativos, em todas as cenas abertas) as 14 árvores da lista do CQ.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var nomes = new[]{ "Arvore_rua_002", "Arvore_rua_003", "Arvore_rua_004", "Arvore_rua_005", "Arvore_rua_006", "Arvore_rua_007", "Arvore_rua_008", "Arvore_rua_013.001", "Arvore_rua_019", "Arvore_rua_025", "Arvore_rua_029", "Arvore_rua_031", "Arvore_rua_033", "Arvore_rua_034.001" };
  var ts = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid() && nomes.Contains(t.name)).ToList(); string r = $"achadas {ts.Count}: ";
  foreach (var t in ts) { string cam = t.name; var p = t.parent; while (p != null) { cam = p.name + "/" + cam; p = p.parent; } var rs = t.GetComponentsInChildren<Renderer>(true);
    r += $"{cam} ({t.position.x:F1};{t.position.z:F1}) ativo {t.gameObject.activeInHierarchy} cena {t.gameObject.scene.name} renders {rs.Length}; "; }
  return r; } }
