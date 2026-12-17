using UnityEngine; using System.Linq; using System.Text; using UnityEditor;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var go in new[]{"ReeloCityBairros/Bairro_Centro/Elevadores_Torres/Elevador_T4/SM_Torre_T4/Terreo_lojas_elev.001"}) {
    var mc = GameObject.Find(go).GetComponent<MeshCollider>(); var m = mc.sharedMesh;
    sb.Append($"{m.name} readable={m.isReadable} path={AssetDatabase.GetAssetPath(m)} sub={m.subMeshCount} ");
    using (var arr = Mesh.AcquireReadOnlyMeshData(m)) { var d = arr[0]; var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v);
      int n = 0; for (int s = 0; s < d.subMeshCount; s++) n += d.GetSubMesh(s).indexCount; sb.Append($"verts={d.vertexCount} idx={n} v0={v[0]}"); v.Dispose(); }
  }
  return sb.ToString();
}}
