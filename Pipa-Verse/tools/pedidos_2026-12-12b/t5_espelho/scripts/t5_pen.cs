// T5 (pedido 12/12b), Ombros/SemPenetracao — prova de "nenhum membro entra no corpo" em TODO quadro, com o espelho aberto (Play, quarto).
// Só lê (e move o controle do espelho, como o jogador). Em cada quadro, DEPOIS de todos os LateUpdate (SemPenetracao incluído), assa a
// malha de todas as peças e conta vértices de antebraço/mão (ossos LowerArm, Hand e filhos) que estão DENTRO do tronco: para a altura
// de cada vértice, o contorno do tronco é o fecho convexo (no plano lado×frente do corpo) dos vértices que não são dos braços numa
// faixa de ±1 cm. Também grava a distância entre as mãos e o quanto o vértice mais fundo entrou (mm).
// @ARG@ = "<tag> <roteiro>" ; roteiro: "ombros" | "bracos" | "corpo" (tamanho Skinny→Medium→Heavy→de volta) | "todos"
// Ombros/Braços: 30 quadros parado, arraste −1 → +1 → 0 em 120 quadros (um passo por quadro, depois do Update), 20 depois de soltar.
// Saída: tools/pedidos_2026-12-12b/t5_espelho/pen/<tag>_<roteiro>.csv + <tag>_FIM.txt (resumo)
using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.UI;
using UnityEngine.LowLevel; using UnityEngine.PlayerLoop; using UnityEditor;
public static class Script {
  const BindingFlags P = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  const string Pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t5_espelho/pen/";
  static PipaVerse.Demo.CriacaoGenies cri; static PipaVerse.Avatares.AvatarJogador av; static Animator anim; static Type T = typeof(PipaVerse.Demo.CriacaoGenies);
  static PlayerLoopSystem original; static bool ligado; static string tag;
  static List<(string nome, int quadros, Action<int> passo)> roteiro = new List<(string, int, Action<int>)>();
  static int k; static StringBuilder csv, resumo; static Mesh m; static float tPrev;
  static Dictionary<string, (int quadros, int comDentro, int maxDentro, float maxFundo, float maoMin, float maoMax)> tot = new Dictionary<string, (int, int, int, float, float, float)>();

  static Slider Controle(string id) => UnityEngine.Object.FindObjectsByType<Slider>(FindObjectsSortMode.None)
      .FirstOrDefault(s => s.name == "deslizante" && s.isActiveAndEnabled && s.transform.parent.name == "traco_" + id);
  static void Sub(int aba, string id) {
    var tAba = T.GetNestedType("Aba", BindingFlags.NonPublic);
    T.GetMethod("MudarAba", P).Invoke(cri, new[] { Enum.ToObject(tAba, aba) });
    T.GetMethod("MudarSub", P).Invoke(cri, new object[] { id });
  }

  static void Arraste(string id) {
    Slider s = null; float antes = 0f;
    roteiro.Add((id, 170, q => {
      if (q == 0) { s = Controle(id); antes = s ? s.value : 0f; }
      if (s == null) return;
      if (q < 30) return; int r = q - 30; float v;
      if (r < 30) v = Mathf.Lerp(antes, -1f, (r + 1) / 30f);
      else if (r < 90) v = Mathf.Lerp(-1f, 1f, (r - 29) / 60f);
      else if (r < 120) v = Mathf.Lerp(1f, 0f, (r - 89) / 30f);
      else { if (r == 120) s.value = antes; return; }
      s.value = Mathf.Abs(v) < 0.06f ? 0f : v;
    }));
  }
  static void Tamanhos() {
    string gen = null, tam = null;
    roteiro.Add(("corpo_tamanho", 140, q => {
      var mo = av.Montado;
      if (q == 0) { gen = (string)typeof(PipaVerse.AvatarProprio.AvatarMontado).GetField("genero", P).GetValue(mo); tam = (string)typeof(PipaVerse.AvatarProprio.AvatarMontado).GetField("tamanho", P).GetValue(mo); }
      if (q == 20) mo.DefinirCorpo(gen, "Skinny");
      if (q == 50) mo.DefinirCorpo(gen, "Heavy");
      if (q == 80) mo.DefinirCorpo(gen, "Medium");
      if (q == 110) mo.DefinirCorpo(gen, tam);
    }));
  }

