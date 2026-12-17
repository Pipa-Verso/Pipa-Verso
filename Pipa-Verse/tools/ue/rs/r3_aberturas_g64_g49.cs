// R3 20/10/2026 — aberturas enterradas na alvenaria da G64 e da G49 (invisíveis de fora).
// G49: a unidade de cima (corpo fc7446, piso 9,00) não tinha porta visível; a Porta_06 estava 25 cm dentro do corpo 1f74e9, de frente para um vão
//      de 9 cm. Vai para a face -z do corpo fc7446 (z medido por raio), centrada no trecho livre, pé no piso do terraço (medido por raio).
//      A janela instanciada na face +z do fc7446 (de frente para o mesmo vão de 9 cm) é invisível: sai junto com a guarnição dela.
// G64: porta 11 e 2 janelas estão 28–42 cm atrás da face z -20,00 do corpo da frente; trazê-las para a face as empilharia sobre a porta/janelas
//      visíveis que já existem ali (sobreposição medida abaixo). A casa já tem portas visíveis (12 e 10, raio direto de fora): as 3 peças
//      escondidas são duplicatas e saem (cópia dos .bytes em R3/antes). Uma chamada; salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic; using System.IO;
public static class Script {
  const string R3="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/";
  static float Raio(Vector3 o, Vector3 d, float L, string prefixo){ foreach(var h in Physics.RaycastAll(o,d,L).OrderBy(x=>x.distance)) if(h.collider.name.StartsWith(prefixo)) return h.distance; return float.NaN; }
  public static string Run(){
    if(EditorApplication.isPlaying||EditorApplication.isCompiling) return "ERRO Play"; Physics.SyncTransforms(); var sb=new StringBuilder();
    var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila"); var casas=vila.transform.Find("Vila_Casas"); var guarn=vila.transform.Find("Vila_Guarnicoes");
    // ---- G49: porta 06 para a face -z do fc7446
    var porta=casas.Find("Casa_G49_Porta_06"); var corpo=casas.Find("Casa_G49_Paredes_fc7446").GetComponent<Renderer>().bounds;
    float cx=corpo.center.x; var o=new Vector3(cx,10.0f,corpo.min.z-1.0f); float d=Raio(o,Vector3.forward,2f,"Casa_G49_Paredes_fc7446"); if(float.IsNaN(d)) return "ERRO: face -z do fc7446 não medida";
    float zFace=o.z+d; var fora=new Vector3(cx,11.5f,zFace-0.6f); var hc=Physics.RaycastAll(fora,Vector3.down,4f).OrderBy(x=>x.distance).FirstOrDefault(); if(!hc.collider) return "ERRO: piso do terraço não medido";
    float piso=hc.point.y; var livre=Physics.OverlapBox(new Vector3(cx,piso+1.1f,zFace-0.45f),new Vector3(0.65f,1.0f,0.4f)).Where(c=>!c.name.StartsWith("Casa_G49_Paredes")).Select(c=>c.name).ToArray();
    if(livre.Length>0) return "ERRO: frente da porta ocupada por "+string.Join(",",livre);
    var antes=porta.position; porta.position=new Vector3(cx,piso,zFace+0.01f); porta.rotation=Quaternion.Euler(0,0,0);
    sb.AppendLine($"G49 Porta_06: {antes:F2} -> {porta.position:F2} (face -z do corpo fc7446 em z={zFace:F3}, piso do terraço {piso:F3} em {hc.collider.name}, frente livre)");
    foreach(var t in guarn.Cast<Transform>().Where(t=>t.name.StartsWith("Guarnicao_G49_porta")&&Vector3.Distance(t.position,antes)<1.5f).ToList()){ Object.DestroyImmediate(t.gameObject); }
    // ---- janelas/portas instanciadas escondidas (G49 vão de 9 cm; G64 atrás da face -20,00)
    var esconder=new List<(Vector3 c,string m)>(); int nInst=0;
    foreach(var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.GetType().Name=="AberturasInstanciadas")){
      var so=new SerializedObject(comp); var pp=so.FindProperty("Pecas"); var dados=so.FindProperty("Dados").objectReferenceValue as TextAsset; if(!dados) continue; var ap=AssetDatabase.GetAssetPath(dados); var b=dados.bytes;
      var bk=R3+"antes/"+Path.GetFileNameWithoutExtension(ap)+"_antes_g64_g49.bytes"; if(!File.Exists(bk)) File.WriteAllBytes(bk,b);
      var outB=new List<byte>(); int p=0; bool mud=false;
      for(int q=0;q<pp.arraySize&&p<b.Length;q++){ var m=pp.GetArrayElementAtIndex(q).FindPropertyRelative("Perto").objectReferenceValue as Mesh; int n=System.BitConverter.ToInt32(b,p); p+=4; var keep=new List<byte[]>();
        for(int i=0;i<n;i++){ var reg=new byte[64]; System.Array.Copy(b,p,reg,0,64); var M=new Matrix4x4(); for(int k=0;k<16;k++) M[k/4,k%4]=System.BitConverter.ToSingle(b,p+k*4); p+=64; bool tira=false;
          if(m && (m.name.StartsWith("AbGLB_janela")||m.name.StartsWith("AbGLB_porta"))){ var c=M.MultiplyPoint3x4(m.bounds.center);
            float frenteZ=-1e9f; for(int k=0;k<8;k++){ var cn=m.bounds.center+Vector3.Scale(m.bounds.extents,new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1)); frenteZ=Mathf.Max(frenteZ,M.MultiplyPoint3x4(cn).z); }
            if(c.x>2f&&c.x<10f&&c.y>6f&&c.y<11.6f&&c.z<-20.05f&&c.z>-20.6f&&frenteZ<-20.0f) tira=true;   // G64: inteira atrás da face -20,00
            if(c.x>-38.8f&&c.x<-32.8f&&c.y>9f&&c.y<11.8f&&c.z>-46.40f&&c.z<-46.20f) tira=true;               // G49: no vão de 9 cm entre os corpos
            if(tira){ esconder.Add((c,m.name)); nInst++; mud=true; continue; } }
          keep.Add(reg); }
        outB.AddRange(System.BitConverter.GetBytes(keep.Count)); foreach(var r in keep) outB.AddRange(r); }
      if(mud){ File.WriteAllBytes(ap,outB.ToArray()); AssetDatabase.ImportAsset(ap,ImportAssetOptions.ForceSynchronousImport); comp.GetType().GetMethod("Carregar").Invoke(comp,null); } }
    foreach(var e in esconder){ sb.AppendLine($"  instância escondida removida: {e.m} em {e.c:F2}");
      foreach(var t in guarn.Cast<Transform>().Where(t=>Vector3.Distance(new Vector3(t.position.x,0,t.position.z),new Vector3(e.c.x,0,e.c.z))<0.35f && Mathf.Abs(t.position.y-e.c.y)<1.5f).ToList()){ sb.AppendLine("    e a guarnição "+t.name+" "+t.position.ToString("F2")); Object.DestroyImmediate(t.gameObject); } }
    // G64 porta 11 (objeto da cena) atrás da face -20,00 e sobreposta à janela visível em x 7,33: sai
    var p11=casas.Find("Casa_G64_Porta_11"); if(p11){ var bb=p11.GetComponent<Renderer>().bounds; sb.AppendLine($"G64 Porta_11 {bb.min:F2}..{bb.max:F2} (atrás da face -20,00; trazida à face cobriria 35 cm da janela visível de x 7,33) -> removida"); Object.DestroyImmediate(p11.gameObject); }
    var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
    return $"instâncias escondidas removidas={nInst}\n"+sb;
  }
}
