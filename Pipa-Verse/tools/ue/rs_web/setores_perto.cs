// agente C2 04/11: foto de perto de uma célula com detalhe × versão distante (para achar ladrilho/luz errados).
using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using PipaVerse.Mundo;
public static class Script {
  public static string Run() {
    var cel = Object.FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    var go = new GameObject("_camPerto") { hideFlags = HideFlags.DontSave }; var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.enabled = false; cam.farClipPlane = 2000;
    { var lc = new float[32]; lc[15] = 50f; cam.layerCullDistances = lc; cam.layerCullSpherical = true; }   // C2: CorteWeb a 50 m, como DistanciaDeCorte no jogo
    var main = Camera.main; if (main != null) { cam.clearFlags = main.clearFlags; cam.backgroundColor = main.backgroundColor; }
    var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var tx = new Texture2D(960, 540, TextureFormat.RGB24, false);
    Shader.SetGlobalFloat("_SetorLodK", QualitySettings.lodBias / Mathf.Tan(30f * Mathf.Deg2Rad));
    var vistas = new (string n, Vector3 o, Vector3 a)[] { ("galpao", new Vector3(240, 40, -40), new Vector3(290, 5, -110)), ("casas_vila", new Vector3(-30, 35, 60), new Vector3(30, 5, 0)) };
    string saida = "D:/Pipa Verse/Pipa-Verse/tools/web/prints/setores/v6_perto_";
    try {
      foreach (var v in vistas) {
        go.transform.position = v.o; go.transform.LookAt(v.a);
        foreach (var longe in new[] { false, true }) {
          foreach (var s in cel) s.Mostrar(!longe, true);
          cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tx.Apply(); RenderTexture.active = null;
          File.WriteAllBytes($"{saida}{v.n}_{(longe ? "distante" : "detalhe")}.png", tx.EncodeToPNG());
        }
      }
    } finally { foreach (var s in cel) s.Mostrar(true, true); cam.targetTexture = null; Object.DestroyImmediate(go); rt.Release(); }
    return "ok";
  }
}
