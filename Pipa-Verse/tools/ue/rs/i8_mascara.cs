// 11/11/2026 (item 8): agentes dos pedestres (máscara, área onde estão), colisores do corpo e travessias
using System.Collections.Generic; using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  int n = 0, mascara = 0, naRua = 0, naFaixa = 0, comCol = 0, beira = 0; var tipos = new Dictionary<string, int>();
  foreach (var nav in Object.FindObjectsByType<PipaVerse.NavegacaoNpc>(FindObjectsSortMode.None)) { var ag = nav.GetComponent<NavMeshAgent>(); if (ag == null || !ag.enabled) continue; n++;
    if (ag.areaMask == PipaVerse.NavegacaoNpc.MascaraPedestre) mascara++;
    if (NavMesh.SamplePosition(nav.transform.position, out var h, 0.5f, NavMesh.AllAreas)) { if ((h.mask & (1 << 3)) != 0) naRua++; if ((h.mask & (1 << 4)) != 0) naFaixa++; }
    if (nav.NaTravessia) beira++;
    bool c = false; foreach (var k in nav.GetComponentsInChildren<Collider>()) if (k.enabled && k.gameObject.layer == PipaVerse.Tri.CamadaMoradores) { c = true; var tn = k.GetType().Name + (k.attachedRigidbody != null ? "+rb" : ""); tipos[tn] = tipos.TryGetValue(tn, out var x) ? x + 1 : 1; }
    if (c) comCol++; }
  var s = ""; foreach (var kv in tipos) s += kv.Key + " " + kv.Value + ", ";
  return $"agentes {n} | máscara de pedestre {mascara} | em área Rua {naRua} | em área Faixa {naFaixa} | na travessia agora {beira} | travessias começadas {PipaVerse.NavegacaoNpc.Travessias} espera somada {PipaVerse.NavegacaoNpc.EsperaSomada:F0}s | com colisor de gente {comCol}: {s}"; } }
