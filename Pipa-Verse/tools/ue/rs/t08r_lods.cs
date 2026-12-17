using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// T08 (29/10): fotos em MODO DE EDIÇÃO de cada LOD na distância em que o jogo usa esse LOD (lodBias e fov do jogo), sem gravar nada.
public static class Script {
  const string D="D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/r4/";
  public static string Run() {
    System.IO.Directory.CreateDirectory(D); var s=new System.Text.StringBuilder();
    var camJogo=GameObject.Find("CameraPrincipal"); float fov=camJogo?camJogo.GetComponent<Camera>().fieldOfView:60f; float bias=QualitySettings.lodBias;
    s.AppendLine("fov jogo="+fov+" lodBias="+bias);
    var alvos=new[]{"ReeloCityBairros/Bairro_Praca/Arbusto_0265","ReeloCityBairros/Bairro_Praca/Arbusto_1013","ReeloCityBairros/Bairro_Praca/Arbusto_0564","ReeloCityBairros/Bairro_Praca/Arbusto_0748","ReeloCityBairros/Bairro_Parque/Arbusto_bosque_66"};
    var go2=new GameObject("t08_cam_tmp"); go2.hideFlags=HideFlags.HideAndDontSave; var cam=go2.AddComponent<Camera>(); cam.nearClipPlane=0.1f; cam.farClipPlane=500; cam.fieldOfView=fov;
    if (camJogo) { var urp=camJogo.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); var u2=go2.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); if(urp){ u2.renderPostProcessing=urp.renderPostProcessing; u2.antialiasing=urp.antialiasing; } }
    var forcados=new List<LODGroup>();
    try {
    foreach (var a in alvos) { var g=GameObject.Find(a); if(!g){ s.AppendLine("nao achei "+a); continue; }
      var lg=g.GetComponentInChildren<LODGroup>(); var lods=lg.GetLODs(); float size=lg.size*g.transform.lossyScale.x; var c=lg.transform.TransformPoint(lg.localReferencePoint);
      float k=size*bias/(2f*Mathf.Tan(fov*0.5f*Mathf.Deg2Rad));
      float ant=0.5f*k/lods[0].screenRelativeTransitionHeight;
      for (int i=0;i<lods.Length;i++) { float dfim=k/lods[i].screenRelativeTransitionHeight; float dini=i==0?2.5f:k/lods[i-1].screenRelativeTransitionHeight; float d=i==0?Mathf.Min(6f,dfim*0.7f):(dini+dfim)*0.5f;
        lg.ForceLOD(i); if(!forcados.Contains(lg)) forcados.Add(lg);
        var dir=new Vector3(0.6f,0.55f,0.6f).normalized; go2.transform.position=c+dir*d; go2.transform.LookAt(c);
        int W=1600,H=900; var rt=RenderTexture.GetTemporary(W,H,24); cam.targetTexture=rt; cam.Render(); cam.Render(); RenderTexture.active=rt;
        var tx=new Texture2D(W,H,TextureFormat.RGB24,false); tx.ReadPixels(new Rect(0,0,W,H),0,0); tx.Apply();
        var nome=g.name+"_LOD"+i+"_"+d.ToString("F0")+"m"; System.IO.File.WriteAllBytes(D+nome+".png",tx.EncodeToPNG());
        // recorte ampliado: a planta ocupa a altura projetada; recorta 3x a altura e amplia
        var sp=cam.WorldToScreenPoint(c); float hpx=size/(2f*d*Mathf.Tan(fov*0.5f*Mathf.Deg2Rad))*H; int r=Mathf.Clamp((int)(hpx*0.9f),24,H/2);
        int x0=Mathf.Clamp((int)sp.x-r,0,W-2*r), y0=Mathf.Clamp((int)sp.y-r,0,H-2*r); var cr=new Texture2D(2*r,2*r,TextureFormat.RGB24,false); cr.SetPixels(tx.GetPixels(x0,y0,2*r,2*r)); cr.Apply();
        System.IO.File.WriteAllBytes(D+nome+"_recorte.png",cr.EncodeToPNG());
        s.AppendLine(nome+" faixa "+dini.ToString("F1")+"-"+dfim.ToString("F1")+" m altura na tela "+hpx.ToString("F0")+" px de "+H);
        RenderTexture.active=null; cam.targetTexture=null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(cr); }
    } } finally { foreach (var lg in forcados) lg.ForceLOD(-1); Object.DestroyImmediate(go2); }
    s.AppendLine("cena suja="+UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().isDirty);
    return s.ToString(); } }
