using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Collections.Generic; using System.Linq;
// T27 v2 (21/10): SIMULAÇÃO em MODO DE EDIÇÃO, antes de mexer no código. Noite (22h) igual ao CicloDiaNoite e as luzes dos postes
// com cada conjunto de ajustes: "v1" = a entrega reprovada (E 1,6, cone 150°, alcance 3,2h, sódio saturado) e "v2" = proposta.
// Mede: brilho no chão sob o poste e entre postes, luz que vaza para superfície coberta (telhado/laje/toldo por cima), tempo de
// render (mediana de 12, intercalado). Tudo temporário; NÃO salva a cena.
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T27_postes_luz/fotos2/";
  struct Lamp { public Vector3 p; public float h; public bool led; }
  class Cfg { public string nome; public float E, fatorSodio, cone, miolo, alcH; public int sombras; public Color led, sodio; }
  static float L(Color c) => 0.2126f*c.r + 0.7152f*c.g + 0.0722f*c.b;
  static float Nota(Vector3 p, Vector3 c, Vector3 fw) {
    var d = p - c; float dist = d.magnitude; if (dist < 0.01f) return 0f;
    float atras = Mathf.InverseLerp(-0.2f, -0.7f, Vector3.Dot(d / dist, fw)) * Mathf.InverseLerp(22f, 40f, dist);
    return dist * (1f + 1.2f * atras);
  }
  static float Alcance(Cfg g, float h) => h >= 6f ? Mathf.Max(8f, h * g.alcH) : Mathf.Max(8f, h * 2.5f);
  static float Forca(Cfg g, Lamp l) => g.E * l.h * l.h * (l.h >= 6f ? 1f : 0.8f) * (l.led ? 1f : g.fatorSodio);
  static void Configurar(Cfg g, Light l, Lamp lp) {
    l.shadows = LightShadows.None; l.color = lp.led ? g.led : g.sodio; l.range = Alcance(g, lp.h);
    if (lp.h >= 6f) { l.type = LightType.Spot; l.spotAngle = g.cone; l.innerSpotAngle = g.miolo; l.transform.SetPositionAndRotation(lp.p + Vector3.down*0.15f, Quaternion.Euler(90f,0f,0f)); }
    else { l.type = LightType.Point; l.transform.position = lp.p + Vector3.down*0.25f; }
    l.intensity = Forca(g, lp);
  }
  // iluminância que a luz do URP dá num ponto (sem sombra): I * atenuação de alcance * cone * cos / d²
  static float E(Cfg g, Lamp lp, Vector3 P, Vector3 n) {
    var lpos = lp.p + Vector3.down * (lp.h >= 6f ? 0.15f : 0.25f); var v = lpos - P; float d2 = v.sqrMagnitude; float r = Alcance(g, lp.h);
    if (d2 > r*r) return 0f; var dir = v / Mathf.Sqrt(d2);
    float f = (1f - (d2*d2)/(r*r*r*r)); f = Mathf.Clamp01(f); f *= f;
    float spot = 1f;
    if (lp.h >= 6f) { float co = Mathf.Cos(g.cone*0.5f*Mathf.Deg2Rad), ci = Mathf.Cos(g.miolo*0.5f*Mathf.Deg2Rad); float ca = Vector3.Dot(-dir, Vector3.down); spot = Mathf.Clamp01((ca - co) / Mathf.Max(0.001f, ci - co)); spot *= spot; }
    return Forca(g, lp) * f * spot * Mathf.Max(0f, Vector3.Dot(n, dir)) / Mathf.Max(d2, 0.0001f);
  }
  public static string Run() {
    string s = "";
    var cfgs = new[] {
      new Cfg{ nome="v1", E=1.6f, fatorSodio=1f, cone=150f, miolo=70f, alcH=3.2f, sombras=0, led=new Color(1f,0.86f,0.70f), sodio=new Color(1f,0.62f,0.28f) }, new Cfg{ nome="v2", E=1.1f, fatorSodio=0.8f, cone=120f, miolo=60f, alcH=2.2f, sombras=0, led=new Color(1f,0.86f,0.72f), sodio=new Color(1f,0.75f,0.48f) },
    };
    var lamps = new List<Lamp>();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var n = t.name; if (!n.StartsWith("Poste") && !n.StartsWith("Praca_redonda_poste")) continue;
      if (t.parent != null && t.parent.name.StartsWith("Poste")) continue;
      Bounds b = default; bool tb = false; foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) { if(!tb){b=r.bounds;tb=true;} else b.Encapsulate(r.bounds);}
      bool tem = false; foreach (Transform f in t) if (f.name == "LuzLED") { lamps.Add(new Lamp{p=f.position, led=true, h=Mathf.Clamp(tb ? f.position.y - b.min.y : 8.5f, 2.5f, 12f)}); tem = true; }
      if (tem) continue;
      if (!tb || b.size.y < 2.5f || b.size.y > 16f) continue;
      var topo = new Vector3(b.center.x, b.max.y-0.35f, b.center.z);
      lamps.Add(new Lamp{p=topo, led=false, h=Mathf.Clamp(topo.y - b.min.y, 2.5f, 12f)});
    }
    s += "lampadas=" + lamps.Count + " (LED=" + lamps.Count(x=>x.led) + ", sodio=" + lamps.Count(x=>!x.led) + ", baixas<6m=" + lamps.Count(x=>x.h<6f) + ")\n";
    var sol = RenderSettings.sun; if (sol == null) sol = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(x => x.type == LightType.Directional);
    var solRot = sol.transform.rotation; var solCor = sol.color; var solI = sol.intensity; var solSS = sol.shadowStrength;
    var sky0 = RenderSettings.skybox; var aS = RenderSettings.ambientSkyColor; var aE = RenderSettings.ambientEquatorColor; var aG = RenderSettings.ambientGroundColor;
    var probe0 = RenderSettings.ambientProbe; var refl0 = RenderSettings.reflectionIntensity; var fog0 = RenderSettings.fogColor;
    var temp = new List<Object>(); var objs = new List<GameObject>();
    var mainCams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(x => x.enabled).ToList();
    var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; SerializedObject so = null; bool sombra0 = false; bool async0 = ShaderUtil.allowAsyncCompilation;
    if (cfgs.Any(x => x.sombras > 0) && urp != null) { so = new SerializedObject(urp); var pr = so.FindProperty("m_AdditionalLightShadowsSupported"); sombra0 = pr.boolValue; pr.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); ShaderUtil.allowAsyncCompilation = false; s += "URP: sombra de luz adicional LIGADA só durante o teste (antes=" + sombra0 + ")" + System.Environment.NewLine; }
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
      var cgo = new GameObject("t27_cam_tmp"); cgo.hideFlags = HideFlags.HideAndDontSave; temp.Add(cgo);
      var cam = cgo.AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = 0.2f; cam.farClipPlane = 900; cam.allowHDR = true;
      var ud = cgo.AddComponent<UniversalAdditionalCameraData>(); ud.renderPostProcessing = true; ud.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
      foreach (var mc in mainCams) mc.enabled = false;
      var vistas = new List<(string, Vector3, Vector3)> {
        ("rua_RE_olho", new Vector3(-80f, 1.7f, 186f), new Vector3(-20f, 1.2f, 186f)),
        ("rua_RE_alto", new Vector3(-75f, 16f, 168f), new Vector3(-40f, 0f, 188f)),
        ("centro", new Vector3(240f, 1.8f, 440f), new Vector3(290f, 1.5f, 440f)),
        ("praca", new Vector3(-9f, 30f, 255f), new Vector3(-9f, 0f, 282f)),
        ("praca_olho", new Vector3(-9f, 1.7f, 262f), new Vector3(-9f, 1.5f, 300f)) };
      
      var prim = GameObject.CreatePrimitive(PrimitiveType.Sphere); var malha = prim.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(prim);
      var matBase = new Material(Shader.Find("Universal Render Pipeline/Unlit")); temp.Add(matBase);
      const int W = 1600, H = 900;
      var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); temp.Add(rt); var tx = new Texture2D(W, H, TextureFormat.RGB24, false); temp.Add(tx);
      cam.targetTexture = rt;
      foreach (var (nome, pos, alvo) in vistas.Take(0)) {
        cgo.transform.position = pos; cgo.transform.LookAt(alvo); var fw = cgo.transform.forward;
        // as 48 lâmpadas escolhidas (mesma regra do jogo) e suas luzes, por conjunto
        var sel = Enumerable.Range(0, lamps.Count).Select(i => (i, Nota(lamps[i].p, pos, fw))).Where(x => x.Item2 < 120f).OrderBy(x => x.Item2).Take(48).ToList();
        float corte = sel.Count == 48 ? sel[47].Item2 : 120f;
        var grupos = new Dictionary<string, List<GameObject>>();
        foreach (var g in cfgs) {
          var lista = new List<GameObject>();
          var perto = sel.OrderBy(x => (lamps[x.i].p - pos).sqrMagnitude).Take(g.sombras).Select(x => x.i).ToList();
          foreach (var (i, nt) in sel) { var go = new GameObject("t27_luz"); go.hideFlags = HideFlags.HideAndDontSave; var l = go.AddComponent<Light>(); Configurar(g, l, lamps[i]);
            l.intensity *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(corte * 0.78f, corte, nt)); if (perto.Contains(i)) { l.shadows = LightShadows.Soft; l.shadowResolution = UnityEngine.Rendering.LightShadowResolution.Medium; } lista.Add(go); objs.Add(go); go.SetActive(false); }
          // brilho da lâmpada (esfera HDR)
          foreach (var lp in lamps) { if ((lp.p - pos).sqrMagnitude > 250f*250f) continue;
            var b = new GameObject("t27_lamp", typeof(MeshFilter), typeof(MeshRenderer)); b.hideFlags = HideFlags.HideAndDontSave; b.transform.position = lp.p; b.transform.localScale = Vector3.one*0.32f;
            b.GetComponent<MeshFilter>().sharedMesh = malha; var m = new Material(matBase); temp.Add(m); m.SetColor("_BaseColor", (lp.led ? g.led : g.sodio) * 4.5f);
            var mr = b.GetComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off; lista.Add(b); objs.Add(b); b.SetActive(false); }
          grupos[g.nome] = lista;
        }
        // tempos: sem luzes de poste / v1 / v2 intercalados, 12 de cada, mediana (Render + ReadPixels = espera a GPU)
        var modos = new List<string>{"sem"}; modos.AddRange(cfgs.Select(x => x.nome)); var tempos = modos.ToDictionary(x => x, x => new List<double>());
        var sw = new System.Diagnostics.Stopwatch(); RenderTexture.active = rt;
        for (int rep = 0; rep < 13; rep++) foreach (var modo in modos) {
          foreach (var kv in grupos) foreach (var go in kv.Value) go.SetActive(kv.Key == modo);
          sw.Restart(); cam.Render(); tx.ReadPixels(new Rect(0,0,W,H),0,0); sw.Stop(); if (rep > 0) tempos[modo].Add(sw.Elapsed.TotalMilliseconds);
        }
        double Med(List<double> x) { var o = x.OrderBy(a=>a).ToList(); return o[o.Count/2]; }
        s += "\n[" + nome + "] lampadas escolhidas=" + sel.Count + " corte=" + corte.ToString("0") + " m ; render ms mediana/min: " + string.Join("  ", modos.Select(m => m + "=" + Med(tempos[m]).ToString("0.0") + "/" + tempos[m].Min().ToString("0.0"))) + "\n";
        foreach (var g in cfgs) {
          foreach (var kv in grupos) foreach (var go in kv.Value) go.SetActive(kv.Key == g.nome);
          cam.Render(); tx.ReadPixels(new Rect(0,0,W,H),0,0); tx.Apply();
          var arq = PASTA + g.nome + "_" + nome + ".png"; System.IO.File.WriteAllBytes(arq, tx.EncodeToPNG());
          var px = tx.GetPixels(); float soma = 0, satSoma = 0; foreach (var c in px) { soma += L(c); Color.RGBToHSV(c, out _, out float sat, out float val); satSoma += sat * val; }
          // chão sob as 3 lâmpadas mais perto visíveis e no meio entre a 1ª e a 2ª
          string chao = ""; int nm = 0; var vis = new List<Vector3>();
          foreach (var (i, nt) in sel.OrderBy(x => (lamps[x.i].p - pos).sqrMagnitude)) {
            if (nm >= 3) break; if (!Physics.Raycast(lamps[i].p + Vector3.down * 0.6f, Vector3.down, out var hit, 30f)) continue;
            var sp = cam.WorldToScreenPoint(hit.point + Vector3.up*0.05f); if (sp.z < 1 || sp.x < 3 || sp.y < 3 || sp.x > W-4 || sp.y > H-4) continue;
            if (Physics.Linecast(pos, hit.point + Vector3.up*0.3f)) continue;
            float lm = 0; for (int dx=-2;dx<=2;dx++) for (int dy=-2;dy<=2;dy++) lm += L(tx.GetPixel((int)sp.x+dx,(int)sp.y+dy)); lm/=25f;
            chao += " sob" + nm + "=" + lm.ToString("0.00"); vis.Add(hit.point); nm++; }
          if (vis.Count >= 2) { var mp = (vis[0] + vis[1]) * 0.5f; if (Physics.Raycast(mp + Vector3.up * 3f, Vector3.down, out var hm, 10f)) { var sp = cam.WorldToScreenPoint(hm.point); if (sp.z > 1 && sp.x > 3 && sp.y > 3 && sp.x < W-4 && sp.y < H-4) { float lm = 0; for (int dx=-2;dx<=2;dx++) for (int dy=-2;dy<=2;dy++) lm += L(tx.GetPixel((int)sp.x+dx,(int)sp.y+dy)); chao += " meio=" + (lm/25f).ToString("0.00"); } } }
          // custo de GPU (Forward+): quantas luzes de poste cada pixel avalia = luzes cujo volume (esfera do alcance) contém o ponto visto
          var ls = grupos[g.nome].Select(x => x.GetComponent<Light>()).Where(x => x != null && x.intensity > 0.001f).ToList();
          int amostras = 0, maxPx = 0; long somaPx = 0;
          for (int yy = 5; yy < H; yy += 10) for (int xx = 5; xx < W; xx += 10) {
            if (!Physics.Raycast(cam.ScreenPointToRay(new Vector3(xx, yy, 0)), out var hp, 900f)) continue; amostras++;
            int nPx = 0; foreach (var l in ls) if ((l.transform.position - hp.point).sqrMagnitude < l.range * l.range) nPx++;
            somaPx += nPx; if (nPx > maxPx) maxPx = nPx; }
          chao += " | luzes de poste por pixel: media=" + (amostras > 0 ? (double)somaPx / amostras : 0).ToString("0.00") + " max=" + maxPx + " ; acesas=" + ls.Count;
          s += "  " + g.nome + ": brilhoMedio=" + (soma/px.Length).ToString("0.000") + " saturacao*valor media=" + (satSoma/px.Length).ToString("0.000") + chao + "\n    " + arq + "\n";
        }
        foreach (var kv in grupos) foreach (var go in kv.Value) Object.DestroyImmediate(go);
      }
      RenderTexture.active = null; cam.targetTexture = null;
      // vazamento: superfícies de cima (raio de cima para baixo, TODAS as batidas) perto das lâmpadas da área do bairro;
      // "coberta" = há algo entre a lâmpada e o ponto (telhado, laje, toldo, parede). Soma da iluminância que chega nelas.
      var quem = new Dictionary<string,int>(); if (true) foreach (var g in cfgs) {
        double livre = 0, coberto = 0, fechado = 0; int ptsFech = 0, ptsCob = 0, ptsCobForte = 0, ptsLivre = 0; int nl = 0;
        foreach (var lp in lamps) {
          if (lp.p.x < -140f || lp.p.x > 40f || lp.p.z < 140f || lp.p.z > 320f) continue; nl++;
          float r = Alcance(g, lp.h);
          for (float x = -r; x <= r; x += 1f) for (float z = -r; z <= r; z += 1f) {
            if (x*x + z*z > r*r) continue;
            var o = new Vector3(lp.p.x + x, lp.p.y + 30f, lp.p.z + z);
            foreach (var hit in Physics.RaycastAll(o, Vector3.down, 60f)) {
              if (hit.point.y > lp.p.y - 0.3f || hit.normal.y < 0.3f) continue;
              float e = E(g, lp, hit.point, hit.normal); if (e < 0.02f) continue;
              var ini = lp.p + Vector3.down * 0.3f; var fim = hit.point + hit.normal * 0.08f;
              bool tapado = Physics.Linecast(ini, fim, out var h2) && (h2.point - fim).sqrMagnitude > 0.04f;
              if (tapado && (h2.point - fim).magnitude < 1.0f) continue;
              if (tapado && new Vector2(h2.point.x - lp.p.x, h2.point.z - lp.p.z).magnitude < 2f) tapado = false;   // o próprio poste/braço (sombra fina, não é vazamento)
              if (tapado && System.Text.RegularExpressions.Regex.IsMatch(h2.collider.name, "Asfalto|Canteiro|Chao|Calcada|Piso|Patamar|Escadaria|COL")) continue;   // chão em camadas (não se vê o de baixo)   // superfície embaixo de outra colada (terreno sob o asfalto): invisível
              if (tapado) {
                int bate = 0; var c0 = fim + Vector3.up * 1.0f;
                for (int a = 0; a < 8; a++) { var dh = Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward; if (Physics.Raycast(c0, dh, 8f)) bate++; }
                { var tr = h2.collider.transform; string nm = tr.name; var rr = tr; while (rr.parent != null) rr = rr.parent; nm = rr.name + "/" + tr.name; nm = System.Text.RegularExpressions.Regex.Replace(nm, @"[0-9_]+", "#"); if (bate < 8 && e > 0.15f) { quem.TryGetValue(nm, out int q); quem[nm] = q + 1; } }
                if (bate == 8) { fechado += e; ptsFech++; } else { coberto += e; ptsCob++; if (e > 0.15f) ptsCobForte++; }
              } else { livre += e; ptsLivre++; }
            }
          }
        }
        s += "\nvazamento " + g.nome + " (" + nl + " lampadas da Rua Reelo/praça, 1 m²/ponto): luz em superfície descoberta=" + livre.ToString("0") + " em " + ptsLivre + " m² ; dentro de casa fechada (não se vê)=" + fechado.ToString("0") + " em " + ptsFech + " m² ; COBERTA mas à vista (toldo, varanda, atrás de muro)=" + coberto.ToString("0") + " em " + ptsCob + " m² (" + (100.0*coberto/System.Math.Max(1, livre+coberto+fechado)).ToString("0.0") + "% da luz; " + ptsCobForte + " m² com mais que a lua 0,15)\n";
      }
      s += string.Join(System.Environment.NewLine, quem.OrderByDescending(x => x.Value).Take(8).Select(x => "  tapado por " + x.Key + ": " + x.Value + " m²"));
    } finally {
      if (so != null) { so.Update(); so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = sombra0; so.ApplyModifiedPropertiesWithoutUndo(); ShaderUtil.allowAsyncCompilation = async0; s += "URP restaurado: sombra adicional=" + urp.supportsAdditionalLightShadows + System.Environment.NewLine; }
      foreach (var go in objs) if (go) Object.DestroyImmediate(go);
      foreach (var mc in mainCams) if (mc) mc.enabled = true;
      sol.transform.rotation = solRot; sol.color = solCor; sol.intensity = solI; sol.shadowStrength = solSS;
      RenderSettings.skybox = sky0; RenderSettings.ambientSkyColor = aS; RenderSettings.ambientEquatorColor = aE; RenderSettings.ambientGroundColor = aG;
      RenderSettings.ambientProbe = probe0; RenderSettings.reflectionIntensity = refl0; RenderSettings.fogColor = fog0;
      foreach (var o in temp) if (o != null) Object.DestroyImmediate(o);
    }
    return s;
  }
}