  public static string Run() {
    if (!EditorApplication.isPlaying) return "só no Play";
    if (ligado) return "já rodando";
    var a = "@ARG@".Trim().Split(' '); tag = a[0];
    var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    cri = (PipaVerse.Demo.CriacaoGenies)typeof(PipaVerse.Jogo).GetField("criacaoGenies", P).GetValue(jogo);
    if (!cri.Aberto && !(bool)typeof(PipaVerse.Jogo).GetMethod("AbrirGuardaRoupa", P).Invoke(jogo, new object[] { false, null, (Action)(() => { }), true })) return "não abriu o espelho";
    av = (PipaVerse.Avatares.AvatarJogador)T.GetField("avatar", P).GetValue(cri); anim = av.AnimatorVisivel;
    System.IO.Directory.CreateDirectory(Pasta); roteiro.Clear(); tot.Clear(); k = 0; m = new Mesh();
    resumo = new StringBuilder(); csv = new StringBuilder("roteiro;q;valor;dt_ms;dentro;fundo_mm;maos_mm;arma_vertices\n");
    var r = a.Length > 1 ? a[1] : "todos";
    roteiro.Add(("abrir_medidas", 15, q => { if (q == 0) Sub(0, "medidas"); }));
    if (r == "ombros" || r == "todos") Arraste("Body_ShoulderBroadness");
    if (r == "bracos" || r == "todos") Arraste("Body_ArmsThickness");
    if (r == "todos") Arraste("Body_ChestBustline");
    if (r == "corpo" || r == "todos") { roteiro.Add(("abrir_tipo", 15, q => { if (q == 0) Sub(0, "tipo"); })); Tamanhos(); }
    Ligar();
    return $"rodando {tag} {r}: {string.Join(",", roteiro.Select(x => x.nome))}";
  }

  static void Ligar() {
    original = PlayerLoop.GetCurrentPlayerLoop(); var pl = original;
    for (int i = 0; i < pl.subSystemList.Length; i++) {
      var sub = pl.subSystemList[i].subSystemList.ToList();
      if (pl.subSystemList[i].type == typeof(Update)) { int j = sub.FindIndex(x => x.type == typeof(Update.ScriptRunBehaviourUpdate)); sub.Insert(j + 1, new PlayerLoopSystem { type = typeof(Script), updateDelegate = PassoA }); }
      if (pl.subSystemList[i].type == typeof(PreLateUpdate)) { int j = sub.FindIndex(x => x.type == typeof(PreLateUpdate.ScriptRunBehaviourLateUpdate)); sub.Insert(j + 1, new PlayerLoopSystem { type = typeof(Script), updateDelegate = PassoB }); }
      pl.subSystemList[i].subSystemList = sub.ToArray();
    }
    PlayerLoop.SetPlayerLoop(pl); ligado = true; tPrev = Time.realtimeSinceStartup;
  }
  static void Desligar() {
    PlayerLoop.SetPlayerLoop(original); ligado = false; UnityEngine.Object.Destroy(m);
    foreach (var kv in tot) resumo.AppendLine($"{kv.Key}: {kv.Value.quadros} quadros; quadros com vértice dentro = {kv.Value.comDentro}; pior quadro = {kv.Value.maxDentro} vértices; mais fundo = {kv.Value.maxFundo:F1} mm; mãos {kv.Value.maoMin:F0}–{kv.Value.maoMax:F0} mm");
    System.IO.File.WriteAllText(Pasta + tag + ".csv", csv.ToString()); System.IO.File.WriteAllText(Pasta + tag + "_FIM.txt", resumo.ToString());
  }

  // passo do roteiro logo depois do Update (como o EventSystem move o controle)
  static void PassoA() {
    if (!ligado) return;
    if (!EditorApplication.isPlaying || roteiro.Count == 0) { Desligar(); return; }
    try { roteiro[0].passo(k); } catch (Exception e) { resumo.AppendLine("ERRO passo: " + e.Message); }
  }
  // medida depois de todos os LateUpdate (SemPenetracao já ajustou o braço)
  static void PassoB() {
    if (!ligado || roteiro.Count == 0) return;
    var nome = roteiro[0].nome; float agora = Time.realtimeSinceStartup, dt = (agora - tPrev) * 1000f; tPrev = agora;
    if (!nome.StartsWith("abrir")) {
      try {
        Medir(out int dentro, out float fundo, out int nArm);
        float maos = 1000f * Vector3.Distance(anim.GetBoneTransform(HumanBodyBones.LeftHand).position, anim.GetBoneTransform(HumanBodyBones.RightHand).position);
        string val = nome == "corpo_tamanho" ? (string)typeof(PipaVerse.AvatarProprio.AvatarMontado).GetField("tamanho", P).GetValue(av.Montado)
                   : (av.Montado.atributos.TryGetValue(nome, out var v) ? v.ToString("F3") : "0");
        csv.AppendLine($"{nome};{k};{val};{dt:F1};{dentro};{fundo:F1};{maos:F1};{nArm}");
        tot.TryGetValue(nome, out var t);
        if (t.quadros == 0) { t.maoMin = float.MaxValue; t.maoMax = 0f; }
        t.quadros++; if (dentro > 0) t.comDentro++; t.maxDentro = Mathf.Max(t.maxDentro, dentro); t.maxFundo = Mathf.Max(t.maxFundo, fundo);
        t.maoMin = Mathf.Min(t.maoMin, maos); t.maoMax = Mathf.Max(t.maoMax, maos); tot[nome] = t;
      } catch (Exception e) { resumo.AppendLine("ERRO medir: " + e.Message); }
    }
    k++; if (k >= roteiro[0].quadros) { roteiro.RemoveAt(0); k = 0; }
  }

