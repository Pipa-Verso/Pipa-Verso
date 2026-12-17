using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  foreach (var nm in new[]{"Muro_Mural_10","Muro_Mural_17","Muro_Mural_30","Muro_Mural_01","Anel_Mureta_frente"}) {
    var c=GameObject.Find("ReeloCityBairros/Bairro_Arena/Muros/"+nm).transform; var m=c.GetComponent<MeshFilter>().sharedMesh; var M=c.localToWorldMatrix;
    var v=m.vertices.Select(p=>M.MultiplyPoint3x4(p)).ToArray(); var t=m.triangles;
    sb.AppendLine($"== {nm} pos={c.position} rot={c.eulerAngles}");
    for(int i=0;i<Mathf.Min(t.Length,60*3);i+=3){ var n=Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]).normalized; sb.AppendLine($"  {v[t[i]].ToString("F2")} {v[t[i+1]].ToString("F2")} {v[t[i+2]].ToString("F2")} n={n.ToString("F2")}"); }
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/arena_tris.txt", sb.ToString());
  return "ok";
}}
