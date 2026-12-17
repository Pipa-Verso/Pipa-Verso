// R3 20/10: guarnições das janelas com REQUADRO na profundidade certa (a face fica 5 mm à frente do caixilho), sem esticar peitoril/verga:
// troca a malha de cada guarnição pelo módulo do Blender com a profundidade medida (R3/guarnicoes/*_pNNN.bin) e zera a escala em z. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.IO; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string R3="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/"; const string A="Assets/PipaVerse/Cenario/FrentesPedra/Guarnicoes";
  public static string Run(){
    if(EditorApplication.isPlaying||EditorApplication.isCompiling) return "ERRO Play";
    var info=JObject.Parse(File.ReadAllText(R3+"guarnicoes/guarnicoes_prof.json")); var MOD=new Dictionary<string,Mesh[]>();
    foreach(var pr in info.Properties()){ var nome=pr.Name; var arq=A+"/"+nome+".asset"; if(AssetDatabase.LoadMainAssetAtPath(arq)) AssetDatabase.DeleteAsset(arq); var ms=new Mesh[3];
      using(var br=new BinaryReader(File.OpenRead(R3+"guarnicoes/"+nome+".bin"))){ br.ReadBytes(4);
        for(int l=0;l<3;l++){ br.ReadInt32(); br.ReadInt32(); int nv=br.ReadInt32(), nt=br.ReadInt32(); var V=new List<Vector3>(); var N=new List<Vector3>(); var U=new List<Vector2>(); var mapa=new int[nv]; var solda=new Dictionary<(int,int,int,int,int,int,int,int),int>();
          for(int i=0;i<nv;i++){ var v=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); var nn=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle()); var u=new Vector2(br.ReadSingle(),br.ReadSingle());
            var key=(Mathf.RoundToInt(v.x*5000),Mathf.RoundToInt(v.y*5000),Mathf.RoundToInt(v.z*5000),Mathf.RoundToInt(nn.x*500),Mathf.RoundToInt(nn.y*500),Mathf.RoundToInt(nn.z*500),Mathf.RoundToInt(u.x*20000),Mathf.RoundToInt(u.y*20000));
            if(!solda.TryGetValue(key,out var id)){ id=V.Count; solda[key]=id; V.Add(v); N.Add(nn); U.Add(u);} mapa[i]=id; }
          var T=new int[nt*3]; for(int i=0;i<T.Length;i++) T[i]=mapa[br.ReadInt32()];
          var m=new Mesh{name=$"{nome}_LOD{l}"}; m.SetVertices(V); m.SetNormals(N); m.SetUVs(0,U); m.triangles=T; m.RecalculateBounds(); m.RecalculateTangents(); m.UploadMeshData(true);
          if(l==0) AssetDatabase.CreateAsset(m,arq); else AssetDatabase.AddObjectToAsset(m,arq); ms[l]=m; } }
      MOD[nome]=ms; }
    var r=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Guarnicoes").transform; int n=0, falta=0; var velhos=new HashSet<string>();
    foreach(Transform t in r){ var mf0=t.Find("LOD0").GetComponent<MeshFilter>(); var baseN=AssetDatabase.GetAssetPath(mf0.sharedMesh); var b=Path.GetFileNameWithoutExtension(baseN); velhos.Add(baseN);
      float D=Mathf.Round(t.localScale.z*0.025f*200f)/200f; var nome=$"{b}_p{Mathf.RoundToInt(D*1000)}"; if(!MOD.ContainsKey(nome)){ falta++; continue; }
      for(int l=0;l<3;l++){ var mf=t.Find("LOD"+l).GetComponent<MeshFilter>(); mf.sharedMesh=MOD[nome][l]; }
      t.localScale=new Vector3(t.localScale.x,t.localScale.y,1f); t.GetComponent<LODGroup>().RecalculateBounds(); n++; }
    if(falta>0){ var s0=EditorSceneManager.GetActiveScene(); EditorSceneManager.OpenScene(s0.path,OpenSceneMode.Single); return "ABORTADO: faltou módulo para "+falta; }
    foreach(var v in velhos) if(!v.Contains("_p")) AssetDatabase.DeleteAsset(v);
    AssetDatabase.SaveAssets(); var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
    return $"guarnições com requadro na profundidade medida={n}; módulos={MOD.Count}; módulos antigos (esticados) apagados={velhos.Count(v=>!v.Contains("_p"))}";
  } }
