// ITEM 11 — print do editor (FORA do Play): rua da foto do Eduardo (Praça, rua ao norte da quadra de basquete) depois da correção.
using UnityEngine; using UnityEditor;
public static class Script {
  static void Foto(Vector3 de, Vector3 para, string arq) {
    var go = new GameObject("I11_foto_temp") { hideFlags = HideFlags.HideAndDontSave };
    var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600f;
    go.transform.position = de; go.transform.LookAt(para);
    var rt = new RenderTexture(1600, 900, 24); cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tx = new Texture2D(1600, 900, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tx.Apply();
    RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(arq, tx.EncodeToPNG());
    Object.DestroyImmediate(tx); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var d = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/"; System.IO.Directory.CreateDirectory(d);
    var fase = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/11_poste_calcada/item11_fase.txt";
    if (System.IO.File.Exists(fase) && System.IO.File.ReadAllText(fase).Trim() == "d") {   // fase D: fileiras do Centro na beira
      Foto(new Vector3(300f, 9f, 406.5f), new Vector3(400f, 3f, 404f), d + "lote0212_11d_centro_avenida_z406.png");
      Foto(new Vector3(260f, 22f, 380f), new Vector3(300f, 2f, 400f), d + "lote0212_11d_centro_poste_039_de_cima.png");
      return "fotos fase D ok";
    }
    if (System.IO.File.Exists(fase) && System.IO.File.ReadAllText(fase).Trim() == "c") {   // fase C: 2 do Centro + fileiras que ficaram
      Foto(new Vector3(400f, 14f, 430f), new Vector3(416f, 4f, 416f), d + "lote0212_11c_centro_poste_033.png");
      Foto(new Vector3(500f, 14f, 385f), new Vector3(514f, 4f, 397f), d + "lote0212_11c_centro_poste_046.png");
      Foto(new Vector3(280f, 40f, 365f), new Vector3(280.2f, 0f, 389.6f), d + "lote0212_11c_centro_poste_039_fica.png");
      Foto(new Vector3(623f, 40f, 212f), new Vector3(623f, 0f, 236.4f), d + "lote0212_11c_parque_fileira_fica.png");
      return "fotos fase C ok";
    }
    if (System.IO.File.Exists(fase)) {   // fase B: os 3 postes
      Foto(new Vector3(400f, 14f, 380f), new Vector3(418f, 4f, 398f), d + "lote0212_11b_centro_poste_043.png");
      Foto(new Vector3(925f, 14f, 352f), new Vector3(943f, 5f, 330f), d + "lote0212_11b_parque_poste_rua_030.png");
      Foto(new Vector3(760f, 12f, -60f), new Vector3(785f, 4f, -45f), d + "lote0212_11b_praca_poste_rua_044.png");
      return "fotos fase B ok";
    }
    Foto(new Vector3(842f, 2.0f, 124.5f), new Vector3(900f, 4.5f, 130f), d + "lote0212_11_praca_rua_da_foto.png");
    Foto(new Vector3(880f, 22f, 110f), new Vector3(870f, 3f, 131f), d + "lote0212_11_praca_de_cima.png");
    Foto(new Vector3(200f, 18f, -110f), new Vector3(260f, 3f, -88f), d + "lote0212_11_arena_fileira_externa.png");
    return "fotos ok";
  }
}
