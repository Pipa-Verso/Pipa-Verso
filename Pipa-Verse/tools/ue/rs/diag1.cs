using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; s += $"bias depth {rp.shadowDepthBias} normal {rp.shadowNormalBias} cascSplit {rp.cascade4Split}\n";
  var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  foreach (var n in new[] { "Palm_Tree_by_00amza", "Palm_Tree_by_00amza.002", "Palm_Tree_by_00amza.003", "Copa_verde_escuro", "MAT_FolhasArvoreVerde_001", "Folhas01.001" }) {
    var m = all.SelectMany(r => r.sharedMaterials).FirstOrDefault(x => x && x.name == n); if (!m) { s += n + " -\n"; continue; }
    var t = m.GetTexture("_BaseMap"); s += $"{n}: tex {(t ? t.name + " " + t.width + " fmt=" + t.graphicsFormat : "-")} clip {m.GetFloat("_AlphaClip")} cutoff {m.GetFloat("_Cutoff")} cull {m.GetFloat("_Cull")} surf {m.GetFloat("_Surface")}\n";
  }
  foreach (var mn in new[] { "LIB_Arvore_media_escuro", "LIB_Arvore_grande_escuro", "LIB_PalmeiraGLB", "Arvores", "PalmeiraAsset" }) {
    var f = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(x => x.sharedMesh && x.sharedMesh.name == mn);
    var mesh = f ? f.sharedMesh : null; if (!mesh) { s += mn + " sem\n"; continue; }
    var uv = mesh.uv; s += $"{mn}: v{mesh.vertexCount} uv {(uv.Length > 0 ? $"{uv.Min(u => u.x):F2}..{uv.Max(u => u.x):F2}" : "nenhum")} subs {mesh.subMeshCount} ex {f.name}<{f.transform.parent.name}\n";
  }
  return s;
} }
