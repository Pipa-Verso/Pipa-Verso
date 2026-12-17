using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
// T14 v3 (21/10/2026). ARG: simular | aplicar
// Causa raiz medida (t14v3_face.cs): MeshCollider do PhysX é de UMA face; a cápsula do jogador atravessa a peça por trás
// e fica entalada dentro de paredes finas abertas. A 1ª tentativa trocou 2752 peças por casco CONVEXO, que fecha vãos de
// porta (elevadores T4/T10/T12, portas de enrolar). Aqui: cada uma dessas peças volta à forma EXATA da malha, mas com
// colisão de FACE DUPLA (os mesmos triângulos + os invertidos): não se atravessa por trás e nenhum vão é fechado.
// Pisos do Parque com normais para baixo: cópia virada para cima (igual à Calcada_externa já corrigida).
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/";
  const string DIR = "Assets/PipaVerse/Cenario/Colisao_T14";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static readonly Vector3 PE0 = Vector3.up * 0.52f, PE1 = Vector3.up * 1.52f;
  static readonly string[] PISOS_PARQUE = { "Trilha_Oeste","Trilha_Sul","Trilha_Alameda_1","Trilha_bosque_circuito","Trilha_Alameda_2","Calcada_interna",
    "Ligacao_lago_contorno","Piso_quarteiroes","Trilha_Palco","Contorno_campo","Ligacao_pavilhao","Passeio_lago","Ligacao_portao_norte","Ligacao_portao_lago" };

  static void Ler(Mesh s, out Vector3[] v, out int[] t) {
    if (s.isReadable) { v = s.vertices; t = s.triangles; return; }
    using (var arr = Mesh.AcquireReadOnlyMeshData(s)) { var d = arr[0]; var nv = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(nv); v = nv.ToArray(); nv.Dispose();
      var l = new List<int>(); for (int k = 0; k < d.subMeshCount; k++) { var sm = d.GetSubMesh(k); if (sm.topology != MeshTopology.Triangles) continue; var ix = new Unity.Collections.NativeArray<int>(sm.indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(ix, k); l.AddRange(ix); ix.Dispose(); } t = l.ToArray(); }
  }
  static Mesh Dupla(Mesh s, bool soInvertida) {
    var m = new Mesh(); m.name = s.name + (soInvertida ? "_T14virada" : "_T14dupla");
    Ler(s, out var v, out var t); if (v.Length > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
    var r = new int[soInvertida ? t.Length : t.Length * 2]; int o = 0;
    if (!soInvertida) { System.Array.Copy(t, r, t.Length); o = t.Length; }
    for (int i = 0; i < t.Length; i += 3) { r[o + i] = t[i]; r[o + i + 1] = t[i + 2]; r[o + i + 2] = t[i + 1]; }
    m.vertices = v; m.triangles = r; m.RecalculateBounds(); return m;
  }
  static List<Collider> Portas() {
    var res = new List<Collider>();
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetTypes().FirstOrDefault(t => t.Name == "ElevadorTorre")).FirstOrDefault(t => t != null);
    if (tipo == null) return res;
    foreach (var o in Object.FindObjectsByType(tipo, FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var mb = (MonoBehaviour)o; var ter = tipo.GetField("terreo").GetValue(mb); var tt = ter.GetType();
      foreach (var fv in (System.Array)tipo.GetField("vidro").GetValue(mb)) { var tf = (Transform)fv.GetType().GetField("folha").GetValue(fv); if (tf) res.AddRange(tf.GetComponentsInChildren<Collider>().Where(x => x.enabled)); }
      foreach (var nm in new[] { "portaEsq", "portaDir" }) { var tf = (Transform)tt.GetField(nm).GetValue(ter); if (tf) res.AddRange(tf.GetComponentsInChildren<Collider>().Where(x => x.enabled)); }
    }
    return res;
  }
  static List<Vector3> PontosLivres(IEnumerable<Collider> cols) {
    var pts = new List<Vector3>();
    foreach (var col in cols) {
      var b = col.bounds; b.Expand(new Vector3(0.7f, 0, 0.7f));
      float passo = 0.3f; while ((b.size.x / passo) * (b.size.z / passo) > 6000) passo *= 1.25f;
      for (float x = b.min.x; x <= b.max.x; x += passo) for (float z = b.min.z; z <= b.max.z; z += passo) {
        var o = new Vector3(x, b.max.y + 0.5f, z);
        foreach (var h in Physics.RaycastAll(o, Vector3.down, b.size.y + 2.5f, MASK, QueryTriggerInteraction.Ignore)) {
          if (h.normal.y < 0.7f) continue; var f = h.point; if (f.y < b.min.y - 1.0f) continue;
          if (Physics.CheckCapsule(f + PE0, f + PE1, 0.30f, MASK, QueryTriggerInteraction.Ignore)) continue;
          pts.Add(f);
        }
      }
    }
    return pts;
  }
  static Dictionary<Collider, List<Vector3>> Perdido(List<Vector3> pts, HashSet<Collider> alvo) {
    var r = new Dictionary<Collider, List<Vector3>>();
    foreach (var f in pts) foreach (var c in Physics.OverlapCapsule(f + PE0, f + PE1, 0.30f, MASK, QueryTriggerInteraction.Ignore)) {
      if (!alvo.Contains(c)) continue;
      if (!r.TryGetValue(c, out var l)) r[c] = l = new List<Vector3>(); l.Add(f);
    }
    return r;
  }

  public static string Run() {
    string modo = "aplicar"; var t0 = System.DateTime.Now; var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    var lista = new List<MeshCollider>();
    foreach (var l in System.IO.File.ReadAllLines(PASTA + "antes/colisores_convertidos.txt")) {
      var p = l.Split('\t'); var go = GameObject.Find(p[0]); if (!go) continue;
      var mc = go.GetComponents<MeshCollider>().ElementAtOrDefault(int.Parse(p[1])); if (mc && mc.convex && mc.sharedMesh) lista.Add(mc);
    }
    if (lista.Count < 2700) return "ERRO: convexos encontrados=" + lista.Count;
    var pisos = new List<MeshCollider>();
    foreach (var n in PISOS_PARQUE) { var go = GameObject.Find("ReeloCityBairros/Bairro_Parque/" + n); var mc = go ? go.GetComponent<MeshCollider>() : null; if (mc && !mc.convex && mc.sharedMesh && mc.sharedMesh.isReadable && !mc.sharedMesh.name.Contains("_T14")) pisos.Add(mc); }
    var orig = lista.ToDictionary(m => m, m => m.sharedMesh); var origP = pisos.ToDictionary(m => m, m => m.sharedMesh);
    int naoLegivel = lista.Count(m => !m.sharedMesh.isReadable);
    var dup = new Dictionary<Mesh, Mesh>(); long trisNovos = 0;
    foreach (var mc in lista) if (!dup.ContainsKey(mc.sharedMesh)) { var d = Dupla(mc.sharedMesh, false); dup[mc.sharedMesh] = d; trisNovos += d.triangles.Length / 3; }
    var vir = new Dictionary<Mesh, Mesh>(); foreach (var mc in pisos) if (!vir.ContainsKey(mc.sharedMesh)) vir[mc.sharedMesh] = Dupla(mc.sharedMesh, true);
    var portas = Portas();
    var setLista = new HashSet<Collider>(lista.Cast<Collider>());

    // 1) ORIGINAL (malha de uma face, como era antes da 1ª tentativa): pontos onde o jogador ficava em pé
    foreach (var mc in lista) mc.convex = false; Physics.SyncTransforms();
    foreach (var x in portas) x.enabled = false; Physics.SyncTransforms();
    var pts = PontosLivres(lista.Cast<Collider>());
    foreach (var x in portas) x.enabled = true;
    // 2) NOVO: face dupla nas 2752 peças; pisos do Parque virados
    foreach (var mc in lista) { if (dup.TryGetValue(orig[mc], out var d)) mc.sharedMesh = d; else mc.convex = true; }   // ilegível: fica convexo como está
    foreach (var mc in pisos) mc.sharedMesh = vir[origP[mc]];
    Physics.SyncTransforms();
    foreach (var x in portas) x.enabled = false; Physics.SyncTransforms();
    var perd = Perdido(pts, setLista);
    foreach (var x in portas) x.enabled = true; Physics.SyncTransforms();
    string elev = Elevadores();
    string vr = Varrer(modo);
    var sb = new StringBuilder();
    sb.AppendLine($"pecas={lista.Count} malhas_unicas={dup.Count} nao_legiveis={naoLegivel} tris_colisao_novos={trisNovos} pisos_parque={pisos.Count} portas_elev={portas.Count}");
    sb.AppendLine($"pontos_em_pe_original={pts.Count} ESPACO_PERDIDO={perd.Count} colisores/{perd.Values.Sum(v => v.Count)} pontos");
    foreach (var kv in perd.Take(30)) sb.AppendLine("  PERDIDO " + Caminho(kv.Key.transform) + " n=" + kv.Value.Count + " ex=" + kv.Value[0].ToString("F2"));
    sb.AppendLine("ELEVADORES:\n" + elev);
    sb.AppendLine("VARREDURA: " + vr);
    bool ok = perd.Count == 0 && !elev.Contains("chegou=False") && !elev.Contains("voltou=False");
    foreach (var mc in lista) if (!mc.sharedMesh.isReadable) sb.AppendLine("  NAO_LEGIVEL (lido por MeshData, face dupla) " + Caminho(mc.transform) + " " + mc.sharedMesh.name);
    if (modo == "aplicar" && !ok) { sb.Insert(0, "NAO APLICADO (falhou conferência)\n"); modo = "simular"; }
    if (modo == "aplicar") {
      if (!AssetDatabase.IsValidFolder(DIR)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario", "Colisao_T14");
      if (!AssetDatabase.IsValidFolder(DIR + "/FaceDupla")) AssetDatabase.CreateFolder(DIR, "FaceDupla");
      var todos = dup.Values.Concat(vir.Values).ToList(); int pac = 0;
      for (int i = 0; i < todos.Count; i += 150) {
        var cam = DIR + "/FaceDupla/colisao_face_dupla_" + (pac++).ToString("00") + ".asset";
        AssetDatabase.CreateAsset(todos[i], cam); for (int j = i + 1; j < Mathf.Min(i + 150, todos.Count); j++) AssetDatabase.AddObjectToAsset(todos[j], cam);
      }
      AssetDatabase.SaveAssets();
      var bk = new StringBuilder();
      foreach (var mc in lista) { if (!dup.ContainsKey(orig[mc])) continue; bk.AppendLine(Caminho(mc.transform) + "\t" + System.Array.IndexOf(mc.GetComponents<MeshCollider>(), mc) + "\tconvex=True\t" + AssetDatabase.GetAssetPath(orig[mc]) + "\t" + orig[mc].name); EditorUtility.SetDirty(mc); }
      foreach (var mc in pisos) { bk.AppendLine(Caminho(mc.transform) + "\t0\tconvex=False\t" + AssetDatabase.GetAssetPath(origP[mc]) + "\t" + origP[mc].name); EditorUtility.SetDirty(mc); }
      System.IO.File.WriteAllText(PASTA + "antes2/v3_valores_antigos.txt", bk.ToString());
      EditorSceneManager.MarkSceneDirty(cena); sb.Insert(0, "APLICADO pacotes=" + pac + " salvo=" + EditorSceneManager.SaveScene(cena) + "\n");
    } else {
      foreach (var mc in lista) { mc.sharedMesh = orig[mc]; mc.convex = true; }
      foreach (var mc in pisos) mc.sharedMesh = origP[mc];
      Physics.SyncTransforms();
      foreach (var m in dup.Values.Concat(vir.Values)) Object.DestroyImmediate(m);
    }
    sb.Insert(0, $"modo={modo} tempo={(System.DateTime.Now - t0).TotalSeconds:F0}s\n");
    System.IO.File.WriteAllText(PASTA + "v3/v3_" + modo + ".txt", sb.ToString());
    return sb.ToString().Substring(0, Mathf.Min(3500, sb.Length));
  }

  static string Elevadores() {
    var sb = new StringBuilder();
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetTypes().FirstOrDefault(t => t.Name == "ElevadorTorre")).FirstOrDefault(t => t != null);
    if (tipo == null) return "sem tipo";
    var go = new GameObject("t14_cc_elev"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    foreach (var o in Object.FindObjectsByType(tipo, FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var mb = (MonoBehaviour)o;
      string torre = (string)tipo.GetField("torre").GetValue(mb);
      var entrada = (Vector3)tipo.GetField("entrada").GetValue(mb);
      var ter = tipo.GetField("terreo").GetValue(mb); var tt = ter.GetType();
      var c = (Vector3)tt.GetField("centro").GetValue(ter); var fr = (Vector3)tt.GetField("frente").GetValue(ter); fr.y = 0; fr.Normalize();
      var desl = new List<Collider>();
      foreach (var fv in (System.Array)tipo.GetField("vidro").GetValue(mb)) { var tf = (Transform)fv.GetType().GetField("folha").GetValue(fv); if (tf) desl.AddRange(tf.GetComponentsInChildren<Collider>().Where(x => x.enabled)); }
      foreach (var nm in new[] { "portaEsq", "portaDir" }) { var tf = (Transform)tt.GetField(nm).GetValue(ter); if (tf) desl.AddRange(tf.GetComponentsInChildren<Collider>().Where(x => x.enabled)); }
      foreach (var x in desl) x.enabled = false;
      Physics.SyncTransforms();
      var alvo = c + fr * 1.0f; Vector3 ini = entrada;
      if (Physics.Raycast(entrada + Vector3.up * 1.5f, Vector3.down, out var hc, 4f, MASK, QueryTriggerInteraction.Ignore)) ini = hc.point + Vector3.up * 0.03f;
      go.transform.position = ini; Physics.SyncTransforms();
      float melhor = 99; int s;
      for (s = 0; s < 600; s++) { var d = alvo - go.transform.position; d.y = 0; float dist = d.magnitude; melhor = Mathf.Min(melhor, dist); if (dist < 0.35f) break; cc.Move(d.normalized * Mathf.Min(0.12f, dist) + Vector3.down * 0.35f); }
      // volta: de dentro da recepção até a calçada
      float volta = 99; for (s = 0; s < 600; s++) { var d = ini - go.transform.position; d.y = 0; float dist = d.magnitude; volta = Mathf.Min(volta, dist); if (dist < 0.35f) break; cc.Move(d.normalized * Mathf.Min(0.12f, dist) + Vector3.down * 0.35f); }
      sb.AppendLine($"{torre}: chegou={(melhor < 0.35f)} falta={melhor:F2} voltou={(volta < 0.35f)}");
      foreach (var x in desl) x.enabled = true;
    }
    Object.DestroyImmediate(go); Physics.SyncTransforms();
    return sb.ToString();
  }

  static readonly string[] Grupos = {
    "ReeloCityBairros/CasasNovas/Quadras/*","ReeloCityBairros/CasasNovas/Praca/*","ReeloCityBairros/CasasNovas/LajeNova_Favela/*","ReeloCityBairros/CasasNovas/LajeNova/*",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos/*","ReeloCityBairros/Bairro_Centro/PrediosReais/*","ReeloCityBairros/Bairro_Centro/Elevadores_Torres/*",
    "ReeloCityBairros/Bairro_Centro/Predio_*","ReeloCityBairros/Bairro_Centro/Torre_*","ReeloCityBairros/Bairro_Centro/Terraco_*",
    "ReeloCityBairros/Bairro_LajeNova/Predio_*","ReeloCityBairros/Bairro_Parque/Predio*","ReeloCityBairros/Bairro_Parque/Barraca*","ReeloCityBairros/Bairro_Praca/Quarteirao*",
    "ReeloCityBairros/Bairro_Praca/Zeladoria*","ReeloCityBairros/Bairro_Vila/Oficina_Quintal_G125","Lojas_Rodas/*","ReeloCityBairros/Bairro_Arena/*" };
  static IEnumerable<Transform> Unidades(string g) {
    int i = g.LastIndexOf('/'); var pai = GameObject.Find(g.Substring(0, i)); if (pai == null) yield break;
    string pad = g.Substring(i + 1);
    if (pad.EndsWith("*")) { string pre = pad.TrimEnd('*'); foreach (Transform c in pai.transform) if (c.name.StartsWith(pre)) yield return c; }
    else { var t = pai.transform.Find(pad); if (t) yield return t; }
  }
  public static string Varrer(string modo) {
    var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    Physics.SyncTransforms();
    var sb = new StringBuilder(); int nU = 0, nP = 0, nPres = 0;
    float[] passos = { 0.12f, 0.22f };
    for (int gi = 0; gi < Grupos.Length; gi++) foreach (var u in Unidades(Grupos[gi]).ToList()) {
      var cols = u.GetComponentsInChildren<Collider>(false).Where(c => c.enabled && !c.isTrigger).ToArray(); if (cols.Length == 0) continue;
      var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds);
      if (b.size.y < 2.2f) continue; nU++;
      for (int k = 0; k < 24; k++) foreach (var passo in passos) {
        float a = k * 15f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
        float ext = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;
        var lado0 = Vector3.Cross(Vector3.up, d);
        var alvo = new Vector3(b.center.x, 0, b.center.z) + (k % 2 == 1 ? lado0 * (Mathf.Abs(lado0.x) * b.extents.x + Mathf.Abs(lado0.z) * b.extents.z) * 0.7f : Vector3.zero);
        var ini = alvo + d * (ext + 2.0f);
        if (!Physics.Raycast(new Vector3(ini.x, b.min.y + 2.5f, ini.z), Vector3.down, out var hc, 8f, MASK, QueryTriggerInteraction.Ignore)) continue;
        ini.y = hc.point.y + 0.03f;
        if (Physics.CheckCapsule(ini + Vector3.up * 0.34f, ini + Vector3.up * 1.5f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
        if (Coberto(ini)) continue;
        nP++;
        go.transform.position = ini; Physics.SyncTransforms();
        int enc = 0; float maxD = ext + 4.0f;
        for (int s = 0; s < 400; s++) {
          var antes = go.transform.position; cc.Move(-d * passo + Vector3.down * 0.35f);
          var mv = go.transform.position - antes; mv.y = 0;
          if (mv.magnitude < 0.03f) { if (++enc >= 6) break; } else enc = 0;
          if (Vector3.Dot(go.transform.position - ini, -d) > maxD) break;
        }
        var bate = go.transform.position; float melhor = 0f; var lado = Vector3.Cross(Vector3.up, d);
        foreach (var e in new[] { d, lado, -lado, (d + lado).normalized, (d - lado).normalized }) {
          go.transform.position = bate; Physics.SyncTransforms();
          for (int s = 0; s < 25; s++) cc.Move(e * 0.12f + Vector3.down * 0.35f);
          var dd = go.transform.position - bate; dd.y = 0; melhor = Mathf.Max(melhor, dd.magnitude); if (melhor > 1.0f) break;
        }
        if (melhor < 0.25f) {
          nPres++;
          var viz = Physics.OverlapCapsule(bate + Vector3.up * 0.30f, bate + Vector3.up * 1.54f, 0.36f, MASK, QueryTriggerInteraction.Ignore).Where(c => c != cc).Select(c => c.name + ((c is MeshCollider m && m.convex) ? "(CVX)" : "")).Distinct().Take(6);
          sb.AppendLine($"PRESO {Caminho(u)} dir{k*15} v{passo/0.02f:F0} sai={melhor:F2} pos=({bate.x:F2};{bate.y:F2};{bate.z:F2}) viz={string.Join(",", viz)}");
        }
      }
    }
    Object.DestroyImmediate(go);
    var cab = $"unidades={nU} sondas={nP} PRESOS={nPres}";
    System.IO.File.WriteAllText(PASTA + "v3/v3_varredura_" + modo + ".txt", cab + "\n" + sb.ToString());
    return cab + " " + sb.ToString().Replace("\n", " | ");
  }
  static bool Coberto(Vector3 p) { bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; bool r = Physics.Raycast(p + Vector3.up * 1.0f, Vector3.up, 40f, MASK, QueryTriggerInteraction.Ignore); Physics.queriesHitBackfaces = hb; return r; }
}
