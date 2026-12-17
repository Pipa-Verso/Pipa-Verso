// O12L (16/11): só lê. Com o NavMesh do Centro carregado: em quantos dos 82 prédios LP_ há NavMesh por dentro (grade de 1 m, 0,5 m para dentro das faces).
using UnityEngine; using UnityEngine.AI; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var d = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/PipaVerse/Resources/NavMeshBairros/Centro.asset"); var inst = NavMesh.AddNavMeshData(d); var sb = new StringBuilder(); int com = 0, pts = 0, n = 0;
  try { foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_"))) { var bc = lg.GetComponent<BoxCollider>(); if (bc == null) continue; n++; int k = 0;
      var hx = bc.size.x / 2 - 0.5f; var hz = bc.size.z / 2 - 0.5f;
      for (float x = -hx; x <= hx; x += 1f) for (float z = -hz; z <= hz; z += 1f) { var w = lg.transform.TransformPoint(bc.center + new Vector3(x, -bc.size.y / 2 + 0.3f, z)); pts++;
          if (NavMesh.SamplePosition(w, out var h, 0.4f, NavMesh.AllAreas) && h.position.y < w.y + 1f) k++; }
      if (k > 0) { com++; sb.Append($"{lg.name}: {k} pontos\n"); } } }
  finally { NavMesh.RemoveNavMeshData(inst); }
  return $"prédios {n}, pontos {pts}, prédios com NavMesh por dentro {com}\n" + sb; } }
