// o12c: esconde/mostra os avisos "Bem-vindo de volta" e "Clique para jogar" para as fotos (só liga/desliga o painel; nada é gravado)
using System.Collections.Generic; using UnityEngine;
public static class Script { const string K = "o12c_ui_esc";
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; string arg = "@ARG@";
    var lista = System.AppDomain.CurrentDomain.GetData(K) as List<GameObject>;
    if (arg == "mostrar") { int n = 0; if (lista != null) foreach (var g in lista) if (g != null) { g.SetActive(true); n++; } System.AppDomain.CurrentDomain.SetData(K, null); return $"mostrados {n}"; }
    lista = lista ?? new List<GameObject>(); var nomes = new List<string>();
    foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) {
      foreach (var c in rt.GetComponents<Component>()) { if (c == null) continue; var p = c.GetType().GetProperty("text"); if (p == null || p.PropertyType != typeof(string)) continue;
        var t = p.GetValue(c) as string; if (string.IsNullOrEmpty(t)) continue;
        if (!(t.Contains("Bem-vindo") || t.Contains("Clique para jogar") || t.Contains("Bem vindo"))) continue;
        // sobe até o filho direto do Canvas
        Transform x = rt; while (x.parent != null && x.parent.GetComponent<Canvas>() == null) x = x.parent;
        if (x.gameObject.activeSelf && !lista.Contains(x.gameObject)) { x.gameObject.SetActive(false); lista.Add(x.gameObject); nomes.Add(x.name + " ('" + t.Substring(0, Mathf.Min(25, t.Length)) + "')"); } } }
    System.AppDomain.CurrentDomain.SetData(K, lista); return "escondidos: " + string.Join(", ", nomes); } }
