// T25 rodada 2 (21/10/2026): fotos em MODO DE EDIÇÃO (câmera temporária apagada no fim, nada é salvo) com luz de NOITE igual à do
// CicloDiaNoite.Noturno() (lua, céu, ambiente, névoa) e a luz original devolvida no fim. depois = prefixo dos arquivos.
// Vistas em tools/agentes_21-10/T25_rampa/w2/vistas.txt: nome;px;py;pz;ax;ay;az;fov;noite(1/0)
using UnityEngine; using UnityEditor; using UnityEngine.Rendering;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var R = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T25_rampa/";
  var D = R + "provas2/"; System.IO.Directory.CreateDirectory(D);
  Light sol = RenderSettings.sun;
  if (sol == null) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sol = l; break; }
  // guarda a luz
  var solRot = sol ? sol.transform.rotation : Quaternion.identity; var solCor = sol ? sol.color : Color.white; float solF = sol ? sol.intensity : 1;
  var sky = RenderSettings.skybox; var aS = RenderSettings.ambientSkyColor; var aE = RenderSettings.ambientEquatorColor; var aG = RenderSettings.ambientGroundColor;
  var refl = RenderSettings.reflectionIntensity; var probe = RenderSettings.ambientProbe; var fog = RenderSettings.fogColor;
  Material ceu = sky ? new Material(sky) : null;
  var go = new GameObject("t25r2_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.nearClipPlane = 0.05f; c.farClipPlane = 800; string s = "";
  try {
    foreach (var lin in System.IO.File.ReadAllLines(R + "w2/vistas.txt")) {
      if (lin.Trim() == "" || lin.StartsWith("#")) continue;
      var p = lin.Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture;
      float F(int i) => float.Parse(p[i], ci);
      bool noite = p.Length > 8 && p[8].Trim() == "1";
      if (noite && sol) {
        sol.transform.rotation = Quaternion.Euler(35f, solRot.eulerAngles.y, 0f); sol.color = new Color(0.55f, 0.66f, 1f); sol.intensity = 0.24f;
        var k = new Color(0.42f, 0.52f, 0.85f) * 0.32f;
        RenderSettings.ambientSkyColor = aS * k; RenderSettings.ambientEquatorColor = aE * k; RenderSettings.ambientGroundColor = aG * k;
        var sh = probe; for (int q = 0; q < 9; q++) { sh[0, q] *= k.r; sh[1, q] *= k.g; sh[2, q] *= k.b; } RenderSettings.ambientProbe = sh;
        RenderSettings.reflectionIntensity = refl * 0.25f; RenderSettings.fogColor = new Color(0.06f, 0.08f, 0.15f);
        if (ceu) { if (ceu.HasProperty("_Tint")) ceu.SetColor("_Tint", new Color(0.16f, 0.2f, 0.42f)); if (ceu.HasProperty("_Exposure")) ceu.SetFloat("_Exposure", sky.GetFloat("_Exposure") * 0.07f); RenderSettings.skybox = ceu; }
      } else {
        if (sol) { sol.transform.rotation = solRot; sol.color = solCor; sol.intensity = solF; }
        RenderSettings.skybox = sky; RenderSettings.ambientSkyColor = aS; RenderSettings.ambientEquatorColor = aE; RenderSettings.ambientGroundColor = aG;
        RenderSettings.ambientProbe = probe; RenderSettings.reflectionIntensity = refl; RenderSettings.fogColor = fog;
      }
      go.transform.position = new Vector3(F(1), F(2), F(3)); go.transform.LookAt(new Vector3(F(4), F(5), F(6))); c.fieldOfView = F(7);
      var rt = RenderTexture.GetTemporary(1554, 602, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
      var t = new Texture2D(1554, 602, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1554, 602), 0, 0); t.Apply();
      var f = D + "depois_" + p[0] + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); s += f + " | ";
      RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
    }
  } finally {
    if (sol) { sol.transform.rotation = solRot; sol.color = solCor; sol.intensity = solF; }
    RenderSettings.skybox = sky; RenderSettings.ambientSkyColor = aS; RenderSettings.ambientEquatorColor = aE; RenderSettings.ambientGroundColor = aG;
    RenderSettings.ambientProbe = probe; RenderSettings.reflectionIntensity = refl; RenderSettings.fogColor = fog;
    Object.DestroyImmediate(go); if (ceu) Object.DestroyImmediate(ceu);
  }
  return s;
}}
