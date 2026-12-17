// 16/10/2026: no avatar da CRIAÇÃO, define um traço em +1 e mede os ossos daquele traço logo após e depois de 30 atualizações
// (se o Animator desfaz a mudança, o "depois" volta ao valor antigo).
using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine; using UnityEditor;
public static class Script {
  const string Arq = "Temp/tracos_ossos.txt";
  static List<(Transform t, Vector3 s0, Vector3 p0)> lista; static string p1; static int q; static PipaVerse.AvatarProprio.AvatarMontado m; static string id;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (System.IO.File.Exists(Arq)) { var r = System.IO.File.ReadAllText(Arq); System.IO.File.Delete(Arq); return r; }
    var c = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(x => x.GetType().Name == "CriacaoGenies");
    var av = (PipaVerse.Avatares.AvatarJogador)c.GetType().GetField("avatar", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
    m = av.Montado; id = System.IO.File.Exists("Temp/traco_id.txt") ? System.IO.File.ReadAllText("Temp/traco_id.txt").Trim() : "Body_ShoulderBroadness";
    var at = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia.atributos.First(a => a.id == id);
    var nomes = new HashSet<string>(at.mais.Where(a => a.escala.magnitude > 0.05f || a.posicao.magnitude > 0.005f).Select(a => a.osso));
    var anim = m.GetComponentInChildren<Animator>();
    lista = m.GetComponentsInChildren<Transform>(true).Where(t => nomes.Contains(t.name)).Select(t => (t, t.localScale, t.localPosition)).ToList();
    m.DefinirAtributo(id, 1f);
    p1 = $"traço={id} ossos={lista.Count} animator={(anim != null ? anim.enabled + " clip=" + anim.runtimeAnimatorController : "nenhum")} | logo após: " + Medir();
    q = 0; EditorApplication.update -= T; EditorApplication.update += T;
    return p1 + " — rode de novo";
  }
  static string Medir() => string.Join(", ", lista.Take(4).Select(x => $"{x.t.name} esc {x.s0.x:F2}→{x.t.localScale.x:F2}"));
  static void T() {
    if (++q < 30) return; EditorApplication.update -= T;
    var d = Medir(); m.DefinirAtributo(id, 0f);
    System.IO.File.WriteAllText(Arq, p1 + " | depois de 30 atualizações: " + d);
  }
}
