// 06/12 teste: jogador do Jogo × Jogador.Atual, e chão embaixo de cada (só lê)
using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = (PipaVerse.Jogador)j.GetType().GetField("jogador", BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(j);
  var a = PipaVerse.Jogador.Atual; string Chao(Vector3 p) { var hs = Physics.RaycastAll(p + Vector3.up, Vector3.down, 41f, ~0, QueryTriggerInteraction.Ignore); return hs.Length + " hits " + string.Join(",", hs.Take(3).Select(h => h.collider.name + "@" + h.point.y.ToString("0.0"))); }
  var cc = f.GetComponent<CharacterController>();
  return $"campo={f.name} {f.transform.position} [{Chao(f.transform.position)}] cc={(cc ? cc.enabled.ToString() : "-")} | Atual={(a ? a.name : "null")} igual={a == f} {(a ? a.transform.position.ToString() : "")} | todos={Object.FindObjectsByType<PipaVerse.Jogador>(FindObjectsSortMode.None).Length} autoSync={Physics.autoSyncTransforms}";
} }
