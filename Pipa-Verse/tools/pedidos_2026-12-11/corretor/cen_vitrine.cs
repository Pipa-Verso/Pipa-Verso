// Pedido 11/12 item 10: vidro de vitrine piscando. Causa: malha do vidro com a face da frente e a de trás NO MESMO PLANO (mesmos vértices,
// normais opostas) e material de duas faces (Cull Off) -> as duas brigam no depth (z-fighting). ARG=ANALISAR|APLICAR.
// Correção: cada face sai 4 mm para o seu lado (normal), a malha é gravada como asset novo em Cenario/ReeloCity/Malhas/VidroVitrine_2026-12-11/.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script { public static string Run() { bool ap="@ARG@"=="APLICAR"; var sb=new StringBuilder(); int nObj=0, nPar=0; var feitas=new Dictionary<Mesh,Mesh>();
  string pasta="Assets/PipaVerse/Cenario/ReeloCity/Malhas/VidroVitrine_2026-12-11"; if(ap&&!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/Malhas","VidroVitrine_2026-12-11");
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var r=mf.GetComponent<Renderer>(); var m=mf.sharedMesh; if(!r||!m||!m.isReadable) continue;
    var mats=r.sharedMaterials; var subs=Enumerable.Range(0,m.subMeshCount).Where(s=>s<mats.Length&&mats[s]&&Regex.IsMatch(mats[s].name,"(?i)vitrine")).ToList(); if(subs.Count==0) continue;
    var v=m.vertices; var nn=m.normals; var mov=new Dictionary<int,Vector3>(); int pares=0; if(nn.Length!=v.Length) continue;
    var idx=new HashSet<int>(); foreach(var s in subs) foreach(var i in m.GetTriangles(s)) idx.Add(i);
    foreach(var g in idx.GroupBy(i=>$"{v[i].x:F4},{v[i].y:F4},{v[i].z:F4}")){ var l=g.ToList(); bool op=false; foreach(var i in l) foreach(var j in l) if(Vector3.Dot(nn[i],nn[j])<-0.99f) op=true; if(!op) continue; pares++; foreach(var i in l) mov[i]=nn[i].normalized; }
    if(pares==0) continue; nObj++; nPar+=pares;
    // vértice compartilhado pelas duas faces? (mesmo índice com normais opostas) -> conta
    sb.Append($"{mf.transform.parent?.name}/{mf.name} mesh={m.name} verticesDuplos={pares} ");
    if(!ap) continue;
    if(!feitas.TryGetValue(m,out var nova)){ nova=Object.Instantiate(m); nova.name=m.name; var nv=nova.vertices;
      // o deslocamento é em espaço local; escala do objeto pode ser != 1 -> usar 4 mm no mundo
      float esc=Mathf.Max(1e-4f,mf.transform.lossyScale.magnitude/Mathf.Sqrt(3f)); foreach(var kv in mov) nv[kv.Key]+=kv.Value*(0.004f/esc);
      nova.vertices=nv; nova.RecalculateBounds(); string arq=AssetDatabase.GenerateUniqueAssetPath(pasta+"/"+Regex.Replace(m.name,@"[^\w\-.]","_")+".asset"); AssetDatabase.CreateAsset(nova,arq); feitas[m]=nova; }
    Undo.RecordObject(mf,"vitrine"); mf.sharedMesh=nova; var mc=mf.GetComponent<MeshCollider>(); if(mc&&mc.sharedMesh==m) mc.sharedMesh=nova; EditorUtility.SetDirty(mf); }
  if(ap){ AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); }
  return $"cena={UnityEngine.SceneManagement.SceneManager.GetActiveScene().path} objetos={nObj} pares={nPar} malhasNovas={feitas.Count} || "+sb; } }
