// 04/12/2026 (ep. 6): SÓ NO PLAY, só leitura. Morador da cidade 36 andando com o pé parado no referencial da raiz (medidor v2: 29 janelas
// seguidas, raiz 1,21 m/s, pé local 0): o grafo avança? modo, tocando, tempo do clipe, Animator ligado, entrada do LOD. 40 quadros → congelado36.txt
using System.Collections; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Playables;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora"; Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(L()); return "lendo"; }
  static object F(object o, string n) { var f = o?.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance); return f?.GetValue(o); }
  static IEnumerator L() { var sb = new StringBuilder(); var nomes = new[] { "Morador da cidade 36", "Empinador_Caio", "Morador da cidade 34" };
    var lod = Object.FindFirstObjectByType<PipaVerse.LodPersonagens>(); var lista = F(lod, "anims") as IList;
    for (int q = 0; q < 40; q++) { yield return new WaitForEndOfFrame();
      foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => nomes.Contains(x.name))) {
        var g = (PlayableGraph)F(p, "graph"); var an = p.Animator; var L = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
        string ls = "-"; if (lista != null) foreach (var it in lista) if (F(it, "p") as PipaVerse.Personagem == p) ls = $"cada{F(it, "cada")} meu{F(it, "meu")} acc{F(it, "acc")} maxDt{F(it, "maxDt")} a={(F(it, "a") as Animator)?.name}";
        var Ll = L != null ? p.transform.InverseTransformPoint(L.position) : Vector3.zero;
        sb.AppendLine($"{p.name} q{Time.frameCount} pers.on={p.isActiveAndEnabled} clip={p.ClipeReal}({p.Animacao}) t={p.Tempo:0.000} modo={(g.IsValid() ? g.GetTimeUpdateMode().ToString() : "inválido")} tocando={(g.IsValid() && g.IsPlaying())} anim={(an != null ? an.name + " on" + an.enabled + " ativo" + an.gameObject.activeInHierarchy + " bound" + an.hasBoundPlayables : "null")} Lloc=({Ll.x:0.000},{Ll.y:0.000},{Ll.z:0.000}) raiz={p.transform.position:F2} lod[{ls}] comps={string.Join(",", p.GetComponents<MonoBehaviour>().Where(c => !c.enabled).Select(c => c.GetType().Name + "(off)"))}"); } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/congelado36.txt", sb.ToString()); } }
