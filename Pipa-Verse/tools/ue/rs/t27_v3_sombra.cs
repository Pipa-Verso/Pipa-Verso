using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Collections.Generic; using System.Linq;
// T27 v3 (22/10): quanto custa a sombra das 4 luzes de poste mais perto, por tipo de sombra (render 1920x1080 no editor, intercalado,
// mediana). Modos: sem sombra / suave (qualidade do URP = Alta) / suave Baixa / dura. Também tira foto de cada um (praça).
public static class Script {
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T27_postes_luz/fotos3/medir_sombra.txt";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T27_postes_luz/fotos3/sombra_";
  const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
  public static string Run() {
    string s = ""; System.IO.File.WriteAllText(LOG, "");
    var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Assembly-CSharp");
    var T = asm.GetType("PipaVerse.CicloDiaNoite"); var mPasso = T.GetMethod("PassoPostes", BF);
    var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
    s += "URP sombra adicional=" + urp.supportsAdditionalLightShadows + " atlas=" + urp.additionalLightsShadowmapResolution + " softShadowQuality(asset)=" + new SerializedObject(urp).FindProperty("m_SoftShadowQuality").intValue + "\n";
    GameObject ago = null, cgo = null; var mainCams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(x => x.enabled).ToList(); var temp = new List<Object>();
    bool async0 = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false;
    try {
      ago = new GameObject("t27_ciclo_tmp"); ago.hideFlags = HideFlags.HideAndDontSave; var comp = ago.AddComponent(T);
      T.GetMethod("AcharPostes", BF).Invoke(comp, null); T.GetProperty("Noite").GetSetMethod(true).Invoke(null, new object[]{ 1f });
      foreach (var t in ago.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
      var luzes = (List<Light>)T.GetField("luzes", BF).GetValue(comp);
      cgo = new GameObject("t27_cam_tmp"); cgo.hideFlags = HideFlags.HideAndDontSave; var cam = cgo.AddComponent<Camera>(); cam.fieldOfView = 60; cam.farClipPlane = 900; cam.allowHDR = true;
      var ud = cgo.AddComponent<UniversalAdditionalCameraData>(); ud.renderPostProcessing = true; ud.renderShadows = true;
      foreach (var mc in mainCams) mc.enabled = false;
      var rt = new RenderTexture(1920, 1080, 24); temp.Add(rt); cam.targetTexture = rt; RenderTexture.active = rt; var tx = new Texture2D(1920, 1080, TextureFormat.RGB24, false); temp.Add(tx);
      float relogio = 1000f;
      foreach (var (nome, pos, olhar) in new[]{ ("praca", new Vector3(-9f,30f,255f), new Vector3(-9f,0f,282f)), ("praca_olho", new Vector3(-9f,1.7f,262f), new Vector3(-9f,1.5f,300f)), ("rua_RE_olho", new Vector3(-80f,1.7f,186f), new Vector3(-20f,1.2f,186f)), ("loja_roupas_fora", new Vector3(14f,1.7f,62f), new Vector3(14f,1.2f,45f)) }) {
        cgo.transform.position = pos; cgo.transform.LookAt(olhar); var fw = cgo.transform.forward;
        for (int f = 0; f < 150; f++) { relogio += 1f/60f; mPasso.Invoke(comp, new object[]{ pos, fw, relogio, 1f/60f }); }
        var somb = luzes.Where(l => l.enabled && l.shadows != LightShadows.None).ToList();
        var dados = somb.Select(l => l.GetUniversalAdditionalLightData()).ToList();
        var q0 = dados.Select(d => d.softShadowQuality).ToList();
        void Modo(string m) {
          for (int i = 0; i < somb.Count; i++) {
            somb[i].shadows = m == "sem" ? LightShadows.None : m == "dura" ? LightShadows.Hard : LightShadows.Soft;
            dados[i].softShadowQuality = m == "suave_baixa" ? SoftShadowQuality.Low : m == "suave_media" ? SoftShadowQuality.Medium : q0[i];
          }
        }
        var modos = new[]{ "sem", "suave", "suave_media", "suave_baixa", "dura" }; var tv = modos.ToDictionary(m => m, m => new List<double>());
        for (int rep = 0; rep < 6; rep++) foreach (var m in modos) {
          Modo(m); cam.Render(); cam.Render(); tx.ReadPixels(new Rect(0,0,8,8),0,0); tx.Apply(false);
          var sw = System.Diagnostics.Stopwatch.StartNew(); for (int q = 0; q < 8; q++) cam.Render(); tx.ReadPixels(new Rect(0,0,8,8),0,0); tx.Apply(false); sw.Stop();
          if (rep > 0) tv[m].Add(sw.Elapsed.TotalMilliseconds / 8);
        }
        double Med(List<double> z) { var o = z.OrderBy(x=>x).ToList(); return o[o.Count/2]; }
        s += "[" + nome + "] sombras=" + somb.Count + " qualidade padrão=" + string.Join(",", q0) + " | ms/quadro (mediana 5x8): " + string.Join("  ", modos.Select(m => m + "=" + Med(tv[m]).ToString("0.00") + " (min " + tv[m].Min().ToString("0.00") + ")")) + "\n";
        foreach (var m in new[]{ "dura", "suave_baixa", "suave" }) { Modo(m); cam.Render(); cam.Render(); tx.ReadPixels(new Rect(0,0,1920,1080),0,0); tx.Apply(); System.IO.File.WriteAllBytes(PASTA + m + "_" + nome + ".png", tx.EncodeToPNG()); }
        Modo("suave");
        System.IO.File.AppendAllText(LOG, s); s = "";
      }
    } finally {
      ShaderUtil.allowAsyncCompilation = async0; RenderTexture.active = null;
      foreach (var mc in mainCams) if (mc) mc.enabled = true;
      if (ago) Object.DestroyImmediate(ago); if (cgo) Object.DestroyImmediate(cgo); foreach (var o in temp) if (o) Object.DestroyImmediate(o);
      s += "fim\n"; System.IO.File.AppendAllText(LOG, s);
    }
    return "ok";
  }
}
