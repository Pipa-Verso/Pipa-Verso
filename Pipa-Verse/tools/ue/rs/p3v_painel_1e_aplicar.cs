// 11/11/2026 (agente 1E): FORA DO PLAY — painel de pipas da Reelo Pipas em quincôncio (fileiras alternadas meio passo) para
// todas as 15 pipas terem a rabiola inteira sem cobrir a pipa de baixo (simulado e medido antes em p3v_painel_1e.cs "simular").
// Mexe SÓ nos 15 Transforms PipaRealista_Painel_<lin>_<col> filhos de Pipas_Realistas, na ReeloCity já carregada (não abre nem
// recarrega a cena); confere que estão na posição antiga antes de mudar e salva a cena NA MESMA chamada.
// ARG = x de mundo do centro das pipas (as costas encostadas no painel).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const float CENTRO_Z = 53.08f, PASSO = 0.50f;
  static readonly float[] LINHA_Y = { 1.30f, 1.82f, 2.34f };
  static Vector3 Layout(int lin, int col, float x) {
    float desl = (lin % 2 == 1 ? 1f : -1f) * PASSO * 0.25f;
    return new Vector3(x, LINHA_Y[lin], CENTRO_Z + (col - 2) * PASSO + desl);
  }
  // posição antiga (YAML de 11/11): x 29,715467; y 1,30/1,82/2,34; z 51,98 + 0,55·col
  static Vector3 Antiga(int lin, int col) => new Vector3(29.715467f, LINHA_Y[lin], 51.98f + 0.55f * col);

  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "RECUSADO: em Play/compilando";
    var ci = System.Globalization.CultureInfo.InvariantCulture; float x = float.Parse(ARG, ci);
    var cena = SceneManager.GetSceneByPath(CENA);
    if (!cena.IsValid() || !cena.isLoaded) return "NAO_CARREGADA: a ReeloCity não está aberta no editor — nada feito";
    var sb = new StringBuilder(); sb.AppendLine($"cena {cena.path} suja antes: {cena.isDirty}");
    var achadas = new Dictionary<string, Transform>();
    foreach (var r in cena.GetRootGameObjects())
      foreach (var t in r.GetComponentsInChildren<Transform>(true))
        if (t.name.StartsWith("PipaRealista_Painel_") && t.parent != null && t.parent.name == "Pipas_Realistas" && t.GetComponent<PipaVerse.PipaDecorativa>() != null) {
          if (achadas.ContainsKey(t.name)) return "RECUSADO: nome repetido " + t.name + " — nada feito";
          achadas[t.name] = t;
        }
    if (achadas.Count != 15) return $"RECUSADO: achei {achadas.Count} pipas do painel (esperava 15) — nada feito";
    // confere tudo antes de mexer em qualquer uma
    foreach (var kv in achadas) {
      var p = kv.Key.Substring("PipaRealista_Painel_".Length).Split('_'); int lin = int.Parse(p[0]), col = int.Parse(p[1]);
      var d = kv.Value.position - Antiga(lin, col);
      if (d.magnitude > 0.002f) return $"RECUSADO: {kv.Key} não está na posição antiga ({kv.Value.position.ToString("F4")}) — nada feito";
    }
    foreach (var kv in achadas) {
      var p = kv.Key.Substring("PipaRealista_Painel_".Length).Split('_'); int lin = int.Parse(p[0]), col = int.Parse(p[1]);
      var t = kv.Value; var antes = t.position;
      Undo.RecordObject(t, "painel quincôncio (1E)");
      t.position = Layout(lin, col, x);
      sb.AppendLine($"   {kv.Key}: {antes.x.ToString("F3", ci)}; {antes.y.ToString("F3", ci)}; {antes.z.ToString("F3", ci)} → {t.position.x.ToString("F3", ci)}; {t.position.y.ToString("F3", ci)}; {t.position.z.ToString("F3", ci)}");
    }
    EditorSceneManager.MarkSceneDirty(cena);
    bool ok = EditorSceneManager.SaveScene(cena);
    sb.AppendLine($"SaveScene: {ok} | suja depois: {cena.isDirty}");
    return sb.ToString();
  }
}
