// [19/10/2026] Fotos em Play das ruas com as texturas novas: para cada material Rua_*, acha um triângulo do topo perto do meio
// do bairro e fotografa de 2 alturas (rua e oblíqua). Câmera movida só no render (beginCameraRendering), sem câmera nova e sem
// mover o jogador; HUD/canvas escondidos durante as fotos e devolvidos no fim. Saída: tools/mapeamento/ruas_play/.
using UnityEngine; using UnityEngine.Rendering; using System.Linq; using System.Collections; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (!j) return "sem jogador";
    string F = "D:/Pipa Verse/Pipa-Verse/tools/mapeamento/ruas_play/"; System.IO.Directory.CreateDirectory(F);
    if (System.IO.File.Exists(F + "pronto.txt")) System.IO.File.Delete(F + "pronto.txt");
    var alvos = new List<(string nome, Vector3 p, Vector3 dir)>();
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var ms = mr.sharedMaterials;
      for (int s = 0; s < ms.Length && s < mf.sharedMesh.subMeshCount; s++) {
        if (!ms[s] || !ms[s].name.StartsWith("Rua_")) continue;
        var tri = mf.sharedMesh.GetTriangles(s); var V = mf.sharedMesh.vertices; if (tri.Length < 3) continue;
        var cent = new List<Vector3>(); for (int i = 0; i < tri.Length; i += 3 * Mathf.Max(1, tri.Length / 3 / 400)) cent.Add(mr.transform.TransformPoint((V[tri[i]] + V[tri[i + 1]] + V[tri[i + 2]]) / 3f));
        var meio = cent.Aggregate(Vector3.zero, (a, b) => a + b) / cent.Count; var p = cent.OrderBy(c => (c - meio).sqrMagnitude).First();
        alvos.Add((ms[s].name + "~" + mr.name, p, Vector3.zero));
      }
    }
    // um alvo por material (o de mais triângulos fica primeiro na lista não importa: pega 2 por material)
    var porMat = alvos.GroupBy(a => a.nome.Split('~')[0]).SelectMany(g => g.OrderBy(a => a.nome.Contains("~Asfalto") || a.nome.Contains("~Calcadas") ? 0 : 1).Take(2)).ToList();
    IEnumerator Rot() {
      var canv = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.enabled).ToList(); foreach (var c in canv) c.enabled = false;
      float h0 = PipaVerse.CicloDiaNoite.Hora;
      Vector3 pos = Vector3.zero; Quaternion rot = Quaternion.identity;
      System.Action<ScriptableRenderContext, Camera> cb = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); };
      RenderPipelineManager.beginCameraRendering += cb;
      int k = 0;
      foreach (var a in porMat) {
        foreach (var (alt, dist, suf) in new[] { (2.2f, 9f, "rua"), (22f, 26f, "alto") }) {
          PipaVerse.CicloDiaNoite.DefinirHora(11f);
          var d = Quaternion.Euler(0, 35 + k * 47, 0) * Vector3.forward; pos = a.p - d * dist + Vector3.up * alt; rot = Quaternion.LookRotation(a.p + d * (suf == "rua" ? 6f : 0f) - pos);
          yield return new WaitForSeconds(0.6f); yield return new WaitForEndOfFrame();
          var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + $"{k:00}_{a.nome.Replace('~', '_').Replace('/', '_')}_{suf}.jpg", tx.EncodeToJPG(88)); Object.Destroy(tx);
        }
        k++;
      }
      RenderPipelineManager.beginCameraRendering -= cb; PipaVerse.CicloDiaNoite.DefinirHora(h0);
      foreach (var c in canv) if (c) c.enabled = true;
      System.IO.File.WriteAllText(F + "pronto.txt", string.Join("\n", porMat.Select(a => a.nome + " " + a.p)));
    }
    j.StartCoroutine(Rot()); return "fotos iniciadas: " + porMat.Count + " alvos";
  }
}
