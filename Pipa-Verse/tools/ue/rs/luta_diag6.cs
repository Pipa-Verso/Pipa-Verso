using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  static System.Text.StringBuilder sb = new System.Text.StringBuilder(); static double t0; static PipaVerse.Morador npc; static int n;
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    npc = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("bebendo"));
    var f = npc.transform.forward; f.y = 0; f.Normalize(); j.Teleportar(npc.transform.position + f * 1.3f); j.facing = PipaVerse.Tri.YawDe(-f);
    sb.Clear(); t0 = EditorApplication.timeSinceStartup; n = 0; EditorApplication.update -= T; EditorApplication.update += T; return "ok";
  }
  static void T() {
    double t = EditorApplication.timeSinceStartup - t0; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var g = j.GetComponent<PipaVerse.Golpes>();
    if (n == 0 && t > 0.5) { sb.AppendLine("bater " + g.Bater()); n = 1; }
    if (n == 1) {
      var op = g.GetType().GetField("ossoPonta", BF).GetValue(g) as Transform; var an = PipaVerse.CorpoLuta.Anim(j);
      var head = PipaVerse.CorpoLuta.Anim(npc).GetBoneTransform(HumanBodyBones.Head).position;
      var hand = an.GetBoneTransform(HumanBodyBones.LeftMiddleProximal).position; var hips = an.GetBoneTransform(HumanBodyBones.Hips).position;
      sb.AppendLine($"{t:0.00} {j.PoseClipe} q{j.PoseQuadro:0.0} peso{j.PosePeso:0.00} jog {j.transform.position} hips {hips} mao {hand} op {(op != null ? op.position.ToString() : "-")} cab {head} d={(hand-head).magnitude:0.00}");
      if (t > 1.6) { EditorApplication.update -= T; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/diag6.txt", sb.ToString()); n = 2; }
    }
  }
}
