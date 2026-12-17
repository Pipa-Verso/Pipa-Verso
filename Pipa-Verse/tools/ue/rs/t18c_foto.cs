using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization;
// T18: renders em MODO DE EDIÇÃO. Lê tools/agentes_21-10/T18_piso_lojas/tmp/fotos.txt: nome;px,py,pz;ax,ay,az;fov
// Linha "ANTES" liga o modo antes: troca TEMPORARIAMENTE (sem salvar) as malhas _t18 pelas originais (antes/estado_malhas_antes.tsv) e desfaz T18c (lista antes2/estado_antes2.tsv)
public static class Script { public static string Run() {
  const string D="D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T18_piso_lojas/";
  var L=System.IO.File.ReadAllLines(D+"tmp/fotos.txt"); var ci=CultureInfo.InvariantCulture; string saida="";
  var trocas=new List<(MeshFilter,Mesh)>(); var movs=new List<(Transform,Vector3)>();
  if (L.Any(l=>l.Trim()=="ANTES")) {
    foreach (var arq in new[]{D+"antes/estado_malhas_antes.tsv", D+"antes2/estado_antes2.tsv"}) { if(!System.IO.File.Exists(arq)) continue;
      foreach (var l in System.IO.File.ReadAllLines(arq)) { var c=l.Split('\t'); if (c.Length<4) continue; var go=GameObject.Find(c[0]); if(!go) continue;
        if (c[1].StartsWith("lp=")) { var v=c[1].Substring(3).Split(','); movs.Add((go.transform,go.transform.localPosition)); go.transform.localPosition=new Vector3(float.Parse(v[0],ci),float.Parse(v[1],ci),float.Parse(v[2],ci)); continue; }
        var g=c[3].StartsWith("gid=")?c[3].Substring(4):c[3]; GlobalObjectId id; if(!GlobalObjectId.TryParse(g,out id)) continue; var m=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Mesh; if(!m) continue;
        var mf=go.GetComponent<MeshFilter>(); if (trocas.Any(t=>t.Item1==mf)) continue; trocas.Add((mf,mf.sharedMesh)); mf.sharedMesh=m; } } }
  var go2 = new GameObject("t18_cam_tmp"); go2.hideFlags = HideFlags.HideAndDontSave; var cam = go2.AddComponent<Camera>(); cam.nearClipPlane=0.05f; cam.farClipPlane=400;
  try {
  foreach (var l in L) { var c=l.Split(';'); if (c.Length<4) continue; Transform T=null; if (c.Length>=5){ var gg=GameObject.Find(c[4]); if(!gg){ saida+="nao achei "+c[4]+" | "; continue; } T=gg.transform; }
    var p=c[1].Split(',').Select(x=>float.Parse(x,ci)).ToArray(); var a=c[2].Split(',').Select(x=>float.Parse(x,ci)).ToArray();
    var P0=new Vector3(p[0],p[1],p[2]); var A0=new Vector3(a[0],a[1],a[2]); if (T){ P0=T.TransformPoint(P0); A0=T.TransformPoint(A0); }
    cam.fieldOfView=float.Parse(c[3],ci); go2.transform.position=P0; go2.transform.LookAt(A0);
    int W=1280,H=960; var rt=RenderTexture.GetTemporary(W,H,24); cam.targetTexture=rt; cam.Render(); cam.Render();
    RenderTexture.active=rt; var tx=new Texture2D(W,H,TextureFormat.RGB24,false); tx.ReadPixels(new Rect(0,0,W,H),0,0); tx.Apply();
    var f=D+"provas/"+c[0]+".png"; System.IO.File.WriteAllBytes(f,tx.EncodeToPNG()); saida+=f+"\n";
    RenderTexture.active=null; cam.targetTexture=null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx); }
  } finally { Object.DestroyImmediate(go2); foreach (var (mf,m) in trocas) mf.sharedMesh=m; foreach (var (t,v) in movs) t.localPosition=v; }
  return saida+"trocas temporarias desfeitas="+trocas.Count+" movs="+movs.Count+" cena suja="+UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().isDirty; } }
