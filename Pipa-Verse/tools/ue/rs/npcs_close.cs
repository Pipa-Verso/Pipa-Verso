// Fila dos NPCs montados SÓ pelo catálogo próprio (sem Genies no projeto), com o visual do jogo (tintas e adereços), na
// qualidade que os NPCs usam. Lote em tools/ue/npcs_lote.txt (9 por foto). Foto: tools/ue/npcs_nossos_lote<N>.png
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script {
  const int PorFoto = 3;
  static double t0; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw, facing0; static string arq;
  static readonly List<GameObject> fila = new List<GameObject>();
  public static string Run() { if (!Application.isPlaying) return "fora";
    int lote = int.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/npcs_lote.txt").Trim());
    foreach (var g in fila) if (g) Object.Destroy(g); fila.Clear();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t && t.name.StartsWith("FilaNossa_")).ToList()) Object.Destroy(t.gameObject);
    var fichas = Resources.LoadAll<TextAsset>("GeniesNpcs").Where(t => !t.name.EndsWith("_visual")).OrderBy(t => t.name).Skip(lote * PorFoto).Take(PorFoto).ToList();
    if (fichas.Count == 0) return "fim dos lotes";
    foreach (var ta in fichas) {
      var n = MontadorAvatar.Montar(ta.text, "FilaNossa_" + ta.name, null, true);
      var vis = Resources.Load<TextAsset>("GeniesNpcs/" + ta.name + "_visual");
      if (vis) PipaVerse.Avatares.NpcsGenies.AplicarVisual(n.transform, n.GetComponentInChildren<Animator>(), JsonUtility.FromJson<PipaVerse.Avatares.NpcsGenies.Visual>(vis.text));
      fila.Add(n);
    }
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var sol = RenderSettings.sun ? RenderSettings.sun.transform.forward : Vector3.forward; sol.y = 0; sol.Normalize();
    facing0 = Mathf.Atan2(-sol.x, sol.z); var f = PipaVerse.Tri.Frente(facing0); yaw = Mathf.Atan2(f.x, -f.z);
    arq = $"npcs_close_lote{lote}";
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"lote {lote}: " + string.Join(", ", fichas.Select(x => x.name));
  }
  static void T() {
    rig.yaw = yaw; rig.distancia = 2.2f; rig.pitch = 0.05f; j.facing = facing0 + Mathf.PI;
    var cam = Camera.main.transform; var frente = -cam.forward; frente.y = 0; frente.Normalize();
    var rot = Quaternion.LookRotation(frente); var dir = cam.right; dir.y = 0; dir.Normalize();
    var centro = j.transform.position - frente * 0.4f;
    for (int i = 0; i < fila.Count; i++) if (fila[i]) fila[i].transform.SetPositionAndRotation(centro + dir * ((i - (fila.Count - 1) * 0.5f) * 0.62f) + frente * 0.6f, rot);
    if (EditorApplication.timeSinceStartup - t0 < 6.0) return; EditorApplication.update -= T;   // tempo das tintas (TingirRoupas) aplicarem
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/{arq}.png", 1);
  }
}
