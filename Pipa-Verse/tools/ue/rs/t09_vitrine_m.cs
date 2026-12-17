// t09 (12/11/2026): em Play, enfileira um cão de cada raça do kit (Resources/Animais/Caes) + o cachorro_animado (Jogo.cachorro)
// a 3 m na frente do jogador, de lado, e a câmera em 1ª pessoa olhando para eles por 40 s. ARG: "montar;dist" | "apagar"
// Só objetos de Play (somem ao parar o Play); nada é gravado.
using UnityEngine; using System.Collections; using System.Reflection;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "montar;3".Split(';');
    var velho = GameObject.Find("T09_Vitrine"); if (velho) Object.Destroy(velho);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
    if (a[0] == "apagar") { typeof(PipaVerse.Jogo).GetMethod("ConferirFim", F).Invoke(j, null); return "vitrine apagada"; }
    float dist = a.Length > 1 ? float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 3f;
    var fw = jog.transform.forward; fw.y = 0; fw.Normalize(); var dir = Vector3.Cross(Vector3.up, fw);
    var centro = jog.Posicao + fw * dist; var raiz = new GameObject("T09_Vitrine");
    string[] racas = { "chihuahua", "corgi", "cur", "germanshepherd", "pug" };
    int n = racas.Length + 1; string log = "";
    for (int i = 0; i < n; i++) {
      var p = centro + dir * ((i - (n - 1) * 0.5f) * 1.1f);
      if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 8f, PipaVerse.Tri.MascaraCenario)) p.y = h.point.y;
      GameObject pf = i < racas.Length ? Resources.Load<GameObject>("Animais/Caes/" + racas[i]) : j.cachorro?.prefab;
      if (pf == null) { log += " falta" + i; continue; }
      var go = Object.Instantiate(pf, p, Quaternion.LookRotation(-dir), raiz.transform); go.name = i < racas.Length ? racas[i] : "cachorro_animado";
      log += " " + go.name;
    }
    var olha = centro + Vector3.up * 0.35f; var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", F);
    IEnumerator R() { for (float t = 0; t < 40f && raiz != null; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { olha, false, 0f }); yield return null; } }
    j.StartCoroutine(R());
    return "vitrine:" + log + " em " + centro;
  }
}
