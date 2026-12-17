// agente C2 (setores-2) 04/11/2026, cópia do setores_fotos.cs do C com: prefixo v6_, _SetorLodK do shader e diferença por pixel contra o só-detalhe.
// agente C (setores) 04/11/2026: fotos em MODO DE EDIÇÃO (câmera própria, fora do Play) + medida de objetos/submalhas/triângulos
// visíveis (frustum + LOD calculado como o Unity), só detalhe × detalhe perto + versão distante a 110/160/210 m.
using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEngine;
using PipaVerse.Mundo;
public static class Script {
  const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/web/prints/setores/v6_";
  static Dictionary<Renderer, (LODGroup g, int i)> lodDe;
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: fora do Play";
    var cel = Object.FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    if (cel.Length == 0) return "ERRO: sem células (rode setores_gerar)";
    var rends = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    lodDe = new Dictionary<Renderer, (LODGroup, int)>();
    foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { var l = g.GetLODs(); for (int i = 0; i < l.Length; i++) foreach (var r in l[i].renderers) if (r != null) lodDe[r] = (g, i); }
    var sb = new StringBuilder();
    float Chao(float x, float z, float pad) { return Physics.Raycast(new Vector3(x, 400, z), Vector3.down, out var h, 800) ? h.point.y : pad; }
    // morro: ponto mais alto do chão (colisor com nome de terreno/morro) na área da cidade
    Vector3 morro = Vector3.zero; float my = -1e9f; string mn = "";
    for (float x = -200; x <= 1000; x += 8) for (float z = -250; z <= 540; z += 8)
      if (Physics.Raycast(new Vector3(x, 400, z), Vector3.down, out var h, 800)) { var n = h.collider.name.ToLower(); if ((n.Contains("morro") || n.Contains("terreno") || n.Contains("colina") || n.Contains("chao")) && h.point.y > my) { my = h.point.y; morro = h.point; mn = h.collider.name; } }
    var vistas = new List<(string nome, Vector3 olho, Vector3 alvo)> {
      ("rua_4_2_62", new Vector3(4, Mathf.Max(2f, Chao(4, 62, 0) + 1.7f), 62), new Vector3(371, 25, 371.5f)),
      ("morro", morro + Vector3.up * 30f, new Vector3(400, 10, 200)),
      ("alto_sobre_vila", new Vector3(60, 70, -120), new Vector3(371, 0, 371.5f)) };
    sb.AppendLine($"morro: {mn} {morro}");
    var go = new GameObject("_camFoto") { hideFlags = HideFlags.DontSave };
    var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = 0.3f; cam.farClipPlane = 1500; cam.enabled = false;
    { var lc = new float[32]; lc[15] = 50f; cam.layerCullDistances = lc; cam.layerCullSpherical = true; }   // C2: CorteWeb a 50 m, como DistanciaDeCorte no jogo
    var main = Camera.main; if (main != null) { cam.clearFlags = main.clearFlags; cam.backgroundColor = main.backgroundColor; cam.farClipPlane = Mathf.Max(1500, main.farClipPlane); }
    var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
    var tx = new Texture2D(1280, 720, TextureFormat.RGB24, false);
    Shader.SetGlobalFloat("_SetorLodK", QualitySettings.lodBias / Mathf.Tan(30f * Mathf.Deg2Rad));
    var cfgs = new (string n, float r)[] { ("so_detalhe", 1e9f), ("R110", 110), ("R160", 160), ("R210", 210) };
    try {
      foreach (var v in vistas) {
        go.transform.position = v.olho; go.transform.LookAt(v.alvo);
        Color32[] base0 = null;
        foreach (var c in cfgs) {
          int perto = 0;
          foreach (var s in cel) { bool p = s.Distancia(v.olho) < c.r; s.Mostrar(p, true); if (p) perto++; }
          cam.targetTexture = rt; cam.Render(); cam.Render();
          RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tx.Apply(); RenderTexture.active = null;
          File.WriteAllBytes($"{Saida}{v.nome}_{c.n}.png", tx.EncodeToPNG());
          var pxs = tx.GetPixels32(); string dif = "";
          if (base0 == null) base0 = pxs;
          else { double soma = 0; int muito = 0; for (int i = 0; i < pxs.Length; i++) { int d = Mathf.Abs(pxs[i].r - base0[i].r) + Mathf.Abs(pxs[i].g - base0[i].g) + Mathf.Abs(pxs[i].b - base0[i].b); soma += d / 3.0; if (d > 36) muito++; }
            dif = $"; diferença do só-detalhe: média {soma / pxs.Length:F2}/255, {100.0 * muito / pxs.Length:F2}% dos pixels com > 12/255"; }
          var (obj, sub, tri, dObj, dTri) = Medir(cam, rends);
          sb.AppendLine($"{v.nome} {c.n}: células com detalhe {perto}/{cel.Length}; visíveis {obj} objetos, {sub} submalhas (≈desenhos antes de agrupar), {tri / 1000} mil triângulos; dos quais versão distante {dObj} objetos/{dTri / 1000} mil tri{dif}");
        }
      }
    } finally { foreach (var s in cel) s.Mostrar(true, true); cam.targetTexture = null; Object.DestroyImmediate(go); rt.Release(); }
    File.WriteAllText(Saida + "medidas.txt", sb.ToString());
    return sb.ToString();
  }
  static (int, long, long, int, long) Medir(Camera cam, Renderer[] rends) {
    var pl = GeometryUtility.CalculateFrustumPlanes(cam);
    float tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), bias = QualitySettings.lodBias; var cp = cam.transform.position;
    var ativo = new Dictionary<LODGroup, int>();
    int obj = 0, dObj = 0; long sub = 0, tri = 0, dTri = 0;
    foreach (var r in rends) {
      if (r == null || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
      var mf = r.GetComponent<MeshFilter>(); if (!(r is MeshRenderer) || mf == null || mf.sharedMesh == null) continue;
      var b = r.bounds; if ((b.center - cp).magnitude - b.extents.magnitude > cam.farClipPlane || !GeometryUtility.TestPlanesAABB(pl, b)) continue;
      if (lodDe.TryGetValue(r, out var gl)) {
        if (!ativo.TryGetValue(gl.g, out int a)) {
          var t = gl.g.transform; var s = t.lossyScale; float tam = gl.g.size * Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
          float d = Mathf.Max(0.01f, (t.TransformPoint(gl.g.localReferencePoint) - cp).magnitude);
          float rel = tam * bias / (2f * d * tan); var l = gl.g.GetLODs(); a = -1;
          for (int i = 0; i < l.Length; i++) if (rel >= l[i].screenRelativeTransitionHeight) { a = i; break; }
          ativo[gl.g] = a;
        }
        if (a != gl.i) continue;
      }
      var m = mf.sharedMesh; long tt = 0; for (int s2 = 0; s2 < m.subMeshCount; s2++) tt += m.GetIndexCount(s2) / 3;
      obj++; sub += m.subMeshCount; tri += tt;
      if (r.GetComponent<SetorCidade>() != null) { dObj++; dTri += tt; }
    }
    return (obj, sub, tri, dObj, dTri);
  }
}