  static void Medir(out int dentro, out float fundoMax, out int nArm) {
    var hips = anim.GetBoneTransform(HumanBodyBones.Hips); var o = hips.position;
    var ex = (anim.GetBoneTransform(HumanBodyBones.RightUpperLeg).position - anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position).normalized;
    var ey = (anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Spine)).position - o; ey = (ey - Vector3.Dot(ey, ex) * ex).normalized; var ez = Vector3.Cross(ex, ey);
    var braco = new HashSet<Transform>(); var baixo = new HashSet<Transform>();
    foreach (var b in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm }) foreach (var t in anim.GetBoneTransform(b).GetComponentsInChildren<Transform>(true)) braco.Add(t);
    foreach (var b in new[] { HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm }) foreach (var t in anim.GetBoneTransform(b).GetComponentsInChildren<Transform>(true)) baixo.Add(t);
    var faixas = new Dictionary<int, List<Vector2>>(); var arm = new List<Vector3>();
    foreach (var smr in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!smr.enabled || smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
      var ossos = smr.bones; smr.BakeMesh(m, true); var vs = m.vertices; var bw = smr.sharedMesh.boneWeights; if (bw.Length != vs.Length) continue;
      var mat = smr.transform.localToWorldMatrix;
      for (int i = 0; i < vs.Length; i++) {
        int bi = bw[i].boneIndex0; if (bi < 0 || bi >= ossos.Length || ossos[bi] == null) continue;
        var d = mat.MultiplyPoint3x4(vs[i]) - o; var p = new Vector3(Vector3.Dot(d, ex), Vector3.Dot(d, ey), Vector3.Dot(d, ez));
        if (baixo.Contains(ossos[bi])) { arm.Add(p); continue; }
        if (braco.Contains(ossos[bi])) continue;
        int f = Mathf.FloorToInt(p.y / 0.01f); if (!faixas.TryGetValue(f, out var l)) faixas[f] = l = new List<Vector2>(); l.Add(new Vector2(p.x, p.z));
      }
    }
    nArm = arm.Count; dentro = 0; fundoMax = 0f; var cascos = new Dictionary<int, List<Vector2>>();
    foreach (var p in arm) {
      int f = Mathf.FloorToInt(p.y / 0.01f);
      if (!cascos.TryGetValue(f, out var h)) {
        var pts = new List<Vector2>(); for (int g = f - 1; g <= f + 1; g++) if (faixas.TryGetValue(g, out var l)) pts.AddRange(l);
        cascos[f] = h = pts.Count >= 3 ? Casco(pts) : null;
      }
      if (h == null) continue;
      float fundo = Dentro(h, new Vector2(p.x, p.z));
      if (fundo > 0f) { dentro++; fundoMax = Mathf.Max(fundoMax, fundo * 1000f); }
    }
  }
  // fecho convexo (cadeia monótona), anti-horário
  static List<Vector2> Casco(List<Vector2> pts) {
    pts.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
    var h = new List<Vector2>();
    for (int pass = 0; pass < 2; pass++) {
      int ini = h.Count;
      for (int i = 0; i < pts.Count; i++) {
        var p = pass == 0 ? pts[i] : pts[pts.Count - 1 - i];
        while (h.Count >= ini + 2 && Cruz(h[h.Count - 2], h[h.Count - 1], p) <= 0f) h.RemoveAt(h.Count - 1);
        h.Add(p);
      }
      h.RemoveAt(h.Count - 1);
    }
    return h;
  }
  static float Cruz(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
  // >0 = dentro (distância até a borda mais próxima), 0 = fora
  static float Dentro(List<Vector2> h, Vector2 p) {
    float min = float.MaxValue;
    for (int i = 0; i < h.Count; i++) {
      var a = h[i]; var b = h[(i + 1) % h.Count]; var e = b - a; float len = e.magnitude; if (len < 1e-6f) continue;
      float c = (e.x * (p.y - a.y) - e.y * (p.x - a.x)) / len; if (c <= 0f) return 0f; min = Mathf.Min(min, c);
    }
    return min == float.MaxValue ? 0f : min;
  }
}
