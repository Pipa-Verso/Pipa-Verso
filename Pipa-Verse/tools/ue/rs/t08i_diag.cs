// T08 — SÓ LÊ: diagnóstico do material/malha dos arbustos (cor escura no Unity)
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var s = new StringBuilder(); const string D = "Assets/PipaVerse/Cenario/PlantasPraca/";
  foreach (var n in new[] { "Arbusto_A", "Vinca_vermelha" }) {
    var p = AssetDatabase.LoadAssetAtPath<GameObject>(D + n + ".prefab");
    foreach (var r in p.GetComponentsInChildren<MeshRenderer>()) {
      var me = r.GetComponent<MeshFilter>().sharedMesh;
      s.Append(r.name + " sub=" + me.subMeshCount + " uv=" + me.uv.Length + " col=" + me.colors.Length + " nrm=" + me.normals.Length + " | ");
      if (r.name.EndsWith("LOD0")) {
        var v = me.vertices; var nn = me.normals; var c = me.bounds.center; int fora = 0; for (int i = 0; i < v.Length; i++) if (Vector3.Dot(nn[i], v[i] - c) > 0) fora++;
        s.Append("normais_p/fora=" + (100f * fora / v.Length).ToString("F0") + "% ");
        var uv = me.uv; s.Append("uvMin=" + uv.Aggregate(Vector2.positiveInfinity, Vector2.Min) + " uvMax=" + uv.Aggregate(Vector2.negativeInfinity, Vector2.Max) + " ");
        for (int k = 0; k < me.subMeshCount; k++) s.Append("sub" + k + " tris=" + me.GetSubMesh(k).indexCount / 3 + " ");
      }
      foreach (var m in r.sharedMaterials) {
        var t = m.GetTexture("_BaseMap") as Texture2D; s.Append(m.name + ":" + (t ? t.name + " " + t.format + " " + t.width : "SEM") + " cor=" + m.GetColor("_BaseColor") + " kw=" + string.Join(",", m.shaderKeywords) + "; ");
        if (t) { var rt = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(t, rt); var a = RenderTexture.active; RenderTexture.active = rt;
          var c2 = new Texture2D(64, 64, TextureFormat.RGBA32, false); c2.ReadPixels(new Rect(0, 0, 64, 64), 0, 0); RenderTexture.active = a; RenderTexture.ReleaseTemporary(rt);
          var px = c2.GetPixels(); var med = px.Aggregate(Color.clear, (x, y) => x + y) / px.Length; s.Append(" media=" + med + " alfa<0.5=" + px.Count(x => x.a < 0.5f) * 100 / px.Length + "%; "); Object.DestroyImmediate(c2); }
      }
      s.Append("\n");
    }
  }
  return s.ToString();
}}
