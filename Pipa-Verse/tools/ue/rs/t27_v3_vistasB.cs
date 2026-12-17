using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Collections.Generic; using System.Linq;
// T27 v3 (21/10): MEDIÇÃO + FOTOS em MODO DE EDIÇÃO com o CicloDiaNoite COMPILADO do jogo (chamado por reflexão: AcharPostes + PassoPostes,
// o mesmo código que o Update roda). Noite de 22h igual ao CicloDiaNoite. NÃO salva a cena; tudo temporário é apagado no fim.
//  A) fotos antes/depois (antes = o código original dos postes, linhas 28-30 e 241-281 do backup, reproduzido igual: 32 pontuais
//     3,2 / 15 m nas 32 lâmpadas mais perto até 90 m), brilho no chão, saturação, custo de render (sem postes / antes / depois sem
//     sombra / depois com sombra nas 4 mais perto), luzes por pixel.
//  B) transições: giro de 360° em 2 s, carro a 90 km/h, teleporte: maior salto de iluminação num ponto do chão entre 2 quadros.
//  C) vazamento para dentro dos interiores que ficam no mapa (com e sem a sombra).
//  D) cidade inteira: em pontos espalhados por todas as lâmpadas, as 3 lâmpadas mais perto acendem com força total?
//  E) CPU do PassoPostes.
public static class Script {
  const string PARTE = "v:bairro_extremo_leste;v:bairro_extremo_leste_alto;v:bairro_sul;v:bairro_sul_alto;v:bairro_oeste;v:bairro_oeste_alto;"; const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T27_postes_luz/fotos3/medir_vistasB.txt";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T27_postes_luz/fotos3/";
  static System.Type T; static object comp; static System.Reflection.MethodInfo mPasso; static float relogio = 1000f;
  const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
  static float L(Color c) => 0.2126f*c.r + 0.7152f*c.g + 0.0722f*c.b;
  static void Passo(Vector3 c, Vector3 fw, float dt) { relogio += dt; mPasso.Invoke(comp, new object[]{ c, fw, relogio, dt }); }
  static void Simular(Vector3 c, Vector3 fw, float seg) { for (float t = 0; t < seg; t += 1f/60f) Passo(c, fw, 1f/60f); }
  // iluminância do URP (Forward+, sem sombra) num ponto P de normal n
  static float E(Light l, Vector3 P, Vector3 n) {
    if (l == null || !l.enabled || l.intensity <= 0f) return 0f;
    var v = l.transform.position - P; float d2 = v.sqrMagnitude; float r = l.range; if (d2 > r*r) return 0f;
    var dir = v / Mathf.Sqrt(d2); float f = Mathf.Clamp01(1f - (d2*d2)/(r*r*r*r)); f *= f; float spot = 1f;
    if (l.type == LightType.Spot) { float co = Mathf.Cos(l.spotAngle*0.5f*Mathf.Deg2Rad), ci = Mathf.Cos(l.innerSpotAngle*0.5f*Mathf.Deg2Rad); float ca = Vector3.Dot(-dir, l.transform.forward); spot = Mathf.Clamp01((ca - co) / Mathf.Max(0.001f, ci - co)); spot *= spot; }
    return l.intensity * f * spot * Mathf.Max(0f, Vector3.Dot(n, dir)) / Mathf.Max(d2, 0.0001f);
  }
  static SerializedObject soUrp; static bool sombraOrig;
  static void SombraUrp(bool on) { soUrp.Update(); var p = soUrp.FindProperty("m_AdditionalLightShadowsSupported"); if (p.boolValue != on) { p.boolValue = on; soUrp.ApplyModifiedPropertiesWithoutUndo(); } }

