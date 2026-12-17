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
      ("obj5_buraco_x65", new Vector3(65.3f, 2.6f, 76.4f), new Vector3(65.3f, 0.1f, 73.5f), 55),
      ("obj5_borda_x58", new Vector3(58.2f, 2.2f, 76.0f), new Vector3(58.1f, 0.1f, 73.5f), 55),
      ("obj5_x65_rasante", new Vector3(63.0f, 0.75f, 75.2f), new Vector3(65.4f, 0.15f, 73.5f), 50),
      ("obj5_x58_rasante", new Vector3(60.2f, 0.75f, 75.2f), new Vector3(58.1f, 0.15f, 73.5f), 50),
      ("obj5_x65_cima", new Vector3(65.35f, 1.6f, 73.55f), new Vector3(65.35f, 0.1f, 73.5f), 60) };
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
