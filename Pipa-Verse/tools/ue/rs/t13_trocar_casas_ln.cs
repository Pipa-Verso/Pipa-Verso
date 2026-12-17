// [20/10/2026] T13 — TROCA das casas da Laje Nova (CasasNovas/LajeNova + CasasNovas/LajeNova_mais, menos Predio1) pelas casas de
// favela CasaFavela_A/B/C (aprovadas no Blender: tools/agentes_20-10/T13). NÃO RODAR "colocar" SEM A APROVAÇÃO DO EDUARDO.
// @ARG@ = "listar"  → só calcula (nada é gravado na cena): T13/troca_plano.json + resumo (por modelo, recusadas e motivo).
//         "colocar" → exige T13/APROVADO.txt (frase do Eduardo) e T11/corredor.json; cópia da cena em Backups; APAGA as casas
//                     antigas (LEI substituído = apagado; os .glb antigos continuam, são usados na Vila/Praça) e cria
//                     ReeloCityBairros/CasasNovas/LajeNova_Favela; salva, conta !u!115. Fora do Play, com a trava do Unity.
// Regras de cada casa nova:
//  - mesmo lote da antiga: frente para a rua mais próxima (eixos de tools/malha/unity/malha_viaria.json), fachada na MESMA linha
//    da frente antiga; se algo da frente (escada/varanda) invade calçada/rua, recua a casa para dentro do lote.
//  - modelo que cabe na largura/fundo do lote (folga 0,3 m); sorteio fixo (semente 2010) + cor de reboco variada.
//  - chão por 9 raios (ignora casas antigas/novas); base = menor chão; desnível > 0,40 m (altura do embasamento) = recusa.
//    Corrige as 21 casas antigas enterradas nos patamares (base em y=0 com chão a 6,25/12,25 → "caixas de mureta" no print).
//  - nada dentro de nada: OverlapBox contra todo colisor que não seja chão nem casa antiga; nunca no corredor do T11.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
using Newtonsoft.Json.Linq;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/";
  const string T13 = P + "tools/agentes_20-10/T13/";
  const string A = "Assets/PipaVerse/Cenario/CasasFavelaLN/";
  static readonly string[] MODELOS = { "CasaFavela_A", "CasaFavela_B", "CasaFavela_C", "CasaFavela_D" };
  static readonly string[] CORES = { "#f2c46a", "#7fb0d8", "#93c793", "#e8a39a", "#efe9dc", "#d9b48a" };  // reboco: amarelo, azul, verde, rosa, branco, areia

  static bool Chao(Collider c) {
    if (!c) return false; string cam = c.name; for (var p = c.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
    var low = cam.ToLowerInvariant();
    if (low.Contains("malhaviaria") || low.Contains("alcad") || low.Contains("sfalto") || low.Contains("faixa") || low.Contains("meio_fio") || low.Contains("rua") || low.Contains("escada") || low.Contains("rampa")) return false;
    if (low.Contains("patamar") || low.Contains("chao")) return true;
    var s = c.bounds.size; return s.x > 60f || s.z > 60f;
  }
  static bool RuaOuCalcada(Collider c) {
    string cam = c.name; for (var p = c.transform.parent; p; p = p.parent) cam = p.name + "/" + cam; var low = cam.ToLowerInvariant();
    return low.Contains("malhaviaria") || low.Contains("alcad") || low.Contains("sfalto") || low.Contains("rua") || low.Contains("meio_fio");
  }

  // ---------------- corredor do T11: aceita {"poligonos":[[[x,z]..]..]}, {"faixas":[{"pts":[[x,z]..],"largura":w}]}, ou lista de polilinhas
  static List<List<Vector2>> polis = new List<List<Vector2>>(); static List<(List<Vector2> pts, float meia)> faixas = new List<(List<Vector2>, float)>();
  static string LerCorredor() {
    var f = P + "tools/agentes_20-10/T11/corredor.json"; if (!System.IO.File.Exists(f)) return "SEM corredor.json do T11";
    var tok = JToken.Parse(System.IO.File.ReadAllText(f));
    List<Vector2> Pts(JToken a) => a.Where(q => q is JArray && q.Count() >= 2).Select(q => new Vector2((float)q[0], (float)q[q.Count() >= 3 ? 2 : 1])).ToList();
    void Visitar(JToken t, float meia) {
      if (t is JObject o) {
        float m = o["meia_largura_corredor_m"] != null ? (float)o["meia_largura_corredor_m"] : o["largura"] != null ? (float)o["largura"] / 2f : o["raio"] != null ? (float)o["raio"] : meia;
        foreach (var kv in o) {
          var k = kv.Key.ToLowerInvariant();
          if (k.StartsWith("poligono") && kv.Value is JArray pa) { if (pa.First is JArray pf && pf.First is JArray) foreach (var p in pa) polis.Add(Pts(p)); else polis.Add(Pts(pa)); }
          else if ((k == "pts" || k == "pontos" || k == "eixo" || k == "linha") && kv.Value is JArray la) faixas.Add((Pts(la), m));
          else Visitar(kv.Value, m);
        }
      } else if (t is JArray a) {
        if (a.First is JArray q && q.First != null && q.First.Type != JTokenType.Array) faixas.Add((Pts(a), meia)); else foreach (var x in a) Visitar(x, meia);
      }
    }
    Visitar(tok, 3f);
    return $"corredor: {polis.Count} polígonos, {faixas.Count} faixas";
  }
  static bool NoCorredor(Vector2 p) {
    foreach (var pg in polis) { bool d = false; for (int i = 0, j = pg.Count - 1; i < pg.Count; j = i++) if ((pg[i].y > p.y) != (pg[j].y > p.y) && p.x < (pg[j].x - pg[i].x) * (p.y - pg[i].y) / (pg[j].y - pg[i].y) + pg[i].x) d = !d; if (d) return true; }
    foreach (var (pts, meia) in faixas) for (int i = 1; i < pts.Count; i++) { var ab = pts[i] - pts[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(p - pts[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); if ((pts[i - 1] + ab * t - p).magnitude < meia) return true; }
    return false;
  }

  // frente local do modelo: o pivô está no pé da fachada e o corpo vai para o fundo → frente = oposto do centro da caixa (eixo dominante)
  static bool ObbBate(Vector3 ca, Vector3 ha, Quaternion qa, Vector3 cb, Vector3 hb, Quaternion qb) {
    var ax = new[] { qa * Vector3.right, qa * Vector3.forward, qb * Vector3.right, qb * Vector3.forward };
    foreach (var a in ax) { float pa = Mathf.Abs(Vector3.Dot(qa * Vector3.right, a)) * (ha.x + 0.15f) + Mathf.Abs(Vector3.Dot(qa * Vector3.forward, a)) * (ha.z + 0.15f);
      float pb = Mathf.Abs(Vector3.Dot(qb * Vector3.right, a)) * (hb.x + 0.15f) + Mathf.Abs(Vector3.Dot(qb * Vector3.forward, a)) * (hb.z + 0.15f);
      var d = cb - ca; d.y = 0; if (Mathf.Abs(Vector3.Dot(d, a)) > pa + pb) return false; }
    return true;
  }
  // casa antiga enterrada: chão sob o centro (ignorando casas) mais de 0,5 m acima da base dela
  static bool EnterradaAntiga(Transform t, Renderer[] rs, System.Func<Collider, bool> deCasa) {
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var h = Physics.RaycastAll(new Vector3(b.center.x, b.max.y + 30f, b.center.z), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance).FirstOrDefault(x => !deCasa(x.collider));
    return h.collider && h.point.y - b.min.y > 0.5f;
  }
  static Vector3 FrenteLocal(Bounds b) { var c = b.center; return Mathf.Abs(c.x) > Mathf.Abs(c.z) ? new Vector3(-Mathf.Sign(c.x), 0, 0) : new Vector3(0, 0, -Mathf.Sign(c.z)); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (EditorApplication.isCompiling) return "ERRO: compilando";
    bool colocar = "@ARG@" == "colocar";
    string corr = LerCorredor();
    if (colocar) {
      if (!System.IO.File.Exists(T13 + "APROVADO.txt")) return "PARADO: sem T13/APROVADO.txt (aprovação do Eduardo no Blender)";
      if (corr.StartsWith("SEM")) return "PARADO: " + corr;
    }
    var raiz = GameObject.Find("ReeloCityBairros"); var cn = raiz ? raiz.transform.Find("CasasNovas") : null; if (!cn) return "ERRO: sem CasasNovas";
    var antigas = new List<Transform>();
    foreach (var g in new[] { "LajeNova", "LajeNova_mais" }) { var t = cn.Find(g); if (t) foreach (Transform c in t) if (!c.name.Contains("Predio1")) antigas.Add(c); }
    if (antigas.Count == 0) return "ERRO: nenhuma casa antiga da Laje";
    var novaRaiz = cn.Find("LajeNova_Favela");
    bool DeCasa(Collider c) => antigas.Any(a => c.transform.IsChildOf(a)) || (novaRaiz && c.transform.IsChildOf(novaRaiz));

    // modelos (prefabs .glb exportados do Blender aprovado) e suas pegadas locais (frente medida no próprio modelo, FrenteLocal)
    var pfs = new Dictionary<string, GameObject>(); var peg = new Dictionary<string, Bounds>();
    foreach (var m in MODELOS) {
      AssetDatabase.ImportAsset(A + m + ".glb", ImportAssetOptions.ForceSynchronousImport); var pf = AssetDatabase.LoadAssetAtPath<GameObject>(A + m + ".glb"); if (!pf) { if (colocar) return $"ERRO: {A}{m}.glb não existe (exportar do Blender aprovado)"; continue; }
      pfs[m] = pf; var tmp = (GameObject)Object.Instantiate(pf); tmp.transform.position = Vector3.zero; tmp.transform.rotation = Quaternion.identity;
      var rs = tmp.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("LOD0_")).ToArray(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); peg[m] = b; Object.DestroyImmediate(tmp);
    }
    // sem prefabs (modo listar antes do export): pegadas do Blender (x = largura, z: frente −1,10 … fundo)
    if (pfs.Count == 0) {
      peg["CasaFavela_A"] = new Bounds(new Vector3(0.45f, 4.5f, 4.5f), new Vector3(7.0f, 9.0f, 9.75f));
      peg["CasaFavela_B"] = new Bounds(new Vector3(0f, 5.5f, 3.65f), new Vector3(5.1f, 11.0f, 9.45f));
      peg["CasaFavela_C"] = new Bounds(new Vector3(0f, 4.5f, 3.8f), new Vector3(7.1f, 9.0f, 10.2f));
      peg["CasaFavela_D"] = new Bounds(new Vector3(0f, 4.0f, 3.9f), new Vector3(5.1f, 8.6f, 9.0f));
    }
    // eixos das ruas da Laje
    var J = JObject.Parse(System.IO.File.ReadAllText(P + "tools/malha/unity/malha_viaria.json"));
    var eixos = new List<List<Vector2>>();
    foreach (var e in (JArray)J["_eixos"]) { var pts = ((JArray)e["pts"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToList(); if (pts.Any(p => p.x > -205 && p.x < 185 && p.y > 185 && p.y < 465)) eixos.Add(pts); }
    Vector2 RuaMaisPerto(Vector2 q) { Vector2 best = q; float bd = float.MaxValue; foreach (var a in eixos) for (int i = 1; i < a.Count; i++) { var ab = a[i] - a[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(q - a[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); var pr = a[i - 1] + ab * t; float d = (pr - q).sqrMagnitude; if (d < bd) { bd = d; best = pr; } } return best; }

    Physics.SyncTransforms();
    var rng = new System.Random(2010);
    var plano = new List<JObject>(); var recusas = new Dictionary<string, int>(); var feitas = new List<(Vector3 c, Vector3 half, Quaternion q)>();
    void Recusa(string m) { recusas[m] = recusas.TryGetValue(m, out var n) ? n + 1 : 1; }
    foreach (var t in antigas) {
      var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => !(r.transform.parent && r.transform.parent.name == "Longe")).ToArray(); if (rs.Length == 0) { Recusa("sem malha"); continue; }
      // caixa da antiga no espaço dela
      var mn = Vector3.positiveInfinity; var mx = Vector3.negativeInfinity;
      foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) { if (!mf.sharedMesh) continue; var bb = mf.sharedMesh.bounds; for (int k = 0; k < 8; k++) { var c = new Vector3((k & 1) == 0 ? bb.min.x : bb.max.x, (k & 2) == 0 ? bb.min.y : bb.max.y, (k & 4) == 0 ? bb.min.z : bb.max.z); var l = t.InverseTransformPoint(mf.transform.TransformPoint(c)); mn = Vector3.Min(mn, l); mx = Vector3.Max(mx, l); } }
      var centroL = (mn + mx) / 2f; var centro = t.TransformPoint(centroL);
      var r2 = RuaMaisPerto(new Vector2(centro.x, centro.z)); var frente = new Vector3(r2.x - centro.x, 0, r2.y - centro.z); if (frente.sqrMagnitude < 1e-4f) frente = -t.forward; frente.Normalize();
      // frente encaixada num dos 4 eixos da casa antiga (alinhada ao lote): nenhuma casa torta
      { var ax4 = new[] { t.right, t.forward, -t.right, -t.forward }.Select(a => { a.y = 0; return a.normalized; }); var fr = frente; frente = ax4.OrderByDescending(a => Vector3.Dot(a, fr)).First(); }
      // largura/fundo do lote antigo nos eixos frente/lateral
      var lat = Vector3.Cross(Vector3.up, frente);
      float hx = 0, hf = 0; for (int k = 0; k < 8; k++) { var c = new Vector3((k & 1) == 0 ? mn.x : mx.x, 0, (k & 4) == 0 ? mn.z : mx.z); var w = t.TransformPoint(c) - centro; w.y = 0; hx = Mathf.Max(hx, Mathf.Abs(Vector3.Dot(w, lat))); hf = Mathf.Max(hf, Mathf.Abs(Vector3.Dot(w, frente))); }
      float larg = hx * 2, fundo = hf * 2; var linhaFrente = centro + frente * hf;  // ponto da fachada antiga
      // candidatos que cabem (folga 0,3 m), em ordem sorteada
      // a pegada antiga só marca o lugar (as casas da Vila têm 4,4–5,5 m); quem manda é o espaço livre medido (OverlapBox + SAT).
      // preferência: modelos que cabem na largura antiga + 1,5 m; depois os demais; ordem sorteada (semente fixa).
      var cands = peg.Keys.OrderBy(m => { var lf = FrenteLocal(peg[m]); float w = Mathf.Abs(lf.x) > 0.5f ? peg[m].size.z : peg[m].size.x; return w <= larg + 1.5f ? 0 : 1; }).ThenBy(_ => rng.Next()).ToList();
      
      bool ok = false;
      foreach (var m in cands) {
        var b = peg[m]; var lf = FrenteLocal(b);
        // o que sai à frente da fachada (escada/varanda), em metros, ao longo da frente local
        float prot = 0; for (int k = 0; k < 8; k++) { var c = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, 0, (k & 4) == 0 ? b.min.z : b.max.z); prot = Mathf.Max(prot, Vector3.Dot(c, lf)); }
        var q = Quaternion.LookRotation(frente) * Quaternion.Inverse(Quaternion.LookRotation(lf));   // frente local → rua
        float prof = Mathf.Abs(lf.x) > 0.5f ? b.size.x : b.size.z;
        for (float recuo = 0; recuo <= 2.01f && !ok; recuo += 0.5f) {
          var origem = linhaFrente - frente * (recuo + prot);                    // pé da fachada
          var cMundo = origem + q * new Vector3(b.center.x, 0, b.center.z);
          var half = new Vector3(b.extents.x, 1.5f, b.extents.z);
          if (NoCorredor(new Vector2(cMundo.x, cMundo.z))) { Recusa("corredor T11"); break; }
          bool cantoCorr = false;
          foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) { var cc = cMundo + q * new Vector3(sx * half.x, 0, sz * half.z); if (NoCorredor(new Vector2(cc.x, cc.z))) cantoCorr = true; }
          if (cantoCorr) { Recusa("corredor T11"); break; }
          // chão: 9 raios
          float yMin = float.MaxValue, yMax = float.MinValue; bool chaoOk = true;
          for (int ix = -1; ix <= 1 && chaoOk; ix++) for (int iz = -1; iz <= 1 && chaoOk; iz++) {
            var o = cMundo + q * new Vector3(ix * (half.x - 0.3f), 0, iz * (half.z - 0.3f)); o.y = 150f;
            var hit = Physics.RaycastAll(o, Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).FirstOrDefault(h => !DeCasa(h.collider));
            if (!hit.collider || !Chao(hit.collider)) { chaoOk = false; break; }
            yMin = Mathf.Min(yMin, hit.point.y); yMax = Mathf.Max(yMax, hit.point.y);
          }
          if (!chaoOk) { Recusa("chão = rua/calçada/escada"); continue; }
          if (yMax - yMin > 0.40f) { Recusa("desnível > 0,40 m"); continue; }
          var cBox = new Vector3(cMundo.x, yMax + 1.7f, cMundo.z);
          var bate = Physics.OverlapBox(cBox, new Vector3(half.x, 1.5f, half.z), q, ~0, QueryTriggerInteraction.Ignore).Where(c => !Chao(c) && !DeCasa(c)).ToList();
          if (bate.Count > 0) { Recusa(RuaOuCalcada(bate[0]) ? "invade rua/calçada" : "bate em " + bate[0].name); continue; }
          if (feitas.Any(f => ObbBate(f.c, f.half, f.q, cBox, half, q))) { Recusa("sobrepõe nova"); continue; }
          feitas.Add((cBox, half, q));
          int cor = rng.Next(CORES.Length);
          plano.Add(new JObject { ["antiga"] = t.name, ["modelo"] = m, ["cor"] = CORES[cor], ["x"] = origem.x, ["y"] = yMin, ["z"] = origem.z, ["rotY"] = q.eulerAngles.y, ["fx"] = frente.x, ["fz"] = frente.z, ["prot"] = prot, ["recuo"] = recuo, ["corrige_enterrada"] = EnterradaAntiga(t, rs, DeCasa) });
          ok = true;
        }
        if (ok) break;
      }
    }
    System.IO.File.WriteAllText(T13 + "troca_plano.json", new JObject { ["casas"] = new JArray(plano), ["recusas"] = JObject.FromObject(recusas), ["antigas"] = antigas.Count }.ToString());
    string resumo = $"{corr}; antigas {antigas.Count}; sem lugar {antigas.Count - plano.Count}; novas {plano.Count} (" + string.Join(", ", plano.GroupBy(p => (string)p["modelo"]).Select(g => g.Key + "=" + g.Count())) + $"); enterradas corrigidas {plano.Count(p => (bool)p["corrige_enterrada"])}; recusas: " + string.Join(", ", recusas.Select(k => k.Key + "=" + k.Value));
    if (!colocar) return "LISTAR (nada gravado): " + resumo;

    // ------------------------------------------------ COLOCAR (só com aprovação)
    // glb = LOD0_*/LOD1_*/LOD2_* (peças por material) + COL (colisor simples). Cores do reboco: script t13_variantes.cs DEPOIS do
    // otimiza_glb (assim as cópias coloridas já apontam para as texturas comprimidas).
    var cena = raiz.scene; if (cena.isDirty) return "ERRO: cena suja ao entrar";
    var bk = P + "Backups/cena_antes_T13_casas_favela_2010.unity"; if (!System.IO.File.Exists(bk)) System.IO.File.Copy(System.IO.Path.GetFullPath(cena.path), bk);
    if (novaRaiz) Object.DestroyImmediate(novaRaiz.gameObject);
    novaRaiz = new GameObject("LajeNova_Favela").transform; novaRaiz.SetParent(cn, false);
    int cols = 0, n = 0;
    foreach (var p in plano) {
      string m = (string)p["modelo"]; var g = (GameObject)PrefabUtility.InstantiatePrefab(pfs[m], novaRaiz);
      g.name = $"CasaFavela_LN_{++n:000}_{m.Substring(11)}_{((string)p["cor"]).TrimStart('#')}";
      g.transform.position = new Vector3((float)p["x"], (float)p["y"], (float)p["z"]); g.transform.rotation = Quaternion.Euler(0, (float)p["rotY"], 0);
      var todos = g.GetComponentsInChildren<MeshRenderer>(true);
      var l0 = todos.Where(r => r.name.StartsWith("LOD0_")).ToArray(); var l1 = todos.Where(r => r.name.StartsWith("LOD1_")).ToArray(); var l2 = todos.Where(r => r.name.StartsWith("LOD2_")).ToArray();
      foreach (var r in todos.Where(r => r.name == "COL")) {
        var mf = r.GetComponent<MeshFilter>(); var mc = r.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols++;
        Object.DestroyImmediate(r);
      }
      foreach (var r in l0.Concat(l1).Concat(l2)) GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | (r.name.StartsWith("LOD0_") ? StaticEditorFlags.OccluderStatic : 0));
      foreach (var r in l1.Concat(l2)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
      foreach (var r in l2) r.receiveShadows = false;
      var lod = g.AddComponent<LODGroup>();
      lod.SetLODs(new[] { new LOD(0.30f, l0), new LOD(0.10f, l1), new LOD(0.012f, l2) }); lod.RecalculateBounds();
      p["unity"] = g.name;
    }
    int apagadas = 0; foreach (var t in antigas) { Object.DestroyImmediate(t.gameObject); apagadas++; }
    var vazio = cn.Find("LajeNova_mais"); if (vazio && vazio.childCount == 0) Object.DestroyImmediate(vazio.gameObject);
    EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    System.IO.File.WriteAllText(T13 + "troca_plano.json", new JObject { ["casas"] = new JArray(plano), ["recusas"] = JObject.FromObject(recusas), ["antigas"] = antigas.Count, ["apagadas"] = apagadas }.ToString());
    return $"COLOCADAS {n}, apagadas {apagadas}, colisores {cols}, salvo={salvo}, !u!115={u115}; {resumo}";
  }
}