  public static string Run() {
    string s = ""; System.IO.Directory.CreateDirectory(PASTA); System.IO.File.WriteAllText(LOG, "");
    var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Assembly-CSharp");
    T = asm.GetType("PipaVerse.CicloDiaNoite");
    mPasso = T.GetMethod("PassoPostes", BF); if (mPasso == null) return "ERRO: PassoPostes não existe (código novo não compilou?)";
    var sol = RenderSettings.sun; if (sol == null) sol = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(x => x.type == LightType.Directional);
    var solRot = sol.transform.rotation; var solCor = sol.color; var solI = sol.intensity; var solSS = sol.shadowStrength;
    var sky0 = RenderSettings.skybox; var aS = RenderSettings.ambientSkyColor; var aE = RenderSettings.ambientEquatorColor; var aG = RenderSettings.ambientGroundColor;
    var probe0 = RenderSettings.ambientProbe; var refl0 = RenderSettings.reflectionIntensity; var fog0 = RenderSettings.fogColor;
    var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; soUrp = new SerializedObject(urp); sombraOrig = soUrp.FindProperty("m_AdditionalLightShadowsSupported").boolValue;
    bool async0 = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false;
    s += "URP " + urp.name + ":  sombra adicional (asset)=" + sombraOrig + " atlas=" + urp.additionalLightsShadowmapResolution + "\n";
    var temp = new List<Object>(); var mainCams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(x => x.enabled).ToList();
    GameObject ago = null;
    try {
      // ---------- noite de 22h (mesmos valores do CicloDiaNoite.Noturno)
      float fh = (22f - 18f) / 12f; float elev = Mathf.Sin(fh*Mathf.PI) * 38f; float yaw = solRot.eulerAngles.y + (fh - 0.5f) * 150f;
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
      var cam = cgo.AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = 0.2f; cam.farClipPlane = 900; cam.allowHDR = true; cam.aspect = 16f/9f;
      var ud = cgo.AddComponent<UniversalAdditionalCameraData>(); ud.renderPostProcessing = true; ud.antialiasing = AntialiasingMode.FastApproximateAntialiasing; ud.renderShadows = true;
      foreach (var mc in mainCams) mc.enabled = false;

      // ---------- componente real
      ago = new GameObject("t27_ciclo_tmp"); ago.hideFlags = HideFlags.HideAndDontSave;
      comp = ago.AddComponent(T);
      T.GetMethod("AcharPostes", BF).Invoke(comp, null);
      T.GetProperty("Noite").GetSetMethod(true).Invoke(null, new object[]{ 1f });
      var luzes = (List<Light>)T.GetField("luzes", BF).GetValue(comp);
      var lampadas = (List<Vector3>)T.GetField("lampadas", BF).GetValue(comp);
      var alturas = (List<float>)T.GetField("alturaLampada", BF).GetValue(comp);
      var led = (List<bool>)T.GetField("lampadaLed", BF).GetValue(comp);
      var brilhos = (List<GameObject>)T.GetField("brilhos", BF).GetValue(comp);
      var luzDaLampada = (List<int>)T.GetField("luzDaLampada", BF).GetValue(comp);
      var luzSombra = (List<float>)T.GetField("luzSombra", BF).GetValue(comp);
      var mForca = T.GetMethod("ForcaBase", BF);
      foreach (var t in ago.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
      s += "lampadas=" + lampadas.Count + " (LED=" + led.Count(x=>x) + ", sodio=" + led.Count(x=>!x) + ") luzes=" + luzes.Count + "\n";

      // ---------- "antes": o código original reproduzido igual
      var antesPai = new GameObject("t27_antes"); antesPai.hideFlags = HideFlags.HideAndDontSave; temp.Add(antesPai);
      var corAntes = new Color(1f, 0.78f, 0.48f);
      var matA = new Material(Shader.Find("Universal Render Pipeline/Unlit")); matA.SetColor("_BaseColor", corAntes * 4.5f); temp.Add(matA);
      var prim = GameObject.CreatePrimitive(PrimitiveType.Sphere); var malha = prim.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(prim);
      foreach (var p in lampadas) { var b = new GameObject("a", typeof(MeshFilter), typeof(MeshRenderer)); b.hideFlags = HideFlags.HideAndDontSave; b.transform.SetParent(antesPai.transform); b.transform.position = p; b.transform.localScale = Vector3.one*0.32f; b.GetComponent<MeshFilter>().sharedMesh = malha; var mr = b.GetComponent<MeshRenderer>(); mr.sharedMaterial = matA; mr.shadowCastingMode = ShadowCastingMode.Off; }
      var luzesA = new List<Light>();
      for (int i = 0; i < 32; i++) { var g = new GameObject("a_luz"); g.hideFlags = HideFlags.HideAndDontSave; g.transform.SetParent(antesPai.transform); var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = 15f; l.color = corAntes; l.shadows = LightShadows.None; l.intensity = 3.2f; luzesA.Add(l); }
      void PosAntes(Vector3 c) { var o = Enumerable.Range(0, lampadas.Count).OrderBy(i => (lampadas[i]-c).sqrMagnitude).ToList(); for (int i = 0; i < 32; i++) { bool tem = i < o.Count && (lampadas[o[i]]-c).sqrMagnitude < 90f*90f; luzesA[i].enabled = tem; if (tem) luzesA[i].transform.position = lampadas[o[i]] + Vector3.down*0.25f; } }
      void Modo(string m) {   // sem / antes / depois
        antesPai.SetActive(m == "antes");
        foreach (var b in brilhos) b.SetActive(m == "depois");
        foreach (var l in luzes) l.gameObject.SetActive(m == "depois");
      }

      // ---------- A) vistas
      const int W = 1920, H = 1080;
      var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); temp.Add(rt); var tx = new Texture2D(W, H, TextureFormat.RGB24, false); temp.Add(tx);
      cam.targetTexture = rt; RenderTexture.active = rt;
      var vistas = new List<(string, Vector3, Vector3)> {
        ("rua_RE_olho", new Vector3(-80f, 1.7f, 186f), new Vector3(-20f, 1.2f, 186f)),
        ("rua_RE_alto", new Vector3(-75f, 16f, 168f), new Vector3(-40f, 0f, 188f)),
        ("centro", new Vector3(240f, 1.8f, 440f), new Vector3(290f, 1.5f, 440f)),
        ("praca", new Vector3(-9f, 30f, 255f), new Vector3(-9f, 0f, 282f)),
        ("praca_olho", new Vector3(-9f, 1.7f, 262f), new Vector3(-9f, 1.5f, 300f)) };
      // outros bairros (a cidade inteira): na lâmpada mais perto de cada ponto, olhando ao longo da rua (para a lâmpada vizinha)
      foreach (var (nm, alvoB) in new[]{ ("bairro_leste", new Vector3(600f,0f,200f)), ("bairro_extremo_leste", new Vector3(900f,0f,450f)), ("bairro_sul", new Vector3(150f,0f,-100f)), ("bairro_oeste", new Vector3(-180f,0f,350f)) }) {
        int i0 = Enumerable.Range(0, lampadas.Count).OrderBy(i => Vector3.SqrMagnitude(new Vector3(lampadas[i].x - alvoB.x, 0, lampadas[i].z - alvoB.z))).First();
        int i1 = Enumerable.Range(0, lampadas.Count).Where(i => { var d = lampadas[i] - lampadas[i0]; d.y = 0; return d.magnitude > 15f && d.magnitude < 45f; }).OrderBy(i => (lampadas[i] - lampadas[i0]).sqrMagnitude).FirstOrDefault();
        var chao0 = lampadas[i0] - Vector3.up * alturas[i0]; var dirR = lampadas[i1] - lampadas[i0]; dirR.y = 0; dirR.Normalize();
        var lado = Vector3.Cross(Vector3.up, dirR);
        var pc0 = chao0 - dirR * 12f + lado * 3f + Vector3.up * 1.7f;
        vistas.Add((nm, pc0, pc0 + dirR * 40f - Vector3.up * 0.4f));
        vistas.Add((nm + "_alto", chao0 - dirR * 15f - lado * 12f + Vector3.up * 18f, chao0 + dirR * 18f));
      }
      var custo = new Dictionary<string, List<double>> { {"sem", new List<double>()}, {"antes", new List<double>()}, {"depois_sem_sombra", new List<double>()}, {"depois_4_sombras", new List<double>()} };
      double Lote(int n) { var sw = System.Diagnostics.Stopwatch.StartNew(); for (int q = 0; q < n; q++) cam.Render(); tx.ReadPixels(new Rect(0,0,8,8),0,0); tx.Apply(false); sw.Stop(); return sw.Elapsed.TotalMilliseconds / n; }
      foreach (var (nome, pos, alvo) in vistas) { if (!PARTE.Contains("v:" + nome + ";")) continue;
        cgo.transform.position = pos; cgo.transform.LookAt(alvo); var fw = cgo.transform.forward;
        PosAntes(pos); Modo("depois"); Simular(pos, fw, 2f);
        var acesas = luzes.Where(l => l.enabled && l.intensity > 0.01f).ToList();
        int sombras = luzes.Count(l => l.enabled && l.shadows != LightShadows.None);
        // tempos intercalados (5 rodadas x 8 quadros; a 1ª rodada só aquece)
        var tv = new Dictionary<string, List<double>>(); foreach (var key in custo.Keys) tv[key] = new List<double>();
        for (int rep = 0; rep < 4; rep++) {
          SombraUrp(false);
          Modo("sem"); cam.Render(); double a = Lote(6); Modo("antes"); cam.Render(); double b = Lote(6); Modo("depois"); cam.Render(); double c2 = Lote(6);
          SombraUrp(true); cam.Render(); cam.Render(); double d = Lote(6);
          if (rep > 0) { tv["sem"].Add(a); tv["antes"].Add(b); tv["depois_sem_sombra"].Add(c2); tv["depois_4_sombras"].Add(d); }
        }
        double Med(List<double> z) { var o = z.OrderBy(q=>q).ToList(); return o[o.Count/2]; }
        foreach (var key in tv.Keys) custo[key].Add(Med(tv[key]));
        s += "\n[" + nome + "] luzes acesas=" + acesas.Count + " (spot " + acesas.Count(l=>l.type==LightType.Spot) + ", point " + acesas.Count(l=>l.type==LightType.Point) + ") com sombra=" + sombras + " força " + acesas.Min(l=>l.intensity).ToString("0") + ".." + acesas.Max(l=>l.intensity).ToString("0") + " alcance max " + acesas.Max(l=>l.range).ToString("0.0") + " m\n";
        s += "  render 1920x1080 (ms, mediana de 3x6): " + string.Join("  ", tv.Keys.Select(q => q + "=" + Med(tv[q]).ToString("0.00"))) + "\n";
        // fotos + medidas: antes, depois sem sombra, depois com sombra (= o que fica no jogo)
        foreach (var (rot, m, somb) in new[]{ ("antes", "antes", false), ("depois_sem_sombra", "depois", false), ("depois", "depois", true) }) {
          SombraUrp(somb); Modo(m); cam.Render(); cam.Render(); tx.ReadPixels(new Rect(0,0,W,H),0,0); tx.Apply();
          var arq = PASTA + rot + "_" + nome + ".png"; System.IO.File.WriteAllBytes(arq, tx.EncodeToPNG());
          var px = tx.GetPixels(); double soma = 0, sat = 0; foreach (var c in px) { soma += L(c); Color.RGBToHSV(c, out _, out float sa, out float va); sat += sa*va; }
          // chão embaixo das 4 lâmpadas visíveis mais perto e no meio entre a 1ª e a 2ª
          string chao = ""; var vis = new List<Vector3>(); int nm = 0;
          foreach (var i in Enumerable.Range(0, lampadas.Count).OrderBy(i => (lampadas[i]-pos).sqrMagnitude)) {
            if (nm >= 4 || (lampadas[i]-pos).sqrMagnitude > 70f*70f) break;
            if (!Physics.Raycast(lampadas[i] + Vector3.down*0.6f, Vector3.down, out var hit, 30f)) continue;
            var sp = cam.WorldToScreenPoint(hit.point + Vector3.up*0.05f); if (sp.z < 1 || sp.x < 3 || sp.y < 3 || sp.x > W-4 || sp.y > H-4) continue;
            if (Physics.Linecast(pos, hit.point + Vector3.up*0.3f)) continue;
            float lm = 0; for (int dx=-2;dx<=2;dx++) for (int dy=-2;dy<=2;dy++) lm += L(tx.GetPixel((int)sp.x+dx,(int)sp.y+dy)); lm/=25f;
            chao += " sob" + nm + "=" + lm.ToString("0.00"); vis.Add(hit.point); nm++; }
          if (vis.Count >= 2) { var mp = (vis[0]+vis[1])*0.5f; if (Physics.Raycast(mp + Vector3.up*3f, Vector3.down, out var hm, 10f)) { var sp = cam.WorldToScreenPoint(hm.point); if (sp.z > 1 && sp.x > 3 && sp.y > 3 && sp.x < W-4 && sp.y < H-4) { float lm = 0; for (int dx=-2;dx<=2;dx++) for (int dy=-2;dy<=2;dy++) lm += L(tx.GetPixel((int)sp.x+dx,(int)sp.y+dy)); chao += " meio=" + (lm/25f).ToString("0.00"); } } }
          s += "  " + rot + ": brilho medio=" + (soma/px.Length).ToString("0.000") + " saturacao*valor=" + (sat/px.Length).ToString("0.000") + chao + "  -> " + arq + "\n";
        }
        // luzes de poste por pixel (Forward+ avalia as luzes cujo volume contém o ponto)
        int amostras = 0, maxPx = 0; long somaPx = 0;
        for (int yy = 5; yy < H; yy += 12) for (int xx = 5; xx < W; xx += 12) {
          if (!Physics.Raycast(cam.ScreenPointToRay(new Vector3(xx, yy, 0)), out var hp, 900f)) continue; amostras++;
          int nPx = 0; foreach (var l in acesas) if ((l.transform.position - hp.point).sqrMagnitude < l.range*l.range) nPx++;
          somaPx += nPx; if (nPx > maxPx) maxPx = nPx; }
        s += "  luzes de poste por pixel: media=" + (amostras > 0 ? (double)somaPx/amostras : 0).ToString("0.00") + " max=" + maxPx + "\n";
      }
      if (custo["sem"].Count > 0) s += "\nCUSTO médio das vistas (ms por quadro 1920x1080, editor): " + string.Join("  ", custo.Keys.Select(q => q + "=" + custo[q].Average().ToString("0.00"))) + "\n";
      System.IO.File.AppendAllText(LOG, s); s = "";
      SombraUrp(sombraOrig);

      // ---------- B) transições (iluminação de cada ponto do chão quadro a quadro, 60 fps)
      if (PARTE.Contains("B")) {
      Modo("depois");
      string Transicao(string nome, System.Func<int, (Vector3, Vector3)> caminho, int quadros) {
        var (p0, _) = caminho(0); var pts = new List<(Vector3 p, Vector3 n)>();
        var (p1, _) = caminho(quadros - 1);
        var mnB = Vector3.Min(p0, p1) - new Vector3(70, 0, 70); var mxB = Vector3.Max(p0, p1) + new Vector3(70, 0, 70);
        for (float x = mnB.x; x <= mxB.x; x += 2f) for (float z = mnB.z; z <= mxB.z; z += 2f)
          if (Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out var h, 120f) && h.normal.y > 0.5f) pts.Add((h.point, h.normal));
        var antesE = new float[pts.Count]; var tem = new bool[pts.Count];
        float maxD = 0f; int saltos = 0; double somaD = 0; long nD = 0; var lista = new List<float>(); string ondeMax = "";
        float tg = Mathf.Tan(30f*Mathf.Deg2Rad);
        for (int f = 0; f < quadros; f++) {
          var (c, fw) = caminho(f); Passo(c, fw, 1f/60f);
          var acesas = luzes.Where(l => l.enabled && l.intensity > 0f).ToList();
          var rot = Quaternion.LookRotation(fw); var inv = Quaternion.Inverse(rot);
          for (int j = 0; j < pts.Count; j++) {
            var lp = inv * (pts[j].p - c); bool v = lp.z > 0.5f && lp.z < 70f && Mathf.Abs(lp.y) < lp.z*tg && Mathf.Abs(lp.x) < lp.z*tg*16f/9f;
            float e = 0f; if (v) foreach (var l in acesas) e += E(l, pts[j].p, pts[j].n);
            if (v && tem[j]) { float d = Mathf.Abs(e - antesE[j]); lista.Add(d); somaD += d; nD++; if (d > maxD) { maxD = d; ondeMax = "quadro " + f + " ponto " + pts[j].p.ToString("0") + " E " + antesE[j].ToString("0.000") + "->" + e.ToString("0.000"); } if (d > 0.05f) saltos++; }
            antesE[j] = e; tem[j] = v;
          }
        }
        lista.Sort(); float p999 = lista.Count > 0 ? lista[(int)(lista.Count*0.999)] : 0;
        return "[" + nome + "] " + quadros + " quadros, " + pts.Count + " pontos do chão: maior salto entre 2 quadros=" + maxD.ToString("0.000") + " (" + ondeMax + ") p99,9=" + p999.ToString("0.0000") + " saltos>0,05=" + saltos + " (o chão sob o poste recebe ≈1,1)\n";
      }
      // giro: parado na Rua Reelo girando 360° em 2 s
      var pg = new Vector3(-50f, 1.7f, 186f); Simular(pg, Vector3.right, 2f);
      s += "\nTRANSIÇÕES\n" + Transicao("giro 180°/s", f => (pg, Quaternion.Euler(0f, 90f + f * 3f, 0f) * Vector3.forward), 120);
      // carro a 90 km/h pela avenida
      var pc = new Vector3(-140f, 1.5f, 186f); Simular(pc, Vector3.right, 2f);
      s += Transicao("carro 25 m/s", f => (pc + Vector3.right * (25f * f / 60f), Vector3.right), 360);
      // giro rápido (câmera do mouse) 540°/s
      Simular(pg, Vector3.right, 2f);
      s += Transicao("giro 540°/s", f => (pg, Quaternion.Euler(0f, 90f + f * 9f, 0f) * Vector3.forward), 80);
      // teleporte para o Centro (as luzes do lugar novo acendem em 0,6 s)
      var pt = new Vector3(240f, 1.8f, 440f);
      s += Transicao("teleporte Rua Reelo -> Centro", f => (f < 2 ? pg : pt, Vector3.right), 60);

      System.IO.File.AppendAllText(LOG, s); s = ""; }
      // ---------- C) vazamento nos interiores que ficam no mapa (a luz atravessa o teto sem sombra?)
      if (PARTE.Contains("C")) {
      s += "\nVAZAMENTO NOS INTERIORES\n";
      foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
        if (!t.name.StartsWith("Interior_")) continue;
        bool ativo0 = t.gameObject.activeSelf; t.gameObject.SetActive(true);
        var rs = t.GetComponentsInChildren<Renderer>(true); var cs = t.GetComponentsInChildren<Collider>(true); if (rs.Length + cs.Length == 0) { t.gameObject.SetActive(ativo0); continue; }
        Bounds b = rs.Length > 0 ? rs[0].bounds : cs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds); foreach (var x in cs) b.Encapsulate(x.bounds);
        if (!lampadas.Any(p => (new Vector3(Mathf.Clamp(p.x,b.min.x,b.max.x), Mathf.Clamp(p.y,b.min.y,b.max.y), Mathf.Clamp(p.z,b.min.z,b.max.z)) - p).magnitude < 20f)) { s += t.name + " (" + b.center.ToString("0") + "): nenhuma lâmpada a menos de 20 m — sem vazamento possível\n"; t.gameObject.SetActive(ativo0); continue; }
        // pontos do piso dentro da sala
        var piso = new List<(Vector3, Vector3)>();
        for (float x = b.min.x + 0.5f; x < b.max.x; x += 0.75f) for (float z = b.min.z + 0.5f; z < b.max.z; z += 0.75f)
          if (Physics.Raycast(new Vector3(x, b.min.y + 2.2f, z), Vector3.down, out var h, 3f) && h.normal.y > 0.7f && Physics.Raycast(h.point + Vector3.up * 0.1f, Vector3.up, 6f)) piso.Add((h.point, h.normal));   // piso coberto (dentro)
        var cIn = b.center; cIn.y = b.min.y + 1.6f;
        Simular(cIn, Vector3.forward, 2f);
        float semS = 0, comS = 0, livre = 0; int nPts = 0;
        foreach (var (p, n) in piso) {
          float a = 0, c3 = 0, lv = 0;
          foreach (var l in luzes) { float e = E(l, p, n); if (e < 0.01f) continue;
            bool tap = Physics.Linecast(l.transform.position + Vector3.down * 0.2f, p + n * 0.05f);
            if (!tap) { lv += e; continue; }   // luz que entra por porta/vitrine aberta: é luz de verdade
            a += e; int k2 = luzes.IndexOf(l); if (l.shadows == LightShadows.None || luzSombra[k2] < 0.99f) c3 += e; }
          semS = Mathf.Max(semS, a); comS = Mathf.Max(comS, c3); livre = Mathf.Max(livre, lv); nPts++;
        }
        s += t.name + " centro=" + b.center.ToString("0") + " pontos do piso=" + nPts + ": luz de poste que ATRAVESSA teto/parede — sem sombra máx=" + semS.ToString("0.000") + " ; com a sombra nas 4 mais perto máx=" + comS.ToString("0.000") + " ; luz que entra pela abertura (real) máx=" + livre.ToString("0.000") + " | sombras ativas=" + luzes.Count(l => l.enabled && l.shadows != LightShadows.None) + "\n";
        // foto de dentro (com e sem sombra)
        if (semS > 0.02f && nPts > 0) foreach (var somb in new[]{ false, true }) {
          SombraUrp(somb); cgo.transform.position = cIn; cgo.transform.rotation = Quaternion.LookRotation(new Vector3(b.extents.x, -1.2f, b.extents.z).normalized);
          cam.Render(); cam.Render(); tx.ReadPixels(new Rect(0,0,W,H),0,0); tx.Apply(); var arq = PASTA + "interior_" + t.name + (somb ? "_com_sombra" : "_sem_sombra") + ".png"; System.IO.File.WriteAllBytes(arq, tx.EncodeToPNG()); s += "  foto " + arq + "\n"; }
        SombraUrp(sombraOrig);
        t.gameObject.SetActive(ativo0);
      }

