// t24 CENA 3 (rodada 3, 13/11) — fora do Play, com a trava. Só o prédio 95_residential_complex (o único que a rodada 2 ainda pulou:
// "só 13 de 24 raios a ±30 cm da mediana" — 11 raios caem em prédios/árvores vizinhos). Regra nova do chão: pega o grupo MAIS BAIXO das
// 24 amostras (tudo até 30 cm acima da menor); se esse grupo tem ≥ 8 raios, o chão é a mediana dele. No 95 a menor é 0,151 (calçada).
// Simulado fora do Unity (glb): o Object_34 do 95 tem 136 triângulos com topo ≤ 0,62 m (a placa, 602,9 m² de faces horizontais) — saem;
// o prédio desce 0,618 m até a placa ficar na calçada. Saída rodada3/aplicar3_saida.txt.
// t24 CENA 2 (rodada 2, 12/11) — fora do Play, com a trava do coordenador. Igual à t24_cena.cs, com 3 correções:
// 1) a regra "calçada irregular" pulava o prédio se UM dos 24 raios batesse em outra coisa (vizinho, poste: max 16,35 m no 203).
//    Agora: pula só se menos de 16 dos 24 raios ficam a ±30 cm da mediana. Assim foram pulados 8 dos 13, INCLUSIVE o 203 da foto do Eduardo.
// 2) roda SÓ nos 8 pulados (plano em t24_chao_predio/rodada2/plano2.txt); os 5 já aplicados não são tocados (o 52 seria aparado de novo).
//    B154: o pCube21_calçada já foi apagado pelo t21 (cena2) → no plano2 só o pCube1_calçada.
// 3) acha o prédio pelo caminho PrediosNovos/Predio_<glb> (o t21 desempacotou o B154: a busca por prefab não o achava mais).
// Sem a varredura (não regrava scan_unity.txt). Saída rodada2/aplicar2_saida.txt; estado de antes rodada2/estado_antes_aplicar2.txt.
// t24 (12/11/2026) — LOTE do coordenador (trava já pega por ele, fora do Play): abre a ReeloCity ADITIVA se não estiver aberta,
// varre os prédios do Centro (scan_unity.txt), simula e APLICA o tirar-o-chão (plano.txt; prédio com medição duvidosa é PULADO),
// SaveScene e fecha o que abriu. Saída completa em tools/agentes_12-11/t24_chao_predio/aplicar_saida.txt.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions;
// t24 (12/11): SÓ LEITURA. Prédios do Centro vindos do Sketchfab (instâncias de .glb de PrediosCentro): base, chão da cidade em volta
// (raio para baixo ignorando o próprio prédio) e peças candidatas a "chão do modelo" (placa/rua/calçada/embasamento).
static class Varrer {
  static string P(Transform t){ var s=t.name; while(t.parent!=null){t=t.parent;s=t.name+"/"+s;} return s; }
  public static string Run() {
    var sb = new StringBuilder(); var I = System.Globalization.CultureInfo.InvariantCulture;
    var cen = GameObject.Find("ReeloCityBairros")?.transform.Find("Bairro_Centro"); if (!cen) return "sem Bairro_Centro (cena: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path + ")";
    var raizes = new List<GameObject>();
    foreach (var r in cen.GetComponentsInChildren<MeshRenderer>(true)) {
      var raiz = PrefabUtility.GetOutermostPrefabInstanceRoot(r.gameObject); if (raiz == null || raizes.Contains(raiz)) continue;
      var src = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(raiz));
      if (src.Contains("/PrediosCentro/") && !src.Contains("/Reais/")) raizes.Add(raiz); }
    sb.AppendLine("raizes=" + raizes.Count);
    foreach (var raiz in raizes) {
      var src = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(raiz));
      var rs = raiz.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.transform.GetComponentsInParent<Transform>(true).Any(p => p.name == "LOD1") && !r.name.StartsWith("Z_Rodape") && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh).ToArray();
      if (rs.Length == 0) continue;
      var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      float fp = b.size.x * b.size.z;
      // chão da cidade: anel 1,5 m fora + centro
      var amostras = new List<float>(); var mats = new List<string>();
      var pts = new List<Vector2>(); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; pts.Add(new Vector2(b.center.x + Mathf.Cos(a) * (b.extents.x + 1.5f), b.center.z + Mathf.Sin(a) * (b.extents.z + 1.5f))); }
      foreach (var p in pts) {
        var hits = Physics.RaycastAll(new Vector3(p.x, b.min.y + 30, p.y), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
        foreach (var h in hits) { if (h.collider.transform.IsChildOf(raiz.transform)) continue; amostras.Add(h.point.y); mats.Add(h.collider.name); break; } }
      amostras.Sort();
      sb.AppendLine($"== {raiz.name} [{System.IO.Path.GetFileName(src)}] caminho={P(raiz.transform)} pos={raiz.transform.position.ToString("F2")} rotY={raiz.transform.eulerAngles.y:F0} esc={raiz.transform.lossyScale.x:F3} base={b.min.y:F3} topo={b.max.y:F1} lote={b.size.x:F1}x{b.size.z:F1} n={rs.Length} lod={(raiz.GetComponent<LODGroup>()?1:0)}");
      sb.AppendLine($"   chão em volta (anel 1,5 m, {amostras.Count}/16 acertos): min={(amostras.Count>0?amostras[0]:float.NaN):F3} med={(amostras.Count>0?amostras[amostras.Count/2]:float.NaN):F3} max={(amostras.Count>0?amostras[amostras.Count-1]:float.NaN):F3} col={string.Join(",", mats.Distinct().Take(5))}");
      foreach (var r in rs) {
        var rb = r.bounds; var mf = r.GetComponent<MeshFilter>(); int tri = mf.sharedMesh.triangles.Length / 3;
        bool chata = rb.size.y < 1.3f && rb.max.y < b.min.y + 1.3f && rb.size.x * rb.size.z >= 0.10f * fp;
        bool embas = tri <= 24 && rb.size.x * rb.size.z >= 0.8f * fp && rb.max.y < b.min.y + 4f;
        if (chata || embas) sb.AppendLine($"   CAND {(embas?"EMBAS":"CHATA")} {r.name} y={rb.min.y:F2}..{rb.max.y:F2} {rb.size.x:F1}x{rb.size.z:F1} tri={tri} mat={string.Join(",", r.sharedMaterials.Select(m=>m?m.name:"-"))}");
      }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t24_chao_predio/scan_unity.txt", sb.ToString());
    return "ok raizes=" + raizes.Count;
  }
}

