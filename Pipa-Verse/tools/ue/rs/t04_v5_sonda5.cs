using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var go = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra/inst24_1_tri_pedra_fff4e0_1_1_n"); var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh;
  var cols = go.GetComponents<Collider>().Select(c => c.GetType().Name + (c is MeshCollider mc ? "(" + (mc.sharedMesh == m ? "mesma malha" : mc.sharedMesh?.name + " " + AssetDatabase.GetAssetPath(mc.sharedMesh)) + ")" : ""));
  int usos = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Count(f => f.sharedMesh == m);
  return $"malha {m.name} asset={AssetDatabase.GetAssetPath(m)} subs={m.subMeshCount} tris={m.triangles.Length/3} vert={m.vertexCount} idx={m.indexFormat} colisores={string.Join(",", cols)} usos={usos} static={go.isStatic} pos={go.transform.position} esc={go.transform.lossyScale}"; } }
