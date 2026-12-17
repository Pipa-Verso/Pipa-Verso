// só leitura: triângulos do topo de asfalto/calçada da MalhaViaria com o material, para conferir a divisão numa planta
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("ReeloCityBairros").transform.Find("MalhaViaria"); var bw = new System.IO.BinaryWriter(System.IO.File.Create("D:/Pipa Verse/Pipa-Verse/tools/mapeamento/regioes_dump.bin")); int n = 0;
  foreach (Transform t in raiz) { var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>(); if (!mr || !mf) continue; var ms = mr.sharedMaterials; var V = mf.sharedMesh.vertices;
    for (int s = 0; s < ms.Length - 1; s++) { if (!ms[s] || !ms[s].name.StartsWith("Rua_")) continue; int cod = ms[s].name.GetHashCode() & 0xffff; var tri = mf.sharedMesh.GetTriangles(s);
      for (int i = 0; i < tri.Length; i += 3) { bw.Write((ushort)cod); for (int q = 0; q < 3; q++) { var p = t.TransformPoint(V[tri[i + q]]); bw.Write(p.x); bw.Write(p.z); } n++; } } }
  bw.Close(); var nomes = string.Join(",", new[] { "Rua_Asfalto", "Rua_Asfalto_Vila", "Rua_Asfalto_Centro", "Rua_Asfalto_LajeNova", "Rua_Calcada", "Rua_Calcada_Vila", "Rua_Calcada_LajeNova", "Rua_Calcada_Centro", "Rua_Calcada_Arena" }.Select(x => x + "=" + (x.GetHashCode() & 0xffff)));
  return n + " " + nomes; } }
