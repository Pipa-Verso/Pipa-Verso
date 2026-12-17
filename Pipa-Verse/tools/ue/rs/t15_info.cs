using UnityEngine; using UnityEditor;
public static class Script { public static string Run() { var r = GameObject.Find("ReeloCityBairros/Bairro_LajeNova").transform; string s="";
  foreach (var n in new[]{"Rampa_Guarda_corpos","Guarda_corpos"}) { var t=r.Find(n); var m=t.GetComponent<MeshFilter>().sharedMesh; var mc=t.GetComponent<MeshCollider>();
    s+=n+" mesh="+m.name+" "+AssetDatabase.GetAssetPath(m)+" v="+m.vertexCount+" sub="+m.subMeshCount+" idx="+m.indexFormat+" uv="+(m.uv.Length>0)+" uv2="+(m.uv2.Length>0)+" tan="+(m.tangents.Length>0)+" col="+(mc?AssetDatabase.GetAssetPath(mc.sharedMesh):"-")+" mats="+t.GetComponent<MeshRenderer>().sharedMaterials.Length+" | "; }
  return s; } }
