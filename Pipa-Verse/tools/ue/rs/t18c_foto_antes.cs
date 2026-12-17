using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization;
// T18: renders ANTES em MODO DE EDIÇÃO sem mexer na cena: o GPU Resident Drawer não troca malha dentro da mesma chamada,
// então as malhas ORIGINAIS (antes/estado_malhas_antes.tsv + antes2/estado_antes2.tsv) são desenhadas por cima com Graphics.RenderMesh
// e os objetos que se MOVERAM (óleo, bikes) têm o renderer atual escondido da câmera por camada (layer 31) só durante a foto.
public static class Script { public static string Run() {
  const string D="D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T18_piso_lojas/";
  var ci=CultureInfo.InvariantCulture; string saida="";
  var desenhos=new List<(Mesh,Material[],Matrix4x4,int)>(); var escondidos=new List<(GameObject,int)>(); var vistos=new HashSet<string>();
  foreach (var arq in new[]{D+"antes/estado_malhas_antes.tsv", D+"antes2/estado_antes2.tsv"}) { if(!System.IO.File.Exists(arq)) continue;
    foreach (var l in System.IO.File.ReadAllLines(arq)) { var c=l.Split('\t'); if (c.Length<4) continue; if (vistos.Contains(c[0])) continue; var go=GameObject.Find(c[0]); if(!go) continue; vistos.Add(c[0]);
      var r=go.GetComponent<MeshRenderer>(); var mf=go.GetComponent<MeshFilter>();
      if (c[1].StartsWith("lp=")) { var v=c[1].Substring(3).Split(','); var lp=new Vector3(float.Parse(v[0],ci),float.Parse(v[1],ci),float.Parse(v[2],ci));
        var M=go.transform.parent.localToWorldMatrix*Matrix4x4.TRS(lp,go.transform.localRotation,go.transform.localScale);
        desenhos.Add((mf.sharedMesh,r.sharedMaterials,M,0)); escondidos.Add((go,go.layer)); continue; }
      GlobalObjectId id; if(!GlobalObjectId.TryParse(c[3].Substring(4),out id)) continue; var m=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Mesh; if(!m) continue;
      bool moveu = go.name.StartsWith("SM_Calcada"); // bikes: a malha atual tem peças em outra posição
      desenhos.Add((m,r.sharedMaterials,r.localToWorldMatrix,0)); if (moveu) escondidos.Add((go,go.layer)); } }
  var L=System.IO.File.ReadAllLines(D+"tmp/fotos_antes.txt");
  var go2=new GameObject("t18_cam_tmp"); go2.hideFlags=HideFlags.HideAndDontSave; var cam=go2.AddComponent<Camera>(); cam.nearClipPlane=0.05f; cam.farClipPlane=400; cam.cullingMask=~(1<<31);
  try {
    foreach (var (g,_) in escondidos) g.layer=31;
    foreach (var l in L) { var c=l.Split(';'); if (c.Length<5) continue; var T=GameObject.Find(c[4]).transform;
      var p=c[1].Split(',').Select(x=>float.Parse(x,ci)).ToArray(); var a=c[2].Split(',').Select(x=>float.Parse(x,ci)).ToArray();
      go2.transform.position=T.TransformPoint(new Vector3(p[0],p[1],p[2])); go2.transform.LookAt(T.TransformPoint(new Vector3(a[0],a[1],a[2]))); cam.fieldOfView=float.Parse(c[3],ci);
      int W=1280,H=960; var rt=RenderTexture.GetTemporary(W,H,24); cam.targetTexture=rt;
      for (int k=0;k<2;k++){ foreach (var (m,mats,M,lay) in desenhos) for(int s=0;s<m.subMeshCount && s<mats.Length;s++){ if(!mats[s]) continue; var rp=new RenderParams(mats[s]){ layer=lay, camera=cam, receiveShadows=true, shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On }; Graphics.RenderMesh(rp,m,s,M); }
        cam.Render(); }
      RenderTexture.active=rt; var tx=new Texture2D(W,H,TextureFormat.RGB24,false); tx.ReadPixels(new Rect(0,0,W,H),0,0); tx.Apply();
      var f=D+"provas/"+c[0]+".png"; System.IO.File.WriteAllBytes(f,tx.EncodeToPNG()); saida+=f+"\n";
      RenderTexture.active=null; cam.targetTexture=null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx); }
  } finally { foreach (var (g,lay) in escondidos) g.layer=lay; Object.DestroyImmediate(go2); }
  return saida+"desenhos originais="+desenhos.Count+" escondidos="+escondidos.Count+" cena suja="+UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().isDirty; } }