      System.IO.File.AppendAllText(LOG, s); s = ""; }
      // ---------- D) cidade inteira
      if (PARTE.Contains("D")) {
      int pontos = 0, ok = 0; string falhas = "";
      for (int i = 0; i < lampadas.Count; i += 9) {
        var c = new Vector3(lampadas[i].x + 3f, lampadas[i].y - alturas[i] + 1.7f, lampadas[i].z + 3f); var fw = Quaternion.Euler(0f, (i * 47) % 360, 0f) * Vector3.forward;
        Simular(c, fw, 1.2f); pontos++;
        var perto = Enumerable.Range(0, lampadas.Count).Where(q => (lampadas[q] - c).sqrMagnitude < 25f*25f).OrderBy(q => (lampadas[q]-c).sqrMagnitude).Take(3).ToList();
        bool todas = perto.All(q => { int kk = luzDaLampada.IndexOf(q); return kk >= 0 && luzes[kk].enabled && luzes[kk].intensity >= 0.97f * (float)mForca.Invoke(comp, new object[]{ q }); });
        if (todas) ok++; else if (falhas.Length < 400) falhas += " " + c.ToString("0");
      }
      s += "\nCIDADE INTEIRA: " + pontos + " pontos espalhados por todas as " + lampadas.Count + " lâmpadas (1 a cada 9), câmera virada para um lado qualquer: as 3 lâmpadas mais perto (≤25 m) acesas com força total em " + ok + "/" + pontos + (falhas.Length > 0 ? " falhas:" + falhas : "") + "\n";

      System.IO.File.AppendAllText(LOG, s); s = ""; }
      // ---------- E) CPU do PassoPostes
      if (PARTE.Contains("E")) {
      var swc = new System.Diagnostics.Stopwatch(); double maxMs = 0; int nq = 600;
      for (int f = 0; f < nq; f++) { var c = new Vector3(-140f + f * 0.4f, 1.7f, 186f); var t0 = System.Diagnostics.Stopwatch.GetTimestamp(); Passo(c, Vector3.right, 1f/60f); var ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; swc.Elapsed.ToString(); if (ms > maxMs) maxMs = ms; }
      swc.Start(); for (int f = 0; f < nq; f++) Passo(new Vector3(-140f + f * 0.4f, 1.7f, 186f), Vector3.right, 1f/60f); swc.Stop();
      s += "CPU PassoPostes (com reflexão, editor): média=" + (swc.Elapsed.TotalMilliseconds / nq).ToString("0.000") + " ms/quadro, pior quadro (com a escolha das lâmpadas)=" + maxMs.ToString("0.000") + " ms\n";
      System.IO.File.AppendAllText(LOG, s); s = ""; }
    } finally {
      SombraUrp(sombraOrig); ShaderUtil.allowAsyncCompilation = async0;
      if (ago != null) Object.DestroyImmediate(ago);
      foreach (var mc in mainCams) if (mc) mc.enabled = true;
      sol.transform.rotation = solRot; sol.color = solCor; sol.intensity = solI; sol.shadowStrength = solSS;
      RenderSettings.skybox = sky0; RenderSettings.ambientSkyColor = aS; RenderSettings.ambientEquatorColor = aE; RenderSettings.ambientGroundColor = aG;
      RenderSettings.ambientProbe = probe0; RenderSettings.reflectionIntensity = refl0; RenderSettings.fogColor = fog0;
      RenderTexture.active = null;
      foreach (var o in temp) if (o != null) Object.DestroyImmediate(o);
      s += "restaurado: URP sombra adicional=" + urp.supportsAdditionalLightShadows + "\n"; System.IO.File.AppendAllText(LOG, s);
    }
    return s;
  }
  static readonly (string, Vector3, Vector3)[] EXTRA = new (string, Vector3, Vector3)[] { /*@EXTRA@*/ };
}
