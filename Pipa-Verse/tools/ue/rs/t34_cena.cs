// t34 (12/11/2026) Eduardo: "Tá faltando o solo aqui nessa parte, só tem grama voando aí." (Laje Nova, tufos do G1).
// UM script (fora do Play): mede, decide e aplica, termina com SaveScene. Abre a ReeloCity aditiva se não estiver aberta e fecha o que abriu.
// 1) backup (cena + G1_Vegetacao_LajeNova.bytes) em tools/agentes_12-11/t34_solo/antes
// 2) mede cada tufo do G1 por raio de cima (colisores da cena): chão a ±6 cm = fica; chão (não asfalto) a ±60 cm = assenta no chão;
//    asfalto = apaga; nada a ±60 cm = "sem solo" (vão)
// 3) para cada grupo de tufos sem solo: grade de 0,25 m a partir dos tufos; enche só o vão de verdade (nada embaixo até 8 m, ou terra/grama
//    até 2,5 m abaixo), nunca sobre rua/calçada/escada mais baixa nem sob teto (passagem); a borda encosta no muro (raio horizontal, entra 3 cm)
//    e passa 10 cm por baixo/por cima da calçada/chão vizinho (sem fresta). Solo = malha fechada (topo, laterais, fundo) com o MESMO material do
//    chão vizinho (PipaVerse/ChaoTerraGrama, coordenadas de mundo = emenda sem costura) + MeshCollider. Objeto Bairro_LajeNova/T34_Solo_Gn.
// 4) tufos sem solo medidos de novo: assentam no solo novo; os que continuam sem chão são apagados
// 5) grava o .bytes, reimporta, SaveScene; relatório em t34_solo/aplicar.txt e remendos.tsv (para a prova)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.IO; using System.Text; using System.Collections.Generic;
public static class Script {
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string BYTES = "Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/G1_Vegetacao_LajeNova.bytes";
  const string MALHAS = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/T34";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t34_solo/";
  const float C = 0.25f;           // célula da grade (m)
  const float JANELA = 0.6f;       // chão a até 60 cm do tufo = é o chão dele
  const float TOL = 0.06f;         // até 6 cm = já está assentado
  const int MAXCEL = 4000;         // 250 m² por remendo, no máximo
  static StringBuilder log = new StringBuilder();
  static Dictionary<Mesh, int[]> subIni = new Dictionary<Mesh, int[]>();

  struct Tufo { public float x, y, z, g, s; public byte t; public bool apagar; public int grupo; }

