// 12/11/2026 t21 (SÓ LEITURA): acha objetos por cima do asfalto da MalhaViaria (sobras de remendo/planos duplicados).
// Abre a ReeloCity aditiva se preciso (e fecha no fim, sem salvar). Grade de 0,5 m com a altura do asfalto da MalhaViaria
// (submalhas Rua_Asfalto* + faixas); para cada outro renderer da cena, triângulos virados para cima rasterizados: célula onde
// a superfície fica de -0,02 a +0,8 m em relação ao asfalto = "cobre a rua". Também acha asfalto da MalhaViaria em 2 camadas.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const float X0 = -300, Z0 = -280, P = 0.5f; const int NX = 2800, NZ = 1900;
  static string Cam(Transform t){ var s=t.name; while(t.parent!=null){t=t.parent; s=t.name+"/"+s;} return s; }
  delegate void Tri(Vector3 a, Vector3 b, Vector3 c);
  static void Rast(Vector3 a, Vector3 b, Vector3 c, System.Action<int,float> f) {
    float mnx=Mathf.Min(a.x,Mathf.Min(b.x,c.x)), mxx=Mathf.Max(a.x,Mathf.Max(b.x,c.x)), mnz=Mathf.Min(a.z,Mathf.Min(b.z,c.z)), mxz=Mathf.Max(a.z,Mathf.Max(b.z,c.z));
    int i0=Mathf.Max(0,Mathf.CeilToInt((mnx-X0)/P-0.5f)), i1=Mathf.Min(NX-1,Mathf.FloorToInt((mxx-X0)/P-0.5f));
    int j0=Mathf.Max(0,Mathf.CeilToInt((mnz-Z0)/P-0.5f)), j1=Mathf.Min(NZ-1,Mathf.FloorToInt((mxz-Z0)/P-0.5f));
    float d=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z); if (Mathf.Abs(d)<1e-8f) return;
    for(int j=j0;j<=j1;j++) for(int i=i0;i<=i1;i++){ float x=X0+(i+0.5f)*P, z=Z0+(j+0.5f)*P;
      float l1=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/d, l2=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/d, l3=1-l1-l2;
      if(l1<-1e-4f||l2<-1e-4f||l3<-1e-4f) continue; f(j*NX+i, l1*a.y+l2*b.y+l3*c.y); }
  }
  static void Tris(MeshRenderer r, System.Func<Material,bool> sel, Tri cb) {
    var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) return; var m=mf.sharedMesh; var M=r.transform.localToWorldMatrix;
    using(var da=Mesh.AcquireReadOnlyMeshData(m)){ var md=da[0]; var v=new Unity.Collections.NativeArray<Vector3>(md.vertexCount,Unity.Collections.Allocator.Temp); md.GetVertices(v);
      var w=new Vector3[v.Length]; for(int k=0;k<v.Length;k++) w[k]=M.MultiplyPoint3x4(v[k]); v.Dispose();
      var mats=r.sharedMaterials;
      for(int s=0;s<md.subMeshCount;s++){ if(!sel(s<mats.Length?mats[s]:null)) continue; var idx=new Unity.Collections.NativeArray<int>(md.GetSubMesh(s).indexCount,Unity.Collections.Allocator.Temp); md.GetIndices(idx,s);
        for(int k=0;k+2<idx.Length;k+=3){ var a=w[idx[k]]; var b=w[idx[k+1]]; var c=w[idx[k+2]]; var n=Vector3.Cross(b-a,c-a); if(n.sqrMagnitude<1e-10f) continue; if(Mathf.Abs(n.normalized.y)<0.85f) continue; cb(a,b,c);} idx.Dispose(); } }
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play";
    const string caminho="Assets/PipaVerse/Cenas/ReeloCity.unity";
    var cena=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(caminho); bool ja=cena.IsValid()&&cena.isLoaded;
    if(!ja) cena=EditorSceneManager.OpenScene(caminho,OpenSceneMode.Additive);
    var sb=new StringBuilder(); var rends=cena.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToList();
    var malha=rends.Where(r=>Cam(r.transform).Contains("/MalhaViaria/")).ToList();
    var ruaY=new float[NX*NZ]; for(int k=0;k<ruaY.Length;k++) ruaY[k]=float.NaN; var ruaY2=new float[NX*NZ]; for(int k=0;k<ruaY2.Length;k++) ruaY2[k]=float.NaN;
    var ruaDono=new int[NX*NZ];
    for(int ri=0;ri<malha.Count;ri++){ var r=malha[ri]; int id=ri;
      Tris(r, m=>m&&m.name.StartsWith("Rua_Asfalto"), (a,b,c)=>{ if(Vector3.Cross(b-a,c-a).y<=0) return; Rast(a,b,c,(k,y)=>{ if(float.IsNaN(ruaY[k])){ruaY[k]=y;ruaDono[k]=id;} else if(Mathf.Abs(y-ruaY[k])>0.02f&&Mathf.Abs(y-ruaY[k])<1.5f){ ruaY2[k]=y; if(y>ruaY[k]){ruaY2[k]=ruaY[k];ruaY[k]=y;ruaDono[k]=id;} } }); }); }
    int nRua=ruaY.Count(y=>!float.IsNaN(y)); sb.AppendLine($"cena aberta antes={ja} renderers={rends.Count} malhaViaria={malha.Count} células rua={nRua} ({nRua*P*P:F0} m²)");
    // 2 camadas na própria malha
    var dupl=new Dictionary<string,int>(); for(int k=0;k<ruaY.Length;k++) if(!float.IsNaN(ruaY2[k])){ var n=malha[ruaDono[k]].name; dupl[n]=dupl.TryGetValue(n,out var c)?c+1:1; }
    sb.AppendLine("MalhaViaria asfalto em 2 camadas (2 cm..1,5 m): "+string.Join("; ",dupl.Select(x=>x.Key+"="+(x.Value*P*P).ToString("F1")+" m²")));
    // outros renderers por cima
    var achados=new List<(string cam,float area,float dmin,float dmax,Bounds b,string mats,int nv,bool ativo)>();
    foreach(var r in rends){ var cam=Cam(r.transform); bool mv=cam.Contains("/MalhaViaria/"); var b=r.bounds;
      if(b.size.x<1.5f&&b.size.z<1.5f) continue; if(b.max.x<X0||b.min.z<Z0-1000) continue;
      int cel=0; float dmin=99,dmax=-99; var vistos=new HashSet<int>();
      Tris(r, m=>!(mv&&m&&m.name.StartsWith("Rua_Asfalto")), (a,bb,c)=>Rast(a,bb,c,(k,y)=>{ float ry=ruaY[k]; if(float.IsNaN(ry)) return; float d=y-ry; if(d<-0.02f||d>0.8f) return; if(vistos.Add(k)){cel++; dmin=Mathf.Min(dmin,d); dmax=Mathf.Max(dmax,d);} }));
      if(cel*P*P<2f) continue;
      var mf=r.GetComponent<MeshFilter>();
      achados.Add((cam,cel*P*P,dmin,dmax,b,string.Join(",",r.sharedMaterials.Where(m=>m).Select(m=>m.name)),mf&&mf.sharedMesh?mf.sharedMesh.vertexCount:0,r.gameObject.activeInHierarchy&&r.enabled));
    }
    foreach(var a in achados.OrderByDescending(a=>a.area)) sb.AppendLine($"{a.area,8:F1} m² d {a.dmin:F3}..{a.dmax:F3} | {a.cam} | c=({a.b.center.x:F1},{a.b.center.y:F2},{a.b.center.z:F1}) s=({a.b.size.x:F1},{a.b.size.y:F2},{a.b.size.z:F1}) | {a.mats} | v={a.nv} ativo={a.ativo}");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t21_asfalto/sobras.txt", sb.ToString());
    if(!ja) EditorSceneManager.CloseScene(cena,true);
    return "ok achados="+achados.Count;
  }
}
