using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
// T08 21/10: só LÊ + fotos em modo de edição (câmera temporária apagada no fim). Tipos de arbusto/flor por malha.
public static class Script { public static string Run() {
  var alvo = new HashSet<string>{"LIB_Flores_1","LIB_Flores_2","LIB_Flores_3","LIB_Flores_4","Vegetacao","LIB_Arbusto_A","LIB_Arbusto_B","LIB_Arbusto_B.001","Bosque","LajeNova_v2_LN_Vegetacao","malha_arbusto"};
  var sb = new StringBuilder(); var por = new Dictionary<string, List<MeshFilter>>();
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var m = mf.sharedMesh; if (!m) continue; string k = m.name;
    if (!(alvo.Contains(k) || k.StartsWith("LIB_Flores") || k.StartsWith("LIB_Arbusto"))) continue;
    if (!por.ContainsKey(k)) por[k] = new List<MeshFilter>(); por[k].Add(mf);
  }
  var go = new GameObject("t08_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); c.fieldOfView = 40; c.nearClipPlane = 0.05f; c.farClipPlane = 300;
  foreach (var kv in por) {
    var m = kv.Value[0].sharedMesh; var r = kv.Value[0].GetComponent<Renderer>();
    sb.AppendLine($"== {kv.Key}: {kv.Value.Count} objs, v={m.vertexCount} tris={m.triangles.Length/3} sub={m.subMeshCount} bounds={m.bounds.size.ToString("F2")} mats=[{string.Join(",", r.sharedMaterials.Select(x => x ? x.name + "(" + x.shader.name + ")" : "null"))}] attrs={string.Join(",", m.GetVertexAttributes().Select(a => a.attribute.ToString()))}");
    foreach (var g in kv.Value.GroupBy(x => Pais(x.transform, 3))) sb.AppendLine($"   {g.Count(),4}x  {g.Key}   ativos={g.Count(x => x.gameObject.activeInHierarchy)}  ex {g.First().transform.position.ToString("F1")} escala {g.First().transform.lossyScale.ToString("F2")}");
    // foto
    var mf0 = kv.Value.FirstOrDefault(x => x.gameObject.activeInHierarchy) ?? kv.Value[0]; var b = mf0.GetComponent<Renderer>().bounds;
    float d = Mathf.Max(b.size.magnitude * 1.4f, 1.5f); go.transform.position = b.center + new Vector3(0.6f, 0.55f, -0.6f).normalized * d; go.transform.LookAt(b.center);
    var rt = RenderTexture.GetTemporary(1200, 800, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
    var t = new Texture2D(1200, 800, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/fotos/antes_tipo_" + kv.Key + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG());
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go);
  var fo = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/tipos.txt"; System.IO.File.WriteAllText(fo, sb.ToString()); return "ok " + por.Count;
}
static string Pais(Transform t, int n) { var l = new List<string>(); var p = t.parent; while (p) { l.Insert(0, p.name); p = p.parent; } return string.Join("/", l.Take(n)); }
}
