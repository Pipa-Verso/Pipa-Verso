// CQ item 11 (2ª rodada): as 14 árvores com tronco na calçada (nomes da 1ª rodada) ainda existem em alguma cena carregada?
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var nomes = new[]{"Arvore_rua_002","Arvore_rua_003","Arvore_rua_004","Arvore_rua_005","Arvore_rua_006","Arvore_rua_007","Arvore_rua_008","Arvore_rua_013.001","Arvore_rua_019","Arvore_rua_025","Arvore_rua_029","Arvore_rua_031","Arvore_rua_033","Arvore_rua_034.001"};
  var ts = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid()).ToList();
  string r = ""; int achou = 0;
  foreach (var n in nomes) { var hit = ts.Where(t => t.name == n).ToList(); achou += hit.Count; foreach (var t in hit) r += $"{n}@{t.position.x:F1},{t.position.z:F1} ativo={t.gameObject.activeInHierarchy}; "; }
  // também qualquer árvore perto das 14 posições antigas (z 236 e 472, x 620-950)
  var pos = new[]{ (637.7f,236f),(663.4f,236f),(675.3f,236f),(700.4f,236f),(727.8f,236f),(750.7f,236f),(762.5f,236f),(839.8f,236f),(626.8f,472f),(751.8f,472f),(847.2f,472f),(905.8f,472f),(931.3f,472f),(943.2f,472f) };
  int perto = 0; string rp = "";
  foreach (var t in ts.Where(t => t.name.StartsWith("Arvore") && t.gameObject.activeInHierarchy && t.GetComponent<Renderer>() != null || (t.name.StartsWith("Arvore") && t.parent != null && !t.parent.name.StartsWith("Arvore"))))
    foreach (var p in pos) if (Mathf.Abs(t.position.x - p.Item1) < 2.5f && Mathf.Abs(t.position.z - p.Item2) < 2.5f) { perto++; rp += $"{t.name}@{t.position.x:F1},{t.position.z:F1}; "; }
  return $"nomes achados={achou} [{r}] | árvores a <2,5 m das 14 posições={perto} [{rp}]"; } }
