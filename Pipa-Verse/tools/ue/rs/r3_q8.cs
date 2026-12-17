using UnityEngine; using System.Linq; using System.IO; using Newtonsoft.Json.Linq;
public static class Script { public static string Run(){ var r=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Guarnicoes").transform; var a=new JArray();
  foreach(Transform t in r){ var m=t.Find("LOD0").GetComponent<MeshFilter>().sharedMesh.name; a.Add(new JObject{["nome"]=t.name,["mod"]=m,["prof"]=t.localScale.z*0.025f}); }
  File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/dump/guarn_prof.json",a.ToString()); return "ok "+a.Count; } }
