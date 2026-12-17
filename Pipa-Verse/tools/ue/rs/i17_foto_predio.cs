// Item 17 (02/12/2026): FOTO do editor (fora do Play) do prédio LP_residencial_a_beira-mar depois de apagar as árvores da floresta.
// Não muda a cena: reimporta o arvores.bytes, recarrega os dados da FlorestaReelo (método Carregar, por reflexão, sem ligar/desligar
// o componente), desenha com uma câmera temporária (HideAndDontSave, apagada no fim) e grava os PNG.
using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-12-02/item17_arvore_predio/";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    AssetDatabase.ImportAsset("Assets/PipaVerse/Cenario/ReeloCity/Floresta/arvores.bytes", ImportAssetOptions.ForceUpdate);
    var flo = Object.FindFirstObjectByType<PipaVerse.FlorestaReelo>(FindObjectsInactive.Include);
    if (flo == null) return "ERRO: sem FlorestaReelo";
    int n = flo.Matrizes != null ? flo.Matrizes.bytes.Length : -1;
    typeof(PipaVerse.FlorestaReelo).GetMethod("Carregar", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(flo, null);
    System.IO.Directory.CreateDirectory(P);
    var go = new GameObject("i17_cam_temp") { hideFlags = HideFlags.HideAndDontSave };
    var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = 0.3f; cam.farClipPlane = 3000;
    var rt = new RenderTexture(1600, 900, 24); var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
    string Foto(string nome, Vector3 de, Vector3 para) {
      go.transform.position = de; go.transform.LookAt(para);
      cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
      tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null; cam.targetTexture = null;
      System.IO.File.WriteAllBytes(P + nome, tex.EncodeToPNG()); return nome;
    }
    var s = "";
    try {
      var predio = new Vector3(-226.55f, 0f, 233.25f);
      s += Foto("depois_rua_rotatoria.png", new Vector3(-203f, 1.8f, 206f), predio + Vector3.up * 10f) + " ";
      s += Foto("depois_lado_mata.png", new Vector3(-252f, 14f, 205f), predio + Vector3.up * 10f) + " ";
      s += Foto("depois_de_cima.png", predio + new Vector3(0.01f, 85f, -20f), predio) + " ";
      // Centro: calçadas onde as árvores com copa dentro do prédio foram apagadas (Arvore_432, Arvore_354, Arvore_230/231.001/278)
      s += Foto("centro_Arvore_432_LP_73.png", new Vector3(452f, 2.5f, 318f), new Vector3(459.4f, 5f, 330.6f)) + " ";
      s += Foto("centro_Arvore_354_Q11_021.png", new Vector3(466f, 2.5f, 292f), new Vector3(478f, 5f, 303f)) + " ";
      s += Foto("centro_Arvore_230_231_278_T31_B116.png", new Vector3(366f, 2.5f, 362f), new Vector3(381f, 5f, 380f)) + " ";
    } finally { Object.DestroyImmediate(go); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
    return $"arvores.bytes {n} bytes; fotos: {s}em {P}";
  }
}
