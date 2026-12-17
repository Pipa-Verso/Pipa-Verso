// R3 20/10: devolve a malha ORIGINAL (da cena salva antes da remoção: R3/antes/pedras_malhas_originais.json) a todos os Casa_*_Pedras
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run(){
  if(EditorApplication.isPlaying) return "ERRO Play"; var sb=new StringBuilder(); int n=0, falta=0;
  var js=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/antes/pedras_malhas_originais.json"));
  var cache=new Dictionary<string,Object[]>();
  foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
    if(!(r.name.StartsWith("Casa_")&&r.name.EndsWith("_Pedras"))) continue; var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue;
    { AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mf.sharedMesh,out string g0,out long l0); var e0=js[r.name]; if(e0!=null && (string)e0[0][1]==g0 && long.Parse((string)e0[0][0])==l0) continue; }
    var e=js[r.name] as Newtonsoft.Json.Linq.JArray; if(e==null){ falta++; sb.AppendLine("sem registro "+r.name); continue; }
    long fid=long.Parse((string)e[0][0]); var path=AssetDatabase.GUIDToAssetPath((string)e[0][1]);
    if(!cache.TryGetValue(path,out var objs)) cache[path]=objs=AssetDatabase.LoadAllAssetsAtPath(path);
    Mesh orig=null; foreach(var o in objs){ if(o is Mesh mm && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mm,out string g,out long l) && l==fid){ orig=mm; break; } }
    if(!orig){ falta++; sb.AppendLine("SEM ORIGINAL "+r.name+" "+path+" "+fid); continue; }
    var mc=r.GetComponent<MeshCollider>(); if(mc) mc.sharedMesh=orig; mf.sharedMesh=orig; n++;
  }
  if(falta>0) return $"ABORTADO (nada salvo): faltam {falta}\n"+sb;
  var c=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(c); EditorSceneManager.SaveScene(c);
  return $"restaurados={n}\n"+sb; } }
