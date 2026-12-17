// T09 v2 (21/10/2026) só MEDIÇÃO (nada gravado na cena): custo de grama 3D curta perto da câmera no campão, usando a malha de grama
// baixa que já existe no jogo (Vegetacao_G1/G1_CapimBaixo_perto + G1_Grama_Baixa, Laje Nova). Desenha por RenderMeshInstanced só nesta
// câmera temporária, num raio R em volta do ponto que a câmera olha, densidade D touceiras/m², e mede o tempo de quadro (render + leitura
// da GPU) com e sem a grama, 20 repetições cada. Fotos com e sem vão para aprovar/.
using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Collections.Generic; using System.Text; using System.Diagnostics;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/aprovar/";
  var malha = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/Malhas/G1_CapimBaixo_perto.asset");
  var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/G1_Grama_Baixa.mat");
  if (!malha || !mat) return "ERRO: malha/material G1 não achados";
  var camJogo = GameObject.Find("CameraPrincipal").GetComponent<Camera>(); var dJ = camJogo.GetComponent<UniversalAdditionalCameraData>();
  var go = new GameObject("t09_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); c.CopyFrom(camJogo); c.fieldOfView = 65; c.farClipPlane = 1200;
  var d = go.GetComponent<UniversalAdditionalCameraData>(); if (!d) d = go.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.volumeLayerMask = dJ.volumeLayerMask;
  var sb = new StringBuilder($"malha {malha.name}: {malha.vertexCount} vért, {malha.triangles.Length / 3} tri; material {mat.shader.name}\n");
  var vistas = new (string n, Vector3 p, Vector3 alvo)[] { ("olho", new Vector3(760, 2.2f, 30), new Vector3(780, 0.7f, 40)), ("print42", new Vector3(715.6f, 8f, 60.6f), new Vector3(722f, 0.5f, 56f)) };
  int W = 1600, H = 911; var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32); var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
  try {
    foreach (var v in vistas) foreach (var (R, D) in new[] { (15f, 4f), (25f, 4f) }) {
      go.transform.position = v.p; go.transform.LookAt(v.alvo);
      var lista = new List<Matrix4x4>(); var rnd = new System.Random(7); var cen = new Vector3(v.alvo.x, 0, v.alvo.z) + (new Vector3(v.alvo.x, 0, v.alvo.z) - new Vector3(v.p.x, 0, v.p.z)).normalized * 0f;
      int n = (int)(Mathf.PI * R * R * D);
      for (int i = 0; i < n; i++) { double a = rnd.NextDouble() * 6.2832, r = R * System.Math.Sqrt(rnd.NextDouble());
        float x = v.p.x + (float)(r * System.Math.Cos(a)), z = v.p.z + (float)(r * System.Math.Sin(a));
        if (!Physics.Raycast(new Vector3(x, 30, z), Vector3.down, out var h, 60f) || !h.collider.name.StartsWith("Campao")) continue;
        float e = 0.6f + (float)rnd.NextDouble() * 0.5f; lista.Add(Matrix4x4.TRS(h.point, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0), Vector3.one * e)); }
      var arr = lista.ToArray(); var rp = new RenderParams(mat) { camera = c, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
      double Medir(bool com, string foto) {
        c.targetTexture = rt; var sw = new Stopwatch(); double tot = 0;
        for (int k = 0; k < 22; k++) {
          if (com) for (int s = 0; s < arr.Length; s += 1023) Graphics.RenderMeshInstanced(rp, malha, 0, arr, Mathf.Min(1023, arr.Length - s), s);
          sw.Restart(); c.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 4, 4), 0, 0); tex.Apply(); sw.Stop();
          if (k >= 2) tot += sw.Elapsed.TotalMilliseconds; }
        if (foto != null) { tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); System.IO.File.WriteAllBytes(SAI + foto, tex.EncodeToPNG()); }
        RenderTexture.active = null; c.targetTexture = null; return tot / 20.0; }
      double sem = Medir(false, R == 15f ? $"grama3d_{v.n}_sem.png" : null), com = Medir(true, R == 15f ? $"grama3d_{v.n}_com.png" : null), sem2 = Medir(false, null);
      sb.AppendLine($"{v.n} raio {R} m, {D}/m²: {arr.Length} touceiras, {(long)arr.Length * malha.triangles.Length / 3} tri, {(arr.Length + 1022) / 1023} lotes | quadro sem {(sem + sem2) / 2:F2} ms, com {com:F2} ms, custo {com - (sem + sem2) / 2:F2} ms");
    }
  } finally { RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go); }
  return sb.ToString();
}}
