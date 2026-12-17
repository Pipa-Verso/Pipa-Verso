// #1 diagnóstico (só em Play, volta tudo no fim): mede o desvio dos ossos *Dyn* do cabelo em relação ao repouso (bindpose),
// foto com a dinâmica ligada, desliga DynamicsParticle/Link e restaura a rotação de repouso, foto, e religa.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script { static double t0; static int fase; static List<Behaviour> din; static Dictionary<Transform, Quaternion> rep; static string res;
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).Where(a => a.GetComponent<PipaVerse.Morador>() == null && a.Raiz).OrderBy(a => (a.Raiz.position - j.transform.position).sqrMagnitude).First();
    din = av.Raiz.GetComponentsInChildren<Behaviour>(true).Where(b => b && b.GetType().FullName.StartsWith("Genies.Components.Dynamics")).ToList();
    rep = new Dictionary<Transform, Quaternion>();
    foreach (var smr in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var bp = smr.sharedMesh.bindposes; var bs = smr.bones;
      for (int i = 0; i < bs.Length; i++) if (bs[i] && bs[i].name.Contains("Dyn") && !rep.ContainsKey(bs[i]) && bs[i].parent) {
        // repouso local = (bind do pai)^-1 * bind do osso; bind do pai: procura o pai na lista
        int ip = System.Array.IndexOf(bs, bs[i].parent); if (ip < 0) continue;
        var mPai = bp[ip].inverse; var mOsso = bp[i].inverse; rep[bs[i]] = (mPai.inverse * mOsso).rotation; } }
    var desv = rep.Select(kv => Quaternion.Angle(kv.Key.localRotation, kv.Value)).ToList();
    res = $"dinâmica: {din.Count} comps; ossos Dyn com repouso {rep.Count}; desvio médio {(desv.Count > 0 ? desv.Average() : 0):F0}°, máx {(desv.Count > 0 ? desv.Max() : 0):F0}°";
    t0 = EditorApplication.timeSinceStartup; fase = 0; EditorApplication.update -= Tick; EditorApplication.update += Tick; return res; }
  static void Foto(string n) => ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/{n}.png", 2);
  static void Tick() { if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    double t = EditorApplication.timeSinceStartup - t0;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var f = PipaVerse.Tri.Frente(j.facing); var lado = new Vector3(f.z, 0, -f.x); rig.yaw = Mathf.Atan2(lado.x, -lado.z); rig.distancia = 1.6f; rig.pitch = -0.38f;
    if (fase >= 2 && fase < 4) foreach (var kv in rep) kv.Key.localRotation = kv.Value;
    if (fase == 0 && t > 1.0) { Foto("din_ligada"); fase = 1; }
    else if (fase == 1 && t > 1.6) { foreach (var b in din) b.enabled = false; fase = 2; }
    else if (fase == 2 && t > 2.4) { Foto("din_desligada"); fase = 3; }
    else if (fase == 3 && t > 3.0) { foreach (var b in din) b.enabled = true; fase = 4; EditorApplication.update -= Tick; } } }
