// O12L (16/11): só lê. NavMeshSurface da cena: nome, dados, limites, coleta, camadas.
using UnityEngine; using UnityEditor; using Unity.AI.Navigation; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (var s in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    sb.Append($"{s.name} (pai {s.transform.parent?.name}) ativo {s.isActiveAndEnabled} agente {s.agentTypeID} dados {(s.navMeshData ? AssetDatabase.GetAssetPath(s.navMeshData) : "-")} coleta {s.collectObjects} geom {s.useGeometry} camadas {s.layerMask.value} centro {s.center} tam {s.size} pos {s.transform.position} voxel {s.overrideVoxelSize}/{s.voxelSize} tile {s.overrideTileSize}/{s.tileSize} area {s.defaultArea}\n");
  sb.Append($"NavMeshModifier na cena: {Object.FindObjectsByType<NavMeshModifier>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length}");
  return sb.ToString(); } }
