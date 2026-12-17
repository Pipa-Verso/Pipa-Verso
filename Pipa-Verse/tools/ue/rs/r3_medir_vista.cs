// R3: só leitura — triângulos das frentes de pedra que a câmera desenharia em cada vista (LOD escolhido como o Unity: altura relativa na tela x lodBias)
using UnityEngine; using System.Linq; using System.Text;
public static class Script {
  static readonly (string n, Vector3 p, Vector3 a)[] POSES = {
    ("rua_oeste", new Vector3(-10f,4.5f,66f), new Vector3(-45f,1f,54.5f)), ("rua_leste", new Vector3(30f,4.5f,66f), new Vector3(65f,1f,54.5f)),
    ("rua_alto", new Vector3(0f,14f,72f), new Vector3(0f,0f,52f)), ("calcada_G125", new Vector3(-22.6f,1.6f,58.6f), new Vector3(-22.6f,1.1f,54.6f)) };
  public static string Run(){
    var raiz=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_FrentesPedra"); if(!raiz) return "sem raiz";
    var go=new GameObject("r3_cam_medir"); go.hideFlags=HideFlags.HideAndDontSave; var cam=go.AddComponent<Camera>(); var main=Camera.main; if(main) cam.CopyFrom(main); cam.fieldOfView=55; cam.aspect=16f/9f;
    var sb=new StringBuilder(); var grupos=raiz.GetComponentsInChildren<LODGroup>();
    float bias=QualitySettings.lodBias;
    try{
      foreach(var q in POSES){ go.transform.position=q.p; go.transform.LookAt(q.a); var pl=GeometryUtility.CalculateFrustumPlanes(cam); long tris=0; int[] porLod=new int[4];
        foreach(var g in grupos){ var lods=g.GetLODs(); if(lods.Length==0) continue; var rs=lods.SelectMany(l=>l.renderers).Where(r=>r).ToArray(); if(rs.Length==0) continue;
          var b=rs[0].bounds; foreach(var r in rs) b.Encapsulate(r.bounds); if(!GeometryUtility.TestPlanesAABB(pl,b)) continue;
          var t=g.transform; float size=g.size*Mathf.Max(Mathf.Abs(t.lossyScale.x),Mathf.Abs(t.lossyScale.y),Mathf.Abs(t.lossyScale.z));
          float d=Vector3.Distance(q.p,t.TransformPoint(g.localReferencePoint)); float rel=size/(2f*d*Mathf.Tan(cam.fieldOfView*0.5f*Mathf.Deg2Rad))*bias;
          int esc=-1; for(int i=0;i<lods.Length;i++) if(rel>=lods[i].screenRelativeTransitionHeight){ esc=i; break; }
          if(esc<0){ porLod[3]++; continue; } porLod[esc]++;
          foreach(var r in lods[esc].renderers){ if(!r) continue; var mf=r.GetComponent<MeshFilter>(); if(mf&&mf.sharedMesh&&GeometryUtility.TestPlanesAABB(pl,r.bounds)) tris+=mf.sharedMesh.triangles.Length/3; } }
        sb.AppendLine($"{q.n}: tris visíveis das frentes={tris:N0}  grupos LOD0/1/2/culled={porLod[0]}/{porLod[1]}/{porLod[2]}/{porLod[3]}"); }
    } finally { Object.DestroyImmediate(go); }
    return $"lodBias={bias} grupos={grupos.Length}\n"+sb;
  }
}
