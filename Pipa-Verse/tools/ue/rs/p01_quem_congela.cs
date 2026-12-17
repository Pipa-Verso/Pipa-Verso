// 25/11/2026 (P01): quem deixou o jogador congelado (j.congelado = true) sem diálogo/cena/missão — depois do caso do bowl.
// Candidatos (todo lugar que faz j.congelado = true): Skate.cs:389 (Montar), SkateCarregar.cs:65, CorpoAtivo.cs:895/899, Rolamento.cs:30,
// Afundar.cs:46, Mergulho.cs:139/179, EscadasMao.cs:152/176, EscaladaLaje.cs:32, Planador.cs:71, Pedalar.cs:426, BikeEmpurrar.cs:42/49, Golpes.cs.
// Devolve, de cada componente do jogador que está LIGADO, os campos de estado (bool/enum) — o que estiver "ativo" é o dono do congelado.
using System.Reflection; using UnityEngine; using UnityEditor; using System.Text;
public static class Script {
  static readonly string[] NOMES = { "Skate", "SkateCarregar", "CorpoAtivo", "Rolamento", "Afundar", "Mergulho", "EscadasMao", "EscaladaLaje", "Planador", "Pedalar", "BikeEmpurrar", "Golpes", "QuedaBicicleta" };
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem Jogador";
    var sb = new StringBuilder($"congelado={j.congelado} poseFixa={j.poseFixa ?? "-"} pos={j.transform.position} | ");
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) {
      if (mb == null || !mb.enabled) continue; var tn = mb.GetType().Name; if (System.Array.IndexOf(NOMES, tn) < 0) continue;
      if (mb.gameObject != j.gameObject && tn != "CorpoAtivo") continue;
      sb.Append(tn).Append("{");
      foreach (var f in mb.GetType().GetFields(F)) {
        var ft = f.FieldType; if (!(ft == typeof(bool) || ft.IsEnum)) continue;
        object v; try { v = f.GetValue(mb); } catch { continue; }
        if (ft == typeof(bool) && !(bool)v) continue;
        sb.Append(f.Name).Append('=').Append(v).Append(' ');
      }
      var pAtivo = mb.GetType().GetProperty("Ativo", F); if (pAtivo != null) { try { sb.Append("Ativo=").Append(pAtivo.GetValue(mb)); } catch { } }
      sb.Append("} ");
    }
    return sb.ToString().Replace("\"", "'");
  }
}
