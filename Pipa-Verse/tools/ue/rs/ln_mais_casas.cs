// [19/10/2026] Eduardo (print da Laje Nova vista de cima): "coloque mais casas em volta dessa região". Enche o terreno vazio
// da Laje Nova com cópias das casas da Vila que já estão lá (CasasNovas/LajeNova: Vila_Casa1/2/3 e variantes de cor),
// uma fileira ao longo de cada rua, de frente para ela. Para cada eixo de rua (malha_viaria.json → _eixos) dentro da caixa
// da Laje (−185..165 × 205..445), dos dois lados, a 1 m de passo: sorteia uma casa, procura a 1ª distância (6–14 m do eixo)
// em que a pegada (+0,8 m de folga) não toca nenhum colisor (OverlapBox, gatilhos incluídos; chão grande ignorado) e os 5
// raios para baixo caem em chão (não em asfalto/calçada) com desnível < 0,8 m. A frente local da casa-modelo é medida na
// própria casa (lado virado para a rua mais próxima). @ARG@ = "listar" (só conta) ou "colocar" (cria em
// CasasNovas/LajeNova_mais, salva, conta !u!115). Fora do Play; cópia da cena antes.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static bool Chao(Collider c) {
    if (!c) return false; string cam = c.name; for (var p = c.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
    var low = cam.ToLowerInvariant();
    if (low.Contains("malhaviaria") || low.Contains("alcad") || low.Contains("sfalto") || low.Contains("faixa") || low.Contains("meio_fio") || low.Contains("rua")) return false;
    var s = c.bounds.size; return s.x > 60f || s.z > 60f;
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool colocar = "@ARG@" == "colocar";
    var raiz = GameObject.Find("ReeloCityBairros"); var ln = raiz.transform.Find("CasasNovas/LajeNova"); if (!ln) return "ERRO: sem CasasNovas/LajeNova";
    var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/malha_viaria.json"));
    var eixos = new List<List<Vector2>>();
    foreach (var e in (JArray)J["_eixos"]) {
      var pts = ((JArray)e["pts"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToList();
      if (pts.Any(p => p.x > -205 && p.x < 185 && p.y > 185 && p.y < 465)) eixos.Add(pts);
    }
    var amostras = eixos.SelectMany(p => p).ToList();
    Vector2 RuaMaisPerto(Vector2 q) { var best = amostras[0]; float bd = float.MaxValue; foreach (var a in eixos) for (int i = 1; i < a.Count; i++) { var ab = a[i] - a[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(q - a[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); var pr = a[i - 1] + ab * t; float d = (pr - q).sqrMagnitude; if (d < bd) { bd = d; best = pr; } } return best; }
    // modelos: só casas da Vila (Predio1 fica de fora), frente local medida na própria casa
    var modelos = new List<(Transform t, Vector3 frenteLocal, float w, float dep)>();
    foreach (Transform t in ln) {
      if (!t.name.Contains("Vila_Casa")) continue;
      if (modelos.Any(m => System.Text.RegularExpressions.Regex.Replace(m.t.name, @"^CasaNova_LajeNova_\d+_", "") == System.Text.RegularExpressions.Regex.Replace(t.name, @"^CasaNova_LajeNova_\d+_", ""))) continue;
      var r = RuaMaisPerto(new Vector2(t.position.x, t.position.z)); var dirMundo = new Vector3(r.x - t.position.x, 0, r.y - t.position.z).normalized;
      var dl = t.InverseTransformDirection(dirMundo); dl.y = 0;
      var fl = Mathf.Abs(dl.x) > Mathf.Abs(dl.z) ? new Vector3(Mathf.Sign(dl.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(dl.z));
      // pegada no espaço local (sem giro): caixa das malhas
      var rs = t.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh).ToList(); if (rs.Count == 0) continue;
      var mn = Vector3.positiveInfinity; var mx = Vector3.negativeInfinity;
      foreach (var f in rs) foreach (var c in new[] { f.sharedMesh.bounds.min, f.sharedMesh.bounds.max }) { var w_ = t.InverseTransformPoint(f.transform.TransformPoint(c)); mn = Vector3.Min(mn, w_); mx = Vector3.Max(mx, w_); }
      var tam = mx - mn; float largura = fl.x != 0 ? tam.z : tam.x, fundo = fl.x != 0 ? tam.x : tam.z;
      modelos.Add((t, fl, largura, fundo));
    }
    if (modelos.Count == 0) return "ERRO: sem modelos Vila_Casa";
    Transform pai = null; var cena = raiz.scene;
    if (colocar) {
      if (cena.isDirty) return "ERRO: cena suja ao entrar";
      var bk = "D:/Pipa Verse/Pipa-Verse/Backups/cena_antes_ln_mais_casas_1910.unity";
      if (!System.IO.File.Exists(bk)) System.IO.File.Copy(System.IO.Path.GetFullPath(cena.path), bk);
      pai = ln.parent.Find("LajeNova_mais"); if (pai) Object.DestroyImmediate(pai.gameObject);
      pai = new GameObject("LajeNova_mais").transform; pai.SetParent(ln.parent, false);
    }
    var rng = new System.Random(1910); var feitas = new List<(Vector3 c, Quaternion q, Vector3 half)>(); int n = 0;
    foreach (var a in eixos) {
      for (int lado = -1; lado <= 1; lado += 2) {
        float acum = 0f; float pular = 0f;
        for (int i = 1; i < a.Count; i++) {
          var p0 = a[i - 1]; var p1 = a[i]; float L = Vector2.Distance(p0, p1); if (L < 0.01f) continue;
          var tg = (p1 - p0) / L; var nr = new Vector2(-tg.y, tg.x) * lado;
          for (float s = 0; s < L; s += 1f) {
            if (pular > 0) { pular -= 1f; continue; }
            var P = p0 + tg * s; var m = modelos[rng.Next(modelos.Count)];
            for (float d = 6f; d <= 14f; d += 0.5f) {
              var c2 = P + nr * (d + m.dep / 2f);
              if (c2.x < -185 || c2.x > 165 || c2.y < 205 || c2.y > 445) break;
              // giro: frente local → direção da rua (−nr)
              var alvo = new Vector3(-nr.x, 0, -nr.y);
              var q = Quaternion.LookRotation(alvo) * Quaternion.Inverse(Quaternion.LookRotation(m.frenteLocal));   // [20/10 T5] só giro em Y: FromToRotation(-Z,+Z) virava a casa de ponta-cabeça (Z=180°)
              var half = new Vector3(m.w / 2f + 0.8f, 3f, m.dep / 2f + 0.8f);
              var qBox = Quaternion.LookRotation(alvo);   // caixa: z = fundo (para a rua), x = largura
              // chão: 5 raios
              float yMin = float.MaxValue, yMax = float.MinValue; bool ok = true;
              foreach (var off in new[] { Vector2.zero, new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) }) {
                var lp = qBox * new Vector3(off.x * (m.w / 2f - 0.2f), 0, off.y * (m.dep / 2f - 0.2f));
                var o = new Vector3(c2.x + lp.x, 120f, c2.y + lp.z);
                if (!Physics.Raycast(o, Vector3.down, out var hit, 300f, ~0, QueryTriggerInteraction.Ignore) || !Chao(hit.collider)) { ok = false; break; }
                yMin = Mathf.Min(yMin, hit.point.y); yMax = Mathf.Max(yMax, hit.point.y);
              }
              if (!ok || yMax - yMin > 0.8f) continue;
              var centro = new Vector3(c2.x, yMin + 3.4f, c2.y);
              if (Physics.OverlapBox(centro, half, qBox, ~0, QueryTriggerInteraction.Collide).Any(c => !Chao(c))) continue;
              if (feitas.Any(f => Vector3.Distance(f.c, centro) < (f.half.magnitude + half.magnitude) * 0.75f && BoxesTocam(f.c, f.half, f.q, centro, half, qBox))) continue;
              feitas.Add((centro, qBox, half)); n++;
              if (colocar) {
                var go = Object.Instantiate(m.t.gameObject, pai); go.name = "CasaMais_LN_" + n.ToString("000") + "_" + System.Text.RegularExpressions.Regex.Replace(m.t.name, @"^CasaNova_LajeNova_\d+_", "");
                // posição: a casa-modelo tem o pivô em algum ponto; põe o centro da pegada em c2 no chão
                go.transform.rotation = q;
                var b = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
                var desloc = new Vector3(c2.x - b.center.x, yMin - b.min.y, c2.y - b.center.z);
                go.transform.position += desloc;
                Physics.SyncTransforms();
              }
              pular = m.w + 1.5f; break;
            }
          }
          acum += L;
        }
      }
    }
    if (!colocar) return $"caberiam {n} casas ({modelos.Count} modelos: {string.Join(", ", modelos.Select(m => System.Text.RegularExpressions.Regex.Replace(m.t.name, @"^CasaNova_LajeNova_\d+_", "") + $" {m.w:F1}x{m.dep:F1}"))})";
    EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    return $"colocadas {n} casas em CasasNovas/LajeNova_mais, salvo={salvo}, blocos !u!115={u115}";
  }
  static bool BoxesTocam(Vector3 c1, Vector3 h1, Quaternion q1, Vector3 c2, Vector3 h2, Quaternion q2) {
    // teste conservador: círculos inscritos nas caixas no plano
    float r1 = Mathf.Min(h1.x, h1.z), r2 = Mathf.Min(h2.x, h2.z); var d = c1 - c2; d.y = 0;
    return d.magnitude < r1 + r2 || d.magnitude < Mathf.Max(h1.x, h1.z) + Mathf.Max(h2.x, h2.z) - 0.5f;
  }
}
