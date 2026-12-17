// 24/11/2026 (P03): fotos FORA do Play (o Play da cidade não cabe na memória do PC agora: commit > 85 % → .PARAR_MEMORIA).
// Abre o núcleo gerado + a cena Perto de cada objeto, roda o MESMO conserto do jogo (ColisorDoSetorNoObjeto.Assumir) e fotografa com
// uma câmera temporária FORA do Play, na altura do olho (1,6 m), de perto e de mais longe, como o jogador vê. Nada é gravado.
// Lista: Banco_027@Perto_13_1|Banco_025@Perto_13_1|Banco_passeio_012@Perto_13_1|Banco.003@Perto_10_5|Banco_alameda_12@Perto_14_7|Banco_bosque_10@Perto_12_8|Banco_madeira1.007@Perto_6_5|Banco_madeira2.004@Perto_6_5|Banco_palco_2@Perto_13_7|Poste_rua_001@Perto_11_2|LP_137_pr_dio_para_sketchfab@Perto_8_10|LP_93_mega_moduler_apartment_building@Perto_8_7|LP_55_textured_3_story_plaster_building@Perto_8_8|LP_Predio1@Perto_1_5 (nome@Perto_x_y ou nome@Perto_x_y@x;z para prédios). Saída: production/qa/evidence/pedidos_2026-11-23/p03_bancos/editor_fotos/
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Text;
public static class Script {
  const string LISTA = "Banco_027@Perto_13_1|Banco_025@Perto_13_1|Banco_passeio_012@Perto_13_1|Banco.003@Perto_10_5|Banco_alameda_12@Perto_14_7|Banco_bosque_10@Perto_12_8|Banco_madeira1.007@Perto_6_5|Banco_madeira2.004@Perto_6_5|Banco_palco_2@Perto_13_7|Poste_rua_001@Perto_11_2|LP_137_pr_dio_para_sketchfab@Perto_8_10|LP_93_mega_moduler_apartment_building@Perto_8_7|LP_55_textured_3_story_plaster_building@Perto_8_8|LP_Predio1@Perto_1_5";
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/editor_fotos/";
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "cena suja aberta: nada feito";
    System.IO.Directory.CreateDirectory(P);
    var nuc = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity", OpenSceneMode.Single);
    var rel = new StringBuilder();
    var camGo = new GameObject("p03_camera_foto_temporaria"); var cam = camGo.AddComponent<Camera>();
    cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600f;
    var rt = new RenderTexture(1600, 900, 24); cam.targetTexture = rt;
    var sol = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
    foreach (var g in LISTA.Split('|').Select(s => s.Split('@')).GroupBy(a => a[1])) {
      // a célula e as vizinhas (o fundo da foto)
      var p = g.Key.Split('_'); int cx = int.Parse(p[1]), cz = int.Parse(p[2]);
      var abertas = new System.Collections.Generic.List<Scene>();
      for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) {
        var cam_ = $"Assets/PipaVerse/Gerado/Cidade/Setores/Perto_{cx + dx}_{cz + dz}.unity";
        if (System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/" + cam_)) abertas.Add(EditorSceneManager.OpenScene(cam_, OpenSceneMode.Additive)); }
      var cena = abertas.First(s => s.name == g.Key);
      foreach (var a in g) {
        string nome = a[0];
        var go = cena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).FirstOrDefault(x => x.name == nome);
        if (go == null) { rel.AppendLine($"{nome}: NÃO ACHADO"); continue; }
        string cols = "";
        if (!go.GetComponents<Collider>().Any(c => c.enabled && !c.isTrigger)) PipaVerse.GTA4.ColisorDoSetorNoObjeto.Assumir(go);
        cols = string.Join(",", go.GetComponents<Collider>().Where(c => c.enabled && !c.isTrigger).Select(c => c.GetType().Name));
        var rs = go.GetComponentsInChildren<Renderer>(); var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.one);
        foreach (var r in rs) b.Encapsulate(r.bounds);
        var fr = new Vector3(go.transform.forward.x, 0, go.transform.forward.z); if (fr.sqrMagnitude < 0.01f) fr = Vector3.forward; fr.Normalize();
        var lado = Vector3.Cross(Vector3.up, fr).normalized;
        float tam = Mathf.Max(b.size.x, b.size.z, b.size.y);
        foreach (var (rot, dist, desl) in new[] { ("perto", 1.6f + tam * 0.9f, 0.8f), ("jogador", 5f + tam * 1.6f, 1.5f) }) {
          var olhoXZ = new Vector3(b.center.x, 0, b.center.z) + fr * dist + lado * desl;
          float chao = Physics.Raycast(olhoXZ + Vector3.up * 60f, Vector3.down, out var h, 120f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : go.transform.position.y;
          cam.transform.position = new Vector3(olhoXZ.x, chao + 1.6f, olhoXZ.z);
          cam.transform.LookAt(b.center);
          cam.Render();
          RenderTexture.active = rt; var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
          System.IO.File.WriteAllBytes(P + $"{nome}_{rot}.png", tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        }
        rel.AppendLine($"{nome} ({g.Key}) pos={go.transform.position} colisores próprios=[{cols}] caixa={b.size}");
      }
      foreach (var s in abertas) EditorSceneManager.CloseScene(s, true);
    }
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo);
    System.IO.File.WriteAllText(P + "fotos.txt", rel.ToString());
    EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single);   // descarta tudo, sem salvar
    return rel.ToString().Replace("\n", " | ");
  }
}
