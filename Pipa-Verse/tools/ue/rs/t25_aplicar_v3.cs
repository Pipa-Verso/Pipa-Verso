// T25 (21/10/2026): troca SÓ as malhas do quarteirão LN_R1_Q1_4 (LOD0/1/2 + colisor) pela versão sem o "morro" (ilha Rua Média x Rua do Muro).
// Edita os .asset NO LUGAR (mesmo GUID). Confere antes que as malhas atuais são as do pacote DE (ninguém mexeu). Salva a cena na mesma chamada.
// DE/PARA: pastas com LN_R1_Q1_4_L0/1/2.bin  (desfazer = trocar DE e PARA)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.Rendering;
using System.IO; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string RAIZ = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T25_rampa/";
  // "Q1_4:aplicado_v2>unity_bins;Q1_5:antes/unity>unity_bins" = "Q1_4:pastaDE>pastaPARA;Q1_5:pastaDE>pastaPARA"
  class Sub { public string mat; public Vector3[] V, N; public Vector2[] UV; public int[] I; }
  static List<Sub> Ler(string arq) {
    var r = new List<Sub>();
    using (var b = new BinaryReader(File.OpenRead(arq))) {
      int ns = b.ReadInt32();
      for (int s = 0; s < ns; s++) {
        var sub = new Sub(); sub.mat = System.Text.Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32())); int nv = b.ReadInt32();
        sub.V = new Vector3[nv]; sub.N = new Vector3[nv]; sub.UV = new Vector2[nv];
        for (int i = 0; i < nv; i++) sub.V[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
        for (int i = 0; i < nv; i++) sub.N[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
        for (int i = 0; i < nv; i++) sub.UV[i] = new Vector2(b.ReadSingle(), b.ReadSingle());
        int ni = b.ReadInt32(); sub.I = new int[ni]; for (int i = 0; i < ni; i++) sub.I[i] = b.ReadInt32(); r.Add(sub); } }
    return r;
  }
  static void Encher(Mesh m, List<Sub> subs, bool semPintura) {
    var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var idx = new List<int[]>();
    foreach (var s in subs) {
      if (semPintura && (s.mat == "faixa_branca" || s.mat == "Faixa_amarela")) continue;
      int o = V.Count; V.AddRange(s.V); N.AddRange(s.N); U.AddRange(s.UV); idx.Add(s.I.Select(k => k + o).ToArray()); }
    m.Clear(); m.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
    m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = idx.Count;
    for (int s = 0; s < idx.Count; s++) m.SetTriangles(idx[s], s, false);
    m.RecalculateBounds(); m.RecalculateTangents(); EditorUtility.SetDirty(m);
  }
  static int Conta(List<Sub> subs, bool semPintura) => subs.Where(s => !(semPintura && (s.mat == "faixa_branca" || s.mat == "Faixa_amarela"))).Sum(s => s.V.Length);
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var log = new System.Text.StringBuilder(); var tarefas = new List<System.Action>(); UnityEngine.SceneManagement.Scene cena = default;
    foreach (var item in "Q1_4:aplicado_v2>unity_bins;Q1_5:antes/unity>unity_bins".Split(';')) {
      var nome = item.Split(':')[0]; var DE = RAIZ + item.Split(':')[1].Split('>')[0] + "/"; var PARA = RAIZ + item.Split('>')[1] + "/";
      var r = Preparar("LN_R1_" + nome, DE, PARA, log, tarefas, out cena); if (r != null) return r + " — NADA foi alterado";
    }
    foreach (var t in tarefas) t();
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
    log.Append($"cena salva={ok}"); return log.ToString();
  }
  static string Preparar(string Q, string DE, string PARA, System.Text.StringBuilder log, List<System.Action> tarefas, out UnityEngine.SceneManagement.Scene cena) {
    var q = GameObject.Find("MalhaViaria/LN_R1_Ruas/" + Q); cena = default; if (!q) return "ERRO: " + Q + " não achado"; cena = q.scene;
    var mfs = new MeshFilter[3]; var de = new List<Sub>[3]; var para = new List<Sub>[3];
    for (int k = 0; k < 3; k++) {
      var t = q.transform.Find(Q + "_LOD" + k); if (!t) return "ERRO: falta " + Q + " LOD" + k;
      mfs[k] = t.GetComponent<MeshFilter>(); de[k] = Ler(DE + Q + "_L" + k + ".bin"); para[k] = Ler(PARA + Q + "_L" + k + ".bin");
      int atual = mfs[k].sharedMesh.vertexCount, esperado = Conta(de[k], false);
      if (atual != esperado) return $"ERRO: {Q} LOD{k} tem {atual} vértices, esperado {esperado} (alguém mexeu?) — nada feito";
      var mr = t.GetComponent<MeshRenderer>();
      if (mr.sharedMaterials.Length != para[k].Count || !de[k].Select(s => s.mat).SequenceEqual(para[k].Select(s => s.mat))) return $"ERRO: submalhas de LOD{k} mudaram de ordem — nada feito";
    }
    var mc = q.GetComponent<MeshCollider>(); if (!mc || !mc.sharedMesh) return "ERRO: sem colisor";
    if (mc.sharedMesh.vertexCount != Conta(de[1], true)) return $"ERRO: colisor tem {mc.sharedMesh.vertexCount} vértices, esperado {Conta(de[1], true)} — nada feito";
    tarefas.Add(() => {
      for (int k = 0; k < 3; k++) { var m = mfs[k].sharedMesh; int a = m.vertexCount; Encher(m, para[k], false); log.Append($"{Q} LOD{k}: {a} -> {m.vertexCount} vértices\n"); }
      var col = mc.sharedMesh; int c0 = col.vertexCount; Encher(col, para[1], true); mc.sharedMesh = null; mc.sharedMesh = col; log.Append($"{Q} colisor: {c0} -> {col.vertexCount}\n");
      q.GetComponent<LODGroup>().RecalculateBounds(); });
    return null;
  }
}
