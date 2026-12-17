// R3: só leitura — exporta as malhas lite das plantas (local, com UV) para OBJ
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.IO; using System.Globalization;
public static class Script { public static string Run(){ var ci=CultureInfo.InvariantCulture; var log="";
  foreach(var nome in new[]{"PlantaGLB_dypsis","PlantaGLB_monstera_lite","PlantaGLB_strelitzia_lite"}){
    Mesh m=null; foreach(var g in AssetDatabase.FindAssets("t:Mesh",new[]{"Assets/PipaVerse/Cenario/ReeloCity/Malhas"})){ foreach(var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g))) if(o is Mesh mm && mm.name==nome){m=mm;break;} if(m) break; }
    if(!m){ log+="falta "+nome+"\n"; continue; }
    var sb=new StringBuilder(); var v=m.vertices; var uv=m.uv; var t=m.triangles;
    foreach(var x in v) sb.AppendLine("v "+x.x.ToString("F5",ci)+" "+x.y.ToString("F5",ci)+" "+x.z.ToString("F5",ci));
    foreach(var x in uv) sb.AppendLine("vt "+x.x.ToString("F5",ci)+" "+x.y.ToString("F5",ci));
    for(int i=0;i<t.Length;i+=3) sb.AppendLine($"f {t[i]+1}/{t[i]+1} {t[i+1]+1}/{t[i+1]+1} {t[i+2]+1}/{t[i+2]+1}");
    File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/dump/"+nome+".obj",sb.ToString()); log+=nome+" "+AssetDatabase.GetAssetPath(m)+" t"+t.Length/3+"\n"; }
  return log; } }
