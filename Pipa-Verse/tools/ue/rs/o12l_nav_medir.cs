// O12L (16/11): só lê. Mede UM bairro sozinho (ARG = Centro | Praca | Parque | Arena | LajeNova | Vila | PracaVento): tira todo NavMesh
// carregado no editor, carrega só o do bairro e conta as construções (prédio LP_, casa CasaNova_, casa da Vila Casa_*) com NavMesh por
// dentro: ponto no meio do chão da construção (0,6 m para dentro da caixa do colisor, 9 pontos) com NavMesh a <= 0,4 m e TETO da
// própria construção logo acima (raio para cima). No fim devolve as superfícies da cena.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using Unity.AI.Navigation; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string b = "@ARG@"; NavMeshData d;
    if (b == "Vila" || b == "PracaVento") d = Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None).First(s => s.name == (b == "Vila" ? "Navegacao" : "Navegacao_PracaVento")).navMeshData;
    else d = AssetDatabase.LoadAssetAtPath<NavMeshData>($"Assets/PipaVerse/Resources/NavMeshBairros/{b}.asset");
    var sup = Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None).ToList();
    NavMesh.RemoveAllNavMeshData(); var inst = NavMesh.AddNavMeshData(d);
    var sb = new StringBuilder(); int n = 0, dentro = 0;
    try {
      Physics.SyncTransforms();
      var alvos = new List<Transform>();
      foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (lg.name.StartsWith("LP_")) alvos.Add(lg.transform);
      foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("CasaNova_") || (t.name.StartsWith("Casa_") && t.parent != null && t.parent.name == "Vila_Casas")) alvos.Add(t);
      foreach (var t in alvos) {
        var cols = t.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.enabled && c.bounds.size.y > 2f).ToList(); if (cols.Count == 0) continue;
        var bb = cols[0].bounds; foreach (var c in cols) bb.Encapsulate(c.bounds);
        if (!d.sourceBounds.Intersects(new Bounds(bb.center - d.position, bb.size))) continue;
        n++; int k = 0;
        for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) {
          var p = new Vector3(bb.center.x + i * Mathf.Max(0, bb.extents.x - 1.2f), bb.min.y + 0.3f, bb.center.z + j * Mathf.Max(0, bb.extents.z - 1.2f));
          if (!NavMesh.SamplePosition(p, out var h, 0.4f, NavMesh.AllAreas) || h.position.y > p.y + 0.8f) continue;
          // teto da própria construção acima do ponto do NavMesh?
          var up = Physics.RaycastAll(h.position + Vector3.up * 0.2f, Vector3.up, 30f, ~0, QueryTriggerInteraction.Ignore);
          if (up.Any(x => x.collider.transform.IsChildOf(t))) k++; }
        if (k > 0) { dentro++; if (sb.Length < 600) sb.Append(t.name + " "); }
      }
    } finally { NavMesh.RemoveNavMeshData(inst); foreach (var s in sup) { s.enabled = false; s.enabled = true; } }
    return $"{b}: construções na área {n}, com NavMesh por dentro {dentro}  {sb}";
  }
}
