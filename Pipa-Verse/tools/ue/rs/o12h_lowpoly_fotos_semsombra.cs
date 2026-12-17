// 13/11/2026 o12h (FORA do Play, sem gravar a cena): fotos ANTES (níveis originais: ModoAntigo) x DEPOIS (low poly) de 1 arbusto
// e 1 vinca na praça (885; 1), com câmera temporária HideAndDontSave + RenderTexture, destruídas no fim. Recarrega o
// PlantasInstanciadas da cena (para pegar o Resources/PlantasLowPoly recém-criado).
// Saída: tools/agentes_2026-11-12/o12h/fotos_lowpoly_unity/semsombra_<nome>_antes|depois.png
using UnityEngine; using UnityEditor; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12h/fotos_lowpoly_unity/semsombra_"; System.IO.Directory.CreateDirectory(dir);
    var pis = Object.FindObjectsByType<PipaVerse.PlantasInstanciadas>(FindObjectsSortMode.None);
    foreach (var p in pis) { p.enabled = false; p.enabled = true; var f = typeof(PipaVerse.PlantasInstanciadas).GetField("lowParte", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); var arr = f.GetValue(p) as PipaVerse.PlantasInstanciadas.Parte[]; if (arr != null) foreach (var lp in arr) if (lp != null) lp.Sombra = false; }
    // (nome, alvo, direção da câmera, distância)
    var tomadas = new List<(string, Vector3, Vector3, float)> {
      ("arbusto_3m", new Vector3(880.57f, 0.33f, 2.40f), new Vector3(-1, 0, -0.6f), 3.2f),
      ("arbusto_8m", new Vector3(880.57f, 0.33f, 2.40f), new Vector3(-1, 0, -0.6f), 8f),
      ("vinca_2m",   new Vector3(884.71f, 0.33f, 0.88f), new Vector3(1, 0, -0.5f), 2.2f),
      ("vinca_8m",   new Vector3(884.71f, 0.33f, 0.88f), new Vector3(1, 0, -0.5f), 8f),
    };
    var go = new GameObject("o12h_cam_temp") { hideFlags = HideFlags.HideAndDontSave };
    var cam = go.AddComponent<Camera>(); cam.fieldOfView = 55; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500;
    var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
    var tx = new Texture2D(1280, 720, TextureFormat.RGB24, false);
    var log = new System.Text.StringBuilder();
    try {
      foreach (var (nome, alvo, dirc, dist) in tomadas) {
        var d = dirc.normalized; var pos = alvo + d * dist; pos.y = alvo.y + 1.6f;
        go.transform.position = pos; go.transform.rotation = Quaternion.LookRotation((alvo + Vector3.up * 0.5f) - pos);
        foreach (var antigo in new[] { true, false }) {
          PipaVerse.PlantasInstanciadas.ModoAntigo = antigo; PipaVerse.FlorestaReelo.ModoAntigo = false;
          cam.Render(); cam.Render();
          RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tx.Apply(); RenderTexture.active = null;
          System.IO.File.WriteAllBytes(dir + nome + (antigo ? "_antes" : "_depois") + ".png", tx.EncodeToPNG());
          log.Append($"{nome}_{(antigo ? "antes" : "depois")} desenhadas={PipaVerse.PlantasInstanciadas.UltDesenhadas} | ");
        }
      }
    } finally {
      PipaVerse.PlantasInstanciadas.ModoAntigo = false;
      cam.targetTexture = null; Object.DestroyImmediate(go); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tx);
    }
    return log.ToString() + " cena suja=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
  }
}
