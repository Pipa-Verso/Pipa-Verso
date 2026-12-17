using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Collections.Generic; using System.Linq;
// ITEM 8 (29/10/2026, Eduardo: "noite muito escura, aumentar a luz dos postes para o chão embaixo ficar claro").
// MEDIÇÃO + FOTOS em MODO DE EDIÇÃO com o CicloDiaNoite COMPILADO (reflexão: AcharPostes + Noturno + PassoPostes, o mesmo código do
// Update). NÃO salva a cena; câmera/volume/componente temporários (HideAndDontSave) apagados no fim. ARG = "tag;F;A;P":
//   tag = prefixo das fotos; F = multiplica a força das luzes dos postes; A = multiplica a luz ambiente da noite; P = soma no postExposure
//   (F=1 A=1 P=0 = exatamente o que o código compilado faz). Hora 03:20 (a do print do Eduardo).
public static class Script {
  const string ARG = "@ARG@";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/item08_luz_postes/fotos/";
  const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
  static float Lum(Color c) => 0.2126f*c.r + 0.7152f*c.g + 0.0722f*c.b;
  static float E(Light l, Vector3 P, Vector3 n) {
    if (l == null || !l.enabled || l.intensity <= 0f) return 0f;
    var v = l.transform.position - P; float d2 = v.sqrMagnitude; float r = l.range; if (d2 > r*r) return 0f;
    var dir = v / Mathf.Sqrt(d2); float f = Mathf.Clamp01(1f - (d2*d2)/(r*r*r*r)); f *= f; float spot = 1f;
    if (l.type == LightType.Spot) { float co = Mathf.Cos(l.spotAngle*0.5f*Mathf.Deg2Rad), ci = Mathf.Cos(l.innerSpotAngle*0.5f*Mathf.Deg2Rad); float ca = Vector3.Dot(-dir, l.transform.forward); spot = Mathf.Clamp01((ca - co) / Mathf.Max(0.001f, ci - co)); spot *= spot; }
    return l.intensity * f * spot * Mathf.Max(0f, Vector3.Dot(n, dir)) / Mathf.Max(d2, 0.0001f);
  }
  public static string Run() {
    if (Application.isPlaying) return "ERRO: em Play";
    var a = ARG.Split(';'); string tag = a[0]; float F = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), A = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), P = float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture);
    System.IO.Directory.CreateDirectory(PASTA);
    string s = "[" + tag + "] F=" + F + " A=" + A + " P=" + P + "\n";
    var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(x => x.GetName().Name == "Assembly-CSharp");
    var T = asm.GetType("PipaVerse.CicloDiaNoite");
    var sol = RenderSettings.sun; if (sol == null) sol = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(x => x.type == LightType.Directional);
    var solRot = sol.transform.rotation; var solCor = sol.color; var solI = sol.intensity; var solSS = sol.shadowStrength;
    var sky0 = RenderSettings.skybox; var aS = RenderSettings.ambientSkyColor; var aE = RenderSettings.ambientEquatorColor; var aG = RenderSettings.ambientGroundColor;
    var probe0 = RenderSettings.ambientProbe; var refl0 = RenderSettings.reflectionIntensity; var fog0 = RenderSettings.fogColor;
    bool async0 = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false;
    var temp = new List<Object>(); var mainCams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(x => x.enabled).ToList();
    GameObject ago = null;
    try {
      float pe0 = 0, wt0 = 0;
      foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) { if (!v.isGlobal || v.sharedProfile == null) continue; if (v.sharedProfile.TryGet(out ColorAdjustments ca)) pe0 = ca.postExposure.value; if (v.sharedProfile.TryGet(out WhiteBalance wb)) wt0 = wb.temperature.value; break; }
      ago = new GameObject("i08_ciclo_tmp"); ago.hideFlags = HideFlags.HideAndDontSave;
      var comp = ago.AddComponent(T);
      // valores de dia que o Start guardaria
      T.GetField("ceuExpo0", BF).SetValue(comp, sky0 != null && sky0.HasProperty("_Exposure") ? sky0.GetFloat("_Exposure") : 1f);
      T.GetField("reflexo0", BF).SetValue(comp, refl0); T.GetField("posExpo0", BF).SetValue(comp, pe0); T.GetField("temperatura0", BF).SetValue(comp, wt0);
      var est = T.GetMethod("Noturno", BF).Invoke(comp, null); var ET = est.GetType();
      T2 G<T2>(string n) => (T2)ET.GetField(n).GetValue(est);
      Color amb = G<Color>("amb"), ceuT = G<Color>("ceu"), solC = G<Color>("sol"), nev = G<Color>("nevoa"); float fAmb = G<float>("forcaAmb"), fSol = G<float>("forcaSol"), expo = G<float>("exposicao"), refl = G<float>("reflexo"), posE = G<float>("posExpo"), temp2 = G<float>("temperatura");
      s += "Noturno(): forcaAmb=" + fAmb + " amb=" + amb + " lua=" + fSol + " posExpo=" + posE + " (dia " + pe0 + ")\n";
      // hora 03:20: lua no caminho de 18h→6h
      float h = 3.333f; float fh = Mathf.Repeat(h - 18f, 24f) / 12f; float elev = Mathf.Sin(fh*Mathf.PI) * 38f; float yaw = solRot.eulerAngles.y + (fh - 0.5f) * 150f;
      sol.transform.rotation = Quaternion.Euler(Mathf.Max(elev, 2f), yaw, 0f); sol.color = solC; sol.intensity = fSol * Mathf.Clamp01(elev/8f); sol.shadowStrength = 0.55f;
      if (sky0 != null) { var ceu = new Material(sky0); temp.Add(ceu); if (ceu.HasProperty("_Tint")) ceu.SetColor("_Tint", ceuT); if (ceu.HasProperty("_Exposure")) ceu.SetFloat("_Exposure", expo); RenderSettings.skybox = ceu; }
      var k = amb * fAmb * A;
      RenderSettings.ambientSkyColor = aS*k; RenderSettings.ambientEquatorColor = aE*k; RenderSettings.ambientGroundColor = aG*k; RenderSettings.reflectionIntensity = refl;
      var sh = probe0; for (int c = 0; c < 9; c++) { sh[0,c]*=k.r; sh[1,c]*=k.g; sh[2,c]*=k.b; } RenderSettings.ambientProbe = sh;
      if (RenderSettings.fogMode == FogMode.Linear) RenderSettings.fogColor = nev;
      var vgo = new GameObject("i08_vol_tmp"); vgo.hideFlags = HideFlags.HideAndDontSave; temp.Add(vgo);
      var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 1000; var prof = ScriptableObject.CreateInstance<VolumeProfile>(); temp.Add(prof); vol.sharedProfile = prof;
      var ca2 = prof.Add<ColorAdjustments>(); ca2.postExposure.Override(posE + P); var wb2 = prof.Add<WhiteBalance>(); wb2.temperature.Override(temp2);
      var cgo = new GameObject("i08_cam_tmp"); cgo.hideFlags = HideFlags.HideAndDontSave; temp.Add(cgo);
      var cam = cgo.AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = 0.2f; cam.farClipPlane = 900; cam.allowHDR = true; cam.aspect = 16f/9f;
      var ud = cgo.AddComponent<UniversalAdditionalCameraData>(); ud.renderPostProcessing = true; ud.antialiasing = AntialiasingMode.FastApproximateAntialiasing; ud.renderShadows = true;
      foreach (var mc in mainCams) mc.enabled = false;

      T.GetMethod("AcharPostes", BF).Invoke(comp, null);
      T.GetProperty("Noite").GetSetMethod(true).Invoke(null, new object[]{ 1f });
      foreach (var t in ago.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
      foreach (var g in (List<GameObject>)T.GetField("brilhos", BF).GetValue(comp)) g.SetActive(true);
      var luzes = (List<Light>)T.GetField("luzes", BF).GetValue(comp);
      var lampadas = (List<Vector3>)T.GetField("lampadas", BF).GetValue(comp);
      var alturas = (List<float>)T.GetField("alturaLampada", BF).GetValue(comp);
      var mPasso = T.GetMethod("PassoPostes", BF); float relogio = 1000f;
      void Simular(Vector3 c, Vector3 fw) { for (int q = 0; q < 150; q++) { relogio += 1f/60f; mPasso.Invoke(comp, new object[]{ c, fw, relogio, 1f/60f }); } foreach (var l in luzes) if (l.enabled) l.intensity *= F; }
      s += "lampadas=" + lampadas.Count + " luzes=" + luzes.Count + "\n";

      const int W = 1920, H = 1080;
      var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); temp.Add(rt); var tx = new Texture2D(W, H, TextureFormat.RGB24, false); temp.Add(tx);
      cam.targetTexture = rt; RenderTexture.active = rt;
      var vistas = new List<(string, Vector3, Vector3)>();
      // vistas de jogador (câmera 3ª pessoa ~2,6 m) junto a um poste perto de cada ponto, olhando ao longo da rua
      foreach (var (nm, alvoB) in new[]{ ("vila_bikes", new Vector3(-56f,0f,55f)), ("esquina_bikes", new Vector3(-91f,0f,271f)), ("rua_RE", new Vector3(-50f,0f,186f)), ("centro", new Vector3(290f,0f,440f)) }) {
        int i0 = Enumerable.Range(0, lampadas.Count).OrderBy(i => Vector3.SqrMagnitude(new Vector3(lampadas[i].x - alvoB.x, 0, lampadas[i].z - alvoB.z))).First();
        int i1 = Enumerable.Range(0, lampadas.Count).Where(i => { var d = lampadas[i] - lampadas[i0]; d.y = 0; return d.magnitude > 12f && d.magnitude < 45f; }).OrderBy(i => (lampadas[i] - lampadas[i0]).sqrMagnitude).FirstOrDefault();
        var chao0 = lampadas[i0] - Vector3.up * alturas[i0]; var dirR = lampadas[i1] - lampadas[i0]; dirR.y = 0; dirR.Normalize();
        var lado = Vector3.Cross(Vector3.up, dirR);
        var pc0 = chao0 - dirR * 10f + lado * 3f + Vector3.up * 2.6f;
        vistas.Add((nm, pc0, chao0 + dirR * 14f));
      }
      foreach (var (nome, pos, alvo) in vistas) {
        cgo.transform.position = pos; cgo.transform.LookAt(alvo); var fw = cgo.transform.forward;
        Simular(pos, fw);
        var acesas = luzes.Where(l => l.enabled && l.intensity > 0.01f).ToList();
        cam.Render(); cam.Render(); tx.ReadPixels(new Rect(0,0,W,H),0,0); tx.Apply();
        var arq = PASTA + tag + "_" + nome + ".png"; System.IO.File.WriteAllBytes(arq, tx.EncodeToPNG());
        var px = tx.GetPixels(); double soma = 0; foreach (var c in px) soma += Lum(c);
        // chão: embaixo das lâmpadas visíveis mais perto, a 4 m e no meio entre duas
        string chao = ""; var vis = new List<Vector3>(); int nmv = 0;
        float Px(Vector3 w) { var sp = cam.WorldToScreenPoint(w); if (sp.z < 1 || sp.x < 3 || sp.y < 3 || sp.x > W-4 || sp.y > H-4) return -1; float lm = 0; for (int dx=-2;dx<=2;dx++) for (int dy=-2;dy<=2;dy++) lm += Lum(tx.GetPixel((int)sp.x+dx,(int)sp.y+dy)); return lm/25f; }
        float Esum(Vector3 p, Vector3 n) { float e = 0; foreach (var l in acesas) e += E(l, p, n); return e; }
        foreach (var i in Enumerable.Range(0, lampadas.Count).OrderBy(i => (lampadas[i]-pos).sqrMagnitude)) {
          if (nmv >= 3 || (lampadas[i]-pos).sqrMagnitude > 60f*60f) break;
          var dRua = (lampadas[i] - pos); dRua.y = 0; var off = -dRua.normalized * 1.5f;   // 1,5 m para o lado da câmera (o pé do poste não tampa)
          if (!Physics.Raycast(lampadas[i] + off + Vector3.down*0.6f, Vector3.down, out var hit, 30f)) continue;
          if (Physics.Linecast(pos, hit.point + Vector3.up*0.3f)) continue;
          float v0 = Px(hit.point + Vector3.up*0.03f); if (v0 < 0) continue;
          string m4 = ""; if (Physics.Raycast(lampadas[i] + off * 4f / 1.5f + Vector3.down*0.6f, Vector3.down, out var h4, 30f)) { float v4 = Px(h4.point + Vector3.up*0.03f); if (v4 >= 0) m4 = " a4m=" + v4.ToString("0.00") + "(E " + Esum(h4.point, h4.normal).ToString("0.00") + ")"; }
          chao += "\n    sob poste " + nmv + ": pixel=" + v0.ToString("0.00") + " (E " + Esum(hit.point, hit.normal).ToString("0.00") + ", " + hit.collider.name + ")" + m4; vis.Add(hit.point); nmv++; }
        if (vis.Count >= 2) { var mp = (vis[0]+vis[1])*0.5f; if (Physics.Raycast(mp + Vector3.up*3f, Vector3.down, out var hm, 10f)) { float vm = Px(hm.point + Vector3.up*0.03f); if (vm >= 0) chao += "\n    meio entre 2 postes: pixel=" + vm.ToString("0.00") + " (E " + Esum(hm.point, hm.normal).ToString("0.00") + ")"; } }
        s += "[" + nome + "] cam=" + pos.ToString("0") + " luzes acesas=" + acesas.Count + " brilho médio da tela=" + (soma/px.Length).ToString("0.000") + chao + "\n  -> " + arq + "\n";
      }
    } finally {
      ShaderUtil.allowAsyncCompilation = async0;
      if (ago != null) Object.DestroyImmediate(ago);
      foreach (var mc in mainCams) if (mc) mc.enabled = true;
      sol.transform.rotation = solRot; sol.color = solCor; sol.intensity = solI; sol.shadowStrength = solSS;
      RenderSettings.skybox = sky0; RenderSettings.ambientSkyColor = aS; RenderSettings.ambientEquatorColor = aE; RenderSettings.ambientGroundColor = aG;
      RenderSettings.ambientProbe = probe0; RenderSettings.reflectionIntensity = refl0; RenderSettings.fogColor = fog0;
      RenderTexture.active = null;
      foreach (var o in temp) if (o != null) Object.DestroyImmediate(o);
      foreach (var g in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (g.name.StartsWith("i08_")) Object.DestroyImmediate(g);
      s += "restaurado\n";
    }
    System.IO.File.AppendAllText(PASTA + "medicoes.txt", s + "\n");
    return s;
  }
}
