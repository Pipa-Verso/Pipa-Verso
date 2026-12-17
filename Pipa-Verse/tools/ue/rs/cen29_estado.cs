// 29/10/2026: leitura (sem gravar) do estado atual das tarefas T03/T04/T07/T14/T25
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  static string Path(Transform t){ var s=t.name; for(var p=t.parent;p!=null;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() {
    var sb = new StringBuilder();
    var all = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid() && t.gameObject.scene.name=="ReeloCity").ToArray();
    sb.AppendLine("T03 calcada_obj=" + all.Count(t=>t.name.StartsWith("calcada_obj")) + " Rampa_LN_Sul_Calcada=" + all.Count(t=>t.name.StartsWith("Rampa_LN_Sul_Calcada")));
    int nrc=0; var pedra = all.FirstOrDefault(t=>t.name=="inst24_1_tri_pedra_fff4e0_1_1_n");
    foreach (var r in all.Select(t=>t.GetComponent<MeshRenderer>()).Where(r=>r!=null)) {
      if (!r.sharedMaterials.Any(m=>m!=null && (m.name=="Rua_Calcada"||m.name=="Rua_Calcada_Vila"))) continue; nrc++;
      var b=r.bounds; bool vila = b.center.x>-90 && b.center.x<90 && b.center.z>-115 && b.center.z<50;
      // raio de cima ignorando o próprio: há pedra debaixo?
      int sobrePedra=0, n=0; for (int i=0;i<5;i++) for(int k=0;k<5;k++){ var p=new Vector3(Mathf.Lerp(b.min.x,b.max.x,(i+.5f)/5f), b.max.y+0.5f, Mathf.Lerp(b.min.z,b.max.z,(k+.5f)/5f));
        var hs=Physics.RaycastAll(p,Vector3.down,b.size.y+2f,~0,QueryTriggerInteraction.Ignore); n++;
        if (hs.Any(h=>h.collider.name.StartsWith("inst24")||h.collider.name.Contains("Patamares"))) sobrePedra++; }
      if (vila || sobrePedra>0) sb.AppendLine($"  RC {Path(r.transform)} b=({b.min.x:F1},{b.min.y:F2},{b.min.z:F1})..({b.max.x:F1},{b.max.y:F2},{b.max.z:F1}) sobrePedra={sobrePedra}/{n}");
    }
    sb.AppendLine("  renderers Rua_Calcada*="+nrc);
    foreach (var nm in new[]{"Escada_1461","Escada_1462","Escada_1464","Escada_1465","Preenchimento_frestas_obj5","Vila_Muros_T04","Quadras_T07","Elevadores_Torres"}) { var t=all.FirstOrDefault(x=>x.name==nm); sb.AppendLine(nm+": "+(t==null?"NAO":Path(t)+" pos="+t.position.ToString("F3")+" filhos="+t.childCount)); }
    var vm = all.FirstOrDefault(x=>x.name=="Vila_Muros_T04"); if (vm!=null) foreach (Transform c in vm) sb.AppendLine("  T04 "+c.name+" "+c.position.ToString("F2")+" col="+c.GetComponentsInChildren<Collider>().Length);
    var et = all.FirstOrDefault(x=>x.name=="Elevadores_Torres");
    foreach (var mc in all.Where(t=>t.name.StartsWith("Terreo_lojas")).Select(t=>t.GetComponent<MeshCollider>()).Where(m=>m!=null))
      sb.AppendLine($"  T14 {Path(mc.transform)} convex={mc.convex} en={mc.enabled} mesh={(mc.sharedMesh?mc.sharedMesh.name+" v"+mc.sharedMesh.vertexCount:"null")} path={AssetDatabase.GetAssetPath(mc.sharedMesh)}");
    int cvx = all.Select(t=>t.GetComponent<MeshCollider>()).Count(m=>m!=null&&m.convex); sb.AppendLine("MeshCollider convex total="+cvx);
    foreach (var nm in new[]{"LN_R1_Q1_4","LN_R1_Q1_5"}) { var t=all.FirstOrDefault(x=>x.name==nm); if(t==null){sb.AppendLine(nm+" NAO");continue;} foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) sb.AppendLine($"  T25 {Path(mf.transform)} v={mf.sharedMesh?.vertexCount} {AssetDatabase.GetAssetPath(mf.sharedMesh)}"); }
    return sb.ToString();
  }
}
