// T27 (23/11): mede, a cada 10 quadros por N s, a distância da câmera (primeira pessoa) até os ossos dos braços e se estão na tela.
// ARG = "N nome" | "ler nome". Grava em tools/pedidos_2026-11-22/t27_primeira_pessoa_pipa/medidas/<nome>.txt
using UnityEngine; using UnityEditor; using System.Reflection; using System.Text; using PipaVerse;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t27_primeira_pessoa_pipa/medidas/";
  static double fim; static string arq; static StringBuilder log = new StringBuilder(); static int q; static float minD = 9; static string minB = "";
  static readonly HumanBodyBones[] OSSOS = { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand };
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  public static string Run() {
    var a = ARG.Split(' ');
    if (a[0] == "ler") return System.IO.File.Exists(D + a[1] + ".txt") ? System.IO.File.ReadAllText(D + a[1] + ".txt") : "sem log";
    arq = D + a[1] + ".txt"; log.Clear(); q = 0; minD = 9; fim = EditorApplication.timeSinceStartup + float.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture);
    EditorApplication.update -= Q; EditorApplication.update += Q; return "braco " + ARG;
  }
  static void Q() {
    var j = Application.isPlaying ? Object.FindFirstObjectByType<Jogo>() : null;
    if (j == null || EditorApplication.timeSinceStartup > fim) { EditorApplication.update -= Q; log.Insert(0, $"menor distancia camera-osso {minD:F3} m ({minB})\n"); System.IO.File.WriteAllText(arq, log.ToString()); return; }
    if (++q % 10 != 0) return;
    var rig = (CameraRig)G(j, "rig"); var cam = rig.camera; var av = G(j, "avatarJogador") as PipaVerse.Avatares.AvatarJogador; var pj = (Pipa)G(j, "pipa");
    var an = av != null ? av.AnimatorVisivel : null; if (an == null || !an.isHuman) { log.AppendLine("sem animator"); return; }
    var sb = new StringBuilder($"{pj.state} pitch={rig.pitch * Mathf.Rad2Deg:F0} ");
    foreach (var o in OSSOS) { var b = an.GetBoneTransform(o); if (b == null) continue; float d = Vector3.Distance(b.position, cam.transform.position); var vp = cam.WorldToViewportPoint(b.position);
      if (d < minD) { minD = d; minB = o.ToString(); } sb.Append($"{o}={d:F2}m({vp.x:F1},{vp.y:F1},{vp.z:F2}) "); }
    log.AppendLine(sb.ToString());
  }
}
