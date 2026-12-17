// o12k (15/11/2026): prova no Play dos prédios low poly (O12G) — @ARG@:
//   medir NOME                -> raiz LP_NOME nas cenas carregadas: cena, malha visível (LOD0) e caixa do colisor no espaço da raiz
//   encostar NOME FACE        -> FACE = +x -x +z -z (eixos da raiz): põe o jogador 3 m fora do meio da face, no chão, e empurra a
//                                cápsula contra a parede por 2,5 s (CharacterController.Move); depois "resultado"
//   resultado                 -> folga entre a cápsula e a malha VISÍVEL (raio contra os triângulos) e o colisor, nos 3 alturas;
//                                pé x chão (flutuando?)
//   dentro                    -> varredura: em cada LP_* carregado, o que está dentro da caixa do prédio (renderers e colisores)
//   dentro_total              -> soma de todas as varreduras feitas neste Play
using UnityEngine; using System.Collections.Generic; using System.Text; using System.Globalization; using System.Reflection;
using UnityEngine.SceneManagement;
public static class Script {
  const string CH_RES = "o12k_predio_res", CH_DENTRO = "o12k_dentro", CH_LP = "o12k_lp_vistos";
  static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static Transform Raiz(string nome) {
    foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (lg.name.StartsWith("LP_" + nome) && !lg.name.Contains("_medio") && !lg.name.Contains("LOD1")) return lg.transform;
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("LP_" + nome) && !t.name.EndsWith("_COL") && !t.name.Contains("LOD1")) return t;
    return null;
  }
  public static List<Renderer> Lod0(Transform r) {
    var l = new List<Renderer>(); var lg = r.GetComponent<LODGroup>();
    if (lg != null) { var lods = lg.GetLODs(); if (lods.Length > 0) foreach (var x in lods[0].renderers) if (x != null) l.Add(x); }
    if (l.Count == 0) foreach (var x in r.GetComponentsInChildren<MeshRenderer>()) if (!x.name.Contains("LOD1")) l.Add(x);
    return l;
  }
  public static bool CaixaLocal(Transform r, List<Renderer> rs, out Bounds b) {
    b = default; bool tem = false;
    foreach (var x in rs) { var mf = x.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; var mb = mf.sharedMesh.bounds;
      for (int i = 0; i < 8; i++) { var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
        var p = r.InverseTransformPoint(x.transform.TransformPoint(c)); if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p); } }
    return tem;
  }
  public static BoxCollider Colisor(Transform r, string nome) {
    var bx = r.GetComponentInChildren<BoxCollider>(); if (bx != null) return bx;
    foreach (var b in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)) if (b.name.StartsWith("LP_" + nome)) return b;
    return null;
  }
  public static Bounds CaixaCol(Transform r, BoxCollider bx) {
    Bounds b = default; bool tem = false;
    for (int i = 0; i < 8; i++) { var c = bx.center + Vector3.Scale(bx.size * 0.5f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
      var p = r.InverseTransformPoint(bx.transform.TransformPoint(c)); if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p); }
    return b;
  }
  // raio contra os triângulos das malhas (Möller–Trumbore), em mundo
  public static float RaioMalha(List<Renderer> rs, Vector3 o, Vector3 d, float max) {
    float melhor = max;
    foreach (var x in rs) { var mf = x.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; var m = mf.sharedMesh;
      var vs = m.vertices; var tr = m.triangles; var M = x.transform.localToWorldMatrix;
      var w = new Vector3[vs.Length]; for (int i = 0; i < vs.Length; i++) w[i] = M.MultiplyPoint3x4(vs[i]);
      for (int i = 0; i < tr.Length; i += 3) { var a = w[tr[i]]; var e1 = w[tr[i + 1]] - a; var e2 = w[tr[i + 2]] - a;
        var p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p); if (Mathf.Abs(det) < 1e-7f) continue; float inv = 1f / det;
        var s = o - a; float u = Vector3.Dot(s, p) * inv; if (u < 0 || u > 1) continue; var q = Vector3.Cross(s, e1); float v = Vector3.Dot(d, q) * inv;
        if (v < 0 || u + v > 1) continue; float t = Vector3.Dot(e2, q) * inv; if (t > 0 && t < melhor) melhor = t; } }
    return melhor;
  }
  static string F3(Vector3 v) => v.ToString("F2");
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@"; var a = arg.Split(' ');
    if (a[0] == "medir") {
      var r = Raiz(a[1]); if (r == null) return "não carregado: LP_" + a[1];
      var rs = Lod0(r); CaixaLocal(r, rs, out var vis); var bx = Colisor(r, a[1]);
      string col = bx == null ? "SEM BoxCollider" : $"colisor {bx.name} (cena {bx.gameObject.scene.name}, ligado={bx.enabled && bx.gameObject.activeInHierarchy}) local {F3(CaixaCol(r, bx).min)}..{F3(CaixaCol(r, bx).max)}";
      int on = 0; foreach (var x in rs) if (x.enabled && x.gameObject.activeInHierarchy) on++;
      var lg = r.GetComponent<LODGroup>();
      return $"{r.name} cena {r.gameObject.scene.name} p={F3(r.position)} yaw={r.eulerAngles.y:F1} | LOD0 {rs.Count} malhas ({on} ligadas) visível local {F3(vis.min)}..{F3(vis.max)} tamanho {F3(vis.size)} | {col} | LODGroup={(lg != null ? lg.lodCount.ToString() : "-")}";
    }
    if (a[0] == "encostar") {
      var r = Raiz(a[1]); if (r == null) return "não carregado: LP_" + a[1];
      var bx = Colisor(r, a[1]); var rs = Lod0(r); CaixaLocal(r, rs, out var vis); var cb = bx != null ? CaixaCol(r, bx) : vis;
      Vector3 n = a[2] == "+x" ? Vector3.right : a[2] == "-x" ? Vector3.left : a[2] == "+z" ? Vector3.forward : Vector3.back;
      float off = a.Length > 3 ? float.Parse(a[3], CultureInfo.InvariantCulture) : 0f;   // deslocamento ao longo da face (m), para fugir de porta/pilar
      var lat = Vector3.Cross(Vector3.up, n);
      var face = new Vector3(n.x != 0 ? (n.x > 0 ? cb.max.x : cb.min.x) : cb.center.x, cb.min.y, n.z != 0 ? (n.z > 0 ? cb.max.z : cb.min.z) : cb.center.z) + lat * off;
      var fora = r.TransformPoint(face + n * 3f); var nw = r.TransformDirection(n); nw.y = 0; nw.Normalize();
      var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", BF);
      var pos = (Vector3)mi.Invoke(j, new object[] { new Vector3(fora.x, r.position.y + 0.1f, fora.z) });
      var jog = PipaVerse.Jogador.Atual; var go = new GameObject("_O12K_Empurra"); go.hideFlags = HideFlags.HideAndDontSave;
      var e = go.AddComponent<O12KEmpurra>(); e.jog = jog; e.dir = -nw; e.raiz = r; e.rs = rs; e.bx = bx; e.nome = a[1] + " " + a[2] + (off != 0 ? " off" + off : "");
      return $"jogador em {F3(pos)} (fora da face {a[2]} de {r.name}), empurrando para {F3(-nw)} por 2,5 s";
    }
    if (a[0] == "resultado") return System.AppDomain.CurrentDomain.GetData(CH_RES) as string ?? "sem resultado ainda";
    if (a[0] == "dentro") {
      var tot = System.AppDomain.CurrentDomain.GetData(CH_DENTRO) as Dictionary<string, string> ?? new Dictionary<string, string>();
      var vistos = System.AppDomain.CurrentDomain.GetData(CH_LP) as HashSet<string> ?? new HashSet<string>();
      var todosR = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
      var sb = new StringBuilder(); int nlp = 0, achados = 0;
      foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) {
        var r = lg.transform; if (!r.name.StartsWith("LP_") || r.name.Contains("_medio") || r.name.Contains("_LOD1")) continue; nlp++; vistos.Add(r.name);
        string baseNome = r.name; var rs = Lod0(r); var bx = r.GetComponentInChildren<BoxCollider>();
        Bounds caixa; if (bx != null) caixa = CaixaCol(r, bx); else if (!CaixaLocal(r, rs, out caixa)) continue;
        var dentro = new Bounds(caixa.center + Vector3.up * 0.15f, caixa.size - new Vector3(0.6f, 0.6f, 0.6f));   // 30 cm para dentro de cada face
        foreach (var x in todosR) {
          if (x == null || !x.enabled || !x.gameObject.activeInHierarchy) continue;
          if (x is ParticleSystemRenderer || x is LineRenderer || x is TrailRenderer) continue;
          if (x.transform.IsChildOf(r)) continue; if (x.name.StartsWith(baseNome) || x.name.StartsWith("LP_")) continue;
          if (x.GetComponentInParent<PipaVerse.Jogador>() != null || x.GetComponentInParent<PipaVerse.AgendaNpc>() != null || x.GetComponentInParent<PipaVerse.NavegacaoNpc>() != null) continue;
          var c = r.InverseTransformPoint(x.bounds.center);
          if (!dentro.Contains(c)) continue;
          string tipo = x is SkinnedMeshRenderer ? "pele" : "malha";
          string k = r.name + " <- " + x.name; if (!tot.ContainsKey(k)) { tot[k] = $"{tipo} {x.name} (pai {(x.transform.parent ? x.transform.parent.name : "-")}, cena {x.gameObject.scene.name}) centro {F3(x.bounds.center)} tamanho {F3(x.bounds.size)}"; achados++; }
        }
        // colisores dentro (OverlapBox na caixa encolhida, sem os do próprio prédio)
        var hits = Physics.OverlapBox(r.TransformPoint(dentro.center), Vector3.Scale(dentro.extents, r.lossyScale), r.rotation, ~0, QueryTriggerInteraction.Collide);
        foreach (var h in hits) {
          if (h.transform.IsChildOf(r) || h.name.StartsWith("LP_")) continue;
          if (h.GetComponentInParent<PipaVerse.Jogador>() != null || h.GetComponentInParent<PipaVerse.AgendaNpc>() != null || h.GetComponentInParent<PipaVerse.NavegacaoNpc>() != null) continue;
          if (h is TerrainCollider) continue;
          // chão/rua que só passa por baixo: a caixa dele não sobe acima de 0,3 m da base do prédio
          var hb = h.bounds; float baseY = r.TransformPoint(caixa.min).y; if (hb.max.y < baseY + 0.45f) continue;
          string k = r.name + " <- COL " + h.name;
          if (!tot.ContainsKey(k)) { tot[k] = $"colisor {h.GetType().Name} {h.name} (pai {(h.transform.parent ? h.transform.parent.name : "-")}, cena {h.gameObject.scene.name}, gatilho={h.isTrigger}) caixa {F3(hb.min)}..{F3(hb.max)}"; achados++; }
        }
      }
      System.AppDomain.CurrentDomain.SetData(CH_DENTRO, tot); System.AppDomain.CurrentDomain.SetData(CH_LP, vistos);
      return $"LP carregados agora {nlp}; achados novos {achados}; total de prédios já varridos {vistos.Count}; itens dentro (total) {tot.Count}";
    }
    if (a[0] == "dentro_total") {
      var tot = System.AppDomain.CurrentDomain.GetData(CH_DENTRO) as Dictionary<string, string>; var vistos = System.AppDomain.CurrentDomain.GetData(CH_LP) as HashSet<string>;
      var sb = new StringBuilder($"prédios varridos {(vistos == null ? 0 : vistos.Count)}; itens dentro {(tot == null ? 0 : tot.Count)}\n");
      if (tot != null) foreach (var kv in tot) sb.Append(kv.Key).Append(" :: ").Append(kv.Value).Append('\n');
      if (vistos != null) sb.Append("varridos: ").Append(string.Join(", ", vistos));
      return sb.ToString();
    }
    return "arg? " + arg;
  }
}
public class O12KEmpurra : MonoBehaviour {
  public PipaVerse.Jogador jog; public Vector3 dir; public Transform raiz; public List<Renderer> rs; public BoxCollider bx; public string nome; float t;
  void LateUpdate() {
    if (jog == null) { Destroy(gameObject); return; }
    t += Time.deltaTime; var cc = jog.GetComponent<CharacterController>();
    if (t < 2.5f) { cc.Move(dir * 3f * Time.deltaTime + Vector3.down * 2f * Time.deltaTime); return; }
    // mede: raio do eixo da cápsula na direção do empurrão
    var c = jog.transform.TransformPoint(cc.center); float baseY = c.y - cc.height * 0.5f; var sb = new StringBuilder($"[{nome}] {Time.time:F0}s ");
    foreach (float h in new[] { 0.3f, 1.0f, 1.6f }) {
      var o = new Vector3(c.x, baseY + h, c.z);
      float dv = Script.RaioMalha(rs, o, dir, 6f);                                       // do eixo da cápsula para a parede
      float dc = float.NaN; string quem = "-";
      foreach (var hh in Physics.RaycastAll(o, dir, 6f, ~0, QueryTriggerInteraction.Ignore)) {
        if (hh.collider.transform.IsChildOf(jog.transform)) continue; if (float.IsNaN(dc) || hh.distance < dc) { dc = hh.distance; quem = hh.collider.name; } }
      var lc = raiz.InverseTransformPoint(o); Script.CaixaLocal(raiz, rs, out var vb);
      if (vb.Contains(lc)) sb.Append($"(h{h:F1}: EIXO DENTRO da caixa visível) ");
      sb.Append($"| h{h:F1}: folga cápsula→malha visível {(dv - cc.radius) * 100f:F0} cm, →colisor {((dc - cc.radius) * 100f):F0} cm ({quem}) ");
    }
    var p = jog.transform.position;
    float chao = float.NaN; string qc = "-";
    foreach (var hh in Physics.RaycastAll(new Vector3(c.x, baseY + 0.5f, c.z), Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore)) {
      if (hh.collider.transform.IsChildOf(jog.transform)) continue; if (float.IsNaN(chao) || hh.point.y > chao) { chao = hh.point.y; qc = hh.collider.name; } }
    sb.Append($"| pé {baseY:F2} chão {chao:F2} ({qc}) → {(baseY - chao) * 100f:F0} cm | noChão={cc.isGrounded} raio {cc.radius:F2} skin {cc.skinWidth:F3} | p={p:F2}");
    System.AppDomain.CurrentDomain.SetData("o12k_predio_res", sb.ToString()); Debug.Log("[O12K] " + sb); Destroy(gameObject);
  }
}
