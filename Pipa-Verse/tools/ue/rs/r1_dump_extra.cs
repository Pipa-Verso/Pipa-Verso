// R1 (20/10) copia do t7_malhas_dump: só leitura, FORA DO PLAY — grava as malhas (mundo) dos objetos de rua/chão da Laje Nova para recorte em Python
// saída tools/agentes_20-10/R1/dump_extra/<nome>.bin : int nv, int nsub, [nv*3 pos mundo], [nv*2 uv0 (0 se não tem)], [nv*3 normal mundo], por sub: int n, n*int
//        + meta.json (caminho, asset, materiais, atributos)
using UnityEngine; using UnityEditor; using System.Linq; using System.IO; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var raiz = GameObject.Find("ReeloCityBairros").transform; var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/dump_extra/"; Directory.CreateDirectory(dir);
  var lista = "Bairro_LajeNova/Bandeirinhas_Patio".Split(','); var meta = new System.Text.StringBuilder("{");
  foreach (var cam in lista) { var t = raiz.Find(cam); if (!t) { meta.Append($"\"{cam}\":null,"); continue; }
    var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>(); var m = mf.sharedMesh; var V = m.vertices; var UV = m.uv; var NN = m.normals;
    var nome = cam.Replace("/", "__");
    using (var w = new BinaryWriter(File.Create(dir + nome + ".bin"))) {
      w.Write(V.Length); w.Write(m.subMeshCount);
      foreach (var v in V) { var p = t.TransformPoint(v); w.Write(p.x); w.Write(p.y); w.Write(p.z); }
      for (int i = 0; i < V.Length; i++) { var u = UV != null && UV.Length == V.Length ? UV[i] : Vector2.zero; w.Write(u.x); w.Write(u.y); }
      for (int i = 0; i < V.Length; i++) { var nn = NN != null && NN.Length == V.Length ? t.TransformDirection(NN[i]) : Vector3.up; w.Write(nn.x); w.Write(nn.y); w.Write(nn.z); }
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); w.Write(tr.Length); foreach (var k in tr) w.Write(k); } }
    var attrs = string.Join(" ", m.GetVertexAttributes().Select(a => a.attribute.ToString()));
    var mc = t.GetComponent<MeshCollider>();
    meta.Append($"\"{cam}\":{{\"asset\":\"{AssetDatabase.GetAssetPath(m)}\",\"mesh\":\"{m.name}\",\"mats\":\"{string.Join("|", mr.sharedMaterials.Select(x => x ? x.name : "null"))}\",\"attrs\":\"{attrs}\",\"col\":{(mc ? "\"" + (mc.sharedMesh ? mc.sharedMesh.name : "null") + "\"" : "null")},\"static\":{(int)GameObjectUtility.GetStaticEditorFlags(t.gameObject)},\"layer\":{t.gameObject.layer},\"pos\":\"{t.position}\",\"rot\":\"{t.rotation.eulerAngles}\",\"esc\":\"{t.lossyScale}\"}},");
  }
  File.WriteAllText(dir + "meta.json", meta.ToString().TrimEnd(',') + "}"); return "ok";
} }
