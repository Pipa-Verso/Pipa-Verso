using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Globalization;
// T18: fotos ANTES/DEPOIS em CENA DE PRÉVIA (EditorSceneManager.NewPreviewScene) — não toca na cena ReeloCity.
// Copia para a prévia (só referência de malha/material) os renderers perto do alvo; no ANTES usa as malhas/posições ORIGINAIS
// (antes/estado_malhas_antes.tsv e antes2/estado_antes2.tsv), no DEPOIS as atuais. Mesma luz nos dois.
// Lê tmp/fotos_preview.txt: nome;px,py,pz;ax,ay,az;fov;caminhoDaLoja;raio   (pos/alvo no espaço local da loja)
public static class Script {
  const string D="D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T18_piso_lojas/";
  static bool NaoLod0(Renderer r){ var lg=r.GetComponentInParent<LODGroup>(true); if(!lg) return false; var ls=lg.GetLODs(); for(int i=1;i<ls.Length;i++) if (ls[i].renderers.Contains(r) && !ls[0].renderers.Contains(r)) return true; return false; }
  public static string Run() {
    var ci=CultureInfo.InvariantCulture; string saida="";
    var origMesh=new Dictionary<MeshFilter,Mesh>(); var origMat=new Dictionary<Transform,Matrix4x4>();
    foreach (var arq in new[]{D+"antes/estado_malhas_antes.tsv", D+"antes2/estado_antes2.tsv"}) { if(!System.IO.File.Exists(arq)) continue;
      foreach (var l in System.IO.File.ReadAllLines(arq)) { var c=l.Split('\t'); if (c.Length<4) continue; var go=GameObject.Find(c[0]); if(!go) continue;
        if (c[1].StartsWith("lp=")) { if (origMat.ContainsKey(go.transform)) continue; var v=c[1].Substring(3).Split(','); var lp=new Vector3(float.Parse(v[0],ci),float.Parse(v[1],ci),float.Parse(v[2],ci));
          origMat[go.transform]=go.transform.parent.localToWorldMatrix*Matrix4x4.TRS(lp,go.transform.localRotation,go.transform.localScale); continue; }
        var mf=go.GetComponent<MeshFilter>(); if (origMesh.ContainsKey(mf)) continue; GlobalObjectId id; if(!GlobalObjectId.TryParse(c[3].Substring(4),out id)) continue; var m=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Mesh; if(m) origMesh[mf]=m; } }
    var todos=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&!NaoLod0(r)).ToArray();
    var sol=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.type==LightType.Directional&&l.isActiveAndEnabled).OrderByDescending(l=>l.intensity).FirstOrDefault();
    foreach (var l in System.IO.File.ReadAllLines(D+"tmp/fotos_preview.txt")) { var c=l.Split(';'); if (c.Length<6) continue;
      var T=GameObject.Find(c[4]).transform; var p=c[1].Split(',').Select(x=>float.Parse(x,ci)).ToArray(); var a=c[2].Split(',').Select(x=>float.Parse(x,ci)).ToArray(); float raio=float.Parse(c[5],ci);
      var P0=T.TransformPoint(new Vector3(p[0],p[1],p[2])); var A0=T.TransformPoint(new Vector3(a[0],a[1],a[2]));
      var perto=todos.Where(r=>{ var b=r.bounds; return b.SqrDistance(A0)<raio*raio || b.SqrDistance(P0)<1f; }).ToArray();
      for (int fase=0; fase<2; fase++) {
        var cena=EditorSceneManager.NewPreviewScene();
        try {
          foreach (var r in perto) { var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue;
            var mesh = (fase==0 && origMesh.ContainsKey(mf)) ? origMesh[mf] : mf.sharedMesh;
            var M = (fase==0 && origMat.ContainsKey(r.transform)) ? origMat[r.transform] : r.localToWorldMatrix;
            var g=new GameObject(r.name); SceneManager_Move(g,cena); g.transform.position=M.GetColumn(3); g.transform.rotation=M.rotation; g.transform.localScale=M.lossyScale;
            g.AddComponent<MeshFilter>().sharedMesh=mesh; var nr=g.AddComponent<MeshRenderer>(); nr.sharedMaterials=r.sharedMaterials; nr.shadowCastingMode=r.shadowCastingMode; nr.receiveShadows=r.receiveShadows; }
          var lg=new GameObject("sol"); SceneManager_Move(lg,cena); var lz=lg.AddComponent<Light>(); lz.type=LightType.Directional; lz.shadows=LightShadows.Soft;
          if (sol){ lg.transform.rotation=sol.transform.rotation; lz.color=sol.color; lz.intensity=sol.intensity; } else { lg.transform.rotation=Quaternion.Euler(50,30,0); lz.intensity=1.2f; }
          var cg=new GameObject("cam"); SceneManager_Move(cg,cena); var cam=cg.AddComponent<Camera>(); cam.scene=cena; cam.nearClipPlane=0.03f; cam.farClipPlane=300; cam.fieldOfView=float.Parse(c[3],ci);
          cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(0.62f,0.72f,0.85f);
          cg.transform.position=P0; cg.transform.LookAt(A0);
          int W=1280,H=960; var rt=RenderTexture.GetTemporary(W,H,24); cam.targetTexture=rt; cam.Render(); cam.Render();
          RenderTexture.active=rt; var tx=new Texture2D(W,H,TextureFormat.RGB24,false); tx.ReadPixels(new Rect(0,0,W,H),0,0); tx.Apply();
          var f=D+"provas/r3p_"+(fase==0?"antes_":"depois_")+c[0]+".png"; System.IO.File.WriteAllBytes(f,tx.EncodeToPNG()); saida+=f+"\n";
          RenderTexture.active=null; cam.targetTexture=null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
        } finally { EditorSceneManager.ClosePreviewScene(cena); }
      } }
    return saida+"cena suja="+EditorSceneManager.GetActiveScene().isDirty; }
  static void SceneManager_Move(GameObject g, UnityEngine.SceneManagement.Scene s){ UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g,s); }
}
