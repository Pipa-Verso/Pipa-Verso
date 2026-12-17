using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic;
// T18 (21/10): z-fighting piso das lojas x chão de fora. Recorta, SÓ NA MALHA VISUAL (MeshFilter) dos objetos de FORA da loja,
// os triângulos horizontais coplanares (±25 mm) que ficam embaixo do piso da loja. Colisores não mudam. ARG: simular | aplicar
public static class Script {
  const string PASTA = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas";
  const string BK = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T18_piso_lojas/antes/";
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  class Reg { public float tol=0.025f; public string loja; public List<Vector2> poly; public float y; public Vector2 mn, mx; }
  static bool Opaco(Material m){ if(!m) return false; if (m.HasProperty("_Surface") && m.GetFloat("_Surface")>0.5f) return false; return m.renderQueue < 2450; }
  static bool NaoLod0(Renderer r){ var lg=r.GetComponentInParent<LODGroup>(true); if(!lg) return false; var ls=lg.GetLODs(); for(int i=1;i<ls.Length;i++) if (ls[i].renderers.Contains(r) && !ls[0].renderers.Contains(r)) return true; return false; }
  static float Cross(Vector2 a, Vector2 b, Vector2 p){ return (b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x); }
  static float Area(List<Vector2> p){ float s=0; for(int i=0;i<p.Count;i++){ var a=p[i]; var b=p[(i+1)%p.Count]; s+=a.x*b.y-b.x*a.y; } return s/2; }
  // mantém o lado onde sinal*Cross(a,b,p) >= 0
  static List<Vector2> Clip(List<Vector2> P, Vector2 a, Vector2 b, float sinal){ var R=new List<Vector2>(); if(P.Count==0) return R;
    for(int i=0;i<P.Count;i++){ var p=P[i]; var q=P[(i+1)%P.Count]; float dp=sinal*Cross(a,b,p), dq=sinal*Cross(a,b,q);
      if (dp>=0) R.Add(p); if ((dp>=0)!=(dq>=0)) { float t=dp/(dp-dq); R.Add(p+(q-p)*t); } } return R; }
  static List<List<Vector2>> Subtrair(List<Vector2> T, List<Vector2> C){ // C convexo anti-horário
    var res=new List<List<Vector2>>(); var resto=T;
    for(int i=0;i<C.Count && resto.Count>=3;i++){ var a=C[i]; var b=C[(i+1)%C.Count];
      var fora=Clip(resto,a,b,-1); if (fora.Count>=3 && Mathf.Abs(Area(fora))>1e-6f) res.Add(fora);
      resto=Clip(resto,a,b,1); }
    return res; }
  public static string Run() {
    bool aplicar = "aplicar"=="aplicar"; var sb=new StringBuilder();

    // [T03 26/11] Este script refaz as malhas _t18 a partir das ORIGINAIS (antes do T18): isso traria de volta as tampas
    // duplicadas que o T03 tirou (Casa_G121_Paredes_fec350_t18, Casa_G124_Paredes_fada75_cortada_semFundo). Só aplica se o
    // T03 for rodado logo depois: python tools/pedidos_2026-11-26/t03_faces_predios/plano_mundo.py e aplicar.py --aplicar.
    if (aplicar && !System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t03_faces_predios/REAPLICAR_T03_DEPOIS.ok"))
      return "ABORTADO (T03): crie REAPLICAR_T03_DEPOIS.ok na pasta do T03 e rode o T03 em seguida, senão as tampas duplicadas voltam";
    var lojas = new List<(string, Transform)>();
    void Add(string n, string c){ var g=GameObject.Find(c); if(g) lojas.Add((n,g.transform)); else sb.AppendLine("NAO ACHEI "+c); }
    Add("Reelo Pipas (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloPipas");
    Add("Reelo Wear (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloWear");
    Add("Reelo Mecanica (Vila)","ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica");
    foreach (var n in new[]{"bikes_vila","skate_vila","bikes_laje","skate_laje","bikes_centro","skate_centro"}) Add("Reelo "+n,"Lojas_Rodas/PF_loja_"+n);
    var excluir = new List<Transform>(); foreach (var (n,t) in lojas) excluir.Add(t);
    var barb=GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_BarbeariaDaQuebrada"); if(barb) excluir.Add(barb.transform);
    var regs = new List<Reg>();
    var todos = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
    // superfícies horizontais de fora (cache por renderer)
    var cand = todos.Where(r=>!excluir.Any(t=>r.transform.IsChildOf(t)) && !P(r.transform).Contains("Casa_G124") && !P(r.transform).StartsWith("Moradores")).ToArray();
    foreach (var (nome, raiz) in lojas) {
      var rl = raiz.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && !NaoLod0(r)).ToArray();
      // 1) piso: tris para cima do Interior_Estrutura, opacos
      var piso = new List<(Vector3,Vector3,Vector3)>(); var ys=new Dictionary<int,float>();
      foreach (var r in rl.Where(r=>r.name.Contains("Interior_Estrutura"))) { var m=r.GetComponent<MeshFilter>().sharedMesh; var v=m.vertices; var M=r.localToWorldMatrix;
        for(int s=0;s<m.subMeshCount;s++){ if (s>=r.sharedMaterials.Length||!Opaco(r.sharedMaterials[s])) continue; var id=m.GetTriangles(s);
          for(int i=0;i<id.Length;i+=3){ var a=M.MultiplyPoint3x4(v[id[i]]); var b=M.MultiplyPoint3x4(v[id[i+1]]); var c=M.MultiplyPoint3x4(v[id[i+2]]);
            var n=Vector3.Cross(b-a,c-a); float ar=n.magnitude/2; if(ar<1e-6f) continue; n.Normalize(); if(n.y<0.99f) continue; if (a.y>raiz.position.y+0.4f) continue;
            piso.Add((a,b,c)); int k=Mathf.RoundToInt(a.y*1000); ys.TryGetValue(k,out var q); ys[k]=q+ar; } } }
      if (piso.Count>0) {
        float y0 = ys.OrderByDescending(k=>k.Value).First().Key/1000f;
        var pt = piso.Where(t=>Mathf.Abs(t.Item1.y-y0)<0.01f && Mathf.Abs(t.Item2.y-y0)<0.01f && Mathf.Abs(t.Item3.y-y0)<0.01f).ToList();
        float mnx=pt.Min(t=>Mathf.Min(t.Item1.x,Mathf.Min(t.Item2.x,t.Item3.x))), mxx=pt.Max(t=>Mathf.Max(t.Item1.x,Mathf.Max(t.Item2.x,t.Item3.x)));
        float mnz=pt.Min(t=>Mathf.Min(t.Item1.z,Mathf.Min(t.Item2.z,t.Item3.z))), mxz=pt.Max(t=>Mathf.Max(t.Item1.z,Mathf.Max(t.Item2.z,t.Item3.z)));
        // cobertura do retângulo pelo piso (grade de 5 cm)
        int tot=0, cob=0; for(float x=mnx+0.025f;x<mxx;x+=0.05f) for(float z=mnz+0.025f;z<mxz;z+=0.05f){ tot++; var p=new Vector2(x,z);
          foreach (var t in pt){ var A=new Vector2(t.Item1.x,t.Item1.z); var B=new Vector2(t.Item2.x,t.Item2.z); var C=new Vector2(t.Item3.x,t.Item3.z);
            float d1=Cross(A,B,p), d2=Cross(B,C,p), d3=Cross(C,A,p); if ((d1>=-1e-5f&&d2>=-1e-5f&&d3>=-1e-5f)||(d1<=1e-5f&&d2<=1e-5f&&d3<=1e-5f)) { cob++; break; } } }
        float e=0.005f; // 5 mm para dentro: a borda fica sob as paredes
        var poly=new List<Vector2>{ new Vector2(mnx+e,mnz+e), new Vector2(mxx-e,mnz+e), new Vector2(mxx-e,mxz-e), new Vector2(mnx+e,mxz-e) };
        sb.AppendLine($"== {nome}: piso y={y0:F3} ret x {mnx:F3}..{mxx:F3} z {mnz:F3}..{mxz:F3} ({(mxx-mnx):F2} x {(mxz-mnz):F2} m) cobertura {100f*cob/Mathf.Max(1,tot):F2}% ({tot} pts)");
        if (cob >= tot*0.995f) regs.Add(new Reg{loja=nome,poly=poly,y=y0,mn=poly[0],mx=poly[2]});
        else sb.AppendLine("   !! piso não é retângulo cheio: NÃO recortado por retângulo");
      } else sb.AppendLine($"== {nome}: sem piso interno");
      // 2) peças da loja (fachada/estrutura) com face para cima exatamente no nível do chão de fora (≤3 mm)
      int nPeca=0;
      var BL=rl[0].bounds; foreach(var r in rl) BL.Encapsulate(r.bounds); BL.Expand(0.1f);
      var candL = cand.Where(o=>o.bounds.Intersects(BL)).ToArray();
      var cacheW = new Dictionary<MeshRenderer,(Vector3[] w,int[] id)>();
      foreach (var o in candL){ var mo=o.GetComponent<MeshFilter>()?.sharedMesh; if(!mo) continue; var Mo=o.localToWorldMatrix; var vw=mo.vertices.Select(x=>Mo.MultiplyPoint3x4(x)).ToArray(); var io=mo.triangles;
        var keep=new List<int>(); for(int j=0;j<io.Length;j+=3){ var A=vw[io[j]]; var B=vw[io[j+1]]; var C=vw[io[j+2]]; if (Mathf.Abs(A.y-B.y)>0.003f||Mathf.Abs(A.y-C.y)>0.003f) continue;
          if (Mathf.Max(A.x,Mathf.Max(B.x,C.x))<BL.min.x||Mathf.Min(A.x,Mathf.Min(B.x,C.x))>BL.max.x||Mathf.Max(A.z,Mathf.Max(B.z,C.z))<BL.min.z||Mathf.Min(A.z,Mathf.Min(B.z,C.z))>BL.max.z||A.y<BL.min.y||A.y>BL.max.y) continue; keep.Add(io[j]);keep.Add(io[j+1]);keep.Add(io[j+2]); }
        if (keep.Count>0) cacheW[o]=(vw,keep.ToArray()); }
      foreach (var r in rl.Where(r=>r.name.Contains("Facade")||r.name.Contains("Interior_Estrutura"))) { var m=r.GetComponent<MeshFilter>().sharedMesh; var v=m.vertices; var M=r.localToWorldMatrix;
        for(int s=0;s<m.subMeshCount;s++){ if (s>=r.sharedMaterials.Length||!Opaco(r.sharedMaterials[s])) continue; var id=m.GetTriangles(s);
          for(int i=0;i<id.Length;i+=3){ var a=M.MultiplyPoint3x4(v[id[i]]); var b=M.MultiplyPoint3x4(v[id[i+1]]); var c=M.MultiplyPoint3x4(v[id[i+2]]);
            var n=Vector3.Cross(b-a,c-a); if(n.magnitude<2e-6f) continue; n.Normalize(); if(n.y<0.99f) continue;
            if (regs.Any(g=>g.loja==nome && Mathf.Abs(g.y-a.y)<0.01f && a.x>=g.mn.x-0.01f && a.x<=g.mx.x+0.01f && a.z>=g.mn.y-0.01f && a.z<=g.mx.y+0.01f && b.x>=g.mn.x-0.01f && b.x<=g.mx.x+0.01f && b.z>=g.mn.y-0.01f && b.z<=g.mx.y+0.01f && c.x>=g.mn.x-0.01f && c.x<=g.mx.x+0.01f && c.z>=g.mn.y-0.01f && c.z<=g.mx.y+0.01f)) continue;
            var cen=(a+b+c)/3; bool toca=false;
            foreach (var kv in cacheW) { var o=kv.Key; var bo=o.bounds; if (cen.x<bo.min.x||cen.x>bo.max.x||cen.z<bo.min.z||cen.z>bo.max.z||cen.y<bo.min.y-0.004f||cen.y>bo.max.y+0.004f) continue;
              var vw=kv.Value.w; var io=kv.Value.id;
              for(int j=0;j<io.Length&&!toca;j+=3){ var A=vw[io[j]]; var B=vw[io[j+1]]; var C=vw[io[j+2]];
                if (Mathf.Abs(A.y-cen.y)>0.003f||Mathf.Abs(B.y-cen.y)>0.003f||Mathf.Abs(C.y-cen.y)>0.003f) continue;
                var p=new Vector2(cen.x,cen.z); var A2=new Vector2(A.x,A.z); var B2=new Vector2(B.x,B.z); var C2=new Vector2(C.x,C.z);
                float d1=Cross(A2,B2,p), d2=Cross(B2,C2,p), d3=Cross(C2,A2,p); if ((d1>=0&&d2>=0&&d3>=0)||(d1<=0&&d2<=0&&d3<=0)) toca=true; }
              if (toca) break; }
            if (!toca) continue;
            var pl=new List<Vector2>{ new Vector2(a.x,a.z), new Vector2(b.x,b.z), new Vector2(c.x,c.z) }; if (Area(pl)<0) pl.Reverse();
            regs.Add(new Reg{tol=0.003f,loja=nome+" (peça "+r.name+")",poly=pl,y=a.y,mn=new Vector2(pl.Min(q=>q.x),pl.Min(q=>q.y)),mx=new Vector2(pl.Max(q=>q.x),pl.Max(q=>q.y))}); nPeca++; } } }
      sb.AppendLine($"   peças coplanares com o chão de fora: {nPeca} tris");
    }
    // 3) recorte nos objetos de fora
    var est=new StringBuilder(); int nMal=0, totRem=0, totNov=0;
    foreach (var r in cand) { var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue; var bo=r.bounds;
      var rr = regs.Where(g=>!(g.mx.x<bo.min.x||g.mn.x>bo.max.x||g.mx.y<bo.min.z||g.mn.y>bo.max.z||g.y<bo.min.y-0.03f||g.y>bo.max.y+0.03f)).ToList(); if (rr.Count==0) continue;
      var m=mf.sharedMesh; var v=m.vertices; var M=r.localToWorldMatrix; var W=v.Select(x=>M.MultiplyPoint3x4(x)).ToArray();
      var novos=new List<(int a,int b,int c,List<Vector2> poly,int sub,bool ccw)>(); var tirar=new HashSet<(int,int)>(); var lojasR=new HashSet<string>();
      for(int s=0;s<m.subMeshCount;s++){ var id=m.GetTriangles(s);
        for(int i=0;i<id.Length;i+=3){ var a=W[id[i]]; var b=W[id[i+1]]; var c=W[id[i+2]];
          var n=Vector3.Cross(b-a,c-a); if(n.sqrMagnitude<1e-12f) continue; n.Normalize(); if(Mathf.Abs(n.y)<0.95f) continue;
          float tmnx=Mathf.Min(a.x,Mathf.Min(b.x,c.x)), tmxx=Mathf.Max(a.x,Mathf.Max(b.x,c.x)), tmnz=Mathf.Min(a.z,Mathf.Min(b.z,c.z)), tmxz=Mathf.Max(a.z,Mathf.Max(b.z,c.z));
          var pecas=new List<List<Vector2>>{ new List<Vector2>{new Vector2(a.x,a.z),new Vector2(b.x,b.z),new Vector2(c.x,c.z)} };
          bool ccw = Area(pecas[0])>0; if(!ccw) pecas[0].Reverse(); bool mexeu=false;
          foreach (var g in rr) { if (Mathf.Abs(a.y-g.y)>g.tol||Mathf.Abs(b.y-g.y)>g.tol||Mathf.Abs(c.y-g.y)>g.tol) continue;
            if (tmxx<=g.mn.x||tmnx>=g.mx.x||tmxz<=g.mn.y||tmnz>=g.mx.y) continue;
            var np=new List<List<Vector2>>(); foreach (var p in pecas) np.AddRange(Subtrair(p,g.poly));
            float aAntes=pecas.Sum(p=>Mathf.Abs(Area(p))), aDep=np.Sum(p=>Mathf.Abs(Area(p)));
            if (aAntes-aDep>1e-6f) { mexeu=true; lojasR.Add(g.loja.Split(' ')[0]+" "+g.loja.Split(' ')[1]); pecas=np; } }
          if (!mexeu) continue; tirar.Add((s,i)); foreach (var p in pecas) novos.Add((id[i],id[i+1],id[i+2],p,s,ccw)); } }
      if (tirar.Count==0) continue;
      nMal++; totRem+=tirar.Count;
      var gid = GlobalObjectId.GetGlobalObjectIdSlow(m).ToString();
      est.AppendLine($"{P(r.transform)}\tmalha={m.name}\tasset={AssetDatabase.GetAssetPath(m)}\tgid={gid}\ttris={m.triangles.Length/3}\tremovidos={tirar.Count}\tpecas={novos.Count}\tlojas={string.Join(",",lojasR)}");
      sb.AppendLine($"   RECORTE {P(r.transform)} [{m.name}] tris horizontais tirados {tirar.Count} -> pedaços {novos.Count} (lojas: {string.Join(", ",lojasR)})");
      if (!aplicar) continue;
      // monta malha nova
      var nm = Object.Instantiate(m); nm.name = (m.name.EndsWith("_t18")? m.name : m.name+"_t18");
      var pos=new List<Vector3>(v); var nor=new List<Vector3>(); m.GetNormals(nor); var tan=new List<Vector4>(); m.GetTangents(tan); var col=new List<Color>(); m.GetColors(col);
      var uvs=new List<Vector4>[8]; for(int u=0;u<8;u++){ uvs[u]=new List<Vector4>(); m.GetUVs(u,uvs[u]); }
      var subs=new List<List<int>>(); for(int s=0;s<m.subMeshCount;s++){ var id=m.GetTriangles(s); var L=new List<int>(); for(int i=0;i<id.Length;i+=3){ if(tirar.Contains((s,i))) continue; L.Add(id[i]);L.Add(id[i+1]);L.Add(id[i+2]); } subs.Add(L); }
      foreach (var nv in novos) { var A=W[nv.a]; var B=W[nv.b]; var C=W[nv.c]; var A2=new Vector2(A.x,A.z); var B2=new Vector2(B.x,B.z); var C2=new Vector2(C.x,C.z);
        float d=Cross(A2,B2,C2); var idx=new List<int>();
        foreach (var p in nv.poly) { float wa=Cross(B2,C2,p)/d, wb=Cross(C2,A2,p)/d, wc=1-wa-wb; idx.Add(pos.Count);
          pos.Add(v[nv.a]*wa+v[nv.b]*wb+v[nv.c]*wc);
          if (nor.Count>0) nor.Add((nor[nv.a]*wa+nor[nv.b]*wb+nor[nv.c]*wc).normalized);
          if (tan.Count>0) tan.Add(tan[nv.a]*wa+tan[nv.b]*wb+tan[nv.c]*wc);
          if (col.Count>0) col.Add(col[nv.a]*wa+col[nv.b]*wb+col[nv.c]*wc);
          for(int u=0;u<8;u++) if (uvs[u].Count>0) uvs[u].Add(uvs[u][nv.a]*wa+uvs[u][nv.b]*wb+uvs[u][nv.c]*wc); }
        for(int k=1;k+1<idx.Count;k++){ if (nv.ccw){ subs[nv.sub].Add(idx[0]); subs[nv.sub].Add(idx[k]); subs[nv.sub].Add(idx[k+1]); } else { subs[nv.sub].Add(idx[0]); subs[nv.sub].Add(idx[k+1]); subs[nv.sub].Add(idx[k]); } totNov++; } }
      nm.Clear(); nm.indexFormat = pos.Count>65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : m.indexFormat; nm.SetVertices(pos);
      if (nor.Count==pos.Count) nm.SetNormals(nor); if (tan.Count==pos.Count) nm.SetTangents(tan); if (col.Count==pos.Count) nm.SetColors(col);
      for(int u=0;u<8;u++) if (uvs[u].Count==pos.Count) nm.SetUVs(u,uvs[u]);
      nm.subMeshCount=subs.Count; for(int s=0;s<subs.Count;s++) nm.SetTriangles(subs[s],s,false); nm.RecalculateBounds();
      string nomeArq = PASTA+"/"+r.name.Replace("/","_")+"_t18.asset"; nomeArq = AssetDatabase.GenerateUniqueAssetPath(nomeArq);
      AssetDatabase.CreateAsset(nm, nomeArq);
      Undo.RecordObject(mf,"t18"); mf.sharedMesh = nm; PrefabUtility.RecordPrefabInstancePropertyModifications(mf); EditorUtility.SetDirty(mf);
    }
    sb.AppendLine($"malhas recortadas={nMal} tris tirados={totRem} tris novos={totNov}");
    if (aplicar) {
      System.IO.File.WriteAllText(BK+"estado_malhas_antes.tsv", est.ToString());
      AssetDatabase.SaveAssets();
      var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); bool ok=EditorSceneManager.SaveScene(cena);
      sb.AppendLine("cena salva="+ok);
    } else System.IO.File.WriteAllText(BK+"simulacao_estado.tsv", est.ToString());
    return sb.ToString();
  }
}
