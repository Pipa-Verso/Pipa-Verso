using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        return string.Join(" ; ", Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.sharedMesh != null && m.sharedMesh.GetIndexCount(0) >= 0).Select(m => (m, t: Enumerable.Range(0, m.sharedMesh.subMeshCount).Sum(s => (long)m.sharedMesh.GetIndexCount(s)) / 3)).OrderByDescending(x => x.t).Take(6).Select(x => $"{x.m.transform.parent?.name}/{x.m.name} [{x.m.sharedMesh.name}] tris={x.t}"));
    }
}
