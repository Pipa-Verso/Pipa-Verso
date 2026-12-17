// [20/10/2026] R2 — SÓ LEITURA: triângulos de Asfalto/Calcadas/Objeto_4_Pedras/Calcada_encosto_T1/Preenchimento_frestas nas duas frentes.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run(){
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sb=new StringBuilder();
    string[] nomes={"ReeloCityBairros/MalhaViaria/Asfalto","ReeloCityBairros/MalhaViaria/Calcadas","ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras","ReeloCityBairros/MalhaViaria/Calcada_encosto_T1","ReeloCityBairros/MalhaViaria/Preenchimento_frestas","ReeloCityBairros/MalhaViaria/Sinalizacao_branca","ReeloCityBairros/MalhaViaria/Sinalizacao_amarela"};
    foreach(var nm in nomes){
      var go=GameObject.Find(nm); if(!go){sb.AppendLine("SEM "+nm); continue;}
      var mf=go.GetComponent<MeshFilter>(); var m=mf.sharedMesh; var mr=go.GetComponent<MeshRenderer>(); var M=go.transform.localToWorldMatrix; var V=m.vertices;
      sb.AppendLine($"## {nm} mesh={m.name} v={m.vertexCount} sub={m.subMeshCount} mats={string.Join(",",mr.sharedMaterials.Select(x=>x?x.name:"null"))} path={AssetDatabase.GetAssetPath(m)}");
      foreach(var (zn,x0,x1) in new[]{("MEC",-12.5f,0.5f),("G131",-44.5f,-35f)}){
        for(int s=0;s<m.subMeshCount;s++){ var t=m.GetTriangles(s); int c=0; var linhas=new List<string>();
          for(int i=0;i<t.Length;i+=3){ var a=M.MultiplyPoint3x4(V[t[i]]); var b=M.MultiplyPoint3x4(V[t[i+1]]); var cc=M.MultiplyPoint3x4(V[t[i+2]]); var ce=(a+b+cc)/3;
            float mnx=Mathf.Min(a.x,b.x,cc.x), mxx=Mathf.Max(a.x,b.x,cc.x), mnz=Mathf.Min(a.z,b.z,cc.z), mxz=Mathf.Max(a.z,b.z,cc.z);
            if(mxx<x0||mnx>x1||mxz<57.4f||mnz>59.2f) continue; c++;
            if(linhas.Count<14) linhas.Add($"  [{a.x:F2},{a.y:F3},{a.z:F2}] [{b.x:F2},{b.y:F3},{b.z:F2}] [{cc.x:F2},{cc.y:F3},{cc.z:F2}]"); }
          if(c>0){ sb.AppendLine($" {zn} sub{s} ({mr.sharedMaterials[s]?.name}) tri={c}"); foreach(var l in linhas) sb.AppendLine(l); }
        }
      }
    }
    return sb.ToString();
  }
}
