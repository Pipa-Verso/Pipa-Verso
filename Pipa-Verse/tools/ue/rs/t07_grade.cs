using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  float x0=-215,z0=-135, st=1f; int W=1220, H=700;
  var tex = new Texture2D(W,H,TextureFormat.RGB24,false); int nL=0,nO=0;
  var cache = new System.Collections.Generic.Dictionary<Collider,int>();
  int Tipo(Collider c){ if(cache.TryGetValue(c,out var k)) return k; string s=c.name; for(var p=c.transform.parent;p;p=p.parent) s=p.name+"/"+s; var l=s.ToLowerInvariant();
    int r = (l.Contains("quadras_novas_lotes")||l.Contains("/quarteirao_"))?1 : l.Contains("ln_r1_q")?5 : (l.Contains("malhaviaria")||l.Contains("rua")||l.Contains("calcad")||l.Contains("asfalto"))?2 : l.Contains("chao_grama")?3 : 4; cache[c]=r; return r; }
  for(int j=0;j<H;j++) for(int i=0;i<W;i++){
    var o=new Vector3(x0+i*st+0.5f,150,z0+j*st+0.5f); Color col=Color.black;
    if(Physics.Raycast(o,Vector3.down,out var h,300,~0,QueryTriggerInteraction.Ignore)){
      int t=Tipo(h.collider);
      col = t==1? new Color(1f,0.85f,0.3f) : t==2? new Color(0.35f,0.35f,0.4f) : t==3? new Color(0.4f,0.6f,0.35f) : t==5? new Color(0.95f,0.6f,0.9f) : new Color(0.8f,0.15f,0.15f);
      if(t==1) nL++; if(t==4) nO++;
    }
    tex.SetPixel(i,j,col);
  }
  tex.Apply(); var f="D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/provas/@ARG@.png";
  System.IO.File.WriteAllBytes(f, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
  return $"{f} lote_vazio_m2={nL} ocupado_m2={nO}";
}}
