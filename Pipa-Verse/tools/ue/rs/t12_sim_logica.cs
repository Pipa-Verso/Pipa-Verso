// T12 (21/10/2026, 2ª tentativa): MODO DE EDIÇÃO — roda o código REAL do jogo (Interativos.Criar / Interativos.MaisProximo /
// Jogo.NoHall / constantes do JogoHall) nos pontos de uma caminhada até a porta do Hall e diz o texto exato que o HUD mostraria
// (JogoDemo.cs:1071: hud.Prompt($"E  {perto.rotulo}")). Também raia a porta com a cápsula do jogador. Nada é salvo; os objetos
// temporários são apagados no fim.
using System.Linq; using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse.Demo;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: não roda";
  var F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  var J = typeof(PipaVerse.Jogo);
  float C(string n) => (float)J.GetField(n, F).GetRawConstantValue();
  float zFora = C("HALL_FORA_Z"), zDentro = C("HALL_DENTRO_Z"), zPorta = C("HALL_PORTA_Z"), alc = C("HALL_ALCANCE");
  var xs = (float[])J.GetField("HallPortasX", F).GetValue(null);
  var noHall = J.GetMethod("NoHall", F); var chao = J.GetMethod("ChaoHall", F);
  var s = new System.Text.StringBuilder();
  s.Append($"constantes: porta z={zPorta} fora z={zFora} dentro z={zDentro} alcance={alc} portas x=[{string.Join(", ", xs)}]\n");
  var criados = new System.Collections.Generic.List<Interativo>();
  var antes = Interativo.Todos.ToList(); Interativo.Todos.Clear();   // em edição a lista fica vazia; isola o teste mesmo assim
  try {
    for (int i = 0; i < xs.Length; i++) { float x = xs[i];
      var a = Interativos.Criar($"t12tmp_hall_entrar_{i+1}", new Vector3(x, (float)chao.Invoke(null, new object[]{x, zFora}), zFora), "entrar no Hall da Fama", alc, null);
      var b = Interativos.Criar($"t12tmp_hall_sair_{i+1}", new Vector3(x, (float)chao.Invoke(null, new object[]{x, zDentro}), zDentro), "sair do Hall da Fama", alc, null);
      foreach (var it in new[]{a, b}) { it.gameObject.hideFlags = HideFlags.HideAndDontSave; criados.Add(it); Interativo.Todos.Add(it); } }
    s.Append("caminhada (x=770, chão real) -> texto do HUD | NoHall\n");
    foreach (var z in new[]{ 95.0f, 97.5f, 98.5f, 99.0f, 100.0f, 100.6f, 101.3f, 101.9f, 102.6f, 103.5f, 104.5f, 110f })
      foreach (var x in new[]{ 767.5f, 770f, 775.5f }) {
        var p = new Vector3(x, 0.3f, z); var perto = Interativos.MaisProximo(p);
        s.Append($"  ({x:F1}; {z:F1}) -> \"{(perto != null ? "E  " + perto.rotulo : "(nada)")}\" | {noHall.Invoke(null, new object[]{p})}\n"); }
    // Digo: casos do AtravessarPortaHall (mesma fórmula do JogoHall.cs) com NoHall real
    bool Levar(Vector3 digo, Vector3 jog, Vector3? alvoMissao, bool entrando) {
      bool deCa = (bool)noHall.Invoke(null, new object[]{digo}) != entrando;
      bool missao = alvoMissao is Vector3 m && (bool)noHall.Invoke(null, new object[]{m}) == entrando;
      bool missaoDeCa = alvoMissao is Vector3 m2 && (bool)noHall.Invoke(null, new object[]{m2}) != entrando;
      return deCa && !missaoDeCa && (missao || Vector3.Distance(digo, jog) < 12f); }
    var reservado = new Vector3(780.4f, 0.3f, 120.6f); var jogPorta = new Vector3(770f, 0.3f, 100.6f);
    s.Append($"Digo a 3 m, sem missão, entrando -> leva={Levar(new Vector3(770,0.3f,97.6f), jogPorta, null, true)}\n");
    s.Append($"Digo a 25 m, sem missão, entrando -> leva={Levar(new Vector3(770,0.3f,75.6f), jogPorta, null, true)} (fica na praça, livre)\n");
    s.Append($"Digo a 25 m, missão 1.4 (hall_reservado), entrando -> leva={Levar(new Vector3(770,0.3f,75.6f), jogPorta, reservado, true)}\n");
    s.Append($"Digo já dentro, missão 1.4, entrando -> leva={Levar(new Vector3(775,0.3f,112f), jogPorta, reservado, true)} (não puxa de volta)\n");
    s.Append($"Digo dentro, missão 1.4, jogador saindo -> leva={Levar(new Vector3(772,0.3f,104f), new Vector3(770,0.3f,102.6f), reservado, false)} (tem de ser False: ele fica no ponto dele)\n");
    s.Append($"Digo dentro a 4 m, sem missão, jogador saindo -> leva={Levar(new Vector3(772,0.3f,104f), new Vector3(770,0.3f,102.6f), null, false)}\n");
    // porta sólida: cápsula do jogador (r 0,3, 1,8 m) andando de fora para dentro em cada folha
    Physics.SyncTransforms();
    foreach (var x in new[]{ 766.5f, 767.5f, 769.5f, 770.5f, 772.5f, 773.5f }) {
      var p1 = new Vector3(x, 0.3f + 0.35f, 99.5f); var p2 = p1 + Vector3.up * 1.1f;
      bool bate = Physics.CapsuleCast(p1, p2, 0.3f, Vector3.forward, out var h, 4f, ~0, QueryTriggerInteraction.Ignore);
      s.Append($"cápsula fora->dentro x={x}: {(bate ? $"para em z={h.point.z:F2} ({h.collider.name})" : "ATRAVESSA")}\n");
      var q1 = new Vector3(x, 0.3f + 0.35f, 103.6f); var q2 = q1 + Vector3.up * 1.1f;
      bool bate2 = Physics.CapsuleCast(q1, q2, 0.3f, Vector3.back, out var h2, 4f, ~0, QueryTriggerInteraction.Ignore);
      s.Append($"cápsula dentro->fora x={x}: {(bate2 ? $"para em z={h2.point.z:F2} ({h2.collider.name})" : "ATRAVESSA")}\n"); }
  } finally {
    foreach (var it in criados) if (it != null) Object.DestroyImmediate(it.gameObject);
    Interativo.Todos.Clear(); Interativo.Todos.AddRange(antes.Where(x => x != null));
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T12_hall_porta/simulacao_logica.txt", s.ToString());
  return s.ToString();
}}
