// t09 (12/11/2026): em Play, ARG "tipo;indice;dist" (tipo = mandado|rua|dono): põe o jogador a dist m de lado do cão,
// segura o cão parado (NavMeshAgent.isStopped) e aponta a câmera (1ª pessoa) para ele por 25 s. Nada é gravado.
using UnityEngine; using UnityEngine.AI; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "mandado;0;2.2".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture;
    var lst = new List<Transform>();
    if (a[0] == "mandado") lst.AddRange(Object.FindObjectsByType<PipaVerse.Demo.Cachorro>(FindObjectsSortMode.InstanceID).Select(c => c.transform));
    else if (a[0] == "rua") lst.AddRange(Object.FindObjectsByType<PipaVerse.CaoDeRua>(FindObjectsSortMode.InstanceID).Select(c => c.transform));
    else lst.AddRange(Object.FindObjectsByType<PipaVerse.CaoDoDono>(FindObjectsSortMode.InstanceID).Select(c => c.transform));
    int i = int.Parse(a[1]); if (i >= lst.Count) return "só há " + lst.Count;
    var cao = lst[i]; float dist = float.Parse(a[2], ci);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
    var ag = cao.GetComponent<NavMeshAgent>(); if (ag != null && ag.isOnNavMesh) ag.isStopped = true;
    var lado = cao.right; var pe = cao.position + lado * dist + Vector3.up * 3f;
    if (Physics.Raycast(pe, Vector3.down, out var h, 10f, PipaVerse.Tri.MascaraCenario)) pe = h.point + Vector3.up * 0.05f; else pe = cao.position + lado * dist;
    jog.Teleportar(pe);
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", F);
    IEnumerator R() { for (float t = 0; t < 25f && cao != null; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { cao.position + Vector3.up * 0.3f, false, 0f }); yield return null; }
      if (ag != null && ag.isOnNavMesh) ag.isStopped = false; typeof(PipaVerse.Jogo).GetMethod("ConferirFim", F).Invoke(j, null); }
    j.StartCoroutine(R());
    return $"olhando {cao.name} em {cao.position:F1} de {pe:F1} (total {lst.Count})";
  } }
