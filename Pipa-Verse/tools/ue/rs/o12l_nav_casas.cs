// O12L (16/11): só lê. Para cada NavMesh de bairro: quantos centros de casa CasaNova_ / prédio LP_ têm NavMesh por dentro.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play"; var sb = new StringBuilder();
  var alvos = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("CasaNova_") || (t.name.StartsWith("LP_") && t.GetComponent<LODGroup>() != null)).ToList();
  foreach (var nome in new[] { "Centro", "Praca", "Parque", "Arena", "LajeNova", "Vila", "PracaVento" }) {
    var d = AssetDatabase.LoadAssetAtPath<NavMeshData>($"Assets/PipaVerse/Resources/NavMeshBairros/{nome}.asset"); if (d == null) continue; var inst = NavMesh.AddNavMeshData(d); int n = 0, dentro = 0; string ex = "";
    try { foreach (var t in alvos) { var cols = t.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.bounds.size.y > 2f).ToList(); if (cols.Count == 0) continue; var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds);
        var p = new Vector3(b.center.x, b.min.y + 0.3f, b.center.z); if (!NavMesh.SamplePosition(p, out var h, 0.5f, NavMesh.AllAreas)) { continue; } n++;
        if (Mathf.Abs(h.position.x - p.x) < 0.3f && Mathf.Abs(h.position.z - p.z) < 0.3f && h.position.y < b.min.y + 1.5f) { dentro++; if (ex.Length < 300) ex += t.name + " "; } } }
    finally { NavMesh.RemoveNavMeshData(inst); }
    sb.Append($"{nome}: construções com NavMesh por dentro {dentro} ({ex})\n"); }
  return sb.ToString(); } }
