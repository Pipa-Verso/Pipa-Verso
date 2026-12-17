using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb=new System.Text.StringBuilder(); Physics.SyncTransforms();
  var raiz=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04").transform;
  int fechadas=0;
  foreach(Transform t in raiz){
    var bc=t.GetComponent<BoxCollider>(); var b=bc.bounds; bool longoX=b.size.x>=b.size.z; var m=t.GetComponent<MeshFilter>().sharedMesh;
    // malha fechada: cada aresta (por posição) usada por exatamente 2 triângulos
    var v=m.vertices; var ar=new Dictionary<(Vector3Int,Vector3Int),int>(); for(int s=0;s<m.subMeshCount;s++){ var tr=m.GetTriangles(s); for(int i=0;i<tr.Length;i+=3) for(int k=0;k<3;k++){ var a=Vector3Int.RoundToInt(v[tr[i+k]]*10000); var c=Vector3Int.RoundToInt(v[tr[i+(k+1)%3]]*10000); var key=a.x<c.x||(a.x==c.x&&(a.y<c.y||(a.y==c.y&&a.z<c.z)))?(a,c):(c,a); ar[key]=ar.TryGetValue(key,out var q)?q+1:1; } }
    int abertas=ar.Count(kv=>kv.Value!=2); if(abertas==0) fechadas++;
    // espessura medida por 2 raios opostos na malha (MeshCollider temporário não: usa o BoxCollider + renderer bounds)
    var dir= longoX? Vector3.forward : Vector3.right; var meio=b.center; meio.y = b.min.y + (b.size.y)*0.5f;
    float e1=float.NaN, e2=float.NaN; if(bc.Raycast(new Ray(meio-dir*3,dir),out var h1,6)) e1=h1.distance; if(bc.Raycast(new Ray(meio+dir*3,-dir),out var h2,6)) e2=h2.distance;
    float espColisor=6-e1-e2; var tr0=m.GetTriangles(0).Distinct().Select(i=>t.TransformPoint(v[i])).ToArray(); float espCorpo= longoX? tr0.Max(p=>p.z)-tr0.Min(p=>p.z) : tr0.Max(p=>p.x)-tr0.Min(p=>p.x);
    var r=t.GetComponent<Renderer>(); 
    // cápsula do jogador (r 0,30, 1,80) e do NPC (r 0,35) atravessando o muro em 5 pontos ao longo dele
    int bloqueou=0, total=0; float L=longoX?b.size.x:b.size.z;
    for(int i=1;i<=5;i++){ var p=b.min+ (longoX? new Vector3(L*i/6f,0,0): new Vector3(0,0,L*i/6f)); p = longoX? new Vector3(p.x, b.min.y, b.center.z) : new Vector3(b.center.x, b.min.y, p.z);
      foreach(var (rad,alt) in new[]{(0.30f,1.8f),(0.35f,1.7f)}) foreach(var sgn in new[]{-1,1}){ total++;
        var o=p - dir*sgn*2f; var p1=o+Vector3.up*(rad+0.05f); var p2=o+Vector3.up*(alt-rad);
        if(Physics.CapsuleCast(p1,p2,rad,dir*sgn,4f,~0,QueryTriggerInteraction.Ignore) ) { var hs=Physics.CapsuleCastAll(p1,p2,rad,dir*sgn,4f,~0,QueryTriggerInteraction.Ignore); if(hs.Any(h=>h.collider==bc)) bloqueou++; } } }
    var ob=t.GetComponent<UnityEngine.AI.NavMeshObstacle>();
    sb.AppendLine($"{t.name}: mat={string.Join("+",r.sharedMaterials.Select(x=>x.name))} tris={m.triangles.Length/3} arestas_abertas={abertas} espessura_corpo_malha={espCorpo:F3} m espessura_colisor={espColisor:F3} m (com aba da capa) altura={b.size.y:F2} capsulas_bloqueadas={bloqueou}/{total} obstaculo_carve={ob&&ob.carving}");
  }
  sb.AppendLine($"malhas fechadas: {fechadas}/{raiz.childCount}");
  // vãos do campinho (entrada) livres
  foreach(var (o,d) in new[]{(new Vector3(19.5f,3.1f,7.9f),Vector3.right),(new Vector3(54.5f,3.1f,7.9f),Vector3.left)}){
    bool bate=Physics.CapsuleCast(o+Vector3.up*0.35f,o+Vector3.up*1.45f,0.35f,d,out var hh,4f,~0,QueryTriggerInteraction.Ignore);
    sb.AppendLine($"vão em z=7,9 a partir de {o}: {(bate? "BATE em "+hh.collider.name : "livre (passa)")}"); }
  // antes x depois: o raio que antes atravessava (x=37 do campo para o canteiro)
  foreach(var (o,d) in new[]{(new Vector3(37,3.6f,-5),Vector3.back),(new Vector3(26,3.6f,8),Vector3.left),(new Vector3(48,3.6f,2),Vector3.right),(new Vector3(37,3.6f,21),Vector3.forward),(new Vector3(37,4.5f,-9.5f),Vector3.back),(new Vector3(-40,6.5f,-30),Vector3.left),(new Vector3(3,13.5f,-90),Vector3.back),(new Vector3(10,13.5f,-85),Vector3.right)}){
    var hs=Physics.RaycastAll(o,d,10f,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).ToArray(); sb.AppendLine($"raio {o}->{d}: 1º = {(hs.Length>0? hs[0].collider.name+" a "+hs[0].distance.ToString("F2")+" m":"nada")}"); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/verificacao.txt", sb.ToString()); return sb.ToString(); }}
