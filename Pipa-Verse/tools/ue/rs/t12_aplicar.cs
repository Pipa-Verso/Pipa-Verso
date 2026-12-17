// [20/10/2026] T12 — FINAL DA RUA (Laje Nova): aplica o que tools/agentes_20-10/T12/py gerou. Fora do Play, com a trava.
//  ARG "simular" = só lista; "aplicar" = grava.
//  1) pista 7 m + calçadas 2 m + meio-fio (rua12.bin) nos objetos Asfalto_Rampa_Direita / Calcada_Rampa_Direita (malhas novas T12_*)
//     + faixa amarela contínua (Sinalizacao_Final_T12)
//  2) Patamar_Medio recortado pelo corredor novo (patamar_cortado12.bin: arrimo + mureta onde desce > 0,6 m)
//  3) malhas existentes recortadas sob a rua nova (saida/recorte/<k>.bin, lista em saida/dump/lista.txt)
//  4) casas e objetos pequenos que invadem a pegada: APAGADOS (lista no retorno)
//  5) postes da rede elétrica no caminho: vão para a calçada; fios dos vãos ligados a eles acompanham (deformação linear)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string T12 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T12/saida/";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/T12/";
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static List<Vector2[]> Aneis(JToken j) => j.Select(p => p.Select(c => new Vector2((float)c[0], (float)c[1])).ToArray()).ToList();
  static bool Dentro(List<Vector2[]> polys, float x, float z) { foreach (var Pp in polys) { bool d = false; for (int i = 0, j = Pp.Length - 1; i < Pp.Length; j = i++) if (((Pp[i].y > z) != (Pp[j].y > z)) && (x < (Pp[j].x - Pp[i].x) * (z - Pp[i].y) / (Pp[j].y - Pp[i].y) + Pp[i].x)) d = !d; if (d) return true; } return false; }
  static Mesh Salvar(Mesh m, string nome) {
    if (!AssetDatabase.IsValidFolder(PASTA.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/Recortes", "T12");
    var arq = PASTA + nome + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); m.name = nome; AssetDatabase.CreateAsset(m, arq); return m;
  }
  // bin "mundo": nv, ns, (x y z u v) | ou com normais (x y z nx ny nz u v)
  static Mesh LerMalha(System.IO.BinaryReader br, Matrix4x4 W, bool comNormal) {
    int nv = br.ReadInt32(), ns = br.ReadInt32(); var V = new Vector3[nv]; var N = new Vector3[nv]; var U = new Vector2[nv];
    for (int i = 0; i < nv; i++) { V[i] = W.MultiplyPoint3x4(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()));
      if (comNormal) N[i] = W.MultiplyVector(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle())).normalized; U[i] = new Vector2(br.ReadSingle(), br.ReadSingle()); }
    var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.vertices = V; m.uv = U; m.subMeshCount = ns;
    for (int s = 0; s < ns; s++) { int n = br.ReadInt32(); var T = new int[n]; for (int k = 0; k < n; k++) T[k] = br.ReadInt32(); m.SetTriangles(T, s); }
    if (comNormal) m.normals = N; else m.RecalculateNormals();
    m.RecalculateTangents(); m.RecalculateBounds(); return m;
  }
  static void Trocar(GameObject go, Mesh m) { go.GetComponent<MeshFilter>().sharedMesh = m; var mc = go.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = m; }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = "@ARG@" == "aplicar"; var log = new System.Text.StringBuilder(aplicar ? "APLICADO\n" : "SIMULAÇÃO\n");
    var R = JObject.Parse(System.IO.File.ReadAllText(T12 + "recorte12.json")); var PEG = Aneis(R["pegada"]);
    var mv = GameObject.Find("ReeloCityBairros/MalhaViaria").transform; var ln = GameObject.Find("ReeloCityBairros/Bairro_LajeNova").transform;
    var goA = mv.Find("Asfalto_Rampa_Direita").gameObject; var goC = mv.Find("Calcada_Rampa_Direita").gameObject;
    var matAsf = goA.GetComponent<MeshRenderer>().sharedMaterials[0]; var matsCal = goC.GetComponent<MeshRenderer>().sharedMaterials;
    var matFaixa = mv.Find("Sinalizacao_amarela").GetComponent<MeshRenderer>().sharedMaterials[0];
    log.Append($"materiais: {matAsf.name} | {string.Join(",", matsCal.Select(x => x.name))} | {matFaixa.name}\n");
    // ---------- 4) casas e objetos que invadem a pegada (vértice dentro da pegada, abaixo de 4,5 m acima do chão) ----------
    var apagar = new List<GameObject>();
    foreach (var raizNome in new[] { "ReeloCityBairros/CasasNovas/LajeNova", "ReeloCityBairros/CasasNovas/LajeNova_mais" }) {
      var raiz = GameObject.Find(raizNome); if (!raiz) continue;
      foreach (Transform casa in raiz.transform) {
        int dentro = 0;
        foreach (var mf in casa.GetComponentsInChildren<MeshFilter>(false)) { var m = mf.sharedMesh; if (!m || !m.isReadable) continue; var r = mf.GetComponent<Renderer>(); if (!r || !r.enabled) continue;
          var b = r.bounds; if (b.max.x < 38 || b.min.x > 108 || b.max.z < 300 || b.min.z > 334) continue;
          var M = mf.transform.localToWorldMatrix; foreach (var v in m.vertices) { var w = M.MultiplyPoint3x4(v); if (Dentro(PEG, w.x, w.z)) dentro++; } }
        if (dentro > 0) { apagar.Add(casa.gameObject); log.Append($"CASA {casa.name}: {dentro} vértices na pegada\n"); }
      }
    }
    foreach (Transform t in ln) {
      if (!(t.name.StartsWith("Vaso") || t.name.StartsWith("Arbusto") || t.name.StartsWith("Banco") || t.name.StartsWith("Lixeira") || t.name.StartsWith("PosteEnergia") || t.name.StartsWith("Ramal_") || t.name.StartsWith("Caixa"))) continue;
      var rs = t.GetComponentsInChildren<Renderer>(false); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      if (b.size.magnitude > 15f) continue;
      bool hit = Dentro(PEG, b.center.x, b.center.z) || Dentro(PEG, b.min.x, b.min.z) || Dentro(PEG, b.max.x, b.max.z) || Dentro(PEG, b.min.x, b.max.z) || Dentro(PEG, b.max.x, b.min.z);
      if (hit) { apagar.Add(t.gameObject); log.Append($"OBJETO {t.name} ({b.center.x:F1},{b.center.y:F1},{b.center.z:F1})\n"); }
    }
    // ---------- 5) postes: destino na calçada nova (x, z, cota da calçada) ----------
    var postes = new Dictionary<string, Vector3> { { "0427", new Vector3(58.823f, 4.822f, 319.955f) }, { "0428", new Vector3(63.160f, 4.321f, 327.616f) },
      { "0429", new Vector3(91.346f, 0.807f, 321.981f) }, { "0430", new Vector3(101.301f, 0.41f, 307.706f) }, { "0433", new Vector3(92.80f, 0.40f, 309.40f) } };
    var rpost = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Postes").transform; var delta = new Dictionary<string, Vector3>(); var base0 = new Dictionary<string, Vector3>();
    foreach (Transform p in rpost) {
      var id = p.name.Replace("Poste_RE_", ""); var rr = p.GetComponent<Renderer>(); if (!rr) continue;
      base0[id] = new Vector3(rr.bounds.center.x, rr.bounds.min.y, rr.bounds.center.z);
      if (postes.TryGetValue(id, out var alvo)) { delta[id] = alvo - base0[id]; log.Append($"POSTE {id}: ({base0[id].x:F2},{base0[id].y:F2},{base0[id].z:F2}) -> ({alvo.x:F2},{alvo.y:F2},{alvo.z:F2}) Δ {delta[id].magnitude:F2} m\n"); }
    }
    var fios = new List<(Transform t, string a, string b)>();
    foreach (Transform f in GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Fiacao").transform) {
      var nm = f.name.Replace("Fios_RE_", "").Split('_'); if (nm.Length < 2) continue;
      if (delta.ContainsKey(nm[0]) || delta.ContainsKey(nm[1])) { fios.Add((f, nm[0], nm[1])); log.Append($"FIO {f.name} acompanha\n"); }
    }
    // conferência: as malhas a recortar têm que ser as MESMAS do dump (ninguém mexeu entre o dump e agora)
    foreach (var linha in System.IO.File.ReadAllLines(T12 + "dump/lista.txt")) {
      var c = linha.Split('|'); if (c.Length < 5) continue; var go = GameObject.Find(c[1]); if (!go) return "ABORTADO: sumiu " + c[1];
      var m = go.GetComponent<MeshFilter>().sharedMesh; if (m.name != c[3] || "v" + m.vertexCount != c[4]) return $"ABORTADO: {c[1]} mudou depois do dump ({m.name} v{m.vertexCount} x {c[3]} {c[4]}) — refazer dump";
    }
    // rede do trânsito (gerada do arquivo vivo por rede12.py)
    var redeSrc = T12 + "rede_trafego.json"; var redeDst = "Assets/PipaVerse/Resources/Trafego/rede_trafego.json";
    if (!System.IO.File.Exists(redeSrc)) return "ABORTADO: sem saida/rede_trafego.json";
    using (var md5 = System.Security.Cryptography.MD5.Create()) { var h = System.BitConverter.ToString(md5.ComputeHash(System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(redeDst)))).Replace("-", "").ToLower();
      if (h != System.IO.File.ReadAllText(T12 + "rede_src.md5").Trim()) return "ABORTADO: rede_trafego.json mudou depois do rede12.py — rodar de novo"; }
    if (!aplicar) { log.Append($"apagar {apagar.Count}, postes {delta.Count}, fios {fios.Count}\n"); return log.ToString(); }

    // ---------- 1) rua nova ----------
    using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(T12 + "rua12.bin"))) {
      br.ReadInt32();
      var mA = Salvar(LerMalha(br, goA.transform.worldToLocalMatrix, false), "T12_Asfalto_Final"); Trocar(goA, mA); goA.GetComponent<MeshRenderer>().sharedMaterials = new[] { matAsf };
      var mC = Salvar(LerMalha(br, goC.transform.worldToLocalMatrix, false), "T12_Calcada_Final"); Trocar(goC, mC); goC.GetComponent<MeshRenderer>().sharedMaterials = new[] { matsCal[0], matsCal[matsCal.Length - 1] };
      var sinT = mv.Find("Sinalizacao_Final_T12"); if (!sinT) { var g = new GameObject("Sinalizacao_Final_T12"); g.transform.SetParent(mv, false); g.AddComponent<MeshFilter>(); var mr = g.AddComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; sinT = g.transform; }
      sinT.gameObject.isStatic = goA.isStatic; GameObjectUtility.SetStaticEditorFlags(sinT.gameObject, GameObjectUtility.GetStaticEditorFlags(goA)); sinT.gameObject.layer = goA.layer;
      var mS = Salvar(LerMalha(br, sinT.worldToLocalMatrix, false), "T12_Faixa_Final"); sinT.GetComponent<MeshFilter>().sharedMesh = mS; sinT.GetComponent<MeshRenderer>().sharedMaterials = new[] { matFaixa };
      log.Append($"rua: asfalto v{mA.vertexCount} calçada v{mC.vertexCount} faixa v{mS.vertexCount}\n");
    }
    // ---------- 2) patamar ----------
    var pm = ln.GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "Patamar_Medio");
    using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(T12 + "patamar_cortado12.bin"))) { var m = Salvar(LerMalha(br, pm.transform.worldToLocalMatrix, false), "T12_Patamar_Medio_corte"); Trocar(pm.gameObject, m); log.Append($"patamar v{m.vertexCount}\n"); }
    // ---------- 3) recortes ----------
    foreach (var linha in System.IO.File.ReadAllLines(T12 + "dump/lista.txt")) {
      var c = linha.Split('|'); if (c.Length < 3) continue; var k = c[0]; var go = GameObject.Find(c[1]); var arq = T12 + "recorte/" + k + ".bin";
      if (!go || !System.IO.File.Exists(arq)) { log.Append($"recorte {k} FALTA\n"); continue; }
      using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(arq))) {
        var m = LerMalha(br, go.transform.worldToLocalMatrix, true); var nome = "T12_" + go.transform.parent.name + "_" + go.name;
        if (m.triangles.Length == 0) { apagar.Add(go); log.Append($"recorte {go.name}: ficou vazio (tudo sob a rua nova) -> apagado\n"); continue; }
        Trocar(go, Salvar(m, nome)); log.Append($"recorte {go.name}: v{m.vertexCount}\n"); }
    }
    // ---------- 5) postes e fios ----------
    foreach (Transform p in rpost) { var id = p.name.Replace("Poste_RE_", ""); if (delta.TryGetValue(id, out var d)) p.position += d; }
    int nfio = 0;
    foreach (var (t, a, b) in fios) {
      Vector3 A = base0.ContainsKey(a) ? base0[a] : Vector3.zero, B = base0.ContainsKey(b) ? base0[b] : Vector3.zero;
      Vector3 dA = delta.ContainsKey(a) ? delta[a] : Vector3.zero, dB = delta.ContainsKey(b) ? delta[b] : Vector3.zero;
      var ab = new Vector2(B.x - A.x, B.z - A.z); float L2 = Mathf.Max(ab.sqrMagnitude, 1e-4f);
      foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) {
        var m = Object.Instantiate(mf.sharedMesh); var V = m.vertices; var M = mf.transform.localToWorldMatrix; var W = mf.transform.worldToLocalMatrix;
        for (int i = 0; i < V.Length; i++) { var w = M.MultiplyPoint3x4(V[i]); float u = Mathf.Clamp01(Vector2.Dot(new Vector2(w.x - A.x, w.z - A.z), ab) / L2); V[i] = W.MultiplyPoint3x4(w + dA * (1 - u) + dB * u); }
        m.vertices = V; m.RecalculateBounds(); mf.sharedMesh = Salvar(m, "T12_" + t.name + "_" + mf.name + "_" + (nfio++));
      }
    }
    // ---------- 4) apagar ----------
    foreach (var g in apagar) Object.DestroyImmediate(g);
    System.IO.File.Copy(redeSrc, System.IO.Path.GetFullPath(redeDst), true); AssetDatabase.ImportAsset(redeDst); log.Append("rede_trafego.json copiada\n");
    AssetDatabase.SaveAssets();
    var cena = goA.scene; EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    log.Append($"apagados {apagar.Count}; postes {delta.Count}; fios {fios.Count}; cena salva\n");
    return log.ToString();
  }
}
