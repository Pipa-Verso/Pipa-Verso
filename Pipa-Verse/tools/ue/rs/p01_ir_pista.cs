// 24/11/2026 (P01) — leva o jogador DIRETO para a pista de skate da Praça e deixa o Play leve para o teste de física do skate/bike.
// Rodar em Play, depois de entrar na cidade (o Play nasce na Vila). Não grava cena, save nem PlayerPrefs; sair do Play devolve tudo.
//  1. Teleporta o jogador para a pista (668, 1, 96 — Perto_13_1).
//  2. StreamingSetores.Nivel = 0 (sem anel longe; perto 50 m, médio 110 m). A célula do jogador + 8 vizinhas continuam carregadas
//     (são as que têm os colisores da pista), então a física do teste NÃO muda.
//  3. Desliga MultidaoCidade, MultidaoGenies e TrafegoCidade (não criam mais nada). Não invalida o teste: o skate/bike não depende
//     deles; e tira carros e pedestres que já derrubaram o skate no meio de um percurso (23/11).
// Devolve: memória livre do PC, reservado pelo Unity e as cenas Perto_* carregadas (a Vila é Perto_0_*/Perto_1_*: o script de
// rodada espera elas saírem antes de medir).
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  static readonly string[] DESLIGAR = { "MultidaoCidade", "MultidaoGenies", "TrafegoCidade" };
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "ERRO: sem Jogador";
    var sk = j.GetComponent<PipaVerse.Skate>(); var pd = j.GetComponent<PipaVerse.Pedalar>();
    if (sk != null && sk.Ativo) sk.Desmontar(); if (pd != null && pd.Ativo) pd.Desmontar();
    if ((j.transform.position - new Vector3(668f, 1f, 96f)).magnitude > 20f) j.Teleportar(new Vector3(668f, 1.0f, 96f));
    PipaVerse.Mundo.StreamingSetores.Nivel = 0;
    int n = 0;
    foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
      if (mb != null && mb.enabled && DESLIGAR.Contains(mb.GetType().Name)) { mb.enabled = false; n++; }
    var perto = new System.Collections.Generic.List<string>();
    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
      var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
      if (s.isLoaded && s.name.StartsWith("Perto_")) perto.Add(s.name);
    }
    bool vila = perto.Any(x => { var p = x.Split('_'); return p.Length == 3 && int.TryParse(p[1], out int cx) && cx <= 3; });
    long res = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024L * 1024L);
    return $"pista ok; nivel={PipaVerse.Mundo.StreamingSetores.Nivel}; desligados={n}; reservado={res} MB; vila={(vila ? "AINDA" : "fora")}; perto={string.Join(",", perto)}";
  }
}
