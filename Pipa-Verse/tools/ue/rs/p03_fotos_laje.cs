// 24/11/2026 (P03): fotos de EDITOR (fora do Play, câmera temporária, nada gravado) das paredes fantasmas da laje do pavilhão
// (Preenchimento_frestas, submalha 21, triângulos altos), antes e depois do p03_frestas_laje.cs. Três pontos medidos em
// cruzar_frestas.tsv (células 19_6, 19_8 e 17_4); abre o núcleo gerado + a célula e as vizinhas. Rótulo das fotos: "@NOME@" (antes/depois).
// Saída: production/qa/evidence/pedidos_2026-11-23/p03_bancos/laje/<rótulo>_<ponto>_{perto,jogador}.png + laje_@NOME@.txt
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ROT = "@NOME@";
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/laje/";
  // (nome, célula x, célula z, ponto da parede fantasma no mundo) — @PONTOS@ é trocado pelo script de rodada a partir do cruzar_frestas.tsv
  static readonly (string n, int cx, int cz, Vector3 p)[] PONTOS = { @PONTOS@ };
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "cena suja aberta: nada feito";
    System.IO.Directory.CreateDirectory(P);
    var sb = new StringBuilder($"P03 laje {ROT} {System.DateTime.Now:dd/MM HH:mm}\n");
    EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity", OpenSceneMode.Single);
    var camGo = new GameObject("p03_cam_tmp"); var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 500f;
    var rt = new RenderTexture(1600, 900, 24); cam.targetTexture = rt;
    foreach (var pt in PONTOS) {
      var abertas = new List<Scene>();
      for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) { var c = $"Assets/PipaVerse/Gerado/Cidade/Setores/Perto_{pt.cx + dx}_{pt.cz + dz}.unity";
        if (System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/" + c)) abertas.Add(EditorSceneManager.OpenScene(c, OpenSceneMode.Additive)); }
      // a câmera fica do lado de fora: do prédio mais perto para o ponto (a parede fantasma fica entre o jogador e a fachada)
      var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.name.StartsWith("Predio") || r.name.StartsWith("LP_")).ToArray();
      var dir = Vector3.forward;
      if (rs.Length > 0) { var maisPerto = rs.OrderBy(r => (r.bounds.ClosestPoint(pt.p) - pt.p).sqrMagnitude).First(); var d = pt.p - maisPerto.bounds.center; d.y = 0; if (d.sqrMagnitude > 0.01f) dir = d.normalized; sb.AppendLine($"{pt.n}: prédio mais perto {maisPerto.name}"); }
      foreach (var (rot, dist) in new[] { ("perto", 3.5f), ("jogador", 9f) }) {
        var pos = pt.p + dir * dist; pos.y = pt.p.y + 1.2f;
        cam.transform.position = pos; cam.transform.LookAt(pt.p);
        cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
        System.IO.File.WriteAllBytes(P + $"{ROT}_{pt.n}_{rot}.png", tex.EncodeToPNG()); Object.DestroyImmediate(tex);
      }
      foreach (var s in abertas) EditorSceneManager.CloseScene(s, true);
    }
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo);
    System.IO.File.WriteAllText(P + $"laje_{ROT}.txt", sb.ToString());
    EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single);   // descarta tudo, sem salvar
    return sb.ToString().Replace("\n", " | ");
  }
}
