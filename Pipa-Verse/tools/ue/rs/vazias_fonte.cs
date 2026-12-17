// 06/12/2026: na FONTE (Unity63, com a trava, fora do Play) apaga os objetos/componentes de malha sem triângulos da ReeloCity e
// dos derivados da cidade (Gerado/Cidade), depois apaga os .asset de malha vazia que nenhuma cena/prefab cita mais.
// Modo: arquivo tools/pedidos_2026-12-06/malhas_vazias/modo.txt = "medir" ou "aplicar". Relatório em malhas_vazias/fonte_<modo>.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static bool Vazia(Mesh m){ if(m==null) return false; for(int s=0;s<m.subMeshCount;s++) if(m.GetIndexCount(s)>0) return false; return true; }
  static string Cam(GameObject g){ var s=g.name; var t=g.transform.parent; while(t!=null){ s=t.name+"/"+s; t=t.parent; } return s; }
  // 06/12: cópia datada de toda cena gravada e de todo .asset apagado (com o .meta) em malhas_vazias/antes/
  static void Copia(string D,string rel){ var a=D+"antes/"; Directory.CreateDirectory(a); var n=rel.Replace("/","__"); if(File.Exists(rel)&&!File.Exists(a+n)) File.Copy(rel,a+n); if(File.Exists(rel+".meta")&&!File.Exists(a+n+".meta")) File.Copy(rel+".meta",a+n+".meta"); }
  public static string Run(){
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var D="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/malhas_vazias/"; var modo=File.ReadAllText(D+"modo.txt").Trim(); bool ap=modo=="aplicar";
    var cenas=new List<string>{"Assets/PipaVerse/Cenas/ReeloCity.unity"};
    if (Directory.Exists("Assets/PipaVerse/Gerado/Cidade")) cenas.AddRange(Directory.GetFiles("Assets/PipaVerse/Gerado/Cidade","*.unity",SearchOption.AllDirectories).Select(p=>p.Replace("\\","/")));
    var sb=new StringBuilder(); var malhas=new HashSet<string>(); int nObj=0,nComp=0,nPul=0;
    foreach(var c in cenas){
      var cena=EditorSceneManager.OpenScene(c,OpenSceneMode.Single); int antes=nObj+nComp;
      var todos=new List<GameObject>(); foreach(var r in cena.GetRootGameObjects()) todos.AddRange(r.GetComponentsInChildren<Transform>(true).Select(t=>t.gameObject));
      foreach(var go in todos){ if(go==null) continue;
        var mf=go.GetComponent<MeshFilter>(); var mc=go.GetComponent<MeshCollider>(); bool fv=mf!=null&&Vazia(mf.sharedMesh), cv=mc!=null&&Vazia(mc.sharedMesh);
        if(!fv&&!cv) continue;
        if(fv) malhas.Add(AssetDatabase.GetAssetPath(mf.sharedMesh)); if(cv) malhas.Add(AssetDatabase.GetAssetPath(mc.sharedMesh));
        if(PrefabUtility.IsPartOfPrefabInstance(go)){ nPul++; sb.AppendLine("  PULADO (prefab): "+Cam(go)); continue; }
        var resto=go.GetComponents<Component>().Where(x=>!(x is Transform)&&!(fv&&(x==mf||x is MeshRenderer))&&!(cv&&x==mc)).ToList(); bool inteiro=resto.Count==0&&go.transform.childCount==0;
        sb.AppendLine($"  {(inteiro?"objeto":"componente")}: {Cam(go)} ({(fv?"visual "+mf.sharedMesh.name:"")}{(cv?" colisor "+mc.sharedMesh.name:"")})"); if(inteiro) nObj++; else nComp++;
        if(!ap) continue;
        if(inteiro){ Object.DestroyImmediate(go); continue; }
        if(cv) Object.DestroyImmediate(mc); if(fv){ var mr=go.GetComponent<MeshRenderer>(); if(mr!=null) Object.DestroyImmediate(mr); Object.DestroyImmediate(mf); } }
      if(nObj+nComp>antes){ sb.AppendLine($"cena {c}: {nObj+nComp-antes}"); if(ap){ Copia(D,c); EditorSceneManager.SaveScene(cena); } }
    }
    // .asset de malha vazia sem ninguém citando (texto de todas as cenas/prefabs do Assets)
    int apagadas=0; var citadas=new List<string>();
    var guids=malhas.Where(p=>p.EndsWith(".asset")).ToDictionary(p=>p,p=>AssetDatabase.AssetPathToGUID(p));
    if(ap && guids.Count>0){
      var textos=Directory.GetFiles("Assets","*.unity",SearchOption.AllDirectories).Concat(Directory.GetFiles("Assets","*.prefab",SearchOption.AllDirectories));
      var vivo=new HashSet<string>();
      foreach(var f in textos){ var t=File.ReadAllText(f); foreach(var kv in guids) if(!vivo.Contains(kv.Key)&&t.Contains(kv.Value)) vivo.Add(kv.Key); }
      foreach(var kv in guids){ if(vivo.Contains(kv.Key)){ citadas.Add(kv.Key); continue; } Copia(D,kv.Key); if(AssetDatabase.DeleteAsset(kv.Key)) apagadas++; }
    }
    var cab=$"modo {modo}: {nObj} objetos e {nComp} componentes, {nPul} pulados, {malhas.Count} malhas vazias; .asset apagados {apagadas}, ainda citados {citadas.Count}\n";
    File.WriteAllText(D+"fonte_"+modo+".txt", cab+sb+(citadas.Count>0?"citados:\n"+string.Join("\n",citadas):""));
    return cab;
  }
}
