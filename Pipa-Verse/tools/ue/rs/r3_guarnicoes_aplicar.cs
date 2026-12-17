// R3 20/10/2026 — troca as MOLDURAS DE PEDRA em volta de portas e janelas das casas da Vila por GUARNIÇÕES DE MADEIRA 3D
// (perfil com rebaixo e chanfro, juntas a 45°, verga, peitoril com pingadeira nas janelas), na MESMA cor da porta/janela
// (cor média da textura x cor do material de cada uma), módulos instanciados por tamanho (R3/guarnicoes/*.bin, Blender), LOD 25/60/400 m.
// Apaga as molduras de pedra encostadas na abertura (malha nova do Casa_*_Pedras em SemPlacasPedra; a original fica no projeto).
// ARG: lista de casas separadas por vírgula (ex. G125,G126,G130) ou "todas". Uma chamada; salva a cena no fim. Sem Play.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using Newtonsoft.Json.Linq;
public static class Script {
  const string R3="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/";
  const string A="Assets/PipaVerse/Cenario/FrentesPedra";
  class Ab { public string tipo, mat; public Color cor; public Vector3 c, u; public float w, h; public Vector3[] cantos; public string casaNome; }
  class Ilha { public Bounds b; public List<int> tris=new List<int>(); }
  static List<Ilha> Ilhas(MeshRenderer r, out Vector3[] w, out int[] t){
    var m=r.GetComponent<MeshFilter>().sharedMesh; var v=m.vertices; w=v.Select(x=>r.transform.TransformPoint(x)).ToArray(); t=m.triangles; var W=w;
    var key=new Dictionary<Vector3Int,int>(); var id=new int[v.Length]; for(int i=0;i<v.Length;i++){ var k=Vector3Int.RoundToInt(W[i]*1000); if(!key.TryGetValue(k,out var q)){q=key.Count;key[k]=q;} id[i]=q; }
    var pai=Enumerable.Range(0,key.Count).ToArray(); int Ac(int x){ while(pai[x]!=x){pai[x]=pai[pai[x]];x=pai[x];} return x; }
    for(int i=0;i<t.Length;i+=3){ int a=Ac(id[t[i]]); pai[Ac(id[t[i+1]])]=a; pai[Ac(id[t[i+2]])]=Ac(a); }
    var g=new Dictionary<int,Ilha>(); for(int i=0;i<t.Length;i+=3){ int r0=Ac(id[t[i]]); if(!g.TryGetValue(r0,out var il)){ il=new Ilha{b=new Bounds(W[t[i]],Vector3.zero)}; g[r0]=il; } il.tris.Add(i); for(int k=0;k<3;k++) il.b.Encapsulate(W[t[i+k]]); }
    return g.Values.ToList();
  }
  static Texture2D Tex(string nome, bool normal, bool linear, int max){
    var p=A+"/Texturas/"+nome; AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport); var ti=(TextureImporter)AssetImporter.GetAtPath(p);
    ti.maxTextureSize=max; ti.textureCompression=TextureImporterCompression.Compressed; ti.mipmapEnabled=true; if(normal) ti.textureType=TextureImporterType.NormalMap; else if(linear) ti.sRGBTexture=false; ti.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
  }
  static Color MediaTextura(Texture t){
    if(t==null) return Color.white; var p=AssetDatabase.GetAssetPath(t); var cam=Path.GetFullPath(p); if(!File.Exists(cam)) return Color.white;
    var tx=new Texture2D(2,2); tx.LoadImage(File.ReadAllBytes(cam)); var px=tx.GetPixels32(); double r=0,g=0,b=0; int n=0;
    for(int i=0;i<px.Length;i+=Mathf.Max(1,px.Length/20000)){ r+=px[i].r; g+=px[i].g; b+=px[i].b; n++; } Object.DestroyImmediate(tx);
    return new Color((float)(r/n/255),(float)(g/n/255),(float)(b/n/255));
  }
  public static string Run(){
    var arg="@ARG@"; if(arg.StartsWith("@")) return "falta ARG";
    if(EditorApplication.isPlaying||EditorApplication.isCompiling) return "ERRO: Play/compilando";
    var alvo=arg=="todas"?null:new HashSet<string>(arg.Split(','));
    Physics.SyncTransforms(); var sb=new StringBuilder();
    var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila"); var rs=vila.GetComponentsInChildren<MeshRenderer>();
    var pedras=rs.Where(r=>r.name.StartsWith("Casa_")&&r.name.EndsWith("_Pedras")&&r.GetComponent<MeshFilter>().sharedMesh.isReadable).ToList();
    var paredes=rs.Where(r=>r.name.StartsWith("Casa_")&&(r.name.Contains("_Paredes")||r.name.EndsWith("_Tijolo"))).ToList();
    // aberturas
    var abs=new List<Ab>(); var corPorMat=new Dictionary<string,Color>();
    Color Cor(Material m){ if(!m) return Color.gray; if(corPorMat.TryGetValue(m.name,out var c)) return c; var bc=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):(m.HasProperty("_Color")?m.color:Color.white);
      var tx=m.HasProperty("_BaseMap")?m.GetTexture("_BaseMap"):(m.HasProperty("_MainTex")?m.mainTexture:null); var mt=MediaTextura(tx); c=new Color(bc.r*mt.r,bc.g*mt.g,bc.b*mt.b); corPorMat[m.name]=c; return c; }
    foreach(var r in rs.Where(r=>r.name.StartsWith("Casa_")&&r.name.Contains("_Porta_"))){ var b=r.bounds; var mats=r.sharedMaterials; var mat=mats.FirstOrDefault(m=>m&&m.name.ToLower().Contains("wood"))??mats[0];
      bool fx=b.size.x<b.size.z; abs.Add(new Ab{tipo="porta",mat=mat.name,cor=Cor(mat),c=b.center,w=fx?b.size.z:b.size.x,h=b.size.y,u=fx?Vector3.forward:Vector3.right,cantos=new[]{b.min,b.max},casaNome=r.name.Split('_')[1]}); }
    foreach(var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.GetType().Name=="AberturasInstanciadas")){
      var so=new SerializedObject(comp); var pp=so.FindProperty("Pecas"); var dados=so.FindProperty("Dados").objectReferenceValue as TextAsset; if(!dados) continue; var bt=dados.bytes; int p=0;
      for(int q=0;q<pp.arraySize&&p<bt.Length;q++){ var e=pp.GetArrayElementAtIndex(q); var m=e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; int n=System.BitConverter.ToInt32(bt,p); p+=4;
        var mm=e.FindPropertyRelative("Materiais"); Material mat=null; { var soma=new Dictionary<Material,int>(); for(int k=0;k<mm.arraySize&&m&&k<m.subMeshCount;k++){ var mk=mm.GetArrayElementAtIndex(k).objectReferenceValue as Material; if(!mk||mk.renderQueue>=3000||mk.name.ToLower().Contains("vidro")||mk.name.ToLower().Contains("glass")) continue; soma[mk]=(soma.TryGetValue(mk,out var q0)?q0:0)+(int)m.GetIndexCount(k); }
          if(soma.Count>0) mat=soma.OrderByDescending(kv=>kv.Value).First().Key; }  // cor = material que cobre mais área da janela/porta (o caixilho)
        for(int i=0;i<n;i++){ var M=new Matrix4x4(); for(int k=0;k<16;k++){ M[k/4,k%4]=System.BitConverter.ToSingle(bt,p); p+=4; }
          if(!m||!(m.name.StartsWith("AbGLB_janela")||m.name.StartsWith("AbGLB_porta"))) continue; var bb=m.bounds; var ax=M.MultiplyVector(Vector3.right); var ay=M.MultiplyVector(Vector3.up);
          abs.Add(new Ab{tipo=m.name.StartsWith("AbGLB_janela")?"janela":"porta",mat=mat?mat.name:"-",cor=Cor(mat),c=M.MultiplyPoint3x4(bb.center),w=bb.size.x*ax.magnitude,h=bb.size.y*ay.magnitude,u=new Vector3(ax.x,0,ax.z).normalized,cantos=Enumerable.Range(0,8).Select(k=>M.MultiplyPoint3x4(bb.center+Vector3.Scale(bb.extents,new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1)))).ToArray()}); } } }
    // módulos e materiais
    if(!AssetDatabase.IsValidFolder(A+"/Guarnicoes")) AssetDatabase.CreateFolder(A,"Guarnicoes");
    var info=JObject.Parse(File.ReadAllText(R3+"guarnicoes/guarnicoes_prof.json")); var MOD=new Dictionary<string,Mesh[]>();
    foreach(var pr in info.Properties()){ var nome=pr.Name; var arq=A+"/Guarnicoes/"+nome+".asset"; var exist=AssetDatabase.LoadAllAssetsAtPath(arq).OfType<Mesh>().ToDictionary(x=>x.name,x=>x);
      var ms=new Mesh[3];
      if(exist.Count==3 && exist.Values.All(x=>x!=null)){ for(int l=0;l<3;l++) ms[l]=exist.TryGetValue($"{nome}_LOD{l}",out var e0)?e0:exist[nome]; MOD[nome]=ms; continue; }
      using(var br=new BinaryReader(File.OpenRead(R3+"guarnicoes/"+nome+".bin"))){ br.ReadBytes(4);
        for(int l=0;l<3;l++){ br.ReadInt32(); br.ReadInt32(); int nv=br.ReadInt32(), nt=br.ReadInt32(); var V=new List<Vector3>(); var N=new List<Vector3>(); var U=new List<Vector2>(); var mapa=new int[nv]; var solda=new Dictionary<(int,int,int,int,int,int,int,int),int>();
          for(int i=0;i<nv;i++){ var v=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); var nn=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); var u=new Vector2(br.ReadSingle(),br.ReadSingle());
            var key=(Mathf.RoundToInt(v.x*5000),Mathf.RoundToInt(v.y*5000),Mathf.RoundToInt(v.z*5000),Mathf.RoundToInt(nn.x*500),Mathf.RoundToInt(nn.y*500),Mathf.RoundToInt(nn.z*500),Mathf.RoundToInt(u.x*20000),Mathf.RoundToInt(u.y*20000));
            if(!solda.TryGetValue(key,out var id)){ id=V.Count; solda[key]=id; V.Add(v); N.Add(nn); U.Add(u);} mapa[i]=id; }
          var T=new int[nt*3]; for(int i=0;i<T.Length;i++) T[i]=mapa[br.ReadInt32()];
          Mesh ex=null; if(!exist.TryGetValue($"{nome}_LOD{l}",out ex) && l==0) exist.TryGetValue(nome,out ex); var mesh=ex??new Mesh{name=$"{nome}_LOD{l}"}; mesh.Clear(); mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetUVs(0,U); mesh.triangles=T; mesh.RecalculateBounds(); mesh.RecalculateTangents();
          if(ex==null){ if(l==0) AssetDatabase.CreateAsset(mesh,arq); else AssetDatabase.AddObjectToAsset(mesh,arq); } else EditorUtility.SetDirty(mesh); ms[l]=mesh; } }
      MOD[nome]=ms; }
    var cor=Tex("r3_madeira_cor.jpg",false,false,1024); var nor=Tex("r3_madeira_normal.jpg",true,true,1024); var mg=Tex("r3_madeira_mg.png",false,true,1024);
    var matsM=new Dictionary<string,Material>();
    Material MatMadeira(Color alvoCor){ var key=$"{alvoCor.r:F2}_{alvoCor.g:F2}_{alvoCor.b:F2}"; if(matsM.TryGetValue(key,out var mm)) return mm;
      var p=A+"/R3_Madeira_"+key.Replace(",","").Replace(".","")+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(p); if(!m){ m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,p); }
      m.SetTexture("_BaseMap",cor); var k=0.784f; m.SetColor("_BaseColor",new Color(Mathf.Min(1.3f,alvoCor.r/k),Mathf.Min(1.3f,alvoCor.g/k),Mathf.Min(1.3f,alvoCor.b/k)));  // textura neutra tem média 0,784: cor final = cor da porta/janela
      m.SetTexture("_BumpMap",nor); m.EnableKeyword("_NORMALMAP"); m.SetTexture("_MetallicGlossMap",mg); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness",1f); m.SetTextureScale("_BaseMap",new Vector2(1.5f,1.5f)); m.enableInstancing=true; EditorUtility.SetDirty(m); matsM[key]=m; return m; }
    float fov=Camera.main?Camera.main.fieldOfView:60f, bias=QualitySettings.lodBias;
    var raizG=vila.transform.Find("Vila_Guarnicoes"); if(!raizG){ raizG=new GameObject("Vila_Guarnicoes").transform; raizG.SetParent(vila.transform,false); }
    if(alvo!=null) foreach(var t in raizG.Cast<Transform>().Where(t=>alvo.Contains(t.name.Split('_')[1])).ToList()) Object.DestroyImmediate(t.gameObject);   // refaz as casas pedidas
    var feitas=new HashSet<string>(raizG.Cast<Transform>().Select(t=>t.name.Split('_')[1]));
    int nG=0,nIl=0,nSemPlano=0,nCasas=0; var ilhasCache=new Dictionary<MeshRenderer,(List<Ilha>,Vector3[],int[])>(); var tirar=new Dictionary<MeshRenderer,HashSet<int>>();
    try{
      foreach(var ab in abs){
        var area=new Bounds(ab.c,new Vector3(ab.w+0.7f,ab.h+0.7f,ab.w+0.7f)); var pr=pedras.FirstOrDefault(r=>r.bounds.Intersects(area)); if(!pr && ab.casaNome!=null) pr=pedras.FirstOrDefault(r=>r.name=="Casa_"+ab.casaNome+"_Pedras"); if(!pr) continue;
        var casa=pr.name.Substring(5,pr.name.Length-12); if(alvo!=null && !alvo.Contains(casa)) continue; if(feitas.Contains(casa)) continue;
        var corpoL=paredes.Where(x=>x.name.StartsWith("Casa_"+casa+"_")).ToList(); if(corpoL.Count==0) continue; var corpo=corpoL[0].bounds; foreach(var x in corpoL) corpo.Encapsulate(x.bounds);
        var nrm=Vector3.Cross(ab.u,Vector3.up).normalized; if(Vector3.Dot(nrm,ab.c-corpo.center)<0) nrm=-nrm; var u=Vector3.Cross(Vector3.up,nrm).normalized;
        float plano=float.NaN; foreach(var lado in new[]{-1f,1f}) foreach(var dy in new[]{0.3f,0.6f}){ var o=ab.c+u*lado*(ab.w/2+0.14f)+Vector3.up*(dy-ab.h/2+ab.h*0.3f)+nrm*0.8f;
          foreach(var hh in Physics.RaycastAll(o,-nrm,1.6f).OrderBy(x=>x.distance)){ var nn=hh.collider.name; if(nn.StartsWith("Casa_"+casa+"_Paredes")||nn.StartsWith("Casa_"+casa+"_Tijolo")){ float d=Vector3.Dot(hh.point,nrm); if(float.IsNaN(plano)||d>plano) plano=d; break; } } }
        if(float.IsNaN(plano)){ nSemPlano++; continue; }
        if(Mathf.Abs(Vector3.Dot(ab.c,nrm)-plano)>0.3f){   // parede recuada/varanda: mede a face real a partir da própria abertura, para trás
          float p2=float.NaN; string quem="";
          foreach(var lado in new[]{-1f,1f}) foreach(var dy in new[]{0.25f,0.5f,0.75f}){ var o=ab.c+u*lado*(ab.w/2+0.12f)+Vector3.up*(ab.h*(dy-0.5f))+nrm*0.25f;
            foreach(var hh in Physics.RaycastAll(o,-nrm,0.7f).OrderBy(x=>x.distance)){ var nn=hh.collider.name; if(nn.Contains("Guarnicao")||nn.StartsWith("Box")||nn.Contains("Planta")||nn.Contains("_Porta_")||nn.Contains("Escada")||nn.EndsWith("_Pedras")) continue; if(Vector3.Dot(hh.normal,nrm)<0.7f) continue;
              float d=Vector3.Dot(hh.point,nrm); if(float.IsNaN(p2)||d>p2){ p2=d; quem=nn; } break; } }
          if(!float.IsNaN(p2) && Mathf.Abs(Vector3.Dot(ab.c,nrm)-p2)<=0.15f){ sb.AppendLine($"  {casa} {ab.tipo}: parede real medida pela abertura em {quem} (a {Mathf.Abs(Vector3.Dot(ab.c,nrm)-p2)*100:F1} cm do centro)"); plano=p2; }
        }
        if(Mathf.Abs(Vector3.Dot(ab.c,nrm)-plano)>0.3f){ nSemPlano++; sb.AppendLine($"  {casa} {ab.tipo}: parede medida a {Mathf.Abs(Vector3.Dot(ab.c,nrm)-plano):F2} m da abertura -> sem guarnição"); continue; }
        // molduras de pedra desta abertura
        if(!ilhasCache.ContainsKey(pr)){ var il=Ilhas(pr,out var w,out var t); ilhasCache[pr]=(il,w,t); tirar[pr]=new HashSet<int>(); }
        var rect=new Bounds(ab.c,Vector3.zero); rect.Encapsulate(ab.c+u*(ab.w/2+0.35f)+Vector3.up*(ab.h/2+0.35f)); rect.Encapsulate(ab.c-u*(ab.w/2+0.35f)-Vector3.up*(ab.h/2+0.35f)); rect.Expand(new Vector3(0.25f,0,0.25f));
        foreach(var il in ilhasCache[pr].Item1){ float comp=Mathf.Abs(Vector3.Dot(il.b.size,new Vector3(Mathf.Abs(u.x),0,Mathf.Abs(u.z))));
          if(rect.Intersects(il.b) && Mathf.Abs(Vector3.Dot(il.b.center,nrm)-plano)<0.25f && il.b.size.y<ab.h+0.8f && comp<ab.w+0.8f){ foreach(var i in il.tris) tirar[pr].Add(i); nIl++; } }
        // guarnição
        float wq=Mathf.Round(ab.w/0.05f)*0.05f, hq=Mathf.Round(ab.h/0.05f)*0.05f; var baseN=$"guarn_{ab.tipo}_{Mathf.RoundToInt(wq*100)}x{Mathf.RoundToInt(hq*100)}";
        float D=0.025f; if(ab.tipo=="janela"){ float fr=ab.cantos.Max(x=>Vector3.Dot(x,nrm)); D=Mathf.Max(0.025f,Mathf.Round((fr-plano+0.005f)*200f)/200f); }
        var cand=MOD.Keys.Where(k=>k.StartsWith(baseN+"_p")).OrderBy(k=>Mathf.Abs(int.Parse(k.Substring(k.LastIndexOf("_p")+2))/1000f-D)).ToList();
        if(cand.Count==0){ sb.AppendLine("  sem módulo "+baseN); continue; } var nome=cand[0];
        var P=ab.c-Vector3.up*(ab.h/2); P+=nrm*(plano-Vector3.Dot(P,nrm));
        var go=new GameObject($"Guarnicao_{casa}_{ab.tipo}"); go.transform.SetParent(raizG,false); go.transform.position=P; go.transform.rotation=Quaternion.LookRotation(nrm,Vector3.up); go.transform.localScale=new Vector3(ab.w/wq,ab.h/hq,1);  // profundidade já no módulo (_pNNN)
        var mat=MatMadeira(ab.cor); var rr=new Renderer[3];
        for(int l=0;l<3;l++){ var c=new GameObject("LOD"+l); c.transform.SetParent(go.transform,false); c.AddComponent<MeshFilter>().sharedMesh=MOD[nome][l]; var mr=c.AddComponent<MeshRenderer>(); mr.sharedMaterial=mat; if(l==2) mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
          GameObjectUtility.SetStaticEditorFlags(c,StaticEditorFlags.OccludeeStatic|StaticEditorFlags.ReflectionProbeStatic); rr[l]=mr; }
        var lg=go.AddComponent<LODGroup>(); float size=Mathf.Max(ab.w,ab.h)+0.3f; float k=size*bias/(2f*Mathf.Tan(fov*0.5f*Mathf.Deg2Rad)); lg.SetLODs(new[]{ new LOD(k/25f,new[]{rr[0]}), new LOD(k/60f,new[]{rr[1]}), new LOD(k/400f,new[]{rr[2]}) }); lg.RecalculateBounds();
        nG++;
      }
      // malhas de pedra sem as molduras
      foreach(var kv in tirar){ if(kv.Value.Count==0) continue; var r=kv.Key; var mf=r.GetComponent<MeshFilter>(); var m=mf.sharedMesh; var t=ilhasCache[r].Item3;
        var nl=new List<int>(); for(int i=0;i<t.Length;i+=3) if(!kv.Value.Contains(i)){ nl.Add(t[i]); nl.Add(t[i+1]); nl.Add(t[i+2]); }
        var nm=Object.Instantiate(m); nm.name=m.name.Replace("_semPlacas","")+"_semMolduras"; nm.SetTriangles(nl,0,false); nm.RecalculateBounds();
        var arq=AssetDatabase.GenerateUniqueAssetPath($"Assets/PipaVerse/Cenario/ReeloCity/SemPlacasPedra/{r.name}_semMolduras.asset"); AssetDatabase.CreateAsset(nm,arq);
        var mc=r.GetComponent<MeshCollider>(); if(mc && mc.sharedMesh==m) mc.sharedMesh=nm; mf.sharedMesh=nm; nCasas++; }
    } catch(System.Exception ex){ var s0=EditorSceneManager.GetActiveScene(); EditorSceneManager.OpenScene(s0.path,OpenSceneMode.Single); return "ERRO (cena recarregada, nada salvo): "+ex; }
    AssetDatabase.SaveAssets(); var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
    return $"OK ({arg}): guarnições={nG}, molduras de pedra apagadas={nIl} em {nCasas} casas, sem plano de parede={nSemPlano}; cores: {string.Join(" ; ",corPorMat.Select(kv=>kv.Key+"="+kv.Value.ToString("F3")))}; materiais de madeira={matsM.Count}\n"+sb;
  }
}
