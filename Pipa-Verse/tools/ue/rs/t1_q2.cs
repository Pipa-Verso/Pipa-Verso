using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var s = "";
  foreach (var c in Physics.RaycastAll(new Vector3(955.1f, 1, -50), Vector3.down, 3)) { var mc = c.collider as MeshCollider; var mf = c.collider.GetComponent<MeshFilter>(); string cam = c.collider.name; for (var p = c.collider.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
    s += $"{cam} y={c.point.y:F3} col={c.collider.GetType().Name} colmesh={(mc ? mc.sharedMesh.name + " v" + mc.sharedMesh.vertexCount : "-")} mfmesh={(mf ? mf.sharedMesh.name + " v" + mf.sharedMesh.vertexCount : "-")} tri={c.triangleIndex}\n"; }
  return s; } }
