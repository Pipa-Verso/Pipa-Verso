// [20/10/2026] R2 — SÓ LEITURA: triângulos (mundo) do meio-fio, topo da calçada, asfalto e sinalização dentro da caixa da Vila -> R2/vila_dump/*.bin
using UnityEngine; using UnityEditor; using System.Linq; using System.IO; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var dir="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R2/vila_dump/"; Directory.CreateDirectory(dir); var log="";
  var cx=new Bounds(); cx.SetMinMax(new Vector3(-96,-2,-111),new Vector3(91,30,75));
  foreach(var (cam,arq) in new[]{("ReeloCityBairros/MalhaViaria/Calcadas","calcadas"),("ReeloCityBairros/MalhaViaria/Asfalto","asfalto"),("ReeloCityBairros/MalhaViaria/Sinalizacao_branca","sin_branca"),("ReeloCityBairros/MalhaViaria/Sinalizacao_amarela","sin_amarela")}){
    var go=GameObject.Find(cam); var mf=go.GetComponent<MeshFilter>(); var mr=go.GetComponent<MeshRenderer>(); var m=mf.sharedMesh; var V=m.vertices; var M=go.transform.localToWorldMatrix; var W=V.Select(v=>M.MultiplyPoint3x4(v)).ToArray();
    using(var w=new BinaryWriter(File.Create(dir+arq+".bin"))){
      w.Write(m.subMeshCount);
      for(int s=0;s<m.subMeshCount;s++){ var t=m.GetTriangles(s); var L=new List<int>(); for(int i=0;i<t.Length;i+=3){ var c=(W[t[i]]+W[t[i+1]]+W[t[i+2]])/3; if(cx.Contains(c)){L.Add(t[i]);L.Add(t[i+1]);L.Add(t[i+2]);} }
        var nm=mr.sharedMaterials[s]?mr.sharedMaterials[s].name:""; w.Write(nm); w.Write(L.Count/3); foreach(var k in L){ var p=W[k]; w.Write(p.x);w.Write(p.y);w.Write(p.z);} log+=$"{arq}[{s}:{nm}]={L.Count/3} "; } }
  }
  return log; } }
