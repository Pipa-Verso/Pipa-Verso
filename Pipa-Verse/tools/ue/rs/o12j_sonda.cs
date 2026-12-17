// o12j: só lê — o que está embaixo de alguns pontos (colisor, malha, arquivo da malha) e quantos MeshColliders usam ColisaoO12J
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  var all = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  sb.Append($"MeshColliders={all.Length} O12J={all.Count(c => c.sharedMesh && AssetDatabase.GetAssetPath(c.sharedMesh).Contains("ColisaoO12J"))} O12A={all.Count(c => c.sharedMesh && AssetDatabase.GetAssetPath(c.sharedMesh).Contains("ColisaoO12A"))} | ");
  foreach (var p in new[] { new Vector2(-20, 330), new Vector2(-32, 347), new Vector2(32, 289), new Vector2(-10, 310) })
    foreach (var h in Physics.RaycastAll(new Vector3(p.x, 60, p.y), Vector3.down, 100).OrderBy(h => h.distance).Take(3)) {
      var mc = h.collider as MeshCollider; sb.Append($"{p}: {h.collider.name} y={h.point.y:F2} {(mc && mc.sharedMesh ? mc.sharedMesh.name + " " + AssetDatabase.GetAssetPath(mc.sharedMesh) : h.collider.GetType().Name)} | "); }
  return sb.ToString(); } }
