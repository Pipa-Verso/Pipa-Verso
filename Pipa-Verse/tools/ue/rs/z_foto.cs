// 05/11/2026 agente Z (casas-suspeitas) — fotos FORA DO PLAY (o editor parado; regra: câmera/RenderTexture só fora do Play).
// Pedido em tools/agentes_2026-11-05/Z_casas/foto_arg.txt, uma foto por linha:
//   <x> <y> <z> <ângulo em volta, graus> <distância m> <altura do olho acima do ponto m> <arquivo.png>
// A câmera fica a <distância> do ponto (x,y,z) na direção <ângulo>, olha para o ponto. Câmera e textura temporárias
// (HideAndDontSave), destruídas no fim; a cena não é marcada como alterada.
using UnityEngine; using System.Globalization; using System.Text; using System.Linq;
public static class Script {
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play (fotos daqui são só fora do Play)";
    var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder();
    const string DIR = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/casas-no-chao-2026-11-05b/";
    System.IO.Directory.CreateDirectory(DIR);
    MeshRenderer[] rodapes = null;
    var main = Camera.main;
    var go = new GameObject("z_foto_tmp") { hideFlags = HideFlags.HideAndDontSave };
    var cam = go.AddComponent<Camera>(); if (main) { cam.CopyFrom(main); }
    cam.enabled = false; cam.fieldOfView = 55f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500f;
    var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; rt.hideFlags = HideFlags.HideAndDontSave;
    var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
    try {
      foreach (var l0 in System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Z_casas/foto_arg.txt")) {
        var l = l0.Trim(); if (l.Length == 0 || l.StartsWith("#")) continue; var a = l.Split(' ');
        if (a[0] == "R0" || a[0] == "R1") {   // liga/desliga os rodapés Z_Rodape só para a foto (antes/depois); a cena não é salva aqui
          if (rodapes == null) rodapes = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.name == "Z_Rodape").ToArray();
          foreach (var r in rodapes) r.enabled = a[0] == "R1"; sb.AppendLine(a[0] + " " + rodapes.Length); continue; }
        if (a[0] == "U") {   // U <caminho> <prefixo> : 4 fotos rente (olho 3 cm acima do chão, horizontal), uma por lado da caixa
          var go2 = GameObject.Find(a[1]); if (!go2) { sb.AppendLine("nao achou " + a[1]); continue; }
          var rr = go2.GetComponentsInChildren<MeshRenderer>(false); var bb = rr[0].bounds; foreach (var r in rr) if (!r.transform.name.Contains("LOD1") && !(r.transform.parent && r.transform.parent.name == "Longe")) bb.Encapsulate(r.bounds);
          for (int lado = 0; lado < 4; lado++) {
            var dir = lado == 0 ? Vector3.forward : lado == 1 ? Vector3.right : lado == 2 ? Vector3.back : Vector3.left;
            float ext = Mathf.Abs(dir.x) * bb.extents.x + Mathf.Abs(dir.z) * bb.extents.z;
            var alvo = new Vector3(bb.center.x, 0, bb.center.z) + dir * ext; var cpos = alvo + dir * 2.2f;
            float g = bb.min.y; if (Physics.Raycast(cpos + Vector3.up * (bb.min.y + 3f), Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore)) g = h.point.y;
            cpos.y = g + 0.03f; alvo.y = g + 0.03f;
            cam.transform.SetPositionAndRotation(cpos, Quaternion.LookRotation(alvo - cpos)); cam.targetTexture = rt; cam.Render();
            var pv = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = pv;
            System.IO.File.WriteAllBytes(DIR + a[2] + "_lado" + lado + ".png", tex.EncodeToPNG()); sb.AppendLine("foto " + a[2] + "_lado" + lado + " chao=" + g.ToString("F3")); }
          continue; }
        var p = new Vector3(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci));
        float ang = float.Parse(a[3], ci), dist = float.Parse(a[4], ci), alt = float.Parse(a[5], ci);
        // ângulo livre: o primeiro (a partir do pedido, abrindo ±15°) com visada desimpedida do ponto até a câmera
        Vector3 pos = p; float usado = ang; bool achou = false;
        for (int k = 0; k <= 24 && !achou; k++) { float aa = ang + (k % 2 == 1 ? 1 : -1) * 15f * ((k + 1) / 2);
          var dd = Quaternion.Euler(0, aa, 0) * Vector3.forward; var pp = p + dd * dist + Vector3.up * alt; var o = p + Vector3.up * 0.25f + dd * 0.4f;
          if (!Physics.Linecast(o, pp, ~0, QueryTriggerInteraction.Ignore) && !Physics.CheckSphere(pp, 0.25f, ~0, QueryTriggerInteraction.Ignore)) { pos = pp; usado = aa; achou = true; } }
        if (!achou) pos = p + (Quaternion.Euler(0, ang, 0) * Vector3.forward) * dist + Vector3.up * alt;
        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(p - pos));
        cam.targetTexture = rt; cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = prev;
        System.IO.File.WriteAllBytes(DIR + a[6], tex.EncodeToPNG()); sb.AppendLine("foto " + a[6] + " ang=" + usado.ToString("F0") + (achou ? "" : " (obstruido)"));
      }
    } finally { if (rodapes != null) foreach (var r in rodapes) r.enabled = true; cam.targetTexture = null; Object.DestroyImmediate(go); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
    return sb.ToString();
  }
}
