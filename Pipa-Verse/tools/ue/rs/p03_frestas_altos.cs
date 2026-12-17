// 24/11/2026 (P03): pente fino do resto do "Preenchimento_frestas" — triângulos que sobem mais de 0,3 m (um piso de fresta é quase
// plano). Para cada um, FORA do Play, com o núcleo + a cena Perto da célula abertos: o centro do triângulo está dentro da caixa de
// outro objeto (coberto/encostado nele: parede, mureta, degrau, laje) ou SOLTO no ar (fantasma visível)? Fotografa até 3 soltos por
// submalha com câmera temporária fora do Play. Nada é gravado. Saída: tools/pedidos_2026-11-23/p03_bancos/frestas_altos.txt + fotos.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string SRC = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset";
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/frestas_altos/";
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (EditorApplication.isPlaying) return "em Play";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "cena suja aberta";
    System.IO.Directory.CreateDirectory(P);
    var m = AssetDatabase.LoadAssetAtPath<Mesh>(SRC); var v = m.vertices;
    var altos = new List<(int sub, Vector3 a, Vector3 b, Vector3 c)>();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s);
      for (int k = 0; k < t.Length; k += 3) { Vector3 a = v[t[k]], b = v[t[k + 1]], c = v[t[k + 2]];
        float lo = Mathf.Min(a.y, b.y, c.y), hi = Mathf.Max(a.y, b.y, c.y); if (hi - lo > 0.3f) altos.Add((s, a, b, c)); } }
    var nuc = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity", OpenSceneMode.Single);
    var sb = new StringBuilder($"triângulos altos (> 0,3 m) no preenchimento: {altos.Count}\n");
    var porSub = new Dictionary<int, int[]>(); var fotosPorSub = new Dictionary<int, int>();
    var camGo = new GameObject("p03_cam_tmp"); var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
    var rt = new RenderTexture(1200, 700, 24); cam.targetTexture = rt;
    foreach (var g in altos.GroupBy(x => new Vector2Int(Mathf.FloorToInt((x.a.x + x.b.x + x.c.x) / 150f), Mathf.FloorToInt((x.a.z + x.b.z + x.c.z) / 150f)))) {
      var path = $"Assets/PipaVerse/Gerado/Cidade/Setores/Perto_{g.Key.x}_{g.Key.y}.unity";
      Scene cena = default; bool abriu = System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/" + path);
      if (abriu) cena = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
      var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                 .Where(r => !r.name.StartsWith("Preenchimento_frestas") && r.bounds.size.y > 0.05f && r.bounds.size.x < 80f && r.bounds.size.z < 80f).ToArray();
      foreach (var x in g) {
        var ce = (x.a + x.b + x.c) / 3f;
        bool coberto = rs.Any(r => { var bb = r.bounds; bb.Expand(0.1f); return bb.Contains(ce); });
        if (!porSub.TryGetValue(x.sub, out var cont)) porSub[x.sub] = cont = new int[2];
        cont[coberto ? 0 : 1]++;
        if (!coberto) { fotosPorSub.TryGetValue(x.sub, out var nf);
          sb.AppendLine($"  SOLTO sub {x.sub} célula {g.Key} centro {ce} y {Mathf.Min(x.a.y, x.b.y, x.c.y):0.00}–{Mathf.Max(x.a.y, x.b.y, x.c.y):0.00}");
          if (nf < 3) { fotosPorSub[x.sub] = nf + 1;
            cam.transform.position = ce + new Vector3(2.5f, 1.2f, 2.5f); cam.transform.LookAt(ce); cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(1200, 700, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1200, 700), 0, 0); tex.Apply(); RenderTexture.active = null;
            System.IO.File.WriteAllBytes(P + $"sub{x.sub}_{nf}.png", tex.EncodeToPNG()); Object.DestroyImmediate(tex); } }
      }
      if (abriu) EditorSceneManager.CloseScene(cena, true);
    }
    foreach (var kv in porSub.OrderBy(k => k.Key)) sb.Insert(0, $"sub {kv.Key}: coberto/encostado {kv.Value[0]}, SOLTO {kv.Value[1]}\n");
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p03_bancos/frestas_altos.txt", sb.ToString());
    EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single);
    return string.Join(" | ", porSub.OrderBy(k => k.Key).Select(kv => $"sub {kv.Key}: coberto {kv.Value[0]} solto {kv.Value[1]}"));
  }
}
