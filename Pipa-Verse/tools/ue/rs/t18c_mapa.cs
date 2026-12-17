using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic; using System.Globalization;
// T18: MAPA DE SOBREPOSIÇÃO (só leitura, modo de edição). Para cada loja calcula a ÁREA (m²) onde uma face horizontal de FORA fica a <=20 mm
// de uma face para cima (opaca) do piso/fachada da loja — ANTES (malhas originais) e DEPOIS (malhas atuais) — e desenha essa área em VERMELHO
// por cima de tudo (ZTest Always) numa foto de cima da loja. Depois do conserto não pode sobrar vermelho.
public static class Script {
  const string D="D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T18_piso_lojas/";
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static bool Opaco(Material m){ if(!m) return false; if (m.HasProperty("_Surface") && m.GetFloat("_Surface")>0.5f) return false; return m.renderQueue < 2450; }
  static bool NaoLod0(Renderer r){ var lg=r.GetComponentInParent<LODGroup>(true); if(!lg) return false; var ls=lg.GetLODs(); for(int i=1;i<ls.Length;i++) if (ls[i].renderers.Contains(r) && !ls[0].renderers.Contains(r)) return true; return false; }
  static float Cross(Vector2 a, Vector2 b, Vector2 p){ return (b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x); }
  static float Area(List<Vector2> p){ float s=0; for(int i=0;i<p.Count;i++){ var a=p[i]; var b=p[(i+1)%p.Count]; s+=a.x*b.y-b.x*a.y; } return s/2; }
  static List<Vector2> Clip(List<Vector2> Pl, Vector2 a, Vector2 b){ var R=new List<Vector2>(); if(Pl.Count==0) return R;
    for(int i=0;i<Pl.Count;i++){ var p=Pl[i]; var q=Pl[(i+1)%Pl.Count]; float dp=Cross(a,b,p), dq=Cross(a,b,q);
      if (dp>=0) R.Add(p); if ((dp>=0)!=(dq>=0)) { float t=dp/(dp-dq); R.Add(p+(q-p)*t); } } return R; }
  static List<Vector2> Inter(List<Vector2> A, List<Vector2> B){ var r=A; for(int i=0;i<B.Count && r.Count>=3;i++) r=Clip(r,B[i],B[(i+1)%B.Count]); return r; }
  class Tr { public List<Vector2> p; public float y, ymin, ymax; public Vector2 mn,mx; }
  static Tr Mk(Vector3 a, Vector3 b, Vector3 c){ var pl=new List<Vector2>{new Vector2(a.x,a.z),new Vector2(b.x,b.z),new Vector2(c.x,c.z)}; if(Area(pl)<0) pl.Reverse();
    return new Tr{p=pl,y=(a.y+b.y+c.y)/3,ymin=Mathf.Min(a.y,Mathf.Min(b.y,c.y)),ymax=Mathf.Max(a.y,Mathf.Max(b.y,c.y)),mn=new Vector2(pl.Min(q=>q.x),pl.Min(q=>q.y)),mx=new Vector2(pl.Max(q=>q.x),pl.Max(q=>q.y))}; }
  public static string Run() {
    var sb=new StringBuilder(); var ci=CultureInfo.InvariantCulture;
    var lojas=new List<(string,Transform)>(); void Add(string n,string c){ var g=GameObject.Find(c); if(g) lojas.Add((n,g.transform)); }
    Add("pipas_vila","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloPipas"); Add("wear_vila","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloWear"); Add("mecanica_vila","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica");
    foreach (var n in new[]{"bikes_vila","skate_vila","bikes_laje","skate_laje","bikes_centro","skate_centro"}) Add(n,"Lojas_Rodas/PF_loja_"+n);
    var barb=GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_BarbeariaDaQuebrada");
    // malhas originais (ANTES de qualquer T18)
    var orig=new Dictionary<MeshFilter,Mesh>();
    foreach (var arq in new[]{D+"antes/estado_malhas_antes.tsv", D+"antes2/estado_antes2.tsv"}) foreach (var l in System.IO.File.ReadAllLines(arq)) { var c=l.Split('\t'); if (c.Length<4||!c[3].StartsWith("gid=")) continue; var go=GameObject.Find(c[0]); if(!go) continue; var mf=go.GetComponent<MeshFilter>(); if (orig.ContainsKey(mf)) continue;
      GlobalObjectId id; if(!GlobalObjectId.TryParse(c[3].Substring(4),out id)) continue; var m=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Mesh; if(m) orig[mf]=m; }
    var todos=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
    var mat=new Material(Shader.Find("Hidden/Internal-Colored")); mat.hideFlags=HideFlags.HideAndDontSave; mat.SetColor("_Color",new Color(1,0,0,1)); mat.SetInt("_ZTest",(int)UnityEngine.Rendering.CompareFunction.Always); mat.SetInt("_Cull",0); mat.SetInt("_ZWrite",0);
    var go2=new GameObject("t18_cam_tmp"); go2.hideFlags=HideFlags.HideAndDontSave; var cam=go2.AddComponent<Camera>(); cam.nearClipPlane=0.05f; cam.farClipPlane=400;
    try {
    foreach (var (nome,raiz) in lojas) {
      var rl=raiz.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&!NaoLod0(r)&&!r.name.StartsWith("SM_Calcada")).ToArray();
      var BL=rl[0].bounds; foreach(var r in rl) BL.Encapsulate(r.bounds); float y0=BL.min.y; var Bz=BL; Bz.Expand(new Vector3(0.6f,0.1f,0.6f));
      var src=new List<Tr>();
      foreach (var r in rl){ var m=r.GetComponent<MeshFilter>()?.sharedMesh; if(!m) continue; var M=r.localToWorldMatrix; var v=m.vertices.Select(x=>M.MultiplyPoint3x4(x)).ToArray();
        for(int s=0;s<m.subMeshCount;s++){ if (s>=r.sharedMaterials.Length||!Opaco(r.sharedMaterials[s])) continue; var id=m.GetTriangles(s); for(int i=0;i<id.Length;i+=3){ var a=v[id[i]]; var b=v[id[i+1]]; var c=v[id[i+2]]; var n=Vector3.Cross(b-a,c-a); if(n.magnitude<2e-6f) continue; if (n.normalized.y<0.95f) continue; if (a.y>y0+0.6f && !r.name.Contains("Facade")) continue; src.Add(Mk(a,b,c)); } } }
      var fora=todos.Where(r=>!r.transform.IsChildOf(raiz) && !(barb&&r.transform.IsChildOf(barb.transform)) && r.bounds.Intersects(Bz) && !P(r.transform).StartsWith("Moradores")).ToArray();
      for (int fase=0; fase<2; fase++) {
        var polys=new List<(List<Vector2>,float)>(); float area=0; var porObj=new Dictionary<string,float>();
        foreach (var r in fora){ var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue; var m=(fase==0 && orig.ContainsKey(mf))? orig[mf] : mf.sharedMesh; var M=r.localToWorldMatrix; var v=m.vertices.Select(x=>M.MultiplyPoint3x4(x)).ToArray(); var id=m.triangles;
          for(int i=0;i<id.Length;i+=3){ var a=v[id[i]]; var b=v[id[i+1]]; var c=v[id[i+2]]; var n=Vector3.Cross(b-a,c-a); if(n.sqrMagnitude<1e-14f) continue; if (Mathf.Abs(n.normalized.y)<0.95f) continue;
            if (Mathf.Max(a.x,Mathf.Max(b.x,c.x))<Bz.min.x||Mathf.Min(a.x,Mathf.Min(b.x,c.x))>Bz.max.x||Mathf.Max(a.z,Mathf.Max(b.z,c.z))<Bz.min.z||Mathf.Min(a.z,Mathf.Min(b.z,c.z))>Bz.max.z) continue;
            var t=Mk(a,b,c);
            foreach (var s in src){ if (t.ymax < s.y-0.020f || t.ymin > s.y+0.020f) continue; if (t.mx.x<=s.mn.x||t.mn.x>=s.mx.x||t.mx.y<=s.mn.y||t.mn.y>=s.mx.y) continue;
              var I=Inter(t.p,s.p); if (I.Count<3) continue; float ar=Mathf.Abs(Area(I)); if (ar<1e-6f) continue; area+=ar; polys.Add((I,s.y)); porObj.TryGetValue(r.name,out var q); porObj[r.name]=q+ar; } } }
        sb.AppendLine($"{nome} {(fase==0?"ANTES ":"DEPOIS")}: área sobreposta a <=20 mm = {area:F3} m²  {string.Join("; ",porObj.OrderByDescending(k=>k.Value).Take(4).Select(k=>k.Key+" "+k.Value.ToString("F3")))}");
        // malha vermelha
        var vs=new List<Vector3>(); var ts=new List<int>(); foreach (var (pl,y) in polys){ int b0=vs.Count; foreach (var p in pl) vs.Add(new Vector3(p.x,y+0.03f,p.y)); for(int k=1;k+1<pl.Count;k++){ ts.Add(b0); ts.Add(b0+k); ts.Add(b0+k+1); } }
        var mm=new Mesh(); mm.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32; mm.SetVertices(vs); mm.SetTriangles(ts,0); mm.RecalculateBounds();
        var cc=BL.center; float tam=Mathf.Max(BL.size.x,BL.size.z); go2.transform.position=new Vector3(cc.x+0.01f,y0+tam*1.25f+3f,cc.z+0.01f); go2.transform.rotation=Quaternion.LookRotation(Vector3.down, raiz.forward); cam.fieldOfView=50;
        int W=1280,H=960; var rt=RenderTexture.GetTemporary(W,H,24); cam.targetTexture=rt;
        for(int k=0;k<2;k++){ if (vs.Count>0) Graphics.RenderMesh(new RenderParams(mat){camera=cam}, mm, 0, Matrix4x4.identity); cam.Render(); }
        RenderTexture.active=rt; var tx=new Texture2D(W,H,TextureFormat.RGB24,false); tx.ReadPixels(new Rect(0,0,W,H),0,0); tx.Apply();
        System.IO.File.WriteAllBytes(D+"provas/r3_mapa_"+(fase==0?"antes_":"depois_")+nome+".png",tx.EncodeToPNG());
        RenderTexture.active=null; cam.targetTexture=null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(mm);
      } }
    } finally { Object.DestroyImmediate(go2); Object.DestroyImmediate(mat); }
    System.IO.File.WriteAllText(D+"comparar/mapa_sobreposicao.txt", sb.ToString());
    return sb.ToString(); } }
