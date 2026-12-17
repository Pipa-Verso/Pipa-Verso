using UnityEngine; using System.Linq; using UnityEditor;
public static class Script { public static string Run() { var sb=new System.Text.StringBuilder();
  foreach (var n in "@ARG@".Split('|')) { var g=AssetDatabase.FindAssets(n+" t:Material").Select(AssetDatabase.GUIDToAssetPath).Where(p=>System.IO.Path.GetFileNameWithoutExtension(p)==n).ToList();
    foreach (var p in g){ var m=AssetDatabase.LoadAssetAtPath<Material>(p); sb.Append($"{p}: shader={m.shader.name} rq={m.renderQueue} ");
      foreach (var k in new[]{"_Cull","_ZWrite","_Surface","_Blend","_AlphaClip","_SrcBlend","_DstBlend","_ZTest"}) if(m.HasProperty(k)) sb.Append($"{k}={m.GetFloat(k)} ");
      sb.Append("kw="+string.Join(",",m.shaderKeywords)+" col="+(m.HasProperty("_BaseColor")?m.GetColor("_BaseColor").ToString():"")+" || "); } }
  foreach (var r in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(x=>x.name.StartsWith("Terreo_lojas_elev")).Take(2)) sb.Append($"{r.name} mesh={r.sharedMesh.name} readable={r.sharedMesh.isReadable} path={AssetDatabase.GetAssetPath(r.sharedMesh)} ");
  return sb.ToString(); } }
