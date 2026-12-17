using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb=new System.Text.StringBuilder();
  var g=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Guias_meio_fio"); var m=g.GetComponent<MeshFilter>().sharedMesh; var v=m.vertices; var uv=m.uv; var t=m.triangles;
  // tri 29: wall B front
  for (int k=29;k<=30;k++){ int i=k*3; sb.AppendLine($"tri{k}: "+string.Join(" ",new[]{t[i],t[i+1],t[i+2]}.Select(j=>v[j].ToString("F2")+"->"+uv[j].ToString("F3")))); }
  for (int k=8;k<=9;k++){ int i=k*3; sb.AppendLine($"tri{k}: "+string.Join(" ",new[]{t[i],t[i+1],t[i+2]}.Select(j=>v[j].ToString("F2")+"->"+uv[j].ToString("F3")))); }
  var capa=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_FrentesPedra/FrentePedra_G72/capa_100_b/LOD0"); if(capa){ var cm=capa.GetComponent<MeshFilter>().sharedMesh; var cb=cm.bounds; var u=cm.uv; sb.AppendLine($"capa granito bounds={cb.size} esc={capa.transform.lossyScale} uvmin={new Vector2(u.Min(a=>a.x),u.Min(a=>a.y))} uvmax={new Vector2(u.Max(a=>a.x),u.Max(a=>a.y))} mat={capa.GetComponent<Renderer>().sharedMaterial.name}"); }
  var jog=GameObject.Find("Jogador"); sb.AppendLine($"Jogador layer={LayerMask.LayerToName(jog.layer)} comps={string.Join(",",jog.GetComponents<Component>().Select(c=>c.GetType().Name))} ignoraDefault={Physics.GetIgnoreLayerCollision(jog.layer,0)}");
  var cc=jog.GetComponent<CharacterController>(); if(cc) sb.AppendLine($" cc r={cc.radius} h={cc.height} step={cc.stepOffset}");
  var ag=Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(); if(ag) sb.AppendLine($"agente r={ag.radius} h={ag.height} layer={LayerMask.LayerToName(ag.gameObject.layer)} ignoraDefault={Physics.GetIgnoreLayerCollision(ag.gameObject.layer,0)}");
  var s=UnityEngine.AI.NavMesh.GetSettingsByID(0); sb.AppendLine($"navmesh agente r={s.agentRadius} climb={s.agentClimb}");
  sb.AppendLine($"static guias={GameObjectUtility.GetStaticEditorFlags(g)} layer={g.layer}");
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/pre.txt", sb.ToString()); return "ok"; }}
