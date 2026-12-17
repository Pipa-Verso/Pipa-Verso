// 15/10/2026: confere que nenhum morador/empinador tem malha Meshy e que os Genies montados têm tamanho normal.
// Também recolhe e solta 5 moradores (POP-12) e confere que o Meshy não volta.
using System.Collections.Generic; using System.Linq; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var sb = new System.Text.StringBuilder();
  int mor = 0, comMeshy = 0, montados = 0, digoSmr = 0; var alturas = new List<float>(); var nomesMeshy = new List<string>();
  System.Func<GameObject, int> meshy = go => {
    var av = go.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var raiz = av != null ? av.Raiz : null; int n = 0;
    foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (raiz == null || !r.transform.IsChildOf(raiz)) n++;
    return n; };
  var alvos = new List<GameObject>();
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Include, FindObjectsSortMode.None)) alvos.Add(m.gameObject);
  foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (p.name.StartsWith("Empinador_")) alvos.Add(p.gameObject);
  foreach (var go in alvos) {
    mor++; int n = meshy(go); if (n > 0) { comMeshy++; if (nomesMeshy.Count < 8) nomesMeshy.Add(go.name + "(" + n + ")"); }
    var av = go.GetComponent<PipaVerse.Avatares.AvatarJogador>();
    if (av != null && av.Raiz != null && av.AnimatorVisivel != null) {
      montados++;
      var cab = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head);
      if (cab != null) alturas.Add(cab.position.y - go.transform.position.y + 0.12f);
    }
  }
  var digo = GameObject.Find("Digo"); if (digo != null) digoSmr = digo.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(r => r.enabled);
  sb.Append($"personagens={mor} comMeshy={comMeshy} {string.Join(",", nomesMeshy)} | geniesMontados={montados} ");
  if (alturas.Count > 0) sb.Append($"altura min={alturas.Min():F2} med={alturas.Average():F2} max={alturas.Max():F2} ");
  sb.Append($"| Digo smr ligados={digoSmr} ");
  // POP-12: recolher e soltar
  int testados = 0, voltou = 0, geniesSumido = 0;
  foreach (var ag in Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None)) {
    var av = ag.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av == null || av.Raiz == null) continue;
    PipaVerse.GTA4.ControleMorador.Recolher(ag); PipaVerse.GTA4.ControleMorador.Soltar(ag, null);
    testados++;
    foreach (var r in ag.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.enabled && !r.transform.IsChildOf(av.Raiz)) { voltou++; break; }
    if (!av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.enabled)) geniesSumido++;
    if (testados >= 5) break;
  }
  sb.Append($"| recolher/soltar testados={testados} meshyVoltou={voltou} geniesSumiu={geniesSumido}");
  return sb.ToString(); } }
