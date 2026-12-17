using UnityEngine; using System.Reflection; using PipaVerse.Demo;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() { var m = Object.FindFirstObjectByType<Missao>(); if (m == null) return "sem Missao"; string s = "";
    foreach (var n in new[] { "pracaMontada", "bairrosMontados", "montandoMundo", "planejandoCeu", "fase", "criancas", "idxSoltos" }) { var f = typeof(Missao).GetField(n, F); var v = f?.GetValue(m); s += $" {n}={(v is System.Array a ? "arr" + a.Length : v)}"; }
    return s + $" enabled={m.enabled} ativo={m.gameObject.activeInHierarchy}"; } }
