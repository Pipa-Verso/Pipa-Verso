using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Collections.Generic; using System.Linq;
// T27 (21/10): fotos noturnas em MODO DE EDICAO. Simula a noite do CicloDiaNoite (22h) e os postes:
// "antes" = luzes como estao no codigo (32 pontuais, 3,2, alcance 15); "depois" = a regra nova. Tudo temporario e restaurado; NAO salva a cena.
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T27_postes_luz/fotos/";
  struct Lamp { public Vector3 p; public float h; public bool led; }
  static float L(Color c) => 0.2126f*c.r + 0.7152f*c.g + 0.0722f*c.b;
  public static string Run() {
    string s = "";
    var lamps = new List<Lamp>();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var n = t.name; if (!n.StartsWith("Poste") && !n.StartsWith("Praca_redonda_poste")) continue;
      if (t.parent != null && t.parent.name.StartsWith("Poste")) continue;
      bool tem = false; foreach (Transform f in t) if (f.name == "LuzLED") { lamps.Add(new Lamp{p=f.position, led=true}); tem = true; }
      if (tem) continue;
      Bounds b = default; bool tb = false; foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) { if(!tb){b=r.bounds;tb=true;} else b.Encapsulate(r.bounds);}
      if (!tb || b.size.y < 2.5f || b.size.y > 16f) continue;
      lamps.Add(new Lamp{p=new Vector3(b.center.x, b.max.y-0.35f, b.center.z), led=false});
    }
    for (int i = 0; i < lamps.Count; i++) { var l = lamps[i]; l.h = Physics.Raycast(l.p + Vector3.down*0.6f, Vector3.down, out var hit, 30f) ? l.p.y - hit.point.y : 8f; lamps[i] = l; }
    s += "lampadas=" + lamps.Count + "\n";
    var sol = RenderSettings.sun; if (sol == null) sol = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(x => x.type == LightType.Directional);
    var solRot = sol.transform.rotation; var solCor = sol.color; var solI = sol.intensity; var solSS = sol.shadowStrength;
    var sky0 = RenderSettings.skybox; var aS = RenderSettings.ambientSkyColor; var aE = RenderSettings.ambientEquatorColor; var aG = RenderSettings.ambientGroundColor;
    var probe0 = RenderSettings.ambientProbe; var refl0 = RenderSettings.reflectionIntensity; var fog0 = RenderSettings.fogColor;
    s += "sol dia intensidade=" + solI + " cor=" + solCor + "\n";
    var temp = new List<Object>();
    try {
      float f = (22f - 18f) / 12f; float elev = Mathf.Sin(f*Mathf.PI) * 38f; float yaw = solRot.eulerAngles.y + (f - 0.5f) * 150f;
      sol.transform.rotation = Quaternion.Euler(Mathf.Max(elev, 2f), yaw, 0f); sol.color = new Color(0.55f,0.66f,1f); sol.intensity = 0.24f * Mathf.Clamp01(elev/8f); sol.shadowStrength = 0.55f;
      if (sky0 != null) { var ceu = new Material(sky0); temp.Add(ceu); if (ceu.HasProperty("_Tint")) ceu.SetColor("_Tint", new Color(0.16f,0.2f,0.42f)); if (ceu.HasProperty("_Exposure")) ceu.SetFloat("_Exposure", sky0.GetFloat("_Exposure")*0.07f); RenderSettings.skybox = ceu; }
      var k = new Color(0.42f,0.52f,0.85f) * 0.32f;
      RenderSettings.ambientSkyColor = aS*k; RenderSettings.ambientEquatorColor = aE*k; RenderSettings.ambientGroundColor = aG*k; RenderSettings.reflectionIntensity = refl0*0.25f;
      var sh = probe0; for (int c = 0; c < 9; c++) { sh[0,c]*=k.r; sh[1,c]*=k.g; sh[2,c]*=k.b; } RenderSettings.ambientProbe = sh;
      if (RenderSettings.fogMode == FogMode.Linear) RenderSettings.fogColor = new Color(0.06f,0.08f,0.15f);
      float pe0 = 0, wt0 = 0;
      foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) { if (!v.isGlobal || v.sharedProfile == null) continue; if (v.sharedProfile.TryGet(out ColorAdjustments ca)) pe0 = ca.postExposure.value; if (v.sharedProfile.TryGet(out WhiteBalance wb)) wt0 = wb.temperature.value; break; }
      var vgo = new GameObject("t27_vol_tmp"); vgo.hideFlags = HideFlags.HideAndDontSave; temp.Add(vgo);
      var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 1000; var prof = ScriptableObject.CreateInstance<VolumeProfile>(); temp.Add(prof); vol.sharedProfile = prof;
      var ca2 = prof.Add<ColorAdjustments>(); ca2.postExposure.Override(pe0 - 0.2f); var wb2 = prof.Add<WhiteBalance>(); wb2.temperature.Override(wt0 - 18f);
      s += "posExpo noite=" + (pe0-0.2f) + "\n";
      var cgo = new GameObject("t27_cam_tmp"); cgo.hideFlags = HideFlags.HideAndDontSave; temp.Add(cgo);
      var cam = cgo.AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = 0.2f; cam.farClipPlane = 900; cam.allowHDR = true;
      var ud = cgo.AddComponent<UniversalAdditionalCameraData>(); ud.renderPostProcessing = true; ud.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
      var vistas = new (string, Vector3, Vector3)[] {
        ("rua_RE_olho", new Vector3(-80f, 1.7f, 186f), new Vector3(-20f, 1.2f, 186f)),
        ("rua_RE_alto", new Vector3(-75f, 16f, 168f), new Vector3(-40f, 0f, 188f)),
        ("centro", new Vector3(240f, 1.8f, 440f), new Vector3(290f, 1.5f, 440f)),
        ("praca", new Vector3(-9f, 30f, 255f), new Vector3(-9f, 0f, 282f)),
        ("rua_RE_olho_volta", new Vector3(-20f, 1.7f, 186f), new Vector3(-80f, 1.2f, 186f)) };

      // ---- componente REAL do jogo (CicloDiaNoite compilado), sem Awake/Start: só AcharPostes + AtualizarPostes
      var raizes0 = new HashSet<GameObject>(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
      var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Assembly-CSharp");
      var tipo = asm.GetType("PipaVerse.CicloDiaNoite"); var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
      var ago = new GameObject("t27_ciclo_tmp"); temp.Add(ago);
      var comp = ago.AddComponent(tipo);
      var mainCams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(x => x.enabled && x != cam).ToList();
      foreach (var mc in mainCams) mc.enabled = false;
      cgo.tag = "MainCamera";
      try {
        tipo.GetMethod("AcharPostes", BF).Invoke(comp, null);
        tipo.GetProperty("Noite").GetSetMethod(true).Invoke(null, new object[]{ 1f });
        var luzes = (List<Light>)tipo.GetField("luzes", BF).GetValue(comp);
        var alturas = (List<float>)tipo.GetField("alturaLampada", BF).GetValue(comp);
        var al = alturas.OrderBy(x=>x).ToList(); s += "runtime: lampadas=" + al.Count + " altura mediana=" + al[al.Count/2].ToString("0.00") + " p10=" + al[al.Count/10].ToString("0.00") + " luzes=" + luzes.Count + "\n";
        var fTroca = tipo.GetField("proximaTroca", BF); var mAt = tipo.GetMethod("AtualizarPostes", BF);
        foreach (var (nome, pos, alvo) in vistas) {
          cgo.transform.position = pos; cgo.transform.LookAt(alvo);
          fTroca.SetValue(comp, 0f); mAt.Invoke(comp, null);
          var on = luzes.Where(l => l.enabled).ToList();
          string tip = "spot=" + on.Count(l=>l.type==LightType.Spot) + " point=" + on.Count(l=>l.type==LightType.Point) + " forca[min..max]=" + (on.Count>0? on.Min(l=>l.intensity).ToString("0")+".."+on.Max(l=>l.intensity).ToString("0") : "-") + " alcance max=" + (on.Count>0? on.Max(l=>l.range).ToString("0.0"):"-");
          var rt = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt;
          var tx = new Texture2D(1600, 900, TextureFormat.RGB24, false);
          // custo aproximado: Render+ReadPixels, 6x com as luzes dos postes e 6x sem
          var sw = new System.Diagnostics.Stopwatch(); double comL = 0, semL = 0;
          for (int rep = 0; rep < 2; rep++) {
            foreach (var l in on) l.enabled = false; cam.Render(); RenderTexture.active = rt; tx.ReadPixels(new Rect(0,0,1600,900),0,0);
            sw.Restart(); for (int q = 0; q < 3; q++) { cam.Render(); tx.ReadPixels(new Rect(0,0,1600,900),0,0); } sw.Stop(); semL += sw.Elapsed.TotalMilliseconds;
            foreach (var l in on) l.enabled = true; cam.Render(); tx.ReadPixels(new Rect(0,0,1600,900),0,0);
            sw.Restart(); for (int q = 0; q < 3; q++) { cam.Render(); tx.ReadPixels(new Rect(0,0,1600,900),0,0); } sw.Stop(); comL += sw.Elapsed.TotalMilliseconds;
          }
          cam.Render(); RenderTexture.active = rt; tx.ReadPixels(new Rect(0,0,1600,900), 0, 0); tx.Apply();
          var arq = PASTA + "depois_real_" + nome + ".png"; System.IO.File.WriteAllBytes(arq, tx.EncodeToPNG());
          float soma = 0; var px = tx.GetPixels(); foreach (var c in px) soma += L(c);
          s += nome + ": luzes acesas=" + on.Count + " (" + tip + ") brilhoMedio=" + (soma/px.Length).ToString("0.000") + " render ms (sem luzes postes/com)=" + (semL/6).ToString("0.0") + "/" + (comL/6).ToString("0.0") + "\n   " + arq + "\n";
          RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
        }
      } finally {
        foreach (var mc in mainCams) if (mc) mc.enabled = true;
        tipo.GetProperty("Noite").GetSetMethod(true).Invoke(null, new object[]{ 0f });
        foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) if (!raizes0.Contains(r)) { s += "apagado temporario: " + r.name + "\n"; Object.DestroyImmediate(r); }
      }
    } finally {
      sol.transform.rotation = solRot; sol.color = solCor; sol.intensity = solI; sol.shadowStrength = solSS;
      RenderSettings.skybox = sky0; RenderSettings.ambientSkyColor = aS; RenderSettings.ambientEquatorColor = aE; RenderSettings.ambientGroundColor = aG;
      RenderSettings.ambientProbe = probe0; RenderSettings.reflectionIntensity = refl0; RenderSettings.fogColor = fog0;
      foreach (var o in temp) if (o != null) Object.DestroyImmediate(o);
    }
    return s;
  }
}
