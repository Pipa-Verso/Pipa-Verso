// o12b (12/11/2026): medição de avatares montados, SkinnedMeshRenderers, Animators e memória (só lê; nada muda)
using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var sb = new System.Text.StringBuilder();
  var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.Posicao : Vector3.zero;
  sb.Append($"t={Time.time:F0}s jogador=({pj.x:F0},{pj.y:F0},{pj.z:F0})");
  var pracas = new (string n, Vector3 p)[] { ("Vento", new Vector3(775,0,36)), ("PracinhaVila", new Vector3(-26,0,-26)), ("Arena", new Vector3(371,0,49)), ("LajeNova", new Vector3(-33.5f,0,233)) };
  foreach (var pr in pracas) sb.Append($" d{pr.n}={Vector3.Distance(new Vector3(pj.x,0,pj.z), pr.p):F0}");
  sb.Append('\n');
  // avatares montados por grupo
  var grupos = new Dictionary<string, int[]>();   // [total componentes, montados]
  var meshes = new HashSet<Mesh>(); int smrAv = 0;
  foreach (var av in Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None)) {
    var go = av.gameObject; string g;
    if (go.GetComponent<PipaVerse.Jogador>() != null || go.name == "Jogador") g = "jogador";
    else if (go.name.StartsWith("Empinador_")) g = go.GetComponent<PipaVerse.EmpinarComoJogador>() != null ? "empinador" : "empinador_sem_pipa";
    else if (go.name.StartsWith("PedestreGenies_")) g = "multidao";
    else if (go.GetComponent<PipaVerse.Morador>() != null) g = "morador";
    else if (go.GetComponentInParent<PipaVerse.PoolMotoristas>(true) != null || go.name.Contains("Motorista") || go.name.Contains("motorista")) g = "motorista";
    else g = "outro:" + go.name.Split(' ')[0];
    if (!grupos.TryGetValue(g, out var c)) grupos[g] = c = new int[2];
    c[0]++; if (av.Raiz != null) { c[1]++; foreach (var s in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { smrAv++; if (s.sharedMesh != null) meshes.Add(s.sharedMesh); } }
  }
  sb.Append("AVATARES (comp/montados): ");
  foreach (var kv in grupos.OrderBy(k => k.Key)) sb.Append($"{kv.Key}={kv.Value[0]}/{kv.Value[1]} ");
  sb.Append($"| total montados={grupos.Values.Sum(v => v[1])}\n");
  long memMalhaAv = 0; foreach (var m in meshes) memMalhaAv += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m);
  // empinadores: perto/longe e montados (precisa do raio)
  var fBot = typeof(PipaVerse.EmpinarComoJogador).GetField("bot", BindingFlags.Instance | BindingFlags.NonPublic);
  var estados = new Dictionary<string, int>(); int perto60 = 0, perto60Mont = 0, perto60Pose = 0, perto60Voa = 0;
  int empTot = 0, empMont = 0, empLonge = 0, empLongeMont = 0, pipasAr = 0;
  float raioE = 180f; var tNg = System.Type.GetType("PipaVerse.Avatares.NpcsGenies, Assembly-CSharp");
  if (tNg != null) { var pr = tNg.GetProperty("RaioEmpinadores", BindingFlags.Static | BindingFlags.Public); if (pr != null) raioE = (float)pr.GetValue(null); }
  foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
    if (!p.name.StartsWith("Empinador_")) continue; empTot++;
    var av = p.GetComponent<PipaVerse.Avatares.AvatarJogador>(); bool mont = av != null && av.Raiz != null; if (mont) empMont++;
    if (Vector3.Distance(p.transform.position, pj) > raioE + 30f) { empLonge++; if (mont) empLongeMont++; }
    var car = p.GetComponent<PipaVerse.CarretelNaMao>(); if (car != null && car.linhaPipa != null && car.linhaPipa.enabled) pipasAr++;
    var ecj = p.GetComponent<PipaVerse.EmpinarComoJogador>();
    if (ecj != null) {
      var bot = fBot.GetValue(ecj) as PipaVerse.Rival; var k = bot != null ? bot.kite : null;
      string st = k == null ? "sem" : k.state.ToString(); estados[st] = (estados.TryGetValue(st, out var ne) ? ne : 0) + 1;
      if (Vector3.Distance(p.transform.position, pj) < 60f) { perto60++; if (mont) perto60Mont++; if (ecj.PoseAtiva) perto60Pose++; if (k != null && k.state == PipaVerse.EstadoPipa.Voando) perto60Voa++; }
    }
  }
  sb.Append($"PIPAS das criancas:"); foreach (var kv in estados) sb.Append($" {kv.Key}={kv.Value}");
  sb.Append($" | a<60m: criancas={perto60} montadas={perto60Mont} pose_empinar={perto60Pose} pipa_voando={perto60Voa}\n");
  sb.Append($"EMPINADORES total={empTot} montados={empMont} alem_de_{raioE + 30f:F0}m={empLonge} (montados entre eles={empLongeMont}) linhas_visiveis={pipasAr}\n");
  // SMR
  int smrTot = 0, smrAtivo = 0, smrVisivel = 0;
  foreach (var s in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) { smrTot++; if (s.enabled && s.gameObject.activeInHierarchy) { smrAtivo++; if (s.isVisible) smrVisivel++; } }
  sb.Append($"SMR na cena={smrTot} ativos={smrAtivo} visiveis={smrVisivel} | SMR dos avatares={smrAv} malhas_unicas_avatares={meshes.Count} ({memMalhaAv / 1048576f:F1} MB)\n");
  // Animators
  var cm = new Dictionary<AnimatorCullingMode, int>(); int anTot = 0, anOn = 0, anSemMalha = 0, anSemMalhaOn = 0;
  foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) {
    anTot++; if (a.enabled) anOn++;
    cm[a.cullingMode] = (cm.TryGetValue(a.cullingMode, out var n) ? n : 0) + 1;
    bool temMalha = false; foreach (var s in a.GetComponentsInChildren<SkinnedMeshRenderer>(false)) if (s.enabled) { temMalha = true; break; }
    if (!temMalha) { anSemMalha++; if (a.enabled) anSemMalhaOn++; }
  }
  sb.Append($"ANIMATORS total={anTot} ligados={anOn} sem_malha_visivel={anSemMalha} (ligados={anSemMalhaOn}) culling:");
  foreach (var kv in cm) sb.Append($" {kv.Key}={kv.Value}"); sb.Append('\n');
  // contadores do NpcsGenies
  if (tNg != null) foreach (var nome in new[] { "Desmontados", "Remontados", "EmpDesmontados", "EmpRemontados", "DesmontarEmpinadores" }) { var f = tNg.GetField(nome, BindingFlags.Static | BindingFlags.Public); if (f != null) sb.Append($"{nome}={f.GetValue(null)} "); }
  // memória
  sb.Append($"\nMEM alocada={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576f:F0} MB reservada={UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576f:F0} MB mono={UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576f:F0} MB gfx={UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576f:F0} MB processo={System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576f:F0} MB");
  return sb.ToString();
} }
