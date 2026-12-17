using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// T08 (29/10): só leitura — plantas da cena: instâncias dos prefabs novos, LODGroup, malhas antigas que sobraram
public static class Script { public static string Run() {
  var s=new System.Text.StringBuilder();
  var cnt=new Dictionary<string,int>(); var ex=new Dictionary<string,string>();
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var m=mf.sharedMesh; if(!m) continue;
    string n=m.name; if (!(n.Contains("LIB_")||n.Contains("Bosque")||n.Contains("Arbusto")||n.Contains("Flor")||n.Contains("Vegeta")||n.Contains("Vinca")||n.Contains("arvore")||n.Contains("Arvore")||n.Contains("planta")||n.Contains("Planta"))) continue;
    string k=n+" | tris "+(m.triangles.Length/3)+" | ativo "+mf.gameObject.activeInHierarchy; cnt[k]=cnt.TryGetValue(k,out var c)?c+1:1; if(!ex.ContainsKey(k)){ var t=mf.transform; string p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;} ex[k]=p; } }
  foreach (var kv in cnt.OrderByDescending(x=>x.Value)) s.AppendLine(kv.Value+"x "+kv.Key+"  ex: "+ex[kv.Key]);
  s.AppendLine("--- LODGroups dos prefabs");
  foreach (var nm in new[]{"Vinca_vermelha","Vinca_rosa","Vinca_branca","Arbusto_A","Arbusto_B"}) { var go=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/PlantasPraca/"+nm+".prefab"); if(!go){s.AppendLine(nm+" sem prefab");continue;}
    var lg=go.GetComponentInChildren<LODGroup>(); s.Append(nm+": size="+(lg?lg.size:0)+" ");
    if(lg) foreach (var l in lg.GetLODs()) s.Append("[h="+l.screenRelativeTransitionHeight.ToString("F4")+" "+string.Join(",",l.renderers.Where(r=>r).Select(r=>r.name+":"+((r as MeshRenderer)?r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3:0)+" mats="+string.Join("+",r.sharedMaterials.Select(mm=>mm?mm.name+"("+mm.shader.name+")":"null"))))+"] ");
    s.AppendLine(); }
  return s.ToString(); } }
