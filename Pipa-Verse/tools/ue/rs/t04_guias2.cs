using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  var go = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Guias_meio_fio");
  var m = go.GetComponent<MeshFilter>().sharedMesh; var v=m.vertices; var t=m.triangles; var uv=m.uv;
  for(int i=0;i<t.Length;i+=3){ var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]]; var no=Vector3.Cross(b-a,c-a).normalized;
    sb.AppendLine($"{i/3}: {a.ToString("F2")} {b.ToString("F2")} {c.ToString("F2")} n={no.ToString("F1")}"); }
  // também os Objeto_* da Vila_Rua perto do campinho
  foreach (var nm in new[]{"Objeto_58_Liso","Objeto_68_Liso","Objeto_69_Liso","Objeto_72_Paredes","Objeto_73_Paredes","Objeto_2_Pichacao"}) {
    var o=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/"+nm); var mm=o.GetComponent<MeshFilter>().sharedMesh; sb.AppendLine($"{nm} mesh={mm.name} path={AssetDatabase.GetAssetPath(mm)} v={mm.vertexCount} pos={o.transform.position} col={o.GetComponent<Collider>()}");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/guias_tris.txt", sb.ToString());
  return "ok";
}}
