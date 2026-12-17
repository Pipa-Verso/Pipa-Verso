// T17: só LEITURA — tem NavMesh na Pracinha da Vila? (sem e com os NavMeshBairros)
using System.Linq; using UnityEngine; using UnityEngine.AI;
public static class Script {
  public static string Run() {
    string r = "";
    var pts = new[] { new Vector3(-26f, 6f, -26f), new Vector3(-24.7f, 6f, -21f), new Vector3(-13.5f, 6f, -18.2f), new Vector3(-30.4f, 6f, -14.1f), new Vector3(0f, 0f, -50f) };
    foreach (var p in pts) r += $"{p}: {(NavMesh.SamplePosition(p, out var h, 4f, NavMesh.AllAreas) ? h.position.ToString() : "SEM navmesh")}\n";
    var tri = NavMesh.CalculateTriangulation(); r += $"triângulos navmesh carregado: {tri.indices.Length / 3}\n";
    var navs = Resources.LoadAll<NavMeshData>("NavMeshBairros"); r += "NavMeshBairros: " + string.Join(", ", navs.Select(n => n.name + " " + n.sourceBounds.center)) + "\n";
    foreach (var s in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None)) r += $"NavMeshSurface {s.name} data={(s.navMeshData != null ? s.navMeshData.name : "NULL")}\n";
    return r;
  }
}
