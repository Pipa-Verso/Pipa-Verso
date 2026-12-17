using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10 T03 (3a rodada): fotos em MODO DE EDIÇÃO (câmera temporária apagada no fim; nunca em Play).
// @ARG@ = prefixo; se o prefixo contém "ret", recoloca TEMPORARIAMENTE (só para a foto, sem salvar) os retângulos apagados
// a partir do backup tools/agentes_21-10/T03_tirar_retangulos/antes/ com o material Rua_Calcada que eles tinham no print 36.
public static class Script { public static string Run() {
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "em Play — abortado (fotos só em modo de edição)";
  const string PREF = "@ARG@"; var o = new System.Text.StringBuilder();
  const string BASE = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T03_tirar_retangulos/";
  var temp = new List<GameObject>(); string pastaTmp = "Assets/_t03_tmp_foto";
  try {
    if (PREF.Contains("ret")) {
      var nomes = new (string arq, float y)[] { ("obj10_508e13_0_0", 0.01f), ("obj21_6cf69b_200_0", 0.01f), ("obj21_6cf69b_0_0", 0.01f), ("obj17_a4736d_200_0", 0.01f), ("obj17_a4736d_0_200", 0.01f), ("obj17_a4736d_200_200", 0.01f), ("obj17_a4736d_0_0", 0.01f),
        ("obj9_12c843_0_0", 0f), ("obj20_0d3b69_0_0", 0f), ("obj19_7e2b47_0_0", 0f), ("obj16_182a03_0_0", 0f), ("obj5_8273f6_0_0", 0f), ("obj5_8273f6_200_0", 0.02f) };
      var abs = Application.dataPath + "/_t03_tmp_foto"; System.IO.Directory.CreateDirectory(abs);
      foreach (var (a, _) in nomes) foreach (var ext in new[] { ".asset", ".asset.meta" }) System.IO.File.Copy(BASE + "antes/Vila_calcada_" + a + "_calcada" + ext, abs + "/Vila_calcada_" + a + "_calcada" + ext, true);
      AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
      var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/Rua_Calcada.mat");
      foreach (var (a, y) in nomes) { var m = AssetDatabase.LoadAssetAtPath<Mesh>(pastaTmp + "/Vila_calcada_" + a + "_calcada.asset"); if (!m) { o.AppendLine("sem malha " + a); continue; }
        var g = new GameObject("t03_tmp_" + a); g.hideFlags = HideFlags.HideAndDontSave; g.transform.position = new Vector3(0, y, 0);
        g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; temp.Add(g); }
      o.AppendLine("retângulos recolocados só para a foto: " + temp.Count);
    }
    var go = new GameObject("t03_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; temp.Add(go); var c = go.AddComponent<Camera>();
    c.fieldOfView = 60; c.nearClipPlane = 0.05f; c.farClipPlane = 800;
    var vistas = new (string, Vector3, Vector3, float)[] {
      ("print36_exato", new Vector3(-4.68f, 7.98f, 17.01f), new Vector3(-0.314f, 4.299f, 25.219f), 39.9f),
      ("print36", new Vector3(3.2f, 7.6f, 19.0f), new Vector3(4.0f, 3.0f, 31.0f), 60),
      ("obj9_frente", new Vector3(4, 1.7f, 52.5f), new Vector3(4, 0.2f, 46.5f), 60),
      ("obj9_alto", new Vector3(4, 6, 57), new Vector3(4, 0, 45), 55),
      ("obj9_lado_oeste", new Vector3(-0.4f, 1.0f, 50.2f), new Vector3(1.0f, 0.0f, 46.0f), 60),
      ("obj9_lado_leste", new Vector3(8.4f, 1.0f, 50.4f), new Vector3(7.0f, 0.0f, 46.0f), 60),
      ("escada1461_pe", new Vector3(4, 1.0f, 50.6f), new Vector3(4, 0.05f, 47.6f), 55),
      ("obj5_buraco_x65", new Vector3(65.3f, 2.6f, 76.4f), new Vector3(65.3f, 0.1f, 73.5f), 55),
      ("obj5_borda_x58", new Vector3(58.2f, 2.2f, 76.0f), new Vector3(58.1f, 0.1f, 73.5f), 55),
      ("obj5_geral", new Vector3(62f, 5f, 80f), new Vector3(62f, 0.1f, 73.5f), 55),
      ("obj20", new Vector3(60, 9.5f, -35.5f), new Vector3(60, 6, -43.5f), 55),
      ("obj19", new Vector3(-26, 9.5f, -35.5f), new Vector3(-26, 6, -43.5f), 55),
      ("obj16", new Vector3(-4, 7.5f, 2.5f), new Vector3(-4, 3, 11), 60),
      ("obj17", new Vector3(-26, 17, -6), new Vector3(-26, 6, -26), 60),
      ("obj21", new Vector3(0, 21, -70), new Vector3(0, 13, -88), 60),
      ("escada1464_pe", new Vector3(-26, 7.0f, -38.8f), new Vector3(-26, 6.05f, -41.6f), 55),
      ("escada1465_pe", new Vector3(60, 7.0f, -38.8f), new Vector3(60, 6.05f, -41.6f), 55),
      ("bmx_preta_mirante", new Vector3(3.3f, 13.45f, -86.6f), new Vector3(1.9f, 13.1f, -87.9f), 55),
      ("bmx_azul_skate", new Vector3(-29.2f, 6.6f, -17.6f), new Vector3(-29.2f, 6.1f, -19.8f), 55) };
    foreach (var (n, p, alvo, fov) in vistas) {
      go.transform.position = p; go.transform.LookAt(alvo); c.fieldOfView = fov;
      int LW = n == "print36_exato" ? 2000 : 1600, LH = n == "print36_exato" ? 800 : 900;
      var rt = RenderTexture.GetTemporary(LW, LH, 24); c.targetTexture = rt; c.Render();
      RenderTexture.active = rt; var t = new Texture2D(LW, LH, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, LW, LH), 0, 0); t.Apply();
      var f = BASE + "prova3/" + PREF + "_" + n + ".png"; System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(f));
      System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); o.AppendLine(f);
      RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
    }
  } finally {
    foreach (var g in temp) if (g) Object.DestroyImmediate(g);
    if (AssetDatabase.IsValidFolder(pastaTmp)) { AssetDatabase.DeleteAsset(pastaTmp); o.AppendLine("pasta temporária apagada: " + !AssetDatabase.IsValidFolder(pastaTmp)); }
  }
  return o.ToString(); }}