// t24 (12/11/2026) — Eduardo: "Esse chão tem que remover do prédio e deixar somente o prédio em cima da calçada."
// Prédios do Centro vindos do Sketchfab que trouxeram o "lote" junto (placa/rua/calçada/embasamento): APAGA essas peças do modelo
// (nós inteiros: o GameObject sai da instância + a cópia "<nome>_LOD1" + Z_Rodape filhos; nós mistos: malha nova sem os
// triângulos do lote, gravada em PrediosCentro/SemChao) e ASSENTA o prédio na calçada real (raio para baixo em volta do prédio,
// ignorando o próprio prédio; mediana). Plano: tools/agentes_12-11/t24_chao_predio/plano.txt, uma linha por prédio:
//   <nome do .glb>|<regex dos nós a apagar, separados por vírgula, ou vazio>|<regex dos nós a aparar>=<altura do corte, m acima da base do modelo>;...
// ARG: simular | aplicar. Estado anterior em t24_chao_predio/antes/estado_antes.txt (pos + nós), para desfazer.
static class Aplicar {
  const string ARG = "aplicar";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t24_chao_predio/rodada3/";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/SemChao";
  static bool EmLod1(Transform t) { for (; t != null; t = t.parent) if (t.name == "LOD1") return true; return false; }
  static float Chao(Transform raiz, Bounds b, List<float> lista) {
    for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12;
      var o = new Vector3(b.center.x + Mathf.Cos(a) * (b.extents.x + 1.2f), b.min.y + 30, b.center.z + Mathf.Sin(a) * (b.extents.z + 1.2f));
      foreach (var h in Physics.RaycastAll(o, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) {
        if (h.collider.transform.IsChildOf(raiz)) continue; lista.Add(h.point.y); break; } }
    lista.Sort(); return lista.Count == 0 ? float.NaN : lista[lista.Count / 2];
  }
  static Mesh Aparar(Mesh m, Matrix4x4 l2w, float corteY, string nome, bool gravar, out int tirados) {
    var v = m.vertices; var w = new float[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = l2w.MultiplyPoint3x4(v[i]).y;
    var nm = Object.Instantiate(m); nm.name = nome; tirados = 0;
    for (int s = 0; s < m.subMeshCount; s++) {
      var t = m.GetTriangles(s); var fica = new List<int>(t.Length);
      for (int i = 0; i < t.Length; i += 3) { if (Mathf.Max(w[t[i]], Mathf.Max(w[t[i + 1]], w[t[i + 2]])) <= corteY) { tirados++; continue; } fica.Add(t[i]); fica.Add(t[i + 1]); fica.Add(t[i + 2]); }
      nm.SetTriangles(fica, s); }
    nm.RecalculateBounds();
    if (gravar) { var arq = PASTA + "/" + nome + ".asset"; AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(nm, arq); }
    return nm;
  }
  static string P(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static float Corte(Dictionary<Regex, float> apara, string nome) => apara.First(k => k.Key.IsMatch(nome)).Value;
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    bool aplicar = ARG == "aplicar"; var I = System.Globalization.CultureInfo.InvariantCulture;
    var cen = GameObject.Find("ReeloCityBairros")?.transform.Find("Bairro_Centro"); if (!cen) return "ERRO: sem Bairro_Centro";
    var cena = cen.gameObject.scene;
    if (aplicar && !AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro", "SemChao");
    var plano = System.IO.File.ReadAllLines(DIR + "plano3.txt").Where(l => l.Contains("|") && !l.StartsWith("#")).Select(l => l.Split('|')).ToList();
    var sb = new StringBuilder(); var antes = new StringBuilder();
    var raizes = new Dictionary<string, GameObject>();
    foreach (var r in cen.GetComponentsInChildren<MeshRenderer>(true)) {
      var raiz = PrefabUtility.GetOutermostPrefabInstanceRoot(r.gameObject); if (raiz == null) continue;
      var src = System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(raiz)));
      if (!raizes.ContainsKey(src)) raizes[src] = raiz; }
    foreach (var p in plano) {
      var tr = cen.Find("PrediosNovos/Predio_" + p[0]); GameObject raiz = tr ? tr.gameObject : null;
      if (!raiz && !raizes.TryGetValue(p[0], out raiz)) { sb.AppendLine($"{p[0]}: NÃO ESTÁ NA CENA"); continue; }
      var rx = p[1].Length > 0 ? new Regex("^(" + string.Join("|", p[1].Split(',')) + ")$") : null;
      var apara = new Dictionary<Regex, float>();
      if (p.Length > 2) foreach (var a in p[2].Split(';').Where(x => x.Contains("="))) { var kv = a.Split('='); apara[new Regex("^(" + kv[0] + ")$")] = float.Parse(kv[1], I); }
      var lod0 = raiz.GetComponentsInChildren<MeshRenderer>(true).Where(r => !EmLod1(r.transform) && !r.name.StartsWith("Z_Rodape") && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh).ToList();
      var b = lod0[0].bounds; foreach (var r in lod0) b.Encapsulate(r.bounds); float baseY = b.min.y;
      var apagar = lod0.Where(r => rx != null && rx.IsMatch(r.name)).Select(r => r.gameObject).ToList();
      var aparar = lod0.Where(r => apara.Keys.Any(k => k.IsMatch(r.name))).ToList();
      // altura de referência = topo do que sai (placa) ou o pé do que fica, o que for MAIOR
      float topoSai = baseY; foreach (var g in apagar) topoSai = Mathf.Max(topoSai, g.GetComponent<Renderer>().bounds.max.y);
      foreach (var r in aparar) topoSai = Mathf.Max(topoSai, baseY + Corte(apara, r.name));
      float peFica = float.MaxValue;
      foreach (var r in lod0.Where(r => !apagar.Contains(r.gameObject))) {
        if (aparar.Contains(r)) { var mf = r.GetComponent<MeshFilter>(); float corte = baseY + Corte(apara, r.name);
          var vv = mf.sharedMesh.vertices; var tt = mf.sharedMesh.triangles; var l2w = r.transform.localToWorldMatrix;
          for (int i = 0; i < tt.Length; i += 3) { float y0 = l2w.MultiplyPoint3x4(vv[tt[i]]).y, y1 = l2w.MultiplyPoint3x4(vv[tt[i + 1]]).y, y2 = l2w.MultiplyPoint3x4(vv[tt[i + 2]]).y;
            if (Mathf.Max(y0, Mathf.Max(y1, y2)) > corte) peFica = Mathf.Min(peFica, Mathf.Min(y0, Mathf.Min(y1, y2))); } }
        else peFica = Mathf.Min(peFica, r.bounds.min.y); }
      float refY = Mathf.Max(topoSai, peFica);
      var amostras = new List<float>(); float chao = Chao(raiz.transform, b, amostras);
      var baixo = amostras.Where(a => a <= (amostras.Count > 0 ? amostras[0] : 0f) + 0.30f).ToList(); if (baixo.Count >= 8) chao = baixo[baixo.Count / 2];
      float dy = chao - refY;
      sb.AppendLine($"{p[0]} ({P(raiz.transform)}): base={baseY:F3} apagar={apagar.Count} [{string.Join(", ", apagar.Select(g => g.name))}] aparar={aparar.Count} [{string.Join(", ", aparar.Select(r => r.name))}] topoPlaca={topoSai - baseY:F2} peDoPredio={peFica - baseY:F2} ref={refY - baseY:F2} calcada={chao:F3} (min {(amostras.Count > 0 ? amostras[0] : 0):F3} max {(amostras.Count > 0 ? amostras[amostras.Count - 1] : 0):F3}, a ±30 cm da mediana {amostras.Count(a => Mathf.Abs(a - chao) <= 0.30f)}/{amostras.Count}) dy={dy:F3}");
      antes.AppendLine($"{p[0]}|{P(raiz.transform)}|{raiz.transform.position.x.ToString("R", I)};{raiz.transform.position.y.ToString("R", I)};{raiz.transform.position.z.ToString("R", I)}|apagar={string.Join(",", apagar.Select(g => g.name))}|aparar={string.Join(",", aparar.Select(r => r.name + "=" + AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh)))}");
      int querApagar = p[1].Length > 0 ? p[1].Split(',').Length : 0;
      string motivo = float.IsNaN(chao) || amostras.Count < 8 ? "chão não medido" : Mathf.Abs(dy) > 4f ? "dy grande demais" : baixo.Count < 8 ? $"chão incerto (só {baixo.Count} de {amostras.Count} raios no grupo mais baixo)" : apagar.Count < querApagar ? $"achei {apagar.Count} de {querApagar} nós a apagar" : aparar.Count < apara.Count ? "nó a aparar faltando" : null;
      if (motivo != null) { sb.AppendLine("   PULADO: " + motivo); continue; }
      if (!aplicar) continue;
      var lod1 = raiz.transform.Find("LOD1");
      // 1) aparar (LOD0 e a cópia LOD1, mesmo corte em Y do mundo)
      foreach (var r in aparar) { float corte = baseY + Corte(apara, r.name);
        var mf = r.GetComponent<MeshFilter>(); var nm = Aparar(mf.sharedMesh, r.transform.localToWorldMatrix, corte, p[0] + "__" + Regex.Replace(r.name, @"[^\w]", "_"), true, out int tir);
        mf.sharedMesh = nm; var mc = r.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = nm;
        sb.AppendLine($"   aparado {r.name}: {tir} triângulos tirados");
        if (lod1) foreach (var c in lod1.GetComponentsInChildren<MeshFilter>(true).Where(c => c.name == r.name + "_LOD1" && c.sharedMesh).ToList()) {
          var n1 = Aparar(c.sharedMesh, c.transform.localToWorldMatrix, corte, p[0] + "__" + Regex.Replace(c.name, @"[^\w]", "_"), true, out int t1); c.sharedMesh = n1; sb.AppendLine($"   aparado {c.name}: {t1}"); } }
      // 2) apagar os nós do lote (+ cópia LOD1 + rodapés deles)
      foreach (var g in apagar) {
        if (lod1) foreach (var c in lod1.GetComponentsInChildren<Transform>(true).Where(c => c.name == g.name + "_LOD1").Select(c => c.gameObject).ToList()) Undo.DestroyObjectImmediate(c);
        foreach (var z in raiz.GetComponentsInChildren<Transform>(true).Where(z => z.name.StartsWith("Z_Rodape") && z.name.Contains(g.name)).Select(z => z.gameObject).ToList()) Undo.DestroyObjectImmediate(z);
        try { Undo.DestroyObjectImmediate(g); }
        catch (System.Exception e) { sb.AppendLine("   (instância não deixa apagar filho: " + e.Message + " → desempacotando " + raiz.name + ")");
          PrefabUtility.UnpackPrefabInstance(raiz, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction); Object.DestroyImmediate(g); } }
      // 3) LODGroup sem renderers nulos
      var lg = raiz.GetComponent<LODGroup>();
      if (lg) { var lods = lg.GetLODs(); for (int i = 0; i < lods.Length; i++) lods[i].renderers = lods[i].renderers.Where(x => x != null).ToArray(); lg.SetLODs(lods); lg.RecalculateBounds(); }
      // 4) assentar na calçada
      var pos = raiz.transform.position; pos.y += dy; raiz.transform.position = pos;
    }
    System.IO.File.WriteAllText(DIR + (aplicar ? "aplicar3_saida.txt" : "simular3_saida.txt"), sb.ToString());
    System.IO.File.WriteAllText(DIR + "estado_antes" + (aplicar ? "_aplicar3" : "_simular3") + ".txt", antes.ToString());
    if (!aplicar) return "SIMULADO\n" + sb;
    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    return $"APLICADO salvo={salvo} !u!115={u115}\n" + sb;
  }
}

public static class Script {
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying || UnityEditor.EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
    var sc = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(CENA); bool abri = false;
    if (!sc.IsValid() || !sc.isLoaded) { sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(CENA, UnityEditor.SceneManagement.OpenSceneMode.Additive); abri = true; }
    UnityEngine.Physics.SyncTransforms();
    string r1 = "(varredura pulada na rodada 2)", r2;
    try { r2 = Aplicar.Run(); }
    finally { if (abri) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(sc, true); }
    return "varredura: " + r1 + " | " + r2 + (abri ? " | (ReeloCity aberta aditiva e fechada)" : "");
  }
}
