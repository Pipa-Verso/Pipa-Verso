// T7 (20/10/2026) — Laje Nova, RUA CURVADA (LN_Rua_Media): aplica a malha nova gerada por
// tools/agentes_20-10/T7_rua_curva/py/parte2.py. FORA DO PLAY, com a trava.
//  1. backup da cena e dos .asset das malhas mexidas em tools/agentes_20-10/T7_rua_curva/antes/
//  2. recortes.bin: troca o CONTEÚDO das malhas vizinhas (mesmo asset, mesmas referências) pela versão recortada na zona da rua
//  3. rua_nova.bin: cria MalhaViaria/LN_RuaCurva_* (asfalto, calçada+meio-fio, muro, faixas) com os materiais das ruas aprovadas,
//     MeshCollider, camada e flags estáticas do asfalto antigo
//  4. APAGA MalhaViaria/Asfalto_LN_Rua_Media e Calcada_LN_Rua_Media (objetos e .asset)
//  5. salva a cena; confere 0 blocos !u!115
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.Rendering;
using System.IO; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string T7 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T7_rua_curva/";
  static List<(string nome, List<(Vector3[] p, float[] a)> subs)> Ler(string arq) {
    var r = new List<(string, List<(Vector3[], float[])>)>();
    using (var b = new BinaryReader(File.OpenRead(arq))) {
      int nm = b.ReadInt32();
      for (int i = 0; i < nm; i++) {
        var nome = System.Text.Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32())); int ns = b.ReadInt32(); var subs = new List<(Vector3[], float[])>();
        for (int s = 0; s < ns; s++) { int nt = b.ReadInt32(); var p = new Vector3[nt * 3]; for (int k = 0; k < nt * 3; k++) p[k] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
          var a = new float[nt * 3 * 5]; for (int k = 0; k < a.Length; k++) a[k] = b.ReadSingle(); subs.Add((p, a)); }
        r.Add((nome, subs)); } }
    return r;
  }
  static void Encher(Mesh m, Transform t, List<(Vector3[] p, float[] a)> subs) {
    var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var idx = new List<int[]>();
    foreach (var (p, a) in subs) { var I = new int[p.Length];
      for (int k = 0; k < p.Length; k++) { I[k] = V.Count; V.Add(t.InverseTransformPoint(p[k])); U.Add(new Vector2(a[k * 5], a[k * 5 + 1]));
        N.Add(t.InverseTransformDirection(new Vector3(a[k * 5 + 2], a[k * 5 + 3], a[k * 5 + 4])).normalized); }
      idx.Add(I); }
    m.Clear(); m.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
    m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = idx.Count;
    for (int s = 0; s < idx.Count; s++) m.SetTriangles(idx[s], s, false);
    m.RecalculateBounds(); m.RecalculateTangents();
  }
  // T7 (20/10): só troca o CONTEÚDO das malhas LN_RuaCurva_* (mesmos assets/objetos) pelo rua_nova.bin atual. Salva a cena.
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var mv = GameObject.Find("ReeloCityBairros").transform.Find("MalhaViaria"); var sb = new System.Text.StringBuilder();
    foreach (var (nome, subs) in Ler(T7 + "saida/rua_nova.bin")) {
      var t = mv.Find(nome); if (!t) { sb.Append("sem " + nome + " | "); continue; }
      var m = t.GetComponent<MeshFilter>().sharedMesh; Encher(m, t, subs); EditorUtility.SetDirty(m);
      var mc = t.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; }
      sb.Append($"{nome}: {m.vertexCount} vért | "); }
    AssetDatabase.SaveAssets(); var c = mv.gameObject.scene; EditorSceneManager.MarkSceneDirty(c); sb.Append("salva=" + EditorSceneManager.SaveScene(c));
    return sb.ToString();
  }
}
