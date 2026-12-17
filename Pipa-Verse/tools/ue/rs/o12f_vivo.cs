// o12f: jogador no chão? NPCs (NavMeshAgent) e carros andando? (compara posições com a chamada anterior). Só lê.
using System.Linq; using UnityEngine; using System.Collections.Generic;
public static class Script {
  static Dictionary<int, Vector3> Ler() { var d = new Dictionary<int, Vector3>(); foreach (var l in UnityEditor.SessionState.GetString("o12f_vivo", "").Split(';')) { var c = l.Split(','); if (c.Length == 4) d[int.Parse(c[0])] = new Vector3(float.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(c[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(c[3], System.Globalization.CultureInfo.InvariantCulture)); } return d; }
  static void Gravar(Dictionary<int, Vector3> d) { UnityEditor.SessionState.SetString("o12f_vivo", string.Join(";", d.Select(k => k.Key + "," + k.Value.x.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + k.Value.y.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + k.Value.z.ToString(System.Globalization.CultureInfo.InvariantCulture)))); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = PipaVerse.Jogador.Atual; var p = j.transform.position;
    bool chao = Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore);
    var ags = Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None).Where(a => a.isActiveAndEnabled).ToList();
    var carros = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.name.ToLower().Contains("carro") || r.GetComponentInParent<PipaVerse.VeiculoRodas>() != null).Select(r => r.transform).Distinct().ToList();
    var a = Ler(); var novo = new Dictionary<int, Vector3>(); int npcMov = 0, npcN = 0, carMov = 0, carN = 0, abaixo = 0;
    foreach (var x in ags) { npcN++; int id = x.GetInstanceID(); var q = x.transform.position; if (a.TryGetValue(id, out var o) && (q - o).magnitude > 0.5f) npcMov++; novo[id] = q; if (q.y < -5f) abaixo++; }
    foreach (var x in carros) { carN++; int id = x.GetInstanceID(); var q = x.position; if (a.TryGetValue(id, out var o) && (q - o).magnitude > 1f) carMov++; novo[id] = q; if (q.y < -5f) abaixo++; }
    Gravar(novo);
    return $"jogador {p} chão embaixo={chao} ({(chao ? hit.collider.name + " a " + (p.y - hit.point.y).ToString("F2") + " m" : "-")}) segurando={PipaVerse.Mundo.StreamingSetores.Segurando} | NPCs com agente {npcN}, andaram desde a última {npcMov} | carros {carN}, andaram {carMov} | abaixo de -5 m: {abaixo} | {PipaVerse.Mundo.StreamingSetores.Estado}";
  } }
