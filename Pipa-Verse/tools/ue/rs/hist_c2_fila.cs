// 16/10/2026 Cap. 2: fila da Bia, do Bruninho e de Os da Vila (fichas hist_*) para o Eduardo aprovar. Arg = distância da câmera.
// qualidade que os NPCs usam. Lote em tools/ue/npcs_lote.txt (9 por foto). Foto: tools/ue/npcs_nossos_lote<N>.png
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script {
  const int PorFoto = 9;
  static double t0; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw, facing0; static string arq; static float D = 6f; static bool feito; static Transform avjR; static Vector3 escalaAvj = Vector3.one; static readonly List<Renderer> escondidos = new List<Renderer>();
  static readonly List<GameObject> fila = new List<GameObject>();
  public static string Run() { if (!Application.isPlaying) return "fora";
    int lote = 0; float dist = float.Parse("@ARG@", System.Globalization.CultureInfo.InvariantCulture);
    foreach (var g in fila) if (g) Object.Destroy(g); fila.Clear();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t && t.name.StartsWith("FilaNossa_")).ToList()) Object.Destroy(t.gameObject);
    var fichas = new[] { "hist_bia", "hist_bruninho", "hist_vila_1", "hist_vila_2", "hist_vila_3", "hist_vila_4" }.Select(n => new TextAsset(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/GeniesNpcs/" + n + ".json")) { name = n }).ToList();
    if (fichas.Count == 0) return "fim dos lotes";
    foreach (var ta in fichas) {
      var n = MontadorAvatar.Montar(ta.text, "FilaNossa_" + ta.name, null, true);
      var vis = new TextAsset(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/GeniesNpcs/" + ta.name + "_visual.json"));
      if (vis) PipaVerse.Avatares.NpcsGenies.AplicarVisual(n.transform, n.GetComponentInChildren<Animator>(), JsonUtility.FromJson<PipaVerse.Avatares.NpcsGenies.Visual>(vis.text));
      var pj = Object.FindFirstObjectByType<PipaVerse.Jogador>().GetComponent<PipaVerse.Personagem>();
      if (pj) { var pn = n.AddComponent<PipaVerse.Personagem>(); pn.Reconfigurar(pj.clipes, pj.metaJson, "idle_peso"); }
      fila.Add(n);
    }
    Time.timeScale = 1f;
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var sol = RenderSettings.sun ? RenderSettings.sun.transform.forward : Vector3.forward; sol.y = 0; sol.Normalize();
    facing0 = Mathf.Atan2(-sol.x, sol.z); var f = PipaVerse.Tri.Frente(facing0); yaw = Mathf.Atan2(f.x, -f.z);
    arq = "cap2_personagens_" + dist.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); D = dist;
    escondidos.Clear(); var avj = j.GetComponent<PipaVerse.Avatares.AvatarJogador>(); avjR = avj ? avj.Raiz : null; foreach (var r in j.GetComponentsInChildren<Renderer>().Concat(avj && avj.Raiz ? avj.Raiz.GetComponentsInChildren<Renderer>() : new Renderer[0])) if (r.enabled) { r.forceRenderingOff = true; escondidos.Add(r); }
    typeof(PipaVerse.Jogo).GetField("everLocked", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(jogo, true);
    feito = false; t0 = EditorApplication.timeSinceStartup; jogo.StartCoroutine(Rotina());
    return $"lote {lote}: " + string.Join(", ", fichas.Select(x => x.name));
  }
  static System.Collections.IEnumerator Rotina() { var fim = EditorApplication.timeSinceStartup + 9; while (EditorApplication.timeSinceStartup < fim) { T(); yield return null; } }
  static void T() { try { T2(); } catch (System.Exception e) { EditorApplication.update -= T; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/erro_T.txt", e.ToString()); } }
  static void T2() {
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/batida.txt", (EditorApplication.timeSinceStartup - t0).ToString("0.0") + " feito=" + feito);
    rig.yaw = yaw; rig.distancia = D; rig.pitch = D < 3f ? -0.06f : (D < 4f ? 0.02f : 0.14f); j.facing = facing0 + Mathf.PI;
    var cam = Camera.main.transform; var frente = -cam.forward; frente.y = 0; frente.Normalize();
    var rot = Quaternion.LookRotation(frente); var dir = cam.right; dir.y = 0; dir.Normalize();
    var esp = D < 3f ? 0.5f : (D < 4f ? 0.62f : 0.8f); var centro = j.transform.position - frente * 0.3f;
    for (int i = 0; i < fila.Count; i++) if (fila[i]) fila[i].transform.SetPositionAndRotation(centro + dir * ((i - (fila.Count - 1) * 0.5f) * esp), rot);
    foreach (var r in escondidos) if (r && EditorApplication.timeSinceStartup - t0 <= 7.0) r.forceRenderingOff = true;
    if (EditorApplication.timeSinceStartup - t0 < 6.0) return;
    if (EditorApplication.timeSinceStartup - t0 > 7.0) { foreach (var r in escondidos) if (r) r.forceRenderingOff = false; return; }
    if (feito) return; feito = true;   // tempo das tintas (TingirRoupas) aplicarem
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/{arq}.png", 1);
  }
}
