// 24/11/2026 (P04): velocidade NATURAL do clipe de andar/correr do NPC Genies (o "andar" é no lugar, sem movimento de raiz; o meta não
// existe para os clipes do jogador -> o código usava 1,4–1,5 m/s chutado). @ARG@ = "<npc> <clipe> <seg>" | "ler".
// Toca o clipe no NPC (velocidade 1) e mede, no referencial do quadril, a velocidade para trás do pé de APOIO (o mais baixo): é a
// velocidade em que o corpo tem que andar para o pé não escorregar. Log: medidas/natural_<clipe>.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@"; static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static PipaVerse.Personagem p; static string clipe; static double t0, dur; static string id; static Vector3[] ant = new Vector3[2]; static bool tem; static int apoioAnt = -1;
  static List<float> vs = new List<float>(); static int quadro;
  public static string Run() {
    if (ARG == "ler") { var f = System.IO.Directory.GetFiles(pasta, "natural_*.txt"); return string.Join("\n", f.Select(System.IO.File.ReadAllText)); }
    var a = ARG.Split(' '); clipe = a[a.Length - 2]; dur = double.Parse(a[a.Length - 1]); var nome = string.Join(" ", a.Take(a.Length - 2));
    var todos = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None);
    if (nome == "*") {   // 25/11: o Personagem de NPC Genies (Morador, humanoide) mais perto do jogador
      var j = PipaVerse.Jogador.Atual; var pj = j != null ? j.transform.position : Vector3.zero;
      p = todos.Where(x => x.enabled && x.npcGenies && x.Animator != null && x.Animator.GetBoneTransform(HumanBodyBones.LeftFoot) != null)
               .OrderBy(x => (x.transform.position - pj).sqrMagnitude).FirstOrDefault();
    } else p = todos.FirstOrDefault(x => x.name == nome);
    if (p == null) return "não achei " + nome;
    var nav = p.GetComponent<PipaVerse.NavegacaoNpc>(); if (nav != null) nav.Suspender(true);
    p.Tocar(clipe, 0f, 1f); vs.Clear(); tem = false; apoioAnt = -1; t0 = EditorApplication.timeSinceStartup;
    id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_nat", id); EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"medindo {clipe} em {p.name} (Animacao={p.Animacao})";
  }
  static void Tick() {
    if (SessionState.GetString("p04_nat", "") != id || !EditorApplication.isPlaying || p == null) { EditorApplication.update -= Tick; return; }
    if (Time.frameCount == quadro) return; quadro = Time.frameCount; float dt = Mathf.Max(1e-4f, Time.deltaTime);
    p.Tocar(clipe, 0f, 1f);
    var an = p.Animator; var q = an.GetBoneTransform(HumanBodyBones.Hips); var pe = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot) };
    var fr = p.transform.forward; fr.y = 0; fr.Normalize();
    var loc = pe.Select(x => { var d = x.position - q.position; return new Vector3(0, x.position.y, Vector3.Dot(d, fr)); }).ToArray();
    int apoio = pe[0].position.y <= pe[1].position.y ? 0 : 1;
    if (tem && apoio == apoioAnt) vs.Add(-(loc[apoio].z - ant[apoio].z) / dt);   // para trás = positivo
    ant = loc; tem = true; apoioAnt = apoio;
    if (EditorApplication.timeSinceStartup - t0 < dur) return;
    EditorApplication.update -= Tick; var nav = p.GetComponent<PipaVerse.NavegacaoNpc>(); if (nav != null) nav.Suspender(false);
    var l = vs.Where(x => x > 0.05f).OrderBy(x => x).ToList();
    string r = $"{clipe}: {l.Count} amostras de apoio, velocidade natural (mediana do pé de apoio para trás) {(l.Count > 0 ? l[l.Count / 2] : 0):0.000} m/s, p25 {(l.Count > 0 ? l[l.Count / 4] : 0):0.000}, p75 {(l.Count > 0 ? l[l.Count * 3 / 4] : 0):0.000} | NPC {p.name} escala {an.transform.lossyScale.x:0.00}";
    System.IO.File.WriteAllText(pasta + "natural_" + clipe + "_" + p.name.Replace(' ', '_') + ".txt", r);
  }
}
