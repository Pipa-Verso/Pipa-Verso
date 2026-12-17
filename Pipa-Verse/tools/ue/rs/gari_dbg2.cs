using UnityEngine; using System.Linq; using System.Reflection; using UnityEditor;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static string s = ""; static int n; static PipaVerse.VarredorPraca vp; static PipaVerse.Morador g;
  public static string Run() {
    g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
    vp = g.GetComponent<PipaVerse.VarredorPraca>(); s = ""; n = 0; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static int ult = -1;
  static void T() {
    var a = (Animator)G(vp, "anim"); float t = (float)G(vp, "tAtual"); int q = Mathf.RoundToInt(t * 30);
    if (q != 0 && q != 18 && q != 36 && q != 54 || q == ult) return; ult = q;
    var r = g.transform; float k = a.transform.lossyScale.x;
    string L(HumanBodyBones b) { var p = r.InverseTransformPoint(a.GetBoneTransform(b).position) / k; return $"({p.x:F3},{p.y:F3},{p.z:F3})"; }
    s += $"q{q} quadril{L(HumanBodyBones.Hips)} pulsoD{L(HumanBodyBones.RightHand)} pulsoE{L(HumanBodyBones.LeftHand)} cabeca{L(HumanBodyBones.Head)} peD{L(HumanBodyBones.RightFoot)} | ";
    if (++n >= 4) { EditorApplication.update -= T; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/gari/dbg2.txt", s); }
  } }
