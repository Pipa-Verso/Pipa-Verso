// Pedido 11/12 itens 12/16: apaga as sobras do recorte das saídas do Parque (Rua_saida_E5/E6/N7/N8/N9/S1/S2/W3): de cada uma só
// sobraram 2 tiras de asfalto de 27 m × 0,48 m soltas na grama a ±7 m do eixo (25,9 m² de topo), que aparecem como faixas pretas.
// O asfalto da saída de verdade é o da MalhaViaria/Asfalto (7 m). A W4 é rua de verdade (204 m²) e fica.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var p = GameObject.Find("ReeloCityBairros/Bairro_Parque").transform; var nomes = new[] { "Rua_saida_E5", "Rua_saida_E6", "Rua_saida_N7", "Rua_saida_N8", "Rua_saida_N9", "Rua_saida_S1", "Rua_saida_S2", "Rua_saida_W3" }; var feitos = new System.Collections.Generic.List<string>();
  foreach (var n in nomes) { var c = p.Find(n); if (!c) continue; Undo.DestroyObjectImmediate(c.gameObject); feitos.Add(n); }
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); return "apagados: " + string.Join(",", feitos); } }
