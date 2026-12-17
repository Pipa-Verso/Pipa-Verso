// T09 v2 (21/10/2026): fotos em MODO DE EDIÇÃO do campão da Praça do Vento, com a câmera configurada igual à CameraPrincipal
// (pós-processamento ligado: ACES, exposição, saturação, balanço de branco) e a luz do CicloDiaNoite calculada para a hora pedida
// (mesmas fórmulas de Scripts/Mundo/CicloDiaNoite.cs: sol, céu, ambiente, névoa, exposição, temperatura). Tudo é devolvido no fim.
// Figurantes (Digo, BMX e empinadores) são só DESENHADOS para a foto (Graphics.DrawMesh), nada entra na cena.
// T09 v3: ARG = "prefixo|modo|horas_dourado(;)|vistas(,)"  modo v3 = prévia em memória Grass005+macro v3+brilho v3 (nada gravado)
// ARG = "prefixo|modo"  modo: atual = material como está; orig = textura original u_campao.png por MaterialPropertyBlock (não salva nada)
using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Collections.Generic; using System.Text; using System.Linq;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/v3/";
  struct Fig { public Mesh m; public Material[] mats; public Matrix4x4 rel; }
  static List<Fig> Pegar(Transform raiz, List<Mesh> lixo) {
    var l = new List<Fig>(); var inv = raiz.worldToLocalMatrix;
    foreach (var r in raiz.GetComponentsInChildren<Renderer>(false)) {
      if (!r.enabled) continue; Mesh m = null; Matrix4x4 w;
      if (r is SkinnedMeshRenderer s) { m = new Mesh(); s.BakeMesh(m, true); lixo.Add(m); w = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one); }
      else { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; m = mf.sharedMesh; w = r.transform.localToWorldMatrix; }
      l.Add(new Fig { m = m, mats = r.sharedMaterials, rel = inv * w });
    }
    return l;
  }
  static void Desenhar(List<Fig> f, Vector3 p, Quaternion q, Camera c) {
    var T = Matrix4x4.TRS(p, q, Vector3.one);
    foreach (var x in f) for (int s = 0; s < x.m.subMeshCount && s < x.mats.Length; s++) if (x.mats[s]) Graphics.DrawMesh(x.m, T * x.rel, x.mats[s], 0, c, s, null, ShadowCastingMode.On, true);
  }
  static float Suave(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var arg = "@ARG@".Split('|'); string pref = arg[0], modo = arg.Length > 1 ? arg[1] : "atual";
    var sb = new StringBuilder();
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); bool sujaAntes = cena.isDirty;
    var camJogo = GameObject.Find("CameraPrincipal").GetComponent<Camera>(); var dJogo = camJogo.GetComponent<UniversalAdditionalCameraData>();
    var go = new GameObject("t09_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
    c.CopyFrom(camJogo); c.fieldOfView = 65; c.nearClipPlane = 0.1f; c.farClipPlane = 1200; c.allowHDR = true;
    var d = go.GetComponent<UniversalAdditionalCameraData>(); if (!d) d = go.AddComponent<UniversalAdditionalCameraData>();
    d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.volumeLayerMask = dJogo.volumeLayerMask; d.renderShadows = true;
    var campao = GameObject.Find("ReeloCityBairros/Bairro_Praca/Campao_grama_terra").GetComponent<MeshRenderer>();
    Texture2D texOrig = null, cinza = null; var lixoTex = new List<Texture2D>();
    if (modo == "orig") {
      texOrig = new Texture2D(2, 2, TextureFormat.RGBA32, true, false); texOrig.LoadImage(System.IO.File.ReadAllBytes("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/antes/u_campao.png"));
      texOrig.wrapMode = TextureWrapMode.Repeat; texOrig.filterMode = FilterMode.Bilinear; texOrig.Apply(true);
      cinza = new Texture2D(1, 1, TextureFormat.RGBA32, false, true); cinza.SetPixel(0, 0, new Color(0.5f, 0.5f, 0.5f, 0.04f)); cinza.Apply();
      var mpb = new MaterialPropertyBlock();
      mpb.SetTexture("_BaseMap", texOrig); mpb.SetVector("_BaseMap_ST", new Vector4(1, 1, 0, 0)); mpb.SetTexture("_BumpMap", Texture2D.normalTexture);
      mpb.SetTexture("_DetailAlbedoMap", cinza); mpb.SetTexture("_MetallicGlossMap", cinza); mpb.SetFloat("_Smoothness", 0.04f); mpb.SetFloat("_Metallic", 0f);
      campao.SetPropertyBlock(mpb);
    }
    if (modo == "novo") {   // prévia em memória (nada gravado): Grass004 + normal + macro do arquivo arg[2]
      string F = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/";
      Texture2D Ler(string f, bool lin) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, lin); t.LoadImage(System.IO.File.ReadAllBytes(f)); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8; t.Apply(true); return t; }
      string bas = arg.Length > 6 ? arg[6] : "Grass004"; texOrig = Ler(F + "fonte/" + bas + "_Cor.jpg", false);
      var nor = Ler(F + "fonte/" + bas + "_Normal.jpg", true); var px = nor.GetPixels32(); for (int i = 0; i < px.Length; i++) { var q = px[i]; px[i] = new Color32(q.r, q.g, 255, 255); } nor.SetPixels32(px); nor.Apply(true);
      cinza = Ler(F + "v2/" + arg[2], true); lixoTex.Add(nor);
      var mpb = new MaterialPropertyBlock();
      mpb.SetTexture("_BaseMap", texOrig); mpb.SetVector("_BaseMap_ST", new Vector4(204.2f / 2.5f, 112.9f / 2.5f, 0, 0)); mpb.SetTexture("_BumpMap", arg.Length > 3 && arg[3] == "plano" ? Texture2D.normalTexture : nor); if (arg.Length > 4 && arg[4] != "") mpb.SetColor("_BaseColor", new Color(float.Parse(arg[4], System.Globalization.CultureInfo.InvariantCulture), float.Parse(arg[4], System.Globalization.CultureInfo.InvariantCulture), float.Parse(arg[4], System.Globalization.CultureInfo.InvariantCulture), 1));
      mpb.SetTexture("_DetailAlbedoMap", cinza); mpb.SetVector("_DetailAlbedoMap_ST", new Vector4(2.5f / 60f, 2.5f / 60f, 0, 0)); mpb.SetFloat("_Smoothness", 0.18f);
      campao.SetPropertyBlock(mpb);
    }
    if (modo == "v3") {
      string F = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/";
      Texture2D Ler(string f, bool lin) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, lin); t.LoadImage(System.IO.File.ReadAllBytes(f)); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8; t.Apply(true); return t; }
      texOrig = Ler(F + "fonte/Grass005_Cor.jpg", false);
      var nor = Ler(F + "fonte/Grass005_Normal.jpg", true); var px = nor.GetPixels32(); for (int i = 0; i < px.Length; i++) { var q = px[i]; px[i] = new Color32(q.r, q.g, 255, q.r); } nor.SetPixels32(px); nor.Apply(true);
      cinza = Ler(F + "v3/Campao_Macro_v3.png", true); var bri = Ler(F + "v3/Campao_Brilho_v3.png", true); lixoTex.Add(nor); lixoTex.Add(bri);
      var mpb = new MaterialPropertyBlock();
      mpb.SetTexture("_BaseMap", texOrig); mpb.SetVector("_BaseMap_ST", new Vector4(81.68f, 45.16f, 0, 0)); mpb.SetTexture("_BumpMap", nor); mpb.SetColor("_BaseColor", Color.white);
      mpb.SetTexture("_DetailAlbedoMap", cinza); mpb.SetVector("_DetailAlbedoMap_ST", new Vector4(2.5f / 60f, 2.5f / 60f, 0, 0)); mpb.SetTexture("_MetallicGlossMap", bri); mpb.SetFloat("_Smoothness", 1f);
      campao.SetPropertyBlock(mpb);
    }
    var sol = RenderSettings.sun; var solRot = sol.transform.rotation; var solCor = sol.color; var solInt = sol.intensity; var solSom = sol.shadowStrength;
    Color aS = RenderSettings.ambientSkyColor, aE = RenderSettings.ambientEquatorColor, aG = RenderSettings.ambientGroundColor, nev = RenderSettings.fogColor;
    var probe = RenderSettings.ambientProbe; float refl = RenderSettings.reflectionIntensity;
    var ceu = RenderSettings.skybox; Color ceuT = ceu && ceu.HasProperty("_Tint") ? ceu.GetColor("_Tint") : Color.gray; float ceuE = ceu && ceu.HasProperty("_Exposure") ? ceu.GetFloat("_Exposure") : 1f;
    ColorAdjustments ajuste = null; WhiteBalance wb = null;
    foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) { if (!v.isGlobal || !v.sharedProfile) continue; v.sharedProfile.TryGet(out ajuste); v.sharedProfile.TryGet(out wb); }
    float pe0 = ajuste ? ajuste.postExposure.value : 0f, te0 = wb ? wb.temperature.value : 0f;
    float yaw0 = sol.transform.eulerAngles.y;
    var lixo = new List<Mesh>();
    try {
      void Hora(float h) {
        float t = h < 16.5f ? 0f : Suave(16.5f, 17.75f, h);
        Color solC = Color.Lerp(solCor, new Color(1f, 0.5f, 0.24f), t); float solF = Mathf.Lerp(solInt, solInt * 0.7f, t);
        Color ceuC = Color.Lerp(ceuT, new Color(0.68f, 0.42f, 0.3f), t); float ceuX = Mathf.Lerp(ceuE, ceuE * 0.75f, t);
        Color amb = Color.Lerp(Color.white, new Color(1f, 0.72f, 0.55f), t); float ambF = Mathf.Lerp(1f, 0.78f, t);
        Color nevC = Color.Lerp(nev, new Color(0.9f, 0.6f, 0.42f), t); float reflF = Mathf.Lerp(refl, refl * 0.7f, t);
        float pe = Mathf.Lerp(pe0, pe0 - 0.1f, t), te = Mathf.Lerp(te0, te0 + 10f, t);
        float f = (h - 6f) / 12f; float elev = Mathf.Sin(f * Mathf.PI) * 62f; float yaw = yaw0 + (f - 0.5f) * 150f;
        sol.transform.rotation = Quaternion.Euler(Mathf.Max(elev, 2f), yaw, 0f); sol.color = solC; sol.intensity = solF * Mathf.Clamp01(elev / 8f); sol.shadowStrength = 1f;
        if (ceu) { if (ceu.HasProperty("_Tint")) ceu.SetColor("_Tint", ceuC); if (ceu.HasProperty("_Exposure")) ceu.SetFloat("_Exposure", ceuX); }
        var k = amb * ambF; RenderSettings.ambientSkyColor = aS * k; RenderSettings.ambientEquatorColor = aE * k; RenderSettings.ambientGroundColor = aG * k;
        var sh = probe; for (int i = 0; i < 9; i++) { sh[0, i] *= k.r; sh[1, i] *= k.g; sh[2, i] *= k.b; } RenderSettings.ambientProbe = sh;
        RenderSettings.fogColor = nevC; RenderSettings.reflectionIntensity = reflF;
        if (ajuste) ajuste.postExposure.value = pe; if (wb) wb.temperature.value = te;
      }
      float Chao(float x, float z) => Physics.Raycast(new Vector3(x, 40, z), Vector3.down, out var hh, 80f) ? hh.point.y : 0.49f;
      var figDigo = Pegar(GameObject.Find("Jogador").transform, lixo); GameObject copiaDigo = null;
      if (figDigo.Count == 0) { var dg = GameObject.Find("Moradores/Digo"); copiaDigo = Object.Instantiate(dg); copiaDigo.hideFlags = HideFlags.HideAndDontSave; copiaDigo.transform.SetPositionAndRotation(dg.transform.position, dg.transform.rotation);
        var clip = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/idle"); try { if (clip) { AnimationMode.StartAnimationMode(); AnimationMode.SampleAnimationClip(copiaDigo, clip, 0.5f); } } catch (System.Exception ex) { sb.AppendLine("pose: " + ex.Message); }
        figDigo = Pegar(copiaDigo.transform, lixo); if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode(); Object.DestroyImmediate(copiaDigo); sb.AppendLine("Digo: copia com pose idle=" + (clip != null)); }
      var bmxT = GameObject.Find("Bicicletas/BMX_Azul_inicio"); var figBmx = bmxT ? Pegar(bmxT.transform, lixo) : new List<Fig>();
      var npcs = new List<List<Fig>>(); var mor = GameObject.Find("Moradores").transform;
      for (int i = 0; i < mor.childCount && npcs.Count < 8; i++) { var ch = mor.GetChild(i); if (!ch.gameObject.activeInHierarchy || ch.name.StartsWith("Vendedor") || ch.name == "Digo") continue; if (!ch.GetComponentInChildren<SkinnedMeshRenderer>()) continue; npcs.Add(Pegar(ch, lixo)); }
      var horas = (arg.Length > 2 && arg[2] != "" ? arg[2] : "17.2").Split(';').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); float H = horas[0]; float fH = (H - 6f) / 12f; float yawSol = yaw0 + (fH - 0.5f) * 150f;
      var sombra = new Vector3(Mathf.Sin(yawSol * Mathf.Deg2Rad), 0, Mathf.Cos(yawSol * Mathf.Deg2Rad));
      var fwd = Quaternion.Euler(0, 8f, 0) * (-sombra); var dir = new Vector3(fwd.z, 0, -fwd.x);
      float a = 20f * Mathf.Deg2Rad; var contra = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var lado = new Vector3(-contra.z, 0, contra.x);
      var praca = new Vector3(775f, 0f, 36f); var e1 = praca + contra * 8f + lado * 26f; var e2 = praca + contra * 8f - lado * 26f;
      var perto = Vector3.Dot(e1, fwd) < Vector3.Dot(e2, fwd) ? e1 : e2;
      var D = perto - fwd * 27f + dir * 8.5f; D.y = Chao(D.x, D.z);
      bool noCampao = Physics.Raycast(D + Vector3.up * 5, Vector3.down, out var hD, 10f) && hD.collider.name.StartsWith("Campao");
      sb.AppendLine($"sol 17h12 yaw={yawSol:F1}; Digo em {D}; fileira {e1}..{e2}; Digo sobre o campão={noCampao}; npcs modelo={npcs.Count}");
      void Figurantes() {
        var qD = Quaternion.LookRotation(fwd); Desenhar(figDigo, D, qD, c); Desenhar(figBmx, D + dir * 0.9f, qD, c);
        int n = 26; int seed = 11; float R() { seed = (int)((seed * 16807L) % 2147483647L); return seed / 2147483647f; }
        for (int i = 0; i < n && npcs.Count > 0; i++) { float u = (i - (n - 1) * 0.5f) / ((n - 1) * 0.5f);
          var p = praca + contra * (6f + (i % 2) * 4.5f + R() * 2f) + lado * (u * 26f + (R() - 0.5f) * 1.5f); p.y = Chao(p.x, p.z);
          Desenhar(npcs[i % npcs.Count], p, Quaternion.LookRotation(contra), c); }
      }
      var cam42 = D - fwd * 6.5f + dir * 3.6f + Vector3.up * 7.5f;
      var q42 = Quaternion.LookRotation(fwd) * Quaternion.Euler(38f, 0, 0);
      var cima = Quaternion.LookRotation(new Vector3(0, -95f, 81));
      var vistas = new (string nome, float hora, Vector3 pos, Quaternion rot, bool fig)[] {
        ("print42_dourado", H, cam42, q42, true),
        ("print42_dia", 11f, cam42, q42, true),
        ("alto_geral_dia", 11f, new Vector3(775, 95.5f, -45), cima, false),
        ("alto_geral_dourado", H, new Vector3(775, 95.5f, -45), cima, false),
        ("perto_olho_dourado", H, new Vector3(760, 2.2f, 30), Quaternion.LookRotation(new Vector3(20, -1.5f, 10)), false),
        ("chao_1m_dia", 11f, new Vector3(770, 1.7f, 36), Quaternion.LookRotation(new Vector3(2.5f, -1.2f, 2f)), false),
        ("borda_sul_dourado", H, new Vector3(822, 3.2f, 4f), Quaternion.LookRotation(new Vector3(10f, -2.6f, -9f)), false),
        ("borda_sul_dia", 11f, new Vector3(822, 3.2f, 4f), Quaternion.LookRotation(new Vector3(10f, -2.6f, -9f)), false) };
      string so = arg.Length > 3 ? arg[3] : "";
      var lista = new List<(string nome, float hora, Vector3 pos, Quaternion rot, bool fig)>();
      foreach (var vv in vistas) { if (so != "" && !so.Split(',').Contains(vv.nome)) continue;
        if (vv.hora == H && horas.Length > 1) foreach (var hh in horas) lista.Add((vv.nome + "_" + hh.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), hh, vv.pos, vv.rot, vv.fig)); else lista.Add(vv); }
      foreach (var vv in lista) {
        Hora(vv.hora); go.transform.SetPositionAndRotation(vv.pos, vv.rot);
        int W = 1600, Hh = 911; var rt = RenderTexture.GetTemporary(W, Hh, 24, RenderTextureFormat.ARGB32); c.targetTexture = rt;
        if (vv.fig) Figurantes(); c.Render(); if (vv.fig) Figurantes(); c.Render();
        RenderTexture.active = rt; var t = new Texture2D(W, Hh, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, Hh), 0, 0); t.Apply();
        var arq = PASTA + pref + "_" + vv.nome + ".png"; System.IO.File.WriteAllBytes(arq, t.EncodeToPNG()); sb.AppendLine(arq);
        RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
      }
    } finally {
      sol.transform.rotation = solRot; sol.color = solCor; sol.intensity = solInt; sol.shadowStrength = solSom;
      RenderSettings.ambientSkyColor = aS; RenderSettings.ambientEquatorColor = aE; RenderSettings.ambientGroundColor = aG; RenderSettings.ambientProbe = probe;
      RenderSettings.fogColor = nev; RenderSettings.reflectionIntensity = refl;
      if (ceu) { if (ceu.HasProperty("_Tint")) ceu.SetColor("_Tint", ceuT); if (ceu.HasProperty("_Exposure")) ceu.SetFloat("_Exposure", ceuE); }
      if (ajuste) ajuste.postExposure.value = pe0; if (wb) wb.temperature.value = te0;
      campao.SetPropertyBlock(null); foreach (var m in lixo) Object.DestroyImmediate(m);
      if (texOrig) Object.DestroyImmediate(texOrig); if (cinza) Object.DestroyImmediate(cinza); foreach (var tt in lixoTex) Object.DestroyImmediate(tt); Object.DestroyImmediate(go);
    }
    sb.AppendLine($"luz devolvida: sol rot={RenderSettings.sun.transform.eulerAngles} int={RenderSettings.sun.intensity:F3}; cena suja antes={sujaAntes} depois={cena.isDirty}");
    return sb.ToString();
  }
}
