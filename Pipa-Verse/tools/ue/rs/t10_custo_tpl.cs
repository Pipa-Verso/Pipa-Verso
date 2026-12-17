// t10 (12/11/2026): custo do chão do campão/terra no Play. ARG "rotulo;modo": modo simples = 3 x 120 quadros (mediana);
// modo velho/novo = só troca e deixa (fotos); modo ab = alterna material NOVO (ChaoNatural) x ANTIGO (Lit com as mesmas texturas/ajustes de antes, cópia só na memória) 2 vezes.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama/fotos/ms_custo.txt";
  static string rot, modo; static int fase, ult; static double t0; static List<float> am = new List<float>();
  static Renderer campo, piso; static Material[] matsNovoC, matsNovoP, matsVelhoC, matsVelhoP;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "@ARG@".Split(';'); rot = a[0]; modo = a.Length > 1 ? a[1] : "simples";
    if (modo != "simples") {
      foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
        if (r.name == "Campao_grama_terra") campo = r; if (r.name == "Praca_piso") piso = r; }
      if (!campo || !piso) return "sem campão/piso carregado";
      matsNovoC = campo.sharedMaterials; matsNovoP = piso.sharedMaterials;
      var lit = Shader.Find("Universal Render Pipeline/Lit"); const string G = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/GramaCampao/";
      var vc = new Material(lit) { name = "Campao_antigo_teste" };
      vc.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(G + "Grass005_Cor.jpg")); vc.SetTextureScale("_BaseMap", new Vector2(81.68f, 45.16f));
      vc.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(G + "Grass005_Normal.jpg")); vc.EnableKeyword("_NORMALMAP");
      vc.SetTexture("_DetailAlbedoMap", AssetDatabase.LoadAssetAtPath<Texture2D>(G + "Campao_Macro.png")); vc.SetTextureScale("_DetailAlbedoMap", Vector2.one * 0.041666668f); vc.EnableKeyword("_DETAIL_MULX2");
      vc.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(G + "Campao_Brilho.png")); vc.EnableKeyword("_METALLICSPECGLOSSMAP"); vc.SetFloat("_Smoothness", 1f);
      var vp = new Material(lit) { name = "Piso_antigo_teste" }; vp.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PipaVerse/Cenario/ReeloCity/Texturas/u_piso_intertravado.png")); vp.SetFloat("_Smoothness", 0.12f);
      matsVelhoC = new[] { vc }; matsVelhoP = matsNovoP.Select(m => m && m.name.StartsWith("Piso_intertravado") ? vp : m).ToArray();
    }
    if (modo == "velho" || modo == "novo") { campo.sharedMaterials = modo == "novo" ? matsNovoC : matsVelhoC; piso.sharedMaterials = modo == "novo" ? matsNovoP : matsVelhoP;
      var vc = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.sharedMaterials.Any(m => m && m.name.StartsWith("Piso_intertravado")) && r != piso).Select(r => r.name);
      return "materiais " + modo + " (campão " + campo.sharedMaterial.shader.name + "); outros com o piso: " + string.Join(",", vc); }
    fase = 0; t0 = EditorApplication.timeSinceStartup; am.Clear(); Trocar(); EditorApplication.update -= U; EditorApplication.update += U; return "custo " + rot + " " + modo + " começou";
  }
  static bool Novo => modo != "ab" || (fase % 2) == 0;
  static void Trocar() { if (modo != "ab") return; campo.sharedMaterials = Novo ? matsNovoC : matsVelhoC; piso.sharedMaterials = Novo ? matsNovoP : matsVelhoP; }
  static void U() {
    if (!Application.isPlaying) { EditorApplication.update -= U; return; }
    if (EditorApplication.timeSinceStartup - t0 < 4) return; if (Time.frameCount == ult) return; ult = Time.frameCount; am.Add(Time.unscaledDeltaTime * 1000f);
    if (am.Count < 120) return;
    var c = am.OrderBy(x => x).ToList();
    System.IO.File.AppendAllText(LOG, $"{System.DateTime.Now:HH:mm:ss} {rot} {(modo == "ab" ? (Novo ? "NOVO" : "ANTIGO") : "atual")}: mediana {c[c.Count / 2]:F2} ms, média {c.Average():F2} ms, p90 {c[(int)(c.Count * 0.9f)]:F2} ms (120 quadros)\n");
    am.Clear(); fase++; t0 = EditorApplication.timeSinceStartup;
    if (fase >= (modo == "ab" ? 4 : 3)) { if (modo == "ab") { fase = 0; Trocar(); } EditorApplication.update -= U; return; }
    Trocar();
  }
}
