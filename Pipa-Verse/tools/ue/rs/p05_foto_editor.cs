// P05 (24/11): foto no EDITOR, FORA do Play, para célula cujo Play estoura a memória. ARG = célula ("14_2").
// Abre Perto_<cel> em modo aditivo (sem gravar), põe câmera e sol TEMPORÁRIOS (fora do Play), fotografa cada tomada da célula
// (de perto olhando a cruzeta + na altura do jogador), apaga câmera/sol e fecha a cena sem gravar.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.IO; using System.Text;
public static class Script {
  const string ARG = "@ARG@";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p05_postes_fios/";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/";
  [System.Serializable] class Tom { public string n, cel; public float[] p, alvo; public float pitch, dist; }
  [System.Serializable] class Lista { public Tom[] itens; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var IC = System.Globalization.CultureInfo.InvariantCulture;
    var lst = File.ReadAllLines(DIR + "tomadas.txt").Where(l => l.Length > 3).Select(l => l.Split('|')).Where(c => c[1] == ARG)
      .Select(c => new Tom { n = c[0], cel = c[1], p = c[2].Split(',').Select(x => float.Parse(x, IC)).ToArray(), alvo = c[3].Split(',').Select(x => float.Parse(x, IC)).ToArray() }).ToList();
    var cam = "Assets/PipaVerse/Gerado/Cidade/Setores/Perto_" + ARG + ".unity"; if (!File.Exists(cam)) return "ERRO: sem " + cam;
    var cena = EditorSceneManager.OpenScene(cam, OpenSceneMode.Additive); var sb = new StringBuilder();
    var go = new GameObject("p05_cam_temp"); var c = go.AddComponent<Camera>(); c.fieldOfView = 60; c.nearClipPlane = 0.1f; c.farClipPlane = 600;
    var lg = new GameObject("p05_sol_temp"); var sol = lg.AddComponent<Light>(); sol.type = LightType.Directional; sol.intensity = 1.2f; lg.transform.rotation = Quaternion.Euler(50, -30, 0);
    SceneManager.MoveGameObjectToScene(go, cena); SceneManager.MoveGameObjectToScene(lg, cena);   // nada vai para a Abertura (fica limpa)
    var rt = new RenderTexture(1280, 720, 24); c.targetTexture = rt;
    foreach (var t in lst) {
      var alvo = new Vector3(t.alvo[0], t.p[1] - 1f, t.alvo[1]); var olho = new Vector3(t.p[0], t.p[1] + 0.6f, t.p[2]);
      var mira = alvo + Vector3.up * (t.n.EndsWith("_perto") ? 7.5f : 4f);
      go.transform.position = olho; go.transform.LookAt(mira); c.Render();
      RenderTexture.active = rt; var tx = new Texture2D(1280, 720, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tx.Apply(); RenderTexture.active = null;
      File.WriteAllBytes(FOTOS + "editor_" + t.n + ".png", tx.EncodeToPNG()); Object.DestroyImmediate(tx);
      sb.Append($"editor_{t.n}: olho {olho:F1} mira {mira:F1}\n");
    }
    c.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(go); Object.DestroyImmediate(lg);
    EditorSceneManager.CloseScene(cena, true);
    File.WriteAllText(DIR + "medidas/editor_" + ARG + "_log.txt", sb.ToString()); return $"{lst.Count} fotos no editor ({ARG})\n" + sb;
  }
}
