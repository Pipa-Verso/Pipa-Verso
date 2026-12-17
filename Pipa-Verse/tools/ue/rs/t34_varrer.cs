// t34 (12/11/2026): só leitura — para cada tufo do G1 (Laje Nova) mede o chão por raio (todas as camadas, colisor e malha).
// Grava tools/agentes_12-11/t34_solo/flutuantes.tsv: x y z tipo distChao objetoAtingido. "sem chão" = nada até 3 m abaixo ou chão > 6 cm abaixo.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.IO; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  var b = File.ReadAllBytes("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/G1_Vegetacao_LajeNova.bytes");
  int n = System.BitConverter.ToInt32(b, 0); var sb = new StringBuilder(); int flut = 0, semNada = 0; var hist = new Dictionary<string,int>();
  if (EditorApplication.isPlaying) return "em Play";
  var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity"); bool abri = false;
  if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Additive); abri = true; }
  Physics.SyncTransforms();
  for (int i = 0; i < n; i++) { int o = 4 + i * 21;
    float x = System.BitConverter.ToSingle(b, o), y = System.BitConverter.ToSingle(b, o + 4), z = System.BitConverter.ToSingle(b, o + 8); byte t = b[o + 20];
    var hs = Physics.RaycastAll(new Vector3(x, y + 0.5f, z), Vector3.down, 3.5f, ~0, QueryTriggerInteraction.Ignore);
    float best = 99; string nome = "-";
    foreach (var h in hs) { float d = y - h.point.y; if (d > -0.5f && d < best) { best = d; nome = h.collider.name; } }
    if (best > 0.06f) { flut++; if (best > 90) semNada++; sb.Append($"{x:F2}\t{y:F2}\t{z:F2}\t{t}\t{best:F2}\t{nome}\n");
      var k = $"{Mathf.Floor(x/10)*10},{Mathf.Floor(z/10)*10}"; hist[k] = hist.TryGetValue(k, out var c) ? c + 1 : 1; } }
  File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t34_solo/flutuantes.tsv", sb.ToString());
  if (abri) EditorSceneManager.CloseScene(cena, true);
  return $"play={EditorApplication.isPlaying} n={n} flutuando={flut} semNadaAte3m={semNada} | celulas10m: " + string.Join(" ", hist.OrderByDescending(k => k.Value).Take(40).Select(k => k.Key + "=" + k.Value));
} }
