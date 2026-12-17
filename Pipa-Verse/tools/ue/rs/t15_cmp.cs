using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { string s="";
  foreach (var p in new[]{"LajeNova_v2_LN_Guarda_corpos_corte","Guarda_corpos_t15"}) { var m = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/Recortes/"+p+".asset");
    s += p+": v="+m.vertexCount+" tris="+Enumerable.Range(0,m.subMeshCount).Sum(i=>m.GetTriangles(i).Length/3)+" b="+m.bounds+" | "; }
  var t = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Guarda_corpos"); s += "cena usa "+t.GetComponent<MeshFilter>().sharedMesh.name;
  return s; } }
