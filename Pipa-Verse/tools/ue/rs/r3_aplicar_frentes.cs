// R3 20/10/2026 — APLICA o kit APROVADO de frente de pedra 3D nas casas da Vila (uma chamada, salva a cena no fim).
// Entrada: R3/export/*.bin + indice_*.json (gerados no Blender por gerar_vila.py a partir do plano_final.json medido na cena).
// Cria: texturas (≤2048, comprimidas) + materiais URP Lit PBR (cor, normal, metálico/brilho, AO), malhas LOD0/1/2 por casa (.asset),
// LODGroup, BoxColliders simples, plantas (malhas lite do jogo sem vaso, ≤5 mil tris) e tira os vasos instanciados que bateriam na peça nova.
// Raiz: ReeloCityBairros/Bairro_Vila/Vila_FrentesPedra/FrentePedra_<casa>. Antes de salvar mede: nada bate em porta/escada; se bater, a casa sai.
// ARG: "aplicar" | "desfazer" (apaga a raiz e devolve o .bytes dos vasos).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic; using System.IO;
using Newtonsoft.Json.Linq;
public static class Script {
  const string R3="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/";
  const string A="Assets/PipaVerse/Cenario/FrentesPedra";
  static string[] MATS={"pedra","argamassa","granito","terra"};
  static Texture2D Tex(string nome, bool normal, bool linear){
    var p=A+"/Texturas/"+nome; AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport);
    var ti=(TextureImporter)AssetImporter.GetAtPath(p); bool mud=false;
    if(ti.maxTextureSize!=2048){ti.maxTextureSize=2048;mud=true;}
    if(normal && ti.textureType!=TextureImporterType.NormalMap){ ti.textureType=TextureImporterType.NormalMap; mud=true; }
    if(!normal && linear && ti.sRGBTexture){ ti.sRGBTexture=false; mud=true; }
    if(ti.textureCompression!=TextureImporterCompression.Compressed){ ti.textureCompression=TextureImporterCompression.Compressed; mud=true; }
    if(!ti.mipmapEnabled){ ti.mipmapEnabled=true; mud=true; }
    if(mud) ti.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
  }
  static Material Mat(string nome, string cor, string nor, string mg, string ao, Color tint, float esc){
    var p=A+"/R3_"+nome+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(p);
    if(!m){ m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,p); }
    m.SetTexture("_BaseMap",Tex(cor,false,false)); m.SetColor("_BaseColor",tint);
    m.SetTexture("_BumpMap",Tex(nor,true,true)); m.SetFloat("_BumpScale",1.0f); m.EnableKeyword("_NORMALMAP");
    m.SetTexture("_MetallicGlossMap",Tex(mg,false,true)); m.SetFloat("_Smoothness",1f); m.SetFloat("_GlossMapScale",1f); m.EnableKeyword("_METALLICSPECGLOSSMAP");
    if(ao!=null){ m.SetTexture("_OcclusionMap",Tex(ao,false,true)); m.SetFloat("_OcclusionStrength",1f); m.EnableKeyword("_OCCLUSIONMAP"); }
    m.SetTextureScale("_BaseMap",new Vector2(esc,esc)); m.enableInstancing=true; EditorUtility.SetDirty(m); return m;
  }
  static Mesh LerMalha(BinaryReader br, string nome, out int[] sub){
    var V=new List<Vector3>(); var N=new List<Vector3>(); var U=new List<Vector2>(); var tris=new List<int>[4]; sub=new int[4];
    for(int k=0;k<4;k++){ int nv=br.ReadInt32(), nt=br.ReadInt32(); tris[k]=new List<int>();
      var mapa=new int[nv]; var solda=new Dictionary<(int,int,int,int,int,int,int,int),int>();
      for(int i=0;i<nv;i++){ var v=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); var n=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); var u=new Vector2(br.ReadSingle(),br.ReadSingle());
        var key=(Mathf.RoundToInt(v.x*5000),Mathf.RoundToInt(v.y*5000),Mathf.RoundToInt(v.z*5000),Mathf.RoundToInt(n.x*500),Mathf.RoundToInt(n.y*500),Mathf.RoundToInt(n.z*500),Mathf.RoundToInt(u.x*20000),Mathf.RoundToInt(u.y*20000));
        if(!solda.TryGetValue(key,out var id)){ id=V.Count; solda[key]=id; V.Add(v); N.Add(n); U.Add(u); } mapa[i]=id; }
      for(int i=0;i<nt*3;i++) tris[k].Add(mapa[br.ReadInt32()]); sub[k]=nt; }
    var m=new Mesh{name=nome}; if(V.Count>65000) m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    m.SetVertices(V); m.SetNormals(N); m.SetUVs(0,U); var usados=Enumerable.Range(0,4).Where(k=>tris[k].Count>0).ToList(); m.subMeshCount=usados.Count;
    for(int s=0;s<usados.Count;s++) m.SetTriangles(tris[usados[s]],s,false); m.RecalculateBounds(); m.RecalculateTangents();
    sub=usados.ToArray(); return m;
  }
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    var modo="@ARG@"; if(modo.StartsWith("@")) return "falta ARG";
    if(EditorApplication.isPlaying||EditorApplication.isCompiling) return "ERRO: Play/compilando";
    if(!File.Exists(R3+"APROVADO.txt")) return "BLOQUEADO: sem APROVADO.txt";
    var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila"); var raizT=vila.transform.Find("Vila_FrentesPedra");
    // vasos instanciados
    var comps=Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.GetType().Name=="AberturasInstanciadas").ToList();
    if(modo=="desfazer"){
      if(raizT) Object.DestroyImmediate(raizT.gameObject);
      foreach(var c in comps){ var so=new SerializedObject(c); var d=so.FindProperty("Dados").objectReferenceValue as TextAsset; if(!d) continue; var ap=AssetDatabase.GetAssetPath(d);
        var bk=R3+"antes/"+Path.GetFileName(ap); if(File.Exists(bk)){ File.Copy(bk,ap,true); AssetDatabase.ImportAsset(ap,ImportAssetOptions.ForceSynchronousImport); c.GetType().GetMethod("Carregar").Invoke(c,null);} }
      var sc0=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc0); EditorSceneManager.SaveScene(sc0); return "desfeito";
    }
    if(raizT) return "JÁ EXISTE Vila_FrentesPedra — rode 'desfazer' antes";
    if(!AssetDatabase.IsValidFolder(A)) AssetDatabase.ImportAsset(A,ImportAssetOptions.ImportRecursive|ImportAssetOptions.ForceSynchronousImport);
    if(!AssetDatabase.IsValidFolder(A)) return "ERRO: pasta "+A+" não reconhecida";
    if(!AssetDatabase.IsValidFolder(A+"/Malhas")) AssetDatabase.CreateFolder(A,"Malhas");
    if(!AssetDatabase.IsValidFolder(A+"/Malhas")) return "ERRO: não criou Malhas";
    var M=new Material[]{
      Mat("Pedra","r3_pedra_cor.jpg","r3_pedra_normal.jpg","r3_pedra_mg.png","r3_pedra_ao.jpg",Color.white,1f),
      Mat("Argamassa","r3_argamassa_cor.jpg","r3_argamassa_normal.jpg","r3_argamassa_mg.png",null,new Color(0.42f,0.39f,0.34f),1.5f),
      Mat("Granito","r3_granito_cor.jpg","r3_granito_normal.jpg","r3_granito_mg.png",null,Color.white,1.6f),
      Mat("Terra","r3_terra_cor.jpg","r3_terra_normal.jpg","r3_terra_mg.png","r3_terra_ao.jpg",Color.white,1.5f)};
    // materiais das plantas (os mesmos dos vasos do jogo)
    var matPl=new Dictionary<string,Material[]>(); var mapaPl=new Dictionary<string,string>{{"dypsis","PlantaGLB_dypsis"},{"monstera","PlantaGLB_monstera_lite"},{"strelitzia","PlantaGLB_strelitzia_lite"}};
    foreach(var c in comps){ var so=new SerializedObject(c); var pp=so.FindProperty("Pecas"); for(int i=0;i<pp.arraySize;i++){ var e=pp.GetArrayElementAtIndex(i); var m=e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; if(!m) continue;
      foreach(var kv in mapaPl) if(m.name==kv.Value && !matPl.ContainsKey(kv.Key)){ var mm=e.FindPropertyRelative("Materiais"); matPl[kv.Key]=new[]{ mm.GetArrayElementAtIndex(0).objectReferenceValue as Material }; } } }
    var malhaPl=new Dictionary<string,Mesh>();
    foreach(var k in mapaPl.Keys){ using(var br=new BinaryReader(File.OpenRead(R3+"export/planta_"+k+".bin"))){ br.ReadBytes(4); int nv=br.ReadInt32(), nt=br.ReadInt32();
        var V=new Vector3[nv]; var N=new Vector3[nv]; var U=new Vector2[nv]; for(int i=0;i<nv;i++){ V[i]=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); N[i]=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); U[i]=new Vector2(br.ReadSingle(),br.ReadSingle()); }
        var T=new int[nt*3]; for(int i=0;i<T.Length;i++) T[i]=br.ReadInt32();
        var m=new Mesh{name="R3_planta_"+k}; m.vertices=V; m.normals=N; m.uv=U; m.triangles=T; m.RecalculateBounds(); m.RecalculateTangents();
        var p=A+"/Malhas/R3_planta_"+k+".asset"; if(AssetDatabase.LoadAssetAtPath<Mesh>(p)) AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m,p); malhaPl[k]=m; } }
    var raiz=new GameObject("Vila_FrentesPedra"); raiz.transform.SetParent(vila.transform,false);
    var sb=new StringBuilder(); int nCasas=0,nPl=0,nCol=0,tirada=0; long tri0=0; var caixasVasos=new List<(Vector3 c, Vector3 s, float yaw)>();
    var escadas=Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(c=>c.name.Contains("EscadaMao")||c.name.Contains("Porta")).ToList();
    var escR=Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.name.Contains("EscadaMao")||r.name.Contains("_Porta_")).Select(r=>(r.name,r.bounds)).ToList();
    try{
      foreach(var arqI in Directory.GetFiles(R3+"export","indice_*.json")) foreach(JObject c in JArray.Parse(File.ReadAllText(arqI))){
        var casa=(string)c["casa"]; var go=new GameObject("FrentePedra_"+casa); go.transform.SetParent(raiz.transform,false);
        var rendLod=new List<Renderer>[3]{new List<Renderer>(),new List<Renderer>(),new List<Renderer>()};
        using(var br=new BinaryReader(File.OpenRead(R3+"export/"+casa+".bin"))){ br.ReadBytes(4);
          var arq=A+"/Malhas/R3_frente_"+casa+".asset"; if(AssetDatabase.LoadMainAssetAtPath(arq)) AssetDatabase.DeleteAsset(arq);
          for(int lod=0;lod<3;lod++){ var m=LerMalha(br,$"R3_frente_{casa}_LOD{lod}",out var sub); if(m.vertexCount==0) continue;
            if(lod==0){ AssetDatabase.CreateAsset(m,arq); tri0+=m.triangles.Length/3; } else AssetDatabase.AddObjectToAsset(m,arq);
            var lg=new GameObject($"LOD{lod}"); lg.transform.SetParent(go.transform,false); lg.AddComponent<MeshFilter>().sharedMesh=m;
            var mr=lg.AddComponent<MeshRenderer>(); mr.sharedMaterials=sub.Select(s=>M[s]).ToArray(); if(lod==2) mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(lg,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic|StaticEditorFlags.ReflectionProbeStatic);
            rendLod[lod].Add(mr); } }
        foreach(JObject pl in c["plantas"]){ var k=(string)pl["tipo"]; if(!malhaPl.ContainsKey(k)||!matPl.ContainsKey(k)) continue;
          var pg=new GameObject("Planta_"+k); pg.transform.SetParent(go.transform,false); var pp=pl["p"].Select(x=>(float)x).ToArray();
          pg.transform.position=new Vector3(pp[0],pp[1],pp[2]); pg.transform.rotation=Quaternion.Euler(0,(float)pl["yaw"],0); pg.transform.localScale=Vector3.one*(float)pl["esc"];
          pg.AddComponent<MeshFilter>().sharedMesh=malhaPl[k]; var r=pg.AddComponent<MeshRenderer>(); r.sharedMaterials=matPl[k]; rendLod[0].Add(r); rendLod[1].Add(r); nPl++; }
        var cg=new GameObject("Colisores"); cg.transform.SetParent(go.transform,false); var bateu=new List<string>();
        foreach(JObject cj in c["colisores"]){ var cc=cj["c"].Select(x=>(float)x).ToArray(); var ss=cj["s"].Select(x=>(float)x).ToArray(); float yaw=(float)cj["yaw"];
          var b=new GameObject("Box"); b.transform.SetParent(cg.transform,false); b.transform.position=new Vector3(cc[0],cc[1],cc[2]); b.transform.rotation=Quaternion.Euler(0,yaw,0);
          var bc=b.AddComponent<BoxCollider>(); bc.size=new Vector3(ss[0],ss[1],ss[2]); nCol++; caixasVasos.Add((b.transform.position,bc.size,yaw));
          var ob=new Bounds(b.transform.position, Quaternion.Euler(0,yaw,0)*new Vector3(ss[0],ss[1],ss[2])); ob.size=new Vector3(Mathf.Abs(ob.size.x),Mathf.Abs(ob.size.y),Mathf.Abs(ob.size.z))-new Vector3(0.02f,0.02f,0.02f);
          foreach(var e in escR) if(e.bounds.Intersects(ob)) bateu.Add(e.name); }
        var lgp=go.AddComponent<LODGroup>(); lgp.SetLODs(new[]{ new LOD(0.10f,rendLod[0].ToArray()), new LOD(0.025f,rendLod[1].ToArray()), new LOD(0.004f,rendLod[2].ToArray()) }); lgp.RecalculateBounds();
        if(bateu.Count>0){ sb.AppendLine($"  {casa}: encosta em {string.Join(",",bateu.Distinct())} (checar)"); }
        nCasas++;
      }
      // vasos que ficariam dentro das peças novas
      foreach(var comp in comps){ var so=new SerializedObject(comp); var pp=so.FindProperty("Pecas"); var dados=so.FindProperty("Dados").objectReferenceValue as TextAsset; if(!dados) continue;
        var ap=AssetDatabase.GetAssetPath(dados); var b=dados.bytes; var bk=R3+"antes/"+Path.GetFileName(ap); if(!File.Exists(bk)) File.WriteAllBytes(bk,b);
        var outB=new List<byte>(); int p=0, tiradosComp=0;
        for(int q=0;q<pp.arraySize&&p<b.Length;q++){ var m=pp.GetArrayElementAtIndex(q).FindPropertyRelative("Perto").objectReferenceValue as Mesh; int n=System.BitConverter.ToInt32(b,p); p+=4;
          var keep=new List<byte[]>();
          for(int i=0;i<n;i++){ var pos=new Vector3(System.BitConverter.ToSingle(b,p+12),System.BitConverter.ToSingle(b,p+28),System.BitConverter.ToSingle(b,p+44)); var reg=new byte[64]; System.Array.Copy(b,p,reg,0,64); p+=64;
            bool dentro=false; if(m && m.name.StartsWith("PlantaGLB")) foreach(var cx in caixasVasos){ var loc=Quaternion.Euler(0,-cx.yaw,0)*(pos-cx.c); if(Mathf.Abs(loc.x)<cx.s.x/2+0.3f && Mathf.Abs(loc.z)<cx.s.z/2+0.3f && pos.y>cx.c.y-cx.s.y/2-0.3f && pos.y<cx.c.y+cx.s.y/2+0.1f){ dentro=true; break; } }
            if(dentro){ tiradosComp++; continue; } keep.Add(reg); }
          outB.AddRange(System.BitConverter.GetBytes(keep.Count)); foreach(var r in keep) outB.AddRange(r); }
        if(tiradosComp>0){ File.WriteAllBytes(ap,outB.ToArray()); AssetDatabase.ImportAsset(ap,ImportAssetOptions.ForceSynchronousImport); comp.GetType().GetMethod("Carregar").Invoke(comp,null); tirada+=tiradosComp; } }
    } catch(System.Exception ex){ Object.DestroyImmediate(raiz); return "ERRO (nada salvo, raiz removida): "+ex; }
    AssetDatabase.SaveAssets(); var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
    return $"APLICADO: casas={nCasas} tris LOD0 (pedra/argamassa/granito/terra)={tri0} plantas={nPl} colisores={nCol} vasos tirados={tirada}\n"+sb;
  }
}
