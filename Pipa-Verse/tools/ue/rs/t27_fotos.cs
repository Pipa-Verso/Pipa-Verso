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
        ("praca", new Vector3(-9f, 30f, 255f), new Vector3(-9f, 0f, 282f)) };
      var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); temp.Add(mat);
      var prim = GameObject.CreatePrimitive(PrimitiveType.Sphere); var malha = prim.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(prim);
      foreach (var modo in new[]{"antes","depois"}) {
        foreach (var (nome, pos, alvo) in vistas) {
          cgo.transform.position = pos; cgo.transform.LookAt(alvo);
          var objs = new List<GameObject>();
          foreach (var lp in lamps) { if ((lp.p - pos).sqrMagnitude > 250f*250f) continue;
            var g = new GameObject("t27_lamp", typeof(MeshFilter), typeof(MeshRenderer)); g.hideFlags = HideFlags.HideAndDontSave; g.transform.position = lp.p; g.transform.localScale = Vector3.one*0.32f;
            g.GetComponent<MeshFilter>().sharedMesh = malha; var mr = g.GetComponent<MeshRenderer>();
            var m = new Material(mat); temp.Add(m); m.SetColor("_BaseColor", (modo=="antes" ? new Color(1f,0.78f,0.48f) : (lp.led ? CicloLuzes.COR_LED : CicloLuzes.COR_SODIO)) * 4.5f); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off; objs.Add(g); }
          int acesas = 0;
          if (modo == "antes") {
            var ord = Enumerable.Range(0, lamps.Count).OrderBy(i => (lamps[i].p - pos).sqrMagnitude).Take(32).ToList();
            foreach (var i in ord) { if ((lamps[i].p - pos).sqrMagnitude > 90f*90f) continue; var g = new GameObject("t27_luz"); g.hideFlags = HideFlags.HideAndDontSave; var l = g.AddComponent<Light>();
              l.type = LightType.Point; l.range = 15f; l.color = new Color(1f,0.78f,0.48f); l.shadows = LightShadows.None; l.intensity = 3.2f; g.transform.position = lamps[i].p + Vector3.down*0.25f; objs.Add(g); acesas++; }
          } else {
            var sel = CicloLuzes.Escolher(lamps.Select(x=>x.p).ToList(), pos, cgo.transform.forward, out float raioCorte);
            foreach (var i in sel) { var g = new GameObject("t27_luz"); g.hideFlags = HideFlags.HideAndDontSave; var l = g.AddComponent<Light>();
              CicloLuzes.Configurar(l, lamps[i].p, lamps[i].h, lamps[i].led); l.intensity *= CicloLuzes.Fade(lamps[i].p, pos, cgo.transform.forward, raioCorte); objs.Add(g); acesas++; }
            s += "  " + nome + ": raioCorte=" + raioCorte.ToString("0") + " m\n";
          }
          var rt = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render();
          RenderTexture.active = rt; var tx = new Texture2D(1600, 900, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0,0,1600,900), 0, 0); tx.Apply();
          var arq = PASTA + modo + "_" + nome + ".png"; System.IO.File.WriteAllBytes(arq, tx.EncodeToPNG());
          float soma = 0; var px = tx.GetPixels(); foreach (var c in px) soma += L(c);
          string chao = ""; int nm = 0;
          foreach (var i in Enumerable.Range(0, lamps.Count).OrderBy(i => (lamps[i].p - pos).sqrMagnitude)) {
            if (nm >= 4) break; var gp = lamps[i].p + Vector3.down * lamps[i].h; var sp = cam.WorldToScreenPoint(gp + Vector3.up*0.05f);
            if (sp.z < 1 || sp.x < 3 || sp.y < 3 || sp.x > 1596 || sp.y > 896) continue;
            if (Physics.Linecast(pos, gp + Vector3.up*0.3f)) continue;
            float lm = 0; for (int dx=-2;dx<=2;dx++) for (int dy=-2;dy<=2;dy++) lm += L(tx.GetPixel((int)sp.x+dx,(int)sp.y+dy)); lm/=25f;
            chao += " sob" + nm + "=" + lm.ToString("0.000"); nm++; }
          s += modo + " " + nome + ": luzes=" + acesas + " brilhoMedioImagem=" + (soma/px.Length).ToString("0.000") + chao + "\n   " + arq + "\n";
          RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
          foreach (var g in objs) Object.DestroyImmediate(g);
        }
      }
      var selC = CicloLuzes.Escolher(lamps.Select(x=>x.p).ToList(), new Vector3(-50,1.7f,186), Vector3.right, out float rc);
      int pts=0; float somaSob=0; int maxSob=0;
      for (float x=-110; x<=10; x+=2) for (float z=150; z<=220; z+=2) { int c=0; var q=new Vector3(x,0,z);
        foreach (var i in selC) { float r = CicloLuzes.Alcance(lamps[i].h); if ((lamps[i].p - q).sqrMagnitude < r*r) c++; } somaSob+=c; pts++; if(c>maxSob) maxSob=c; }
      s += "custo: luzes ativas=" + selC.Count + " (max " + CicloLuzes.N + ") ; luzes que tocam cada ponto do chao: media=" + (somaSob/pts).ToString("0.0") + " max=" + maxSob + "\n";
    } finally {
      sol.transform.rotation = solRot; sol.color = solCor; sol.intensity = solI; sol.shadowStrength = solSS;
      RenderSettings.skybox = sky0; RenderSettings.ambientSkyColor = aS; RenderSettings.ambientEquatorColor = aE; RenderSettings.ambientGroundColor = aG;
      RenderSettings.ambientProbe = probe0; RenderSettings.reflectionIntensity = refl0; RenderSettings.fogColor = fog0;
      foreach (var o in temp) if (o != null) Object.DestroyImmediate(o);
    }
    return s;
  }
}
// copia exata da regra que vai para o CicloDiaNoite (manter igual)
public static class CicloLuzes {
  public const int N = @N@; public const float RAIO = @RAIO@f, E_ALVO = @E@f;
  public static readonly Color COR_LED = new Color(1f, 0.86f, 0.70f), COR_SODIO = new Color(1f, 0.62f, 0.28f);
  public static float Alcance(float h) => Mathf.Max(10f, h * 3.2f);
  public static void Configurar(Light l, Vector3 p, float h, bool led) {
    h = Mathf.Clamp(h, 2.5f, 14f);
    l.shadows = LightShadows.None; l.color = led ? COR_LED : COR_SODIO; l.range = Alcance(h);
    if (h >= 6f) { l.type = LightType.Spot; l.spotAngle = @ANG@f; l.innerSpotAngle = @INN@f; l.transform.SetPositionAndRotation(p + Vector3.down*0.15f, Quaternion.Euler(90f,0f,0f)); l.intensity = E_ALVO * h * h; }
    else { l.type = LightType.Point; l.transform.position = p + Vector3.down*0.25f; l.intensity = E_ALVO * h * h * 0.8f; }
  }
  static float Nota(Vector3 p, Vector3 c, Vector3 fw) { var d = p - c; float dist = d.magnitude; if (dist > 22f && Vector3.Dot(d / dist, fw) < -0.2f) dist *= 2.2f; return dist; }
  public static List<int> Escolher(List<Vector3> ps, Vector3 c, Vector3 fw, out float corte) {
    var ord = Enumerable.Range(0, ps.Count).Select(i => (i, Nota(ps[i], c, fw))).Where(x => x.Item2 < RAIO).OrderBy(x => x.Item2).Take(N).ToList();
    corte = ord.Count == N ? ord[ord.Count-1].Item2 : RAIO; return ord.Select(x => x.i).ToList();
  }
  public static float Fade(Vector3 p, Vector3 c, Vector3 fw, float corte) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(corte * 0.78f, corte, Nota(p, c, fw)));
}
