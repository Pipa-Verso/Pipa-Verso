// R3 20/10/2026 — ajuste da otimização: (a) LOD1 dos módulos mais leve (12%) atualizando as malhas NO MESMO asset (referências ficam);
// (b) plantas refeitas no tamanho aprovado, afastadas do peitoril por teste de VÉRTICE (folha x peitoril), recuando para a frente da
// floreira e só então reduzindo até 80%; somem a 35 m; (c) reimporta as texturas reduzidas (rugosidade/terra 1024). Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic; using System.IO;
using Newtonsoft.Json.Linq;
public static class Script {
  const string R3="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/";
  const string A="Assets/PipaVerse/Cenario/FrentesPedra";
  static void Preenche(Mesh m, BinaryReader br){
    int ns=br.ReadInt32(); var V=new List<Vector3>(); var N=new List<Vector3>(); var U=new List<Vector2>(); var subs=new List<List<int>>();
    for(int s=0;s<ns;s++){ br.ReadInt32(); int nv=br.ReadInt32(), nt=br.ReadInt32(); var mapa=new int[nv]; var solda=new Dictionary<(int,int,int,int,int,int,int,int),int>();
      for(int i=0;i<nv;i++){ var v=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); var n=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); var u=new Vector2(br.ReadSingle(),br.ReadSingle());
        var key=(Mathf.RoundToInt(v.x*5000),Mathf.RoundToInt(v.y*5000),Mathf.RoundToInt(v.z*5000),Mathf.RoundToInt(n.x*500),Mathf.RoundToInt(n.y*500),Mathf.RoundToInt(n.z*500),Mathf.RoundToInt(u.x*20000),Mathf.RoundToInt(u.y*20000));
        if(!solda.TryGetValue(key,out var id)){ id=V.Count; solda[key]=id; V.Add(v); N.Add(n); U.Add(u);} mapa[i]=id; }
      var t=new List<int>(nt*3); for(int i=0;i<nt*3;i++) t.Add(mapa[br.ReadInt32()]); subs.Add(t); }
    m.Clear(); if(V.Count>65000) m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(V); m.SetNormals(N); m.SetUVs(0,U); m.subMeshCount=subs.Count;
    for(int s=0;s<subs.Count;s++) m.SetTriangles(subs[s],s,false); m.RecalculateBounds(); m.RecalculateTangents(); EditorUtility.SetDirty(m);
  }
  static void PulaLod(BinaryReader br){ int ns=br.ReadInt32(); for(int s=0;s<ns;s++){ br.ReadInt32(); int nv=br.ReadInt32(), nt=br.ReadInt32(); br.BaseStream.Seek((long)nv*32+(long)nt*12,SeekOrigin.Current); } }
  public static string Run(){
    if(EditorApplication.isPlaying||EditorApplication.isCompiling) return "ERRO: Play/compilando";
    var sb=new StringBuilder();
    // (c) texturas
    foreach(var g in AssetDatabase.FindAssets("t:Texture2D",new[]{A+"/Texturas"})){ var p=AssetDatabase.GUIDToAssetPath(g); var ti=(TextureImporter)AssetImporter.GetAtPath(p);
      int alvo=(p.Contains("_mg")||p.Contains("terra")||p.Contains("argamassa"))?1024:2048; ti.maxTextureSize=alvo; ti.textureCompression=TextureImporterCompression.Compressed; ti.SaveAndReimport(); }
    // (a) LOD1 dos módulos
    int nm=0; foreach(var nome in JObject.Parse(File.ReadAllText(R3+"modulos/modulos.json")).Properties().Select(p=>p.Name)){
      var arq=A+"/Modulos/"+nome+".asset"; var ms=AssetDatabase.LoadAllAssetsAtPath(arq).OfType<Mesh>().ToDictionary(m=>m.name,m=>m);
      using(var br=new BinaryReader(File.OpenRead(R3+"modulos/"+nome+".bin"))){ br.ReadBytes(4); PulaLod(br); if(ms.TryGetValue(nome+"_LOD1",out var m1)){ Preenche(m1,br); nm++; } } }
    // (b) plantas
    var raiz=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_FrentesPedra"); var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila"); var rsVila=vila.GetComponentsInChildren<MeshRenderer>();
    var malhaPl=new Dictionary<string,Mesh>(); var matPl=new Dictionary<string,Material[]>();
    foreach(Transform h in raiz.transform) foreach(Transform c in h){ if(!c.name.StartsWith("Planta_")) continue; var k=c.name.Substring(7); if(!matPl.ContainsKey(k)){ matPl[k]=c.GetComponent<MeshRenderer>().sharedMaterials; malhaPl[k]=c.GetComponent<MeshFilter>().sharedMesh; } }
    foreach(var k in new[]{"dypsis","monstera","strelitzia"}) if(!malhaPl.ContainsKey(k)){ malhaPl[k]=AssetDatabase.LoadAssetAtPath<Mesh>(A+"/Malhas/R3_planta_"+k+".asset"); }
    var mapaPl=new Dictionary<string,string>{{"dypsis","PlantaGLB_dypsis"},{"monstera","PlantaGLB_monstera_lite"},{"strelitzia","PlantaGLB_strelitzia_lite"}};
    foreach(var cp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.GetType().Name=="AberturasInstanciadas")){ var so=new SerializedObject(cp); var ppc=so.FindProperty("Pecas");
      for(int i=0;i<ppc.arraySize;i++){ var e=ppc.GetArrayElementAtIndex(i); var mm=e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; if(!mm) continue;
        foreach(var kv in mapaPl) if(mm.name==kv.Value && !matPl.ContainsKey(kv.Key)) matPl[kv.Key]=new[]{ e.FindPropertyRelative("Materiais").GetArrayElementAtIndex(0).objectReferenceValue as Material }; } }
    if(matPl.Count<3) return "ERRO: materiais das plantas não achados ("+string.Join(",",matPl.Keys)+")";
    var pv=malhaPl.ToDictionary(kv=>kv.Key,kv=>{ var path=AssetDatabase.GetAssetPath(kv.Value); return kv.Value.isReadable? kv.Value.vertices : null; });
    var plantasIdx=new Dictionary<string,JArray>(); foreach(var f in Directory.GetFiles(R3+"export","indice_*.json")) foreach(JObject c in JArray.Parse(File.ReadAllText(f))) plantasIdx[(string)c["casa"]]=(JArray)c["plantas"];
    float fov=Camera.main?Camera.main.fieldOfView:60f, bias=QualitySettings.lodBias; int nPl=0,nMex=0,nRed=0,nTir=0,nApag=0;
    foreach(Transform h in raiz.transform){
      foreach(var c in h.Cast<Transform>().Where(t=>t.name.StartsWith("Planta_")).ToList()){ Object.DestroyImmediate(c.gameObject); nApag++; }
      var casa=h.name.Substring("FrentePedra_".Length); if(!plantasIdx.TryGetValue(casa,out var pls)) continue;
      var flores=h.Cast<Transform>().Where(t=>t.name.StartsWith("floreira_")).ToList(); if(flores.Count==0) continue;
      float baseY=flores.Min(t=>t.position.y);
      var peit=new List<Bounds>(); var pr=rsVila.FirstOrDefault(r=>r.name=="Casa_"+casa+"_Pedras");
      if(pr){ var m=pr.GetComponent<MeshFilter>().sharedMesh; if(m.isReadable){ var v=m.vertices.Select(x=>pr.transform.TransformPoint(x)).ToArray(); var t=m.triangles;
          for(int i=0;i<t.Length;i+=3){ var bb=new Bounds(v[t[i]],Vector3.zero); bb.Encapsulate(v[t[i+1]]); bb.Encapsulate(v[t[i+2]]); if(bb.max.y>baseY+0.9f && bb.min.y<baseY+2.6f) { bb.Expand(0.015f); peit.Add(bb);} } } }
      foreach(JObject pl in pls){ var k=(string)pl["tipo"]; var pp=pl["p"].Select(x=>(float)x).ToArray(); var p0=new Vector3(pp[0],pp[1],pp[2]); float e0=(float)pl["esc"]; var rot=Quaternion.Euler(0,(float)pl["yaw"],0);
        var fl=flores.OrderBy(t=>Vector3.Distance(t.position,p0)).First(); var nOut=fl.forward; float dist=Vector3.Dot(p0-fl.position,nOut);
        var verts=pv[k]; bool Bate(Vector3 pos,float e){ if(verts==null) return false; foreach(var v in verts){ var w=pos+rot*(v*e); foreach(var b in peit) if(b.Contains(w)) return true; } return false; }
        Vector3 pos=p0; float esc=e0; bool ok=!Bate(pos,esc); var ESC=new Dictionary<string,float>{{"monstera",1.75f},{"dypsis",0.62f},{"strelitzia",0.42f}};
        if(!ok){ foreach(var kt in new[]{k,"monstera","dypsis","strelitzia"}.Distinct()){ verts=pv[kt]; float eb=kt==k?e0:ESC[kt];
            for(float f2=1f; f2>=0.549f && !ok; f2-=0.05f) for(float dd=0f; dd<=Mathf.Max(0f,0.28f-dist)+1e-4f && !ok; dd+=0.02f){ pos=p0+nOut*dd; esc=eb*f2; ok=!Bate(pos,esc); if(ok){ k=kt; if(f2<0.999f) nRed++; else nMex++; } }
            if(ok) break; } }
        if(!ok){ nTir++; continue; }
        var pg=new GameObject("Planta_"+k); pg.transform.SetParent(h,false); pg.transform.position=pos; pg.transform.rotation=rot; pg.transform.localScale=Vector3.one*esc;
        pg.AddComponent<MeshFilter>().sharedMesh=malhaPl[k]; var r=pg.AddComponent<MeshRenderer>(); r.sharedMaterials=matPl[k];
        var lg=pg.AddComponent<LODGroup>(); float sz=r.bounds.size.magnitude; float kk=sz*bias/(2f*Mathf.Tan(fov*0.5f*Mathf.Deg2Rad)); lg.SetLODs(new[]{ new LOD(kk/35f,new Renderer[]{r}) }); nPl++; }
    }
    AssetDatabase.SaveAssets(); var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
    return $"LOD1 atualizados={nm}; plantas: refeitas={nPl} (tamanho aprovado intacto={nPl-nMex-nRed}, só recuadas={nMex}, menores (55–95%)={nRed}, sem lugar={nTir}; apagadas antes={nApag})";
  }
}
