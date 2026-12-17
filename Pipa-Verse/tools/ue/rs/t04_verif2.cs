using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb=new System.Text.StringBuilder(); Physics.SyncTransforms();
  var raiz=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04").transform;
  var g=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Guias_meio_fio"); var gm=g.GetComponent<MeshFilter>().sharedMesh;
  sb.AppendLine($"Guias_meio_fio malha={(gm?gm.name+" tris="+gm.triangles.Length/3+" "+AssetDatabase.GetAssetPath(gm):"FALTANDO")}");
  int fechadas=0, n=0;
  foreach(var mf in raiz.GetComponentsInChildren<MeshFilter>()){ n++; var m=mf.sharedMesh; var t=mf.transform; var v=m.vertices;
    var ar=new Dictionary<(Vector3Int,Vector3Int),int>(); int degen=0;
    for(int s=0;s<m.subMeshCount;s++){ var tr=m.GetTriangles(s); for(int i=0;i<tr.Length;i+=3){ if(Vector3.Cross(v[tr[i+1]]-v[tr[i]],v[tr[i+2]]-v[tr[i]]).sqrMagnitude<1e-10f) degen++;
      for(int k=0;k<3;k++){ var a=Vector3Int.RoundToInt(v[tr[i+k]]*10000); var c=Vector3Int.RoundToInt(v[tr[i+(k+1)%3]]*10000); if(a==c) continue; var key=(a.x<c.x||(a.x==c.x&&(a.y<c.y||(a.y==c.y&&a.z<c.z))))?(a,c):(c,a); ar[key]=ar.TryGetValue(key,out var q)?q+1:1; } } }
    int abertas=ar.Count(kv=>kv.Value!=2); if(abertas==0) fechadas++;
    // espessura e altura medidas na MALHA com MeshCollider temporário: raios dos dois lados no meio do 1º trecho, 25 cm abaixo do topo
    var mc=t.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh=m; var b=t.GetComponent<Renderer>().bounds;
    var cols=t.GetComponentsInChildren<BoxCollider>(); var c0= cols.Length>0? cols[0].bounds : b; bool longoX=c0.size.x>=c0.size.z; var dir=longoX?Vector3.forward:Vector3.right;
    var meio=new Vector3(c0.center.x, b.max.y-0.25f, c0.center.z); float e1=float.NaN,e2=float.NaN, alt=float.NaN, capa=float.NaN;
    if(mc.Raycast(new Ray(meio-dir*3,dir),out var h1,6)) e1=h1.distance; if(mc.Raycast(new Ray(meio+dir*3,-dir),out var h2,6)) e2=h2.distance;
    var meioC=new Vector3(c0.center.x, b.max.y-0.03f, c0.center.z); float c1=float.NaN,c2=float.NaN; if(mc.Raycast(new Ray(meioC-dir*3,dir),out var h3,6)) c1=h3.distance; if(mc.Raycast(new Ray(meioC+dir*3,-dir),out var h4,6)) c2=h4.distance;
    if(mc.Raycast(new Ray(new Vector3(c0.center.x,b.max.y+1,c0.center.z),Vector3.down),out var h5,5)) alt=h5.point.y;
    Object.DestroyImmediate(mc);
    // cápsulas jogador (r 0,30 h 1,80) e NPC (r 0,35 h 1,70), dos 2 lados, 5 pontos por trecho
    int bl=0,tot=0; foreach(var bc in cols){ var bb=bc.bounds; bool lx=bb.size.x>=bb.size.z; var d=lx?Vector3.forward:Vector3.right; float L=lx?bb.size.x:bb.size.z;
      for(int i=1;i<=5;i++){ var p= lx? new Vector3(bb.min.x+L*i/6f, bb.min.y, bb.center.z) : new Vector3(bb.center.x, bb.min.y, bb.min.z+L*i/6f);
        foreach(var (rad,h) in new[]{(0.30f,1.8f),(0.35f,1.7f)}) foreach(var sg in new[]{-1,1}){ tot++; var o=p-d*sg*2f; var hs=Physics.CapsuleCastAll(o+Vector3.up*(rad+0.08f),o+Vector3.up*(h-rad),rad,d*sg,4f,~0,QueryTriggerInteraction.Ignore); if(hs.Any(x=>x.collider==bc)) bl++; } } }
    var obs=t.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>();
    sb.AppendLine($"{t.name}: tris={m.triangles.Length/3} arestas_abertas={abertas} degenerados={degen} espessura_corpo={(6-e1-e2):F3} m largura_capa={(6-c1-c2):F3} m topo_y={alt:F3} colisores={cols.Length} capsulas_bloqueadas={bl}/{tot} obstaculos_carve={obs.Count(o=>o.carving)}/{obs.Length}");
  }
  sb.AppendLine($"malhas fechadas (toda aresta em 2 faces): {fechadas}/{n}");
  foreach(var (o,d) in new[]{(new Vector3(19.5f,3.1f,7.9f),Vector3.right),(new Vector3(54.5f,3.1f,7.9f),Vector3.left)}){
    bool bate=Physics.CapsuleCast(o+Vector3.up*0.35f,o+Vector3.up*1.45f,0.35f,d,out var hh,4f,~0,QueryTriggerInteraction.Ignore);
    sb.AppendLine($"vão do campinho z=7,9 a partir de {o}: {(bate? "BATE em "+hh.collider.name : "livre (passa)")}"); }
  foreach(var (o,d) in new[]{(new Vector3(37,3.6f,-5),Vector3.back),(new Vector3(30,3.6f,20),Vector3.forward),(new Vector3(26,3.6f,2),Vector3.left),(new Vector3(48,3.6f,15),Vector3.right),(new Vector3(37,4.5f,-9.5f),Vector3.back),(new Vector3(-40,6.5f,-30),Vector3.left),(new Vector3(-38,6.5f,-35),Vector3.back),(new Vector3(-14,6.5f,-35),Vector3.back),(new Vector3(3,13.5f,-90),Vector3.back),(new Vector3(10,13.5f,-85),Vector3.right),(new Vector3(-10,13.5f,-85),Vector3.left)}){
    var hs=Physics.RaycastAll(o,d,10f,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).ToArray(); sb.AppendLine($"raio {o}->{d}: 1º = {(hs.Length>0? hs[0].collider.transform.parent.name+"/"+hs[0].collider.name+" a "+hs[0].distance.ToString("F2")+" m":"nada")}"); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/verificacao2.txt", sb.ToString()); return "ok"; }}
