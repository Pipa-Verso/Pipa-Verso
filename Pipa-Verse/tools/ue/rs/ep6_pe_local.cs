// 04/12/2026 (ep. 6): SÓ NO PLAY, só leitura. Quadro a quadro (90 quadros), pés no espaço do mundo e da raiz de: uma criança da
// amarelinha, um vendedor (conversar) e o moço com o cachorro; mais modo do grafo/cada do LOD. Grava pe_local.txt.
using System.Collections; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Playables;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora";
    Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(L()); return "lendo → pe_local.txt"; }
  static Transform Osso(PipaVerse.Personagem p, HumanBodyBones b, string nome) { var a = p.GetComponentInChildren<Animator>();
    Transform t = a != null && a.isHuman ? a.GetBoneTransform(b) : null; if (t != null) return t;
    foreach (var x in p.GetComponentsInChildren<Transform>()) { var n = x.name.ToLowerInvariant(); if (n.Contains(nome) && !n.Contains("toe") && !n.Contains("twist")) return x; } return null; }
  static IEnumerator L() { var sb = new StringBuilder(); var todos = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None);
    var ps = new[] { todos.FirstOrDefault(p => p.name.StartsWith("Criança no chafariz")), todos.FirstOrDefault(p => p.name == "Morador da cidade 31"), todos.FirstOrDefault(p => p.name.StartsWith("Senhor com o cachorro")) }.Where(p => p != null).ToArray();
    var fG = typeof(PipaVerse.Personagem).GetField("graph", BindingFlags.NonPublic | BindingFlags.Instance);
    for (int q = 0; q < 90; q++) { yield return new WaitForEndOfFrame();
      foreach (var p in ps) { var L = Osso(p, HumanBodyBones.LeftFoot, "leftfoot"); var R = Osso(p, HumanBodyBones.RightFoot, "rightfoot"); if (L == null || R == null) continue;
        var g = (PlayableGraph)fG.GetValue(p); var lL = p.transform.InverseTransformPoint(L.position); var lR = p.transform.InverseTransformPoint(R.position);
        sb.AppendLine($"{p.name} q{Time.frameCount} t={Time.time:0.000} L=({L.position.x:0.000},{L.position.y:0.000},{L.position.z:0.000}) R=({R.position.x:0.000},{R.position.y:0.000},{R.position.z:0.000}) Lloc=({lL.x:0.000},{lL.y:0.000},{lL.z:0.000}) Rloc=({lR.x:0.000},{lR.y:0.000},{lR.z:0.000}) raiz=({p.transform.position.x:0.000},{p.transform.position.y:0.000},{p.transform.position.z:0.000}) clip={p.ClipeReal} modo={(g.IsValid() ? g.GetTimeUpdateMode().ToString() : "-")} dist={(p.transform.position - Camera.main.transform.position).magnitude:0}"); } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/pe_local.txt", sb.ToString()); } }
