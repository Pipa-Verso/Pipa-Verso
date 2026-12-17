// 04/12/2026 (ep. 6): SÓ NO PLAY, só leitura. Empinador_Bento 2 anda com o pé parado no referencial da raiz (medidor: 31 janelas, 0,80 m/s,
// 'andar_natural'). 60 quadros: pé local, raiz, clipe/tempo/modo do grafo, LOD, EmpinarComoJogador (andando, pernas, clipe, peso, souFonte,
// prioridade, movel/PernasAndando/VelocidadeReal/agente), guarda do Personagem, PoseCalculadaGenies (fonte, PoseAtiva, pernas, temSnapshot),
// Animators no corpo e quem move o transform (componentes ligados). Grava bento.txt.
using System.Collections; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Playables;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora"; Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(L()); return "lendo → bento.txt"; }
  static object F(object o, string n) { if (o == null) return null; var t = o.GetType(); while (t != null) { var f = t.GetField(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance); if (f != null) return f.GetValue(o); var pr = t.GetProperty(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance); if (pr != null) return pr.GetValue(o); t = t.BaseType; } return "?"; }
  static IEnumerator L() { var sb = new StringBuilder();
    var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == "Empinador_Bento 2");
    if (p == null) { System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/bento.txt", "sem Bento 2"); yield break; }
    var lod = Object.FindFirstObjectByType<PipaVerse.LodPersonagens>(); var lista = F(lod, "anims") as IList;
    var ecj = p.GetComponent<PipaVerse.EmpinarComoJogador>(); var pcg = p.GetComponentInChildren<PipaVerse.PoseCalculadaGenies>(true);
    sb.AppendLine($"animators: {string.Join(", ", p.GetComponentsInChildren<Animator>(true).Select(a => a.name + "#" + a.GetInstanceID() + (a.enabled ? "" : "(off)") + (a == p.Animator ? "[p.Animator]" : "")))}");
    sb.AppendLine("comps ligados: " + string.Join(",", p.GetComponents<MonoBehaviour>().Where(c => c.enabled).Select(c => c.GetType().Name)));
    var movel = F(ecj, "movel") as Component;
    var L = p.Animator.GetBoneTransform(HumanBodyBones.LeftFoot); var hip = p.Animator.GetBoneTransform(HumanBodyBones.Hips);
    for (int q = 0; q < 60; q++) { yield return new WaitForEndOfFrame();
      var g = (PlayableGraph)F(p, "graph"); var Ll = p.transform.InverseTransformPoint(L.position); var Hl = p.transform.InverseTransformPoint(hip.position);
      string ls = "-"; if (lista != null) foreach (var it in lista) if (F(it, "p") as PipaVerse.Personagem == p) ls = $"cada{F(it, "cada")} meu{F(it, "meu")}";
      var fonte = F(pcg, "jogador");
      sb.AppendLine($"q{Time.frameCount} Lloc=({Ll.x:0.000},{Ll.y:0.000},{Ll.z:0.000}) quadril=({Hl.x:0.000},{Hl.y:0.000},{Hl.z:0.000}) raiz=({p.transform.position.x:0.00},{p.transform.position.z:0.00}) clip={p.ClipeReal}({p.Animacao}) t={p.Tempo:0.000} w={p.PesoMistura:0.00} modo={(g.IsValid() ? g.GetTimeUpdateMode().ToString() : "-")} lod[{ls}] guarda={p.PernasNaGuarda}"
        + $" | ECJ on={(ecj != null && ecj.enabled)} pernas={F(ecj, "pernas")} clipe={F(ecj, "clipe")} peso={F(ecj, "peso")} souFonte={F(ecj, "souFonte")} PoseAtiva={(ecj != null && ecj.PoseAtiva)} andando={F(ecj, "andando")}"
        + $" | movel={(movel != null ? movel.GetType().Name + " on=" + ((Behaviour)movel).enabled + " PernasAndando=" + F(movel, "PernasAndando") + " vReal=" + F(movel, "VelocidadeReal") + " Andando=" + F(movel, "Andando") : "null")}"
        + $" | PCG on={(pcg != null && pcg.isActiveAndEnabled)} fonte={(fonte != null ? fonte.GetType().Name : "null")} temSnap={F(pcg, "temSnapshot")}"); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/bento.txt", sb.ToString()); } }
