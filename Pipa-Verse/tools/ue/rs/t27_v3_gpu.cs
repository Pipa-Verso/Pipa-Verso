using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEngine.Profiling; using System.Collections.Generic; using System.Linq;
// T27 v3 (22/10): custo SEM depender da carga do editor: (1) tempo de GPU por passe (Profiling.Recorder, se o editor der), e
// (2) contagens: luzes de poste por pixel (Forward+) antes x depois, e quantos objetos cada sombra de poste desenha a mais.
public static class Script {
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T27_postes_luz/fotos3/medir_gpu.txt";
  const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
  public static string Run() {
    string s = ""; System.IO.File.WriteAllText(LOG, "");
    var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Assembly-CSharp");
    var T = asm.GetType("PipaVerse.CicloDiaNoite"); var mPasso = T.GetMethod("PassoPostes", BF);
    var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; var so = new SerializedObject(urp); bool s0 = so.FindProperty("m_AdditionalLightShadowsSupported").boolValue;
    void Sombra(bool on) { so.Update(); var p = so.FindProperty("m_AdditionalLightShadowsSupported"); if (p.boolValue != on) { p.boolValue = on; so.ApplyModifiedPropertiesWithoutUndo(); } }
    var nomes = new List<string>(); Sampler.GetNames(nomes);
    var alvo = nomes.Where(n => n.IndexOf("Shadow", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Opaque", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Forward+", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Light", System.StringComparison.OrdinalIgnoreCase) >= 0).Distinct().Take(40).ToList();
    s += "samplers: " + string.Join(" | ", alvo) + "\n";
    var recs = alvo.Select(n => (n, Recorder.Get(n))).Where(x => x.Item2.isValid).ToList(); foreach (var (_, r) in recs) r.enabled = true;
    GameObject ago = null, cgo = null; var mainCams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(x => x.enabled).ToList();
    var temp = new List<Object>();
    try {
      ago = new GameObject("t27_ciclo_tmp"); ago.hideFlags = HideFlags.HideAndDontSave; var comp = ago.AddComponent(T);
      T.GetMethod("AcharPostes", BF).Invoke(comp, null); T.GetProperty("Noite").GetSetMethod(true).Invoke(null, new object[]{ 1f });
      foreach (var t in ago.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
      var luzes = (List<Light>)T.GetField("luzes", BF).GetValue(comp); var lampadas = (List<Vector3>)T.GetField("lampadas", BF).GetValue(comp);
      cgo = new GameObject("t27_cam_tmp"); cgo.hideFlags = HideFlags.HideAndDontSave; var cam = cgo.AddComponent<Camera>(); cam.fieldOfView = 60; cam.farClipPlane = 900; cgo.AddComponent<UniversalAdditionalCameraData>();
      foreach (var mc in mainCams) mc.enabled = false;
      var rt = new RenderTexture(1920, 1080, 24); temp.Add(rt); cam.targetTexture = rt;
      // antes: 32 pontuais 3,2 / 15 m
      var antes = new List<Light>(); for (int i = 0; i < 32; i++) { var g = new GameObject("a"); g.hideFlags = HideFlags.HideAndDontSave; temp.Add(g); var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = 15f; l.intensity = 3.2f; l.shadows = LightShadows.None; antes.Add(l); }
      var casters = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && r.shadowCastingMode != ShadowCastingMode.Off).ToList();
      float relogio = 1000f;
      foreach (var (nome, pos, olhar) in new[]{ ("rua_RE_olho", new Vector3(-80f,1.7f,186f), new Vector3(-20f,1.2f,186f)), ("centro", new Vector3(240f,1.8f,440f), new Vector3(290f,1.5f,440f)), ("praca_olho", new Vector3(-9f,1.7f,262f), new Vector3(-9f,1.5f,300f)), ("loja_roupas", new Vector3(14f,1.7f,58f), new Vector3(14f,1.5f,40f)) }) {
        cgo.transform.position = pos; cgo.transform.LookAt(olhar); var fw = cgo.transform.forward;
        for (int f = 0; f < 150; f++) { relogio += 1f/60f; mPasso.Invoke(comp, new object[]{ pos, fw, relogio, 1f/60f }); }
        var o = Enumerable.Range(0, lampadas.Count).OrderBy(i => (lampadas[i]-pos).sqrMagnitude).ToList();
        for (int i = 0; i < 32; i++) { bool tem = (lampadas[o[i]]-pos).sqrMagnitude < 8100f; antes[i].enabled = tem; antes[i].transform.position = lampadas[o[i]] + Vector3.down*0.25f; }
        var dep = luzes.Where(l => l.enabled && l.intensity > 0f).ToList(); var somb = dep.Where(l => l.shadows != LightShadows.None).ToList();
        // luzes por pixel (amostras na tela)
        string PorPixel(List<Light> ls) { int n = 0, mx = 0; long sm = 0; for (int y = 5; y < 1080; y += 15) for (int x = 5; x < 1920; x += 15) { if (!Physics.Raycast(cam.ScreenPointToRay(new Vector3(x, y, 0)), out var h, 900f)) continue; n++; int k = ls.Count(l => l.enabled && (l.transform.position - h.point).sqrMagnitude < l.range*l.range); sm += k; if (k > mx) mx = k; } return "média " + (n > 0 ? (double)sm/n : 0).ToString("0.00") + " máx " + mx; }
        // objetos que cada sombra de poste desenha (bounds dentro do alcance e do cone)
        var porSombra = somb.Select(l => casters.Count(r => { var b = r.bounds; var q = b.ClosestPoint(l.transform.position); if ((q - l.transform.position).sqrMagnitude > l.range*l.range) return false; var d = (b.center - l.transform.position); return Vector3.Angle(l.transform.forward, d) < l.spotAngle*0.5f + Mathf.Rad2Deg*Mathf.Atan2(b.extents.magnitude, Mathf.Max(0.1f, d.magnitude)); })).ToList();
        s += "\n[" + nome + "] ANTES luzes " + antes.Count(l => l.enabled) + " pontuais, por pixel " + PorPixel(antes) + " | DEPOIS luzes " + dep.Count + " spots, por pixel " + PorPixel(dep) + " | sombras " + somb.Count + " (objetos desenhados por sombra: " + string.Join(", ", porSombra) + "; total " + porSombra.Sum() + ")\n";
        // GPU por passe: 4 modos, 6 quadros cada, média
        foreach (var modo in new[]{ "sem", "antes", "depois", "depois+sombra" }) {
          Sombra(modo == "depois+sombra"); foreach (var l in antes) l.gameObject.SetActive(modo == "antes"); foreach (var l in luzes) l.gameObject.SetActive(modo.StartsWith("depois"));
          cam.Render(); cam.Render();
          var gpu = new Dictionary<string, double>(); var cpu = new Dictionary<string, double>(); int qd = 6;
          for (int q = 0; q < qd; q++) { cam.Render(); GL.Flush(); foreach (var (n, r) in recs) { gpu[n] = (gpu.TryGetValue(n, out var g) ? g : 0) + r.gpuElapsedNanoseconds / 1e6 / qd; cpu[n] = (cpu.TryGetValue(n, out var c) ? c : 0) + r.elapsedNanoseconds / 1e6 / qd; } }
          s += "  " + modo + ": " + string.Join("  ", recs.Where(x => gpu[x.Item1] > 0.001 || cpu[x.Item1] > 0.001).Select(x => x.Item1 + " gpu=" + gpu[x.Item1].ToString("0.000") + " cpu=" + cpu[x.Item1].ToString("0.000"))) + "\n";
        }
        System.IO.File.AppendAllText(LOG, s); s = "";
      }
    } finally {
      Sombra(s0); foreach (var (_, r) in recs) r.enabled = false;
      foreach (var mc in mainCams) if (mc) mc.enabled = true;
      if (ago) Object.DestroyImmediate(ago); if (cgo) Object.DestroyImmediate(cgo); foreach (var o in temp) if (o) Object.DestroyImmediate(o);
      s += "restaurado: sombra adicional=" + urp.supportsAdditionalLightShadows + "\n"; System.IO.File.AppendAllText(LOG, s);
    }
    return "ok";
  }
}
