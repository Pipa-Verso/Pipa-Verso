using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var g=GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Escada_Laje"); var m=g.GetComponent<MeshFilter>().sharedMesh; var W=g.transform.localToWorldMatrix; var v=m.vertices; var t=m.GetTriangles(1);
  var L=GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Laje_Principal_Base"); var lm=L.GetComponent<MeshFilter>().sharedMesh; var lc=L.GetComponent<MeshCollider>();
  string s="laje mesh="+lm.name+" path="+UnityEditor.AssetDatabase.GetAssetPath(lm)+" readable="+lm.isReadable+" v="+lm.vertexCount+" sub="+lm.subMeshCount+" col="+(lc&&lc.sharedMesh?lc.sharedMesh.name:"-")+" pos="+L.transform.position+" | muro: ";
  for(int i=0;i<t.Length;i+=3){ var A=W.MultiplyPoint3x4(v[t[i]]); var B=W.MultiplyPoint3x4(v[t[i+1]]); var C=W.MultiplyPoint3x4(v[t[i+2]]); var n=Vector3.Cross(B-A,C-A).normalized; s+=$"[{A:F2}{B:F2}{C:F2} n={n:F1}] "; }
  var ec=g.GetComponent<MeshCollider>(); s+=" colEscada="+(ec&&ec.sharedMesh?ec.sharedMesh.name:"-");
  return s; } }
