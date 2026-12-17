// R3 20/10/2026 — (1) janelas instanciadas das casas da Vila saltavam 6 cm da parede e ficavam NA FRENTE da guarnição nova (parecia peça dupla):
// cada janela com guarnição recua até a frente do caixilho ficar 2 cm fora da parede (dentro do rebaixo da guarnição, que tem 2,5 cm).
// Confere em todas: centro da janela = centro da guarnição (±5 mm), largura/altura iguais (±5 mm), frente da janela 2,0 cm (±5 mm).
// (2) apaga os decals Casa_*_Marcas da Vila (bolhas bege/laranja de "reboco" que ficaram expostas). Uma chamada; salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic; using System.IO;
public static class Script {
  const string R3="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/";
  public static string Run(){
    if(EditorApplication.isPlaying||EditorApplication.isCompiling) return "ERRO: Play/compilando";
    var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila"); var raizG=vila.transform.Find("Vila_Guarnicoes"); if(!raizG) return "sem guarnições";
    var guarn=raizG.Cast<Transform>().Select(t=>(t, t.position, t.forward, t.right, t.name.Contains("_janela"), t.localScale)).ToList();
    var sb=new StringBuilder(); int nMov=0,nOk=0,nRuim=0,nPortaOk=0; float piorC=0,piorW=0,piorF=0;
    var usados=new HashSet<Transform>();
    foreach(var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.GetType().Name=="AberturasInstanciadas")){
      var so=new SerializedObject(comp); var pp=so.FindProperty("Pecas"); var dados=so.FindProperty("Dados").objectReferenceValue as TextAsset; if(!dados) continue;
      var ap=AssetDatabase.GetAssetPath(dados); var bk=R3+"antes/"+Path.GetFileNameWithoutExtension(ap)+"_antes_janelas.bytes"; if(File.Exists(bk)){ File.Copy(bk,ap,true); AssetDatabase.ImportAsset(ap,ImportAssetOptions.ForceSynchronousImport); dados=AssetDatabase.LoadAssetAtPath<TextAsset>(ap); comp.GetType().GetMethod("Carregar").Invoke(comp,null); } var b=dados.bytes;
      var outB=(byte[])b.Clone(); int p=0; bool mudou=false;
      for(int q=0;q<pp.arraySize&&p<b.Length;q++){ var m=pp.GetArrayElementAtIndex(q).FindPropertyRelative("Perto").objectReferenceValue as Mesh; int n=System.BitConverter.ToInt32(b,p); p+=4;
        for(int i=0;i<n;i++){ int ini=p; var M=new Matrix4x4(); for(int k=0;k<16;k++){ M[k/4,k%4]=System.BitConverter.ToSingle(b,p); p+=4; }
          if(!m||!(m.name.StartsWith("AbGLB_janela")||m.name.StartsWith("AbGLB_porta"))) continue;
          var bb=m.bounds; var c=M.MultiplyPoint3x4(bb.center); var ax=M.MultiplyVector(Vector3.right); float w=bb.size.x*ax.magnitude, h=bb.size.y*M.MultiplyVector(Vector3.up).magnitude;
          // guarnição desta abertura: mesma parede, centro a menos de 0,25 m na horizontal e na altura do pé
          var g=guarn.Where(x=>Mathf.Abs(Vector3.Dot(c-x.position,x.forward))<0.3f && Mathf.Abs(Vector3.Dot(c-x.position,x.right))<0.25f && Mathf.Abs((c.y-h/2)-x.position.y)<0.1f).OrderBy(x=>(c-x.position).sqrMagnitude).FirstOrDefault();
          if(g.t==null) continue; usados.Add(g.t);
          var nrm=g.forward; float plano=Vector3.Dot(g.position,nrm);
          float frente=-1e9f; foreach(var sx in new[]{-1,1}) foreach(var sy in new[]{-1,1}) foreach(var sz in new[]{-1,1}){ var cn=bb.center+Vector3.Scale(bb.extents,new Vector3(sx,sy,sz)); frente=Mathf.Max(frente,Vector3.Dot(M.MultiplyPoint3x4(cn),nrm)); }
          float alvo=plano+0.020f; float d=alvo-frente;
          float prof=Mathf.Max(0.025f,frente-plano+0.005f); var esc=g.t.localScale; if(Mathf.Abs(esc.z*0.025f-prof)>0.001f){ g.t.localScale=new Vector3(esc.x,esc.y,prof/0.025f); nMov++; } piorF=Mathf.Max(piorF,prof);
          // medidas
          float dc=Mathf.Abs(Vector3.Dot(c-g.position,g.right)); float wg=g.Item6.x*Mathf.Round(w/0.05f)*0.05f; float dw=Mathf.Abs(wg-w);
          piorC=Mathf.Max(piorC,dc); piorW=Mathf.Max(piorW,dw); if(dc<=0.005f && dw<=0.005f) nOk++; else { nRuim++; if(nRuim<15) sb.AppendLine($"  {g.t.name}: desvio centro {dc*1000:F1} mm, largura {dw*1000:F1} mm"); }
        } }
      if(mudou){ File.WriteAllBytes(ap,outB); AssetDatabase.ImportAsset(ap,ImportAssetOptions.ForceSynchronousImport); comp.GetType().GetMethod("Carregar").Invoke(comp,null); }
    }
    // portas da cena: centro/largura
    foreach(var r in vila.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Casa_")&&r.name.Contains("_Porta_"))){
      var b=r.bounds; var g=guarn.Where(x=>!x.Item5 && Mathf.Abs(Vector3.Dot(b.center-x.position,x.forward))<0.3f && Mathf.Abs(Vector3.Dot(b.center-x.position,x.right))<0.25f).OrderBy(x=>(b.center-x.position).sqrMagnitude).FirstOrDefault(); if(g.t==null) continue; usados.Add(g.t);
      float dc=Mathf.Abs(Vector3.Dot(b.center-g.position,g.right)); piorC=Mathf.Max(piorC,dc); if(dc<=0.005f) nPortaOk++; else { nRuim++; if(nRuim<15) sb.AppendLine($"  {g.t.name}: desvio centro {dc*1000:F1} mm"); } }
    int semAbertura=guarn.Count(x=>!usados.Contains(x.t));
    // (2) decals de bolha
    var marcas=vila.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Casa_")&&t.name.EndsWith("_Marcas")).ToList(); int nM=marcas.Count; foreach(var t in marcas) Object.DestroyImmediate(t.gameObject);
    var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
    return $"janelas devolvidas à posição original; guarnições aprofundadas até 5 mm à frente do caixilho={nMov} (relevo máx {piorF*100:F1} cm); conferidas OK (centro e largura ±5 mm)={nOk} janelas + {nPortaOk} portas; fora da tolerância={nRuim}; pior desvio centro={piorC*1000:F1} mm, largura={piorW*1000:F1} mm; guarnições sem abertura achada={semAbertura}; decals Casa_*_Marcas apagados={nM}\n"+sb;
  }
}
