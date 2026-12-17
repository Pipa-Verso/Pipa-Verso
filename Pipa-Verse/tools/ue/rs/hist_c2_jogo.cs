// 16/10/2026 Cap. 2 (conferência no jogo: rosto pelo código do AvatarMontado/ExpressaoFacial, sem ajuste do gancho; teste do rosto: jeito/inclinação/realce lidos de pipaverse.rosto da ficha): fila da Bia, do Bruninho e de Os da Vila (fichas hist_*) para o Eduardo aprovar. Arg = distância da câmera.
// qualidade que os NPCs usam. Lote em tools/ue/npcs_lote.txt (9 por foto). Foto: tools/ue/npcs_nossos_lote<N>.png
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script {
  const int PorFoto = 9;
  static double t0; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw, facing0; static string arq; static float D = 6f; static bool feito; static Transform avjR; static Vector3 escalaAvj = Vector3.one; static readonly List<Renderer> escondidos = new List<Renderer>();
  static readonly List<GameObject> fila = new List<GameObject>();
  public static string Run() { if (!Application.isPlaying) return "fora";
    int lote = 0; var argp = "@ARG@".Split('|'); float dist = float.Parse(argp[0], System.Globalization.CultureInfo.InvariantCulture); string grupo = argp.Length > 1 ? argp[1] : "T"; rostos.Clear();
    foreach (var g in fila) if (g) Object.Destroy(g); fila.Clear();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t && t.name.StartsWith("FilaNossa_")).ToList()) Object.Destroy(t.gameObject);
    var fichas = (grupo == "A" ? new[] { "hist_bia", "hist_bruninho", "hist_vila_1" } : grupo == "B" ? new[] { "hist_vila_2", "hist_vila_3", "hist_vila_4" } : new[] { "hist_bia", "hist_bruninho", "hist_vila_1", "hist_vila_2", "hist_vila_3", "hist_vila_4" }).Select(n => new TextAsset(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/GeniesNpcs/" + n + ".json")) { name = n }).ToList();
    if (fichas.Count == 0) return "fim dos lotes";
    foreach (var ta in fichas) {
      var n = MontadorAvatar.Montar(ta.text, "FilaNossa_" + ta.name, null, true);
      var vis = new TextAsset(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/GeniesNpcs/" + ta.name + "_visual.json"));
      if (vis) PipaVerse.Avatares.NpcsGenies.AplicarVisual(n.transform, n.GetComponentInChildren<Animator>(), JsonUtility.FromJson<PipaVerse.Avatares.NpcsGenies.Visual>(vis.text));
      var pj = Object.FindFirstObjectByType<PipaVerse.Jogador>().GetComponent<PipaVerse.Personagem>();
      if (pj) { var pn = n.AddComponent<PipaVerse.Personagem>(); pn.Reconfigurar(pj.clipes, pj.metaJson, "idle_peso"); }
      fila.Add(n);
    }
    Time.timeScale = 1f;
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var sol = RenderSettings.sun ? RenderSettings.sun.transform.forward : Vector3.forward; sol.y = 0; sol.Normalize();
    facing0 = Mathf.Atan2(-sol.x, sol.z); var f = PipaVerse.Tri.Frente(facing0); yaw = Mathf.Atan2(f.x, -f.z);
    arq = "cap2_jogo_" + grupo + "_" + dist.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); D = dist;
    escondidos.Clear(); var avj = j.GetComponent<PipaVerse.Avatares.AvatarJogador>(); avjR = avj ? avj.Raiz : null; foreach (var r in j.GetComponentsInChildren<Renderer>().Concat(avj && avj.Raiz ? avj.Raiz.GetComponentsInChildren<Renderer>() : new Renderer[0])) if (r.enabled) { r.forceRenderingOff = true; escondidos.Add(r); }
    typeof(PipaVerse.Jogo).GetField("everLocked", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(jogo, true);
    feito = false; t0 = EditorApplication.timeSinceStartup; jogo.StartCoroutine(Rotina());
    return $"lote {lote}: " + string.Join(", ", fichas.Select(x => x.name));
  }
  // ---- rosto próprio (protótipo do que irá para AvatarMontado/ExpressaoFacial)
  class Rosto { public List<(SkinnedMeshRenderer r, int i, float w)> pesos = new List<(SkinnedMeshRenderer, int, float)>(); public List<(Transform t, Vector3 p, Vector3 s, Quaternion q)> ossos = new List<(Transform, Vector3, Vector3, Quaternion)>(); }
  static GameObject luz; static readonly List<Rosto> rostos = new List<Rosto>();
  static readonly string[] OssosRosto = { "BrowBind", "EyeSocketBind", "JawBind", "MouthBind", "MouthInnerBind", "NoseBind" };
  static void PrepararRosto(GameObject n, string json) {
    var o = Newtonsoft.Json.Linq.JObject.Parse(json); var ro = o["pipaverse"]?["rosto"] as Newtonsoft.Json.Linq.JObject; if (ro == null) return;
    foreach (var ef in n.GetComponentsInChildren<PipaVerse.Avatares.ExpressaoFacial>(true)) ef.enabled = false;
    var rosto = new Rosto(); var tr = n.GetComponentsInChildren<Transform>(true);
    float realce = (float?)ro["realce"] ?? 1f; var at = o["bodyAttributes"] as Newtonsoft.Json.Linq.JObject; var extra = new Dictionary<Transform, (Vector3 p, Vector3 s)>();
    if (at != null) foreach (var kv in at) {
      var a = CatalogoAvatar.Instancia.atributos.FirstOrDefault(x => x.id == kv.Key); float v = (float)kv.Value; if (a == null || v == 0) continue;
      foreach (var aj in (v < 0 ? a.menos : a.mais)) { if (!OssosRosto.Any(k => aj.osso.EndsWith(k))) continue; var t = tr.FirstOrDefault(x => x.name == aj.osso); if (!t) continue;
        extra.TryGetValue(t, out var e); float w = Mathf.Abs(v) * (realce - 1f); extra[t] = (e.p + aj.posicao * w, e.s + aj.escala * w); } }
    foreach (var kv in extra) rosto.ossos.Add((kv.Key, kv.Key.localPosition + kv.Value.p, kv.Key.localScale + kv.Value.s, kv.Key.localRotation));
    // inclinação do olho: canto de fora sobe (+) ou desce (−)
    float inc = (float?)ro["olhoInclina"] ?? 0f; var cab = tr.FirstOrDefault(x => x.name == "Head");
    if (cab && Mathf.Abs(inc) > 0.1f) foreach (var nm in new[] { "LeftEyeSocketBind", "RightEyeSocketBind" }) { var t = tr.FirstOrDefault(x => x.name == nm); if (!t) continue;
      var fora = Vector3.ProjectOnPlane(t.position - cab.position, Vector3.up); fora = Vector3.Project(fora, n.transform.right).normalized; var eixo = Vector3.Cross(fora, Vector3.up);
      var mundo = Quaternion.AngleAxis(inc, eixo) * t.rotation; var loc = Quaternion.Inverse(t.parent.rotation) * mundo;
      int k = rosto.ossos.FindIndex(x => x.t == t); if (k >= 0) rosto.ossos[k] = (t, rosto.ossos[k].p, rosto.ossos[k].s, loc); else rosto.ossos.Add((t, t.localPosition, t.localScale, loc)); }
    // cara de repouso + sorriso próprio
    var jeito = new Dictionary<string, float>(); if (ro["jeito"] is Newtonsoft.Json.Linq.JObject j2) foreach (var kv in j2) jeito[kv.Key] = (float)kv.Value;
    float sr = (float?)ro["sorriso"] ?? 0f;
    void Max(string k, float w) { jeito[k] = Mathf.Max(jeito.TryGetValue(k, out var x) ? x : 0f, w); }
    Max("LIP_CORNER_PULLER_L", sr * .85f); Max("LIP_CORNER_PULLER_R", sr * .8f); Max("CHEEK_RAISER_L", sr * .55f); Max("CHEEK_RAISER_R", sr * .5f);
    foreach (var r in n.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var m = r.sharedMesh; if (!m || m.blendShapeCount == 0) continue;
      for (int i = 0; i < m.blendShapeCount; i++) { int fc = m.GetBlendShapeFrameCount(i); float esc = fc > 0 ? m.GetBlendShapeFrameWeight(i, fc - 1) : 100f;
        if (jeito.TryGetValue(m.GetBlendShapeName(i), out var w)) rosto.pesos.Add((r, i, w * esc)); else if (m.GetBlendShapeName(i) != "hair_geo_blendShape") r.SetBlendShapeWeight(i, 0f); } }
    rostos.Add(rosto);
  }
  static void AplicarRostos() { foreach (var ro in rostos) { foreach (var p in ro.pesos) if (p.r) p.r.SetBlendShapeWeight(p.i, p.w); foreach (var o in ro.ossos) if (o.t) { o.t.localPosition = o.p; o.t.localScale = o.s; o.t.localRotation = o.q; } } }
  static System.Collections.IEnumerator Rotina() { var fim = EditorApplication.timeSinceStartup + 9; while (EditorApplication.timeSinceStartup < fim) { T(); yield return null; } }
  static void T() { try { T2(); } catch (System.Exception e) { EditorApplication.update -= T; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/erro_T.txt", e.ToString()); } }
  static void T2() {
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/batida.txt", (EditorApplication.timeSinceStartup - t0).ToString("0.0") + " feito=" + feito);
    rig.yaw = yaw + (D < 2f ? Mathf.PI : 0f); rig.distancia = D; rig.pitch = D < 2f ? -0.2f : D < 3f ? -0.06f : (D < 4f ? 0.02f : 0.14f); j.facing = facing0 + Mathf.PI;
    var cam = Camera.main.transform; var frente = -cam.forward; frente.y = 0; frente.Normalize();
    var rot = Quaternion.LookRotation(frente); var dir = cam.right; dir.y = 0; dir.Normalize();
    var esp = D < 2f ? 0.42f : D < 3f ? 0.5f : (D < 4f ? 0.62f : 0.8f); var centro = j.transform.position - frente * 0.3f;
    if (D < 2f) { // retrato: cabeças na frente da câmera, na altura dela (+ luz de preenchimento só para a foto)
      if (!luz) { luz = new GameObject("LuzRetrato_tmp"); var l = luz.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 70; l.range = 4; l.intensity = 2.2f; l.color = new Color(1f, .96f, .9f); l.shadows = LightShadows.None; }
      luz.transform.SetPositionAndRotation(cam.position + Vector3.up * 0.25f - cam.forward * 0.2f, Quaternion.LookRotation(cam.forward + Vector3.down * 0.15f));
      var cf = cam.forward; cf.y = 0; cf.Normalize(); var rot2 = Quaternion.LookRotation(-cf);
      for (int i = 0; i < fila.Count; i++) { if (!fila[i]) continue; var cab = fila[i].GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "Head"); fila[i].transform.rotation = rot2;
        var alvo = cam.position + cf * 1.05f + dir * ((i - (fila.Count - 1) * 0.5f) * 0.36f) + Vector3.down * 0.06f; fila[i].transform.position += alvo - (cab ? cab.position + Vector3.up * 0.09f : fila[i].transform.position); }
    } else
    for (int i = 0; i < fila.Count; i++) if (fila[i]) fila[i].transform.SetPositionAndRotation(centro + dir * ((i - (fila.Count - 1) * 0.5f) * esp), rot);
    foreach (var r in escondidos) if (r && EditorApplication.timeSinceStartup - t0 <= 7.0) r.forceRenderingOff = true;
    if (EditorApplication.timeSinceStartup - t0 < 6.0) return;
    if (EditorApplication.timeSinceStartup - t0 > 7.0) { if (luz) Object.Destroy(luz); foreach (var r in escondidos) if (r) r.forceRenderingOff = false; return; }
    if (feito) return; feito = true;   // tempo das tintas (TingirRoupas) aplicarem
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/{arq}.png", 1);
  }
}
