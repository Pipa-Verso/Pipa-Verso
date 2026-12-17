using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  public static string Run(){
    var sb=new StringBuilder();
    var t=GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica/SM_Shop_ReeloMecanica/SM_Rampa_ReeloMecanica").transform;
    foreach(var c in t.GetComponents<Component>()) sb.AppendLine(c.GetType().Name+(c is Collider col?" enabled="+col.enabled:""));
    var m=t.GetComponent<MeshFilter>().sharedMesh; var M=t.localToWorldMatrix;
    for(int s=0;s<m.subMeshCount;s++){ var tri=m.GetTriangles(s); var ys=tri.Select(i=>M.MultiplyPoint3x4(m.vertices[i])).ToArray();
      sb.AppendLine($"sub{s} tris={tri.Length/3} ymin={ys.Min(p=>p.y):F3} ymax={ys.Max(p=>p.y):F3} zmin={ys.Min(p=>p.z):F2} zmax={ys.Max(p=>p.z):F2} xmin={ys.Min(p=>p.x):F2} xmax={ys.Max(p=>p.x):F2}"); }
    var lg=t.GetComponentInParent<LODGroup>(); var lods=lg.GetLODs(); for(int i=0;i<lods.Length;i++) sb.AppendLine($"LOD{i} {lods[i].screenRelativeTransitionHeight}: "+string.Join(",",lods[i].renderers.Select(r=>r?r.name:"null")));
    var pf=GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica");
    foreach(var c in pf.GetComponentsInChildren<Collider>(true)) sb.AppendLine("col "+c.name+" "+c.GetType().Name+" "+c.bounds.min.ToString("F2")+".."+c.bounds.max.ToString("F2"));
    // pedras do meio-fio: vértices perto da mecânica
    var p=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var pm=p.GetComponent<MeshFilter>().sharedMesh; var PM=p.transform.localToWorldMatrix;
    var pc=p.GetComponent<MeshCollider>(); sb.AppendLine("pedras mesh="+pm.name+" col="+(pc?pc.sharedMesh.name:"-")+" tris="+pm.triangles.Length/3);
    var orig=AssetDatabase.FindAssets("Objeto_4_Pedras t:Mesh"); sb.AppendLine("assets: "+string.Join(";",orig.Select(g=>AssetDatabase.GUIDToAssetPath(g))));
    return sb.ToString();
  }
}
