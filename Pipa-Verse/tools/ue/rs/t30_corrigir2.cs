using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions;
// 29/10/2026 T30 (prédios flutuando/sobrepostos + colisão). @ARG@ = simular|aplicar
// A) prédios do Centro (PrediosNovos) flutuando: desce a raiz até a base do LOD0 tocar o chão MAIS BAIXO sob a planta (raios só no chão real:
//    calçada/asfalto/lote; colisores de outros prédios não contam). Nenhum sobe (os enterrados de propósito ficam).
// B) prédios do Centro um DENTRO do outro: desloca em X/Z o prédio novo (Sketchfab) só o necessário para sair do vizinho (lista MOVER).
// C) colisão: portas/portões de folha única (malha de 4 vértices, espessura 0: o CharacterController passa por trás) viram BoxCollider de 8 cm;
//    peças sólidas sem colisor que o teste de cápsula atravessou viram BoxCollider da própria peça (caixa d'água, vidros, toldo, botijão...).
// Tudo em UMA chamada, termina com SaveScene. Sem Play.
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static readonly Regex CHAO = new Regex(@"^(Chao|inst24|Quadras_novas_lotes|Asfalto|Calcada|Piso|Patamar|Alameda|Pracas|Praca_piso|Praca_Piso|Rua|R2_|LN_R1|Trilha|Canteiros)");
  static readonly Regex RUA = new Regex(@"^(Asfalto|Rua|R2_)");
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static bool EhLod(Renderer r) { var t = r.transform; for (int k = 0; k < 3 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("LOD2") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  static readonly string[] Grupos = { "ReeloCityBairros/CasasNovas/Quadras", "ReeloCityBairros/CasasNovas/Quadras_T07", "ReeloCityBairros/CasasNovas/Praca", "ReeloCityBairros/CasasNovas/LajeNova_Favela", "ReeloCityBairros/CasasNovas/LajeNova",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos", "ReeloCityBairros/Bairro_Centro/PrediosReais", "ReeloCityBairros/Bairro_Centro/Elevadores_Torres", "ReeloCityBairros/Bairro_LajeNova", "Lojas_Rodas" };
  // B) deslocamentos (preenchidos pela medição interpen_regiao): nome | dx | dz
  static readonly string[] MOVER_OFF = { "Predio_203_genipabu_build|9|0", "Predio_95_residential_complex_modern_apartment_bui|-4.24|-4.24", "Predio_83_residential_complex_modern_apartment_bui|3.44|-8.31", "Predio_248_classic_argentine_corner_building_3d_iso|0|6.5", "Predio_93_mega_moduler_apartment_building|0|5" };
  static readonly string[] DESCER = { };
  static readonly HashSet<string> PORTAS = new HashSet<string> { "Vila_Casa1_Materiais.004", "Vila_Casa1_Materiais.005", "Vila_Casa2_Materiais.009", "Vila_Casa2_Materiais.010" };
  static void Ler(Mesh s, out Vector3[] v, out int[] t) {
    if (s.isReadable) { v = s.vertices; t = s.triangles; return; }
    using (var arr = Mesh.AcquireReadOnlyMeshData(s)) { var d = arr[0]; var nv = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(nv); v = nv.ToArray(); nv.Dispose();
      var l = new List<int>(); for (int k = 0; k < d.subMeshCount; k++) { var sm = d.GetSubMesh(k); if (sm.topology != MeshTopology.Triangles) continue; var ix = new Unity.Collections.NativeArray<int>(sm.indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(ix, k); l.AddRange(ix); ix.Dispose(); } t = l.ToArray(); }
  }
  static Mesh Dupla(Mesh s) { var m = new Mesh(); m.name = s.name + "_T30dupla"; Ler(s, out var v, out var t); if (v.Length > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
    var r = new int[t.Length * 2]; System.Array.Copy(t, r, t.Length); for (int i = 0; i < t.Length; i += 3) { r[t.Length + i] = t[i]; r[t.Length + i + 1] = t[i + 2]; r[t.Length + i + 2] = t[i + 1]; }
    m.vertices = v; m.triangles = r; m.RecalculateBounds(); return m; }
  static readonly HashSet<string> DUPLA = new HashSet<string> { "Vila_Casa1_Materiais", "Vila_Casa1_Materiais.001", "Vila_Casa2_Materiais.007", "Vila_Casa2_Materiais.008", "Vila_Casa3_parede_casa" };
  static readonly string[] GRUPOS_CASAS = { };
  // C2) peças que a cápsula atravessou (arquivo pecas_caixa.txt: caminho completo do renderer por linha)
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    bool aplicar = "@ARG@" == "aplicar"; var log = new StringBuilder(); var I = System.Globalization.CultureInfo.InvariantCulture;
    var predCols = new HashSet<Collider>();
    foreach (var g in Grupos) { var go = GameObject.Find(g); if (go) foreach (var c in go.GetComponentsInChildren<Collider>(true)) predCols.Add(c); }
    foreach (var t in GameObject.Find("ReeloCityBairros/Bairro_Centro").transform.Cast<Transform>()) if (t.name.StartsWith("Predio_") || t.name.StartsWith("Torre_") || t.name.StartsWith("Terraco_")) foreach (var c in t.GetComponentsInChildren<Collider>(true)) predCols.Add(c);
    int nA = 0, nB = 0, nC1 = 0, nC2 = 0;
    // ---------- B) deslocar sobrepostos ----------
    var pn = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos").transform;
    foreach (var m in new string[0]) { if (string.IsNullOrEmpty(m)) continue; var a = m.Split('|'); var u = pn.Find(a[0]); if (!u) { log.AppendLine("B NAO " + a[0]); continue; }
      var d = new Vector3(float.Parse(a[1], I), 0, float.Parse(a[2], I)); log.AppendLine($"B {a[0]} pos {u.position:F2} -> {(u.position + d):F2}");
      if (aplicar) { Undo.RecordObject(u, "t30"); u.position += d; } nB++; }
    if (aplicar) Physics.SyncTransforms();
    // ---------- A) assentar no chão ----------
    foreach (var caminhoU in DESCER) { var u = GameObject.Find(caminhoU)?.transform; if (!u) { log.AppendLine("A NAO " + caminhoU); continue; } // T14 (agente de cenário)
      var rends = u.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && !EhLod(r)).ToArray(); if (rends.Length == 0) continue;
      var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
      float base0 = b.min.y; float gMin = 1e9f, gMax = -1e9f; int nPts = 0, nRua = 0;
      for (float fx = -0.9f; fx <= 0.91f; fx += 0.3f) for (float fz = -0.9f; fz <= 0.91f; fz += 0.3f) {
        var o = new Vector3(b.center.x + fx * b.extents.x, b.max.y + 2f, b.center.z + fz * b.extents.z);
        var hits = Physics.RaycastAll(o, Vector3.down, b.size.y + 30f, MASK, QueryTriggerInteraction.Ignore).Where(h => !predCols.Contains(h.collider) && CHAO.IsMatch(h.collider.name)).OrderByDescending(h => h.point.y).ToArray();
        if (hits.Length == 0) continue; var h0 = hits[0]; if (h0.point.y > base0 + 1.5f) continue; nPts++;
        gMin = Mathf.Min(gMin, h0.point.y); gMax = Mathf.Max(gMax, h0.point.y); if (RUA.IsMatch(h0.collider.name)) nRua++; }
      if (nPts == 0) { log.AppendLine($"A {u.name} sem chão medido"); continue; }
      float dy = gMin - base0; // <0 = flutua
      string st = dy < -0.02f ? "DESCE" : "ok";
      log.AppendLine($"A {u.name}\tbase={base0:F3}\tchao_min={gMin:F3}\tchao_max={gMax:F3}\tvao={-dy:F3}\tpontos={nPts}\tsobre_rua={nRua}\t{st}");
      if (st == "DESCE") { nA++; if (aplicar) { Undo.RecordObject(u, "t30"); u.position += new Vector3(0, dy, 0); } }
    }
    // ---------- C1) portas de folha única ----------
    foreach (var g in GRUPOS_CASAS) { var go = GameObject.Find(g); if (!go) continue;
      foreach (var mc in go.GetComponentsInChildren<MeshCollider>(true)) { if (!mc.sharedMesh || !PORTAS.Contains(mc.sharedMesh.name)) continue;
        var mb = mc.sharedMesh.bounds; var s = mb.size; var ls = mc.transform.lossyScale; var sz = new Vector3(Mathf.Abs(s.x * ls.x), Mathf.Abs(s.y * ls.y), Mathf.Abs(s.z * ls.z));
        int ax = sz.x <= sz.y && sz.x <= sz.z ? 0 : (sz.y <= sz.z ? 1 : 2); var nova = s; nova[ax] = 0.08f / Mathf.Max(1e-4f, Mathf.Abs(ls[ax]));
        nC1++; if (!aplicar) continue;
        var go2 = mc.gameObject; bool en = mc.enabled; Undo.DestroyObjectImmediate(mc);
        var bc = Undo.AddComponent<BoxCollider>(go2); bc.center = mb.center; bc.size = nova; bc.enabled = en; } }
    // ---------- C3) paredes de face única -> face dupla (mesma forma, nenhum vão fechado) ----------
    int nC3 = 0; var cache = new Dictionary<Mesh, Mesh>(); var novas = new List<Mesh>();
    foreach (var g in GRUPOS_CASAS) { var go = GameObject.Find(g); if (!go) continue;
      foreach (var mc in go.GetComponentsInChildren<MeshCollider>(true)) { if (!mc.sharedMesh || mc.convex || !DUPLA.Contains(mc.sharedMesh.name)) continue;
        nC3++; if (!aplicar) continue;
        if (!cache.TryGetValue(mc.sharedMesh, out var d)) { d = Dupla(mc.sharedMesh); cache[mc.sharedMesh] = d; novas.Add(d); }
        Undo.RecordObject(mc, "t30"); mc.sharedMesh = d; } }
    log.AppendLine($"C3 paredes face dupla: {nC3} colisores, {cache.Count} malhas");
    // ---------- C2) peças sólidas sem colisor: MeshCollider com a forma EXATA da peça, face dupla (não cria parede invisível) ----------
    var arq = PASTA + "pecas_caixa2.txt"; var vistos = new HashSet<GameObject>();
    if (System.IO.File.Exists(arq)) foreach (var linha in System.IO.File.ReadAllLines(arq)) { var p = linha.Trim(); if (p.Length == 0 || p.StartsWith("#")) continue;
      var ab = p.Split(new[] { "::" }, System.StringSplitOptions.None); var un = GameObject.Find(ab[0]); if (!un) { log.AppendLine("C2 NAO " + p); continue; }
      var alvos = ab.Length > 1 ? un.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name == ab[1] && !EhLod(f.GetComponent<Renderer>())).Select(f => f.gameObject).ToList() : new List<GameObject> { un };
      foreach (var go in alvos) { if (!vistos.Add(go)) continue; var mf = go.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var mcx = go.GetComponent<MeshCollider>();
        if (mcx && !mcx.convex && mcx.sharedMesh && !mcx.sharedMesh.name.Contains("dupla")) { nC2++; log.AppendLine("C2 dupla em colisor existente " + Caminho(go.transform)); if (aplicar) { var src = mcx.sharedMesh; if (!cache.TryGetValue(src, out var d0)) { d0 = Dupla(src); cache[src] = d0; novas.Add(d0); } Undo.RecordObject(mcx, "t30"); mcx.sharedMesh = d0; } continue; }
        if (go.GetComponent<Collider>()) continue;
        nC2++; log.AppendLine("C2 " + Caminho(go.transform) + " tri=" + (mf.sharedMesh.triangles.Length / 3)); if (!aplicar) continue;
        if (!cache.TryGetValue(mf.sharedMesh, out var d)) { d = Dupla(mf.sharedMesh); cache[mf.sharedMesh] = d; novas.Add(d); }
        var mc = Undo.AddComponent<MeshCollider>(go); mc.sharedMesh = d; } }
    if (aplicar && novas.Count > 0) { System.IO.Directory.CreateDirectory("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/Colisao_T30");
      var cam = "Assets/PipaVerse/Cenario/Colisao_T30/colisao_face_dupla_t30_3.asset"; AssetDatabase.CreateAsset(novas[0], cam); for (int k = 1; k < novas.Count; k++) AssetDatabase.AddObjectToAsset(novas[k], cam); AssetDatabase.SaveAssets(); }
    var cab = $"modo={(aplicar ? "APLICAR" : "simular")} A_descer={nA} B_mover={nB} C1_portas={nC1} C2_pecas={nC2} C3_paredes={nC3}";
    if (aplicar) { var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); cab += " SALVO"; }
    System.IO.File.WriteAllText(PASTA + "corrigir2_" + (aplicar ? "aplicar" : "simular") + ".txt", cab + "\n" + log);
    return cab;
  }
}
