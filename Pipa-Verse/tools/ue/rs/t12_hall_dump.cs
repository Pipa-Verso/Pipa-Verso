using UnityEngine; using System.Linq;
// T12 (21/10/2026): só leitura — Hall_da_Fama: filhos, caixas, colisores, portas
public static class Script { public static string Run() { var s=new System.Text.StringBuilder(); var h = GameObject.Find("Hall_da_Fama"); if (h==null) return "sem hall";
 s.Append($"Hall pos {h.transform.position} rot {h.transform.eulerAngles} esc {h.transform.lossyScale} pai {(h.transform.parent?h.transform.parent.name:"-")}\n");
 foreach (Transform t in h.GetComponentsInChildren<Transform>(true)) {
   int prof=0; var p=t; while(p!=h.transform && p!=null){prof++;p=p.parent;}
   var nm=t.name; bool porta = nm.Contains("porta")||nm.Contains("Porta")||nm.Contains("door");
   if (prof>2 && !porta) continue;
   var rs=t.GetComponentsInChildren<Renderer>(true); string cx="";
   if (rs.Length>0){var b=rs[0].bounds; foreach(var x in rs) b.Encapsulate(x.bounds); cx=$"min{b.min.ToString("F2")} max{b.max.ToString("F2")}";}
   var cols=t.GetComponents<Collider>(); string cs=string.Join(",",cols.Select(c=>c.GetType().Name+(c.enabled?"":"(off)")+(c.isTrigger?"(trig)":"")));
   s.Append($"{new string(' ',prof)}{nm} act{t.gameObject.activeInHierarchy} lay{t.gameObject.layer} st{(int)UnityEditor.GameObjectUtility.GetStaticEditorFlags(t.gameObject)} {cx} col[{cs}] colsub{t.GetComponentsInChildren<Collider>(true).Length} comps[{string.Join(",",t.GetComponents<Component>().Select(c=>c==null?"null":c.GetType().Name))}]\n");
 }
 foreach (var n in new[]{"Ponto_Reservado","Luzes_Hall","Titulo_Hall.001"}) { var g=GameObject.Find(n); s.Append($"{n}: {(g?g.transform.position.ToString("F2")+" pai "+(g.transform.parent?g.transform.parent.name:"-"):"?")}\n"); }
 return s.ToString(); } }
