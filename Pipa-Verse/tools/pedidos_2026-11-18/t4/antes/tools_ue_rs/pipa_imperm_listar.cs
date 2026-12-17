// 18/10/2026: lista as pipas expostas na Reelo Pipas (PipaDecorativa) para escolher onde entram as impermeáveis.
using UnityEngine; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); sb.AppendLine("cena=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path + " play=" + EditorApplication.isPlaying);
  var g = GameObject.Find("PF_Shop_ReeloPipas"); if (!g) return sb + "sem loja";
  var gr = g.transform.Find("Pipas_Realistas"); if (!gr) return sb + "sem grupo";
  foreach (Transform t in gr) { var d = t.GetComponent<PipaVerse.PipaDecorativa>();
    sb.AppendLine($"{t.name} pos={t.position.ToString("F2")} fr={t.forward.ToString("F2")} alt={d.altura:0.00} cima={ColorUtility.ToHtmlStringRGB(d.cima)} baixo={ColorUtility.ToHtmlStringRGB(d.baixo)} rab={d.comRabiola} mat={d.material}"); }
  return sb.ToString(); } }
