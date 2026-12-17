// Foto de comparação dos NPCs: em fila, Genies (fila de trás) x nosso (fila da frente), os dois com o visual do jogo (tintas e
// adereços do _visual.json), na qualidade que os NPCs usam (baixa). Lote em tools/ue/npcs_lote.txt (0, 1, 2...: 7 por foto).
using UnityEngine; using UnityEditor; using System; using System.Linq; using System.Reflection; using System.Collections.Generic; using Cysharp.Threading.Tasks; using Genies.Sdk; using PipaVerse.AvatarProprio;
public static class Script {
  const int PorFoto = 7;
  static double t0; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw, facing0; static string arq;
  static readonly List<(GameObject nosso, ManagedAvatar g)> fila = new List<(GameObject, ManagedAvatar)>();
  public static string Run() { if (!Application.isPlaying) return "fora";
    int lote = int.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/npcs_lote.txt").Trim());
    foreach (var g in GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t && t.name.StartsWith("FilaNpc_")).Select(t => t.gameObject).ToList()) UnityEngine.Object.Destroy(g);
    var fichas = Resources.LoadAll<TextAsset>("GeniesNpcs").Where(t => !t.name.EndsWith("_visual")).OrderBy(t => t.name).Skip(lote * PorFoto).Take(PorFoto).ToList();
    if (fichas.Count == 0) return "fim dos lotes";
    j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var sol = RenderSettings.sun ? RenderSettings.sun.transform.forward : Vector3.forward; sol.y = 0; sol.Normalize();
    facing0 = Mathf.Atan2(-sol.x, sol.z); var f = PipaVerse.Tri.Frente(facing0); yaw = Mathf.Atan2(f.x, -f.z);
    arq = $"npcs_lote{lote}";
    Montar(fichas).Forget();
    return $"lote {lote}: " + string.Join(", ", fichas.Select(x => x.name));
  }
  static async UniTaskVoid Montar(List<TextAsset> fichas) {
    fila.Clear();
    if (!AvatarSdk.IsLoggedIn) await PipaVerse.Avatares.AvatarJogador.Entrar();   // o jogo não loga mais na Genies; só a ferramenta
    foreach (var ta in fichas) {
      var vis = Resources.Load<TextAsset>("GeniesNpcs/" + ta.name + "_visual");
      var v = vis ? JsonUtility.FromJson<PipaVerse.Avatares.NpcsGenies.Visual>(vis.text) : null;
      var n = MontadorAvatar.Montar(ta.text, "FilaNpc_N_" + ta.name, null, true);
      var g = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = ta.text, AvatarName = "FilaNpc_G_" + ta.name, TargetLods = new[] { AvatarLods.Low } });
      g.Root.name = "FilaNpc_G_" + ta.name;
      fila.Add((n, g));
      if (v != null) { PipaVerse.Avatares.NpcsGenies.AplicarVisual(n.transform, n.GetComponentInChildren<Animator>(), v); PipaVerse.Avatares.NpcsGenies.AplicarVisual(g.Root.transform, g.Animator, v); }
    }
    float t = 0; while (t < 12) { await UniTask.Yield(); t += Time.unscaledDeltaTime; }   // Genies termina de montar, tintas aplicam
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
  }
  static void T() {
    rig.yaw = yaw; rig.distancia = 6.2f; rig.pitch = 0.16f; j.facing = facing0 + Mathf.PI;
    var cam = Camera.main.transform; var frente = -cam.forward; frente.y = 0; frente.Normalize();
    var rot = Quaternion.LookRotation(frente); var dir = cam.right; dir.y = 0; dir.Normalize();
    var centro = j.transform.position - frente * 1.2f;
    for (int i = 0; i < fila.Count; i++) {
      float x = (i - (fila.Count - 1) * 0.5f) * 0.85f;
      if (fila[i].nosso) fila[i].nosso.transform.SetPositionAndRotation(centro + dir * x + frente * 0.9f, rot);
      if (fila[i].g?.Root) fila[i].g.Root.transform.SetPositionAndRotation(centro + dir * x - frente * 0.9f, rot);
    }
    if (EditorApplication.timeSinceStartup - t0 < 2.0) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/{arq}.png", 1);
  }
}
