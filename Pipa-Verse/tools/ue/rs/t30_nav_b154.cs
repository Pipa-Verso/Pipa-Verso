using UnityEngine; using UnityEditor; using UnityEngine.AI;
public static class Script { public static string Run() { var d = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/PipaVerse/Resources/NavMeshBairros/Centro.asset"); var i = NavMesh.AddNavMeshData(d);
  var p = new Vector3(498.3f, 0.6f, 302.7f); bool ok = NavMesh.SamplePosition(p, out var h, 0.3f, NavMesh.AllAreas); var b = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_B154_predio_2");
  var r = $"ponto do cachorro (498,3;0,6;302,7): navmesh_a_30cm={ok} {(ok ? h.position.ToString("F2") : "")} B154_existe={(b != null)}"; NavMesh.RemoveNavMeshData(i); return r; } }
