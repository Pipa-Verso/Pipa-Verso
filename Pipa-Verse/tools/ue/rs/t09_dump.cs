// T09 (21/10): só leitura — material/texturas do gramado da Praça do Vento
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_Praca"); if (!raiz) return "sem Bairro_Praca";
  foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) {
    var b = r.bounds; if (b.size.x * b.size.z < 400) continue;
    sb.AppendLine($"{AnimationUtility.CalculateTransformPath(r.transform, raiz.transform)} ativo={r.gameObject.activeInHierarchy} bounds c={b.center} s={b.size} static={r.gameObject.isStatic}");
    var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) sb.AppendLine($"   mesh {mf.sharedMesh.name} v={mf.sharedMesh.vertexCount} sub={mf.sharedMesh.subMeshCount} path={AssetDatabase.GetAssetPath(mf.sharedMesh)} uv2={mf.sharedMesh.uv2.Length>0}");
    foreach (var m in r.sharedMaterials) { if (!m) { sb.AppendLine("   mat NULL"); continue; }
      sb.AppendLine($"   mat {m.name} shader={m.shader.name} path={AssetDatabase.GetAssetPath(m)}");
      foreach (var p in m.GetTexturePropertyNames()) { var t = m.GetTexture(p); if (t) sb.AppendLine($"      {p}={t.name} {t.width}x{t.height} st={m.GetTextureScale(p)} {AssetDatabase.GetAssetPath(t)}"); }
      if (m.HasProperty("_BaseColor")) sb.AppendLine($"      cor={m.GetColor("_BaseColor")} smooth={(m.HasProperty("_Smoothness")?m.GetFloat("_Smoothness"):-1)}");
    }
  }
  return sb.ToString();
}}
