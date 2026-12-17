// 26/11 (sessão 0f182f76): conferência do T09 pelo CORPO do NPC. O critério do aplicador contava como "atravessável" todo ponto do
// NavMesh na caixa da casa + 0,5 m, ligado ao lado de fora — isso inclui a faixa de chão encostada na parede e embaixo do beiral, que é
// chão de verdade. Aqui: um ponto do NavMesh da Vila (grade 0,5 m, caixa dos colisores da casa + 0,5 m) só conta se o corpo de um NPC
// parado nele (cápsula r 0,25 m, de 0,3 a 1,6 m) entra num colisor da casa nova. Só leitura.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var s = new StringBuilder();
  var dados = AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>("Assets/PipaVerse/Resources/NavMeshBairros/Vila.asset");
  var sup = Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  foreach (var sf in sup) sf.RemoveData();
  var inst = UnityEngine.AI.NavMesh.AddNavMeshData(dados);
  var fora = new Vector3(-70f, -0.08f, -107.5f); int totalCorpo = 0, totalPontos = 0;
  try {
    UnityEngine.AI.NavMesh.SamplePosition(fora, out var hf, 1.5f, UnityEngine.AI.NavMesh.AllAreas);
    var cam = new UnityEngine.AI.NavMeshPath();
    var casas = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, @"^Casa_T09_\d+_G\d+$")).OrderBy(t => t.name).ToList();
    if (casas.Count == 0) return "nenhuma Casa_T09_ na cena aberta";
    foreach (var c in casas) {
      var cols = c.GetComponentsInChildren<Collider>(); if (cols.Length == 0) { s.Append(c.name + ": sem colisor\n"); continue; }
      var b = cols[0].bounds; foreach (var k in cols) b.Encapsulate(k.bounds);
      float y = b.min.y; int pts = 0, corpo = 0;
      for (float x = b.min.x - 0.5f; x <= b.max.x + 0.5f; x += 0.5f)
        for (float z = b.min.z - 0.5f; z <= b.max.z + 0.5f; z += 0.5f) {
          var p = new Vector3(x, y + 0.05f, z);
          if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 0.6f, UnityEngine.AI.NavMesh.AllAreas)) continue;
          if (new Vector2(h.position.x - x, h.position.z - z).magnitude > 0.2f) continue;
          if (!(UnityEngine.AI.NavMesh.CalculatePath(hf.position, h.position, UnityEngine.AI.NavMesh.AllAreas, cam) && cam.status == UnityEngine.AI.NavMeshPathStatus.PathComplete)) continue;
          pts++;
          var a = h.position + Vector3.up * 0.55f; var t2 = h.position + Vector3.up * 1.35f;   // cápsula de 0,3 a 1,6 m, r 0,25
          foreach (var k in Physics.OverlapCapsule(a, t2, 0.25f, ~0, QueryTriggerInteraction.Ignore))
            if (k.transform.IsChildOf(c)) { corpo++; break; }
        }
      totalCorpo += corpo; totalPontos += pts;
      s.Append($"{c.name}: {pts} pontos andáveis ligados ao lado de fora; corpo do NPC dentro da casa em {corpo}\n");
    }
  } finally { UnityEngine.AI.NavMesh.RemoveNavMeshData(inst); foreach (var sf in sup) if (sf != null) sf.AddData(); }
  s.Append($"TOTAL: {totalPontos} pontos andáveis; corpo entrando nas casas = {totalCorpo}");
  return s.ToString(); } }