  static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }

  static Material MatDoHit(RaycastHit h) {
    var r = h.collider.GetComponent<Renderer>(); if (!r) return null;
    var mats = r.sharedMaterials; if (mats.Length == 0) return null;
    var mc = h.collider as MeshCollider;
    if (mats.Length > 1 && mc && mc.sharedMesh && h.triangleIndex >= 0) {
      var m = mc.sharedMesh; int idx = h.triangleIndex * 3;
      for (int s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); if (idx >= d.indexStart && idx < d.indexStart + d.indexCount) return mats[Mathf.Min(s, mats.Length - 1)]; }
    }
    return mats[0];
  }
  // "chao" = terra/grama; "asfalto"; "outro" (calçada, escada, laje, telhado...)
  static string Classe(RaycastHit h) {
    var m = MatDoHit(h); string n = (m ? m.name : "").ToLowerInvariant() + "|" + h.collider.name.ToLowerInvariant();
    string sh = m && m.shader ? m.shader.name : "";
    if (n.Contains("asfalto")) return "asfalto";
    if (sh.Contains("ChaoTerraGrama") || n.Contains("terra") || n.Contains("grama") || (n.Contains("ln_piso") && !n.Contains("escuro"))) return "chao";
    return "outro";
  }
  // chão do tufo: entre os pontos atingidos a ±60 cm, o mais perto da base do tufo
  static bool ChaoDoTufo(Vector3 p, out RaycastHit best) {
    best = default; float bd = 99; bool achou = false;
    foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + JANELA, p.z), Vector3.down, 2 * JANELA, ~0, QueryTriggerInteraction.Ignore)) {
      float d = Mathf.Abs(p.y - h.point.y); if (d < bd) { bd = d; best = h; achou = true; } }
    return achou;
  }
  static bool Topo(Vector3 p, float acima, float abaixo, out RaycastHit hit) {
    return Physics.Raycast(new Vector3(p.x, p.y + acima, p.z), Vector3.down, out hit, acima + abaixo, ~0, QueryTriggerInteraction.Ignore);
  }

  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    Directory.CreateDirectory(PASTA + "antes");
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(CENA); bool abri = false;
    if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Additive); abri = true; }
    try { return Aplicar(cena); }
    catch (System.Exception e) { log.AppendLine("EXCEÇÃO " + e); File.WriteAllText(PASTA + "aplicar.txt", log.ToString()); return "ERRO " + e.Message; }
    finally { if (abri) EditorSceneManager.CloseScene(cena, true); }
  }

  static string Aplicar(UnityEngine.SceneManagement.Scene cena) {
    // 1) backup
    var raiz = Path.GetFullPath(Application.dataPath + "/..") + "/";
    if (!File.Exists(PASTA + "antes/ReeloCity_antes_t34.unity")) File.Copy(raiz + CENA, PASTA + "antes/ReeloCity_antes_t34.unity");
    if (!File.Exists(PASTA + "antes/G1_Vegetacao_LajeNova.bytes")) File.Copy(raiz + BYTES, PASTA + "antes/G1_Vegetacao_LajeNova.bytes");
    var ln = cena.GetRootGameObjects().Select(g => g.transform.Find("Bairro_LajeNova")).FirstOrDefault(t => t);
    if (!ln) return "ERRO: Bairro_LajeNova não achado";
    foreach (Transform velho in ln.Cast<Transform>().Where(t => t.name.StartsWith("T34_Solo_")).ToList()) Object.DestroyImmediate(velho.gameObject); // reaplicável
    Physics.SyncTransforms();

    // 2) medir os tufos
    var b = File.ReadAllBytes(raiz + BYTES); int n = System.BitConverter.ToInt32(b, 0);
    var tf = new Tufo[n];
    for (int i = 0; i < n; i++) { int o = 4 + i * 21;
      tf[i] = new Tufo { x = System.BitConverter.ToSingle(b, o), y = System.BitConverter.ToSingle(b, o + 4), z = System.BitConverter.ToSingle(b, o + 8),
        g = System.BitConverter.ToSingle(b, o + 12), s = System.BitConverter.ToSingle(b, o + 16), t = b[o + 20], grupo = -1 }; }
    int ok = 0, assentados = 0, apagAsf = 0, apagBaixo = 0; var semSolo = new List<int>(); var difAntes = new List<float>();
    for (int i = 0; i < n; i++) {
      var p = new Vector3(tf[i].x, tf[i].y, tf[i].z);
      if (ChaoDoTufo(p, out var h)) {
        float d = tf[i].y - h.point.y; difAntes.Add(Mathf.Abs(d));
        var cl = Classe(h);
        if (cl == "asfalto") { tf[i].apagar = true; apagAsf++; }
        else if (Mathf.Abs(d) <= TOL) ok++;
        else if (d > 0 || cl == "chao") { tf[i].y = h.point.y; assentados++; }   // flutuando: desce; enterrado na terra: sobe
        else { tf[i].apagar = true; apagBaixo++; }                             // embaixo de calçada/laje: some de vista, apaga
      } else semSolo.Add(i);
    }
    log.AppendLine($"ANTES: tufos={n} assentados(±6cm)={ok} fora do chão 6–60 cm={assentados} sobre asfalto={apagAsf} sob calçada/laje={apagBaixo} SEM SOLO (nada a ±60 cm)={semSolo.Count}");
    log.AppendLine($"ANTES: maior desvio com chão a ±60 cm = {(difAntes.Count > 0 ? difAntes.Max() : 0):F3} m");

    // 3) grupos dos sem-solo (grade 3 m, vizinhança 8)
    var cel3 = new Dictionary<Vector2Int, List<int>>();
    foreach (var i in semSolo) { var k = new Vector2Int(Mathf.FloorToInt(tf[i].x / 3), Mathf.FloorToInt(tf[i].z / 3)); if (!cel3.TryGetValue(k, out var l)) cel3[k] = l = new List<int>(); l.Add(i); }
    var vis = new HashSet<Vector2Int>(); var grupos = new List<List<int>>();
    foreach (var k0 in cel3.Keys) { if (vis.Contains(k0)) continue; var g = new List<int>(); var f = new Queue<Vector2Int>(); f.Enqueue(k0); vis.Add(k0);
      while (f.Count > 0) { var k = f.Dequeue(); g.AddRange(cel3[k]); for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) { var v = new Vector2Int(k.x + dx, k.y + dz); if (cel3.ContainsKey(v) && vis.Add(v)) f.Enqueue(v); } }
      grupos.Add(g); }
    grupos = grupos.OrderByDescending(g => g.Count).ToList();
    log.AppendLine($"grupos sem solo: {grupos.Count} (tamanhos: {string.Join(",", grupos.Take(30).Select(g => g.Count))})");

    // material do chão (LN_piso com ChaoTerraGrama) e da lateral (LN_muro)
    Material matChao = null, matLado = null;
    foreach (var r in ln.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials) { if (!m) continue;
      if (!matChao && m.shader && m.shader.name.Contains("ChaoTerraGrama")) matChao = m;
      if (!matLado && m.name == "LN_muro") matLado = m; }
    if (!matChao) return "ERRO: material do chão (ChaoTerraGrama) não achado na Laje Nova";
    if (!matLado) matLado = matChao;
    var refChao = ln.Find("Chao_Nivel_Baixo") ? ln.Find("Chao_Nivel_Baixo").gameObject : null;
    if (!AssetDatabase.IsValidFolder(MALHAS)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/Recortes", "T34");

    var tsv = new StringBuilder(); int gi = 0, nRem = 0; float areaTot = 0;
    var novos = new List<GameObject>();
    foreach (var g in grupos) {
      gi++;
      if (g.Count < 3) { continue; } // tufo solto sem chão: apagado no passo 4
      // altura do solo = a dos tufos (plantados no chão antigo), interpolada
      System.Func<float, float, float> H = (x, z) => {
        float sw = 0, sy = 0, dmin = 1e9f, ymin = 0;
        foreach (var i in g) { float dx = tf[i].x - x, dz = tf[i].z - z, d2 = dx * dx + dz * dz; if (d2 < dmin) { dmin = d2; ymin = tf[i].y; } if (d2 < 25f) { float w = 1f / (d2 + 0.05f); sw += w; sy += w * tf[i].y; } }
        return sw > 0 ? sy / sw : ymin; };
      var bb = new Bounds(new Vector3(tf[g[0]].x, 0, tf[g[0]].z), Vector3.zero); foreach (var i in g) bb.Encapsulate(new Vector3(tf[i].x, 0, tf[i].z));
      bb.Expand(new Vector3(6, 0, 6));
      // estado da célula: 1 buraco, 2 superfície existente, 3 sólido (muro), 4 bloqueado (rua/escada embaixo, teto), 0 fora
      var est = new Dictionary<Vector2Int, int>(); var esp = new Dictionary<Vector2Int, float>();
      System.Func<Vector2Int, int> Estado = k => {
        if (est.TryGetValue(k, out var e)) return e;
        float x = (k.x + 0.5f) * C, z = (k.y + 0.5f) * C;
        if (x < bb.min.x || x > bb.max.x || z < bb.min.z || z > bb.max.z) { est[k] = 0; return 0; }
        float h = H(x, z); var c = new Vector3(x, h, z);
        if (Physics.CheckBox(new Vector3(x, h + 0.25f, z), new Vector3(0.02f, 0.2f, 0.02f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) { est[k] = 3; return 3; }
        if (Topo(c, JANELA, JANELA, out var hh)) { est[k] = 2; return 2; }
        if (Physics.Raycast(new Vector3(x, h + 0.05f, z), Vector3.up, 2.2f, ~0, QueryTriggerInteraction.Ignore)) { est[k] = 4; return 4; }
        if (Topo(c, 0f, 8f, out var hb)) {
          if (Classe(hb) != "chao" || h - hb.point.y > 2.5f) { est[k] = 4; return 4; }
          esp[k] = h - hb.point.y + 0.05f; est[k] = 1; return 1; }
        esp[k] = 0.8f; est[k] = 1; return 1; };
      var cheio = new HashSet<Vector2Int>(); var fila = new Queue<Vector2Int>();
      foreach (var i in g) { var k = new Vector2Int(Mathf.FloorToInt(tf[i].x / C), Mathf.FloorToInt(tf[i].z / C)); if (!cheio.Contains(k) && Estado(k) == 1) { cheio.Add(k); fila.Enqueue(k); } }
      var dirs = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
      bool grande = false;
      while (fila.Count > 0) { var k = fila.Dequeue(); foreach (var d in dirs) { var v = k + d; if (cheio.Contains(v)) continue; if (Estado(v) == 1) { cheio.Add(v); fila.Enqueue(v); if (cheio.Count > MAXCEL) { grande = true; break; } } } if (grande) break; }
      if (grande) { log.AppendLine($"G{gi}: vão maior que {MAXCEL * C * C:F0} m² perto de {bb.center} — NÃO enchido (seria preenchimento de área inteira; tufos apagados)"); continue; }
      if (cheio.Count == 0) { log.AppendLine($"G{gi} ({g.Count} tufos em {bb.center.x:F1},{bb.center.z:F1}): sem célula de vão de verdade (rua/escada embaixo ou teto) — tufos apagados"); continue; }

      // malha: topo (submalha 0) + laterais e fundo (submalha 1)
      var V = new List<Vector3>(); var UV = new List<Vector2>(); var T0 = new List<int>(); var T1 = new List<int>();
      System.Action<Vector3, Vector3, Vector3, Vector3, List<int>> Quad = (a, bq, cq, dq, lista) => { int o = V.Count; V.Add(a); V.Add(bq); V.Add(cq); V.Add(dq);
        foreach (var q in new[] { a, bq, cq, dq }) UV.Add(new Vector2(q.x + q.y * 0.5f, q.z + q.y * 0.5f)); lista.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); };
      float minY = 1e9f, maxY = -1e9f;
      foreach (var k in cheio) {
        float cx = (k.x + 0.5f) * C, cz = (k.y + 0.5f) * C; float[] ext = new float[4];
        for (int di = 0; di < 4; di++) { var v = k + dirs[di]; int e = cheio.Contains(v) ? 9 : Estado(v); float ex = C * 0.5f;
          if (e == 2) ex = C * 0.5f + 0.10f;
          else if (e == 3) { float h0 = H(cx, cz); var dir3 = new Vector3(dirs[di].x, 0, dirs[di].y);
            ex = Physics.Raycast(new Vector3(cx, h0 + 0.08f, cz), dir3, out var hm, 0.45f, ~0, QueryTriggerInteraction.Ignore) ? Mathf.Min(hm.distance + 0.03f, 0.45f) : C * 0.5f + 0.10f; }
          ext[di] = ex; }
        float x0 = cx - ext[1], x1 = cx + ext[0], z0 = cz - ext[3], z1 = cz + ext[2];
        float e2 = esp.TryGetValue(k, out var es) ? es : 0.8f;
        Vector3 p00 = new Vector3(x0, H(x0, z0) - 0.005f, z0), p10 = new Vector3(x1, H(x1, z0) - 0.005f, z0), p11 = new Vector3(x1, H(x1, z1) - 0.005f, z1), p01 = new Vector3(x0, H(x0, z1) - 0.005f, z1);
        Quad(p00, p01, p11, p10, T0); // topo (para cima)
        var dn = Vector3.down * e2; Quad(p00 + dn, p10 + dn, p11 + dn, p01 + dn, T1); // fundo
        if (!cheio.Contains(k + dirs[0])) Quad(p10, p11, p11 + dn, p10 + dn, T1); // +x
        if (!cheio.Contains(k + dirs[1])) Quad(p01, p00, p00 + dn, p01 + dn, T1); // -x
        if (!cheio.Contains(k + dirs[2])) Quad(p11, p01, p01 + dn, p11 + dn, T1); // +z
        if (!cheio.Contains(k + dirs[3])) Quad(p00, p10, p10 + dn, p00 + dn, T1); // -z
        minY = Mathf.Min(minY, p00.y); maxY = Mathf.Max(maxY, p00.y);
      }
      nRem++;
      var mesh = new Mesh { name = "T34_Solo_G" + nRem }; if (V.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
      mesh.SetVertices(V); mesh.SetUVs(0, UV); mesh.subMeshCount = 2; mesh.SetTriangles(T0, 0); mesh.SetTriangles(T1, 1);
      mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
      var caminho = MALHAS + "/" + mesh.name + ".asset"; AssetDatabase.DeleteAsset(caminho); AssetDatabase.CreateAsset(mesh, caminho);
      var go = new GameObject(mesh.name); go.transform.SetParent(ln, false); go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
      if (refChao) { go.layer = refChao.layer; GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(refChao)); }
      go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { matChao, matLado };
      var col = go.AddComponent<MeshCollider>(); col.sharedMesh = mesh; novos.Add(go);
      float area = cheio.Count * C * C; areaTot += area;
      var mb = mesh.bounds;
      log.AppendLine($"G{gi} -> {go.name}: {g.Count} tufos sem solo, {cheio.Count} células = {area:F1} m², topo y {minY:F2}..{maxY:F2}, caixa {mb.min} {mb.max}, tri={(T0.Count + T1.Count) / 3}");
      tsv.Append($"{go.name}\t{mb.center.x:F2}\t{maxY:F2}\t{mb.center.z:F2}\t{mb.size.x:F2}\t{mb.size.z:F2}\t{g.Count}\n");
      foreach (var i in g) tf[i].grupo = nRem;
    }
    Physics.SyncTransforms();

    // 4) tufos sem solo: assentar no solo novo ou apagar
    int noSoloNovo = 0, apagSem = 0;
    foreach (var i in semSolo) {
      if (ChaoDoTufo(new Vector3(tf[i].x, tf[i].y, tf[i].z), out var h) && Classe(h) != "asfalto" && (tf[i].y >= h.point.y - TOL || Classe(h) == "chao")) { tf[i].y = h.point.y; noSoloNovo++; }
      else { tf[i].apagar = true; apagSem++; } }
    // conferência final: todo tufo que fica tem chão a ≤ 1 cm
    int ficam = 0, ruins = 0; float pior = 0; var ms = new MemoryStream(); var bw = new BinaryWriter(ms); bw.Write(0);
    for (int i = 0; i < n; i++) { if (tf[i].apagar) continue;
      if (ChaoDoTufo(new Vector3(tf[i].x, tf[i].y, tf[i].z), out var h)) { float d = Mathf.Abs(tf[i].y - h.point.y); pior = Mathf.Max(pior, d); if (d > 0.01f) ruins++; } else ruins++;
      bw.Write(tf[i].x); bw.Write(tf[i].y); bw.Write(tf[i].z); bw.Write(tf[i].g); bw.Write(tf[i].s); bw.Write(tf[i].t); ficam++; }
    bw.Seek(0, SeekOrigin.Begin); bw.Write(ficam); bw.Flush();
    File.WriteAllBytes(raiz + BYTES, ms.ToArray());
    AssetDatabase.ImportAsset(BYTES, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
    var vc = ln.GetComponentsInChildren<MonoBehaviour>(true).FirstOrDefault(m => m && m.GetType().Name == "VegetacaoChao");
    if (vc) vc.GetType().GetMethod("Carregar")?.Invoke(vc, null);
    log.AppendLine($"DEPOIS: remendos de solo={nRem} ({areaTot:F1} m²); tufos sem solo assentados no solo novo={noSoloNovo}, apagados sem chão={apagSem}, apagados sobre asfalto={apagAsf}, assentados 6–60 cm={assentados}");
    log.AppendLine($"DEPOIS: tufos={ficam} (antes {n}); fora do chão >1 cm = {ruins}; maior distância tufo×chão = {pior * 1000:F1} mm");

    // 5) gravar
    EditorSceneManager.MarkSceneDirty(cena); bool salva = EditorSceneManager.SaveScene(cena); AssetDatabase.SaveAssets();
    int u115 = 0; using (var sr = new StreamReader(raiz + CENA)) { string l; while ((l = sr.ReadLine()) != null) if (l.StartsWith("--- !u!115 ")) u115++; }
    log.AppendLine($"salva={salva} blocos !u!115 na cena={u115}");
    File.WriteAllText(PASTA + "aplicar.txt", log.ToString()); File.WriteAllText(PASTA + "remendos.tsv", tsv.ToString());
    return log.ToString().Replace("\n", " | ");
  }
}
