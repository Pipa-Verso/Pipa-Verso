// 12/11/2026 t20 PROVA (FASE B: roda DENTRO de um Play já aberto com a cidade carregada; não entra/sai do Play, não grava nada no
// projeto, não troca save). Vídeo "Malha em cima da outra parecendo sombra bugada no chão" (Alameda das barracas do Parque).
// 1) Mede: nas 12 malhas de trilha consertadas por t20s_aplicar.cs, quantos triângulos de topo ainda apontam para baixo (tem que
//    ser 0) e a altura do topo (a que entra na Alameda, y 0,080, tem que ficar abaixo dela: sem malha no mesmo plano).
// 2) Fotos às 10h nas 4 vistas (A/B Alameda com as trilhas entrando, C curva da Trilha_Alameda_1 de perto, D trilha do bosque na grama)
//    -> tools/agentes_12-11/t20_sombra_chao/fotos/depois_*.png (+ medida em fotos/prova.txt). Leva ~35 s; a resposta volta na hora.
using UnityEngine; using UnityEditor; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Text;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo (cidade não carregada)";
  var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t20_sombra_chao/fotos/";
  var sb = new StringBuilder("t20 prova " + System.DateTime.Now.ToString("HH:mm:ss") + "\n");
  // 1) malhas
  var nomes = new HashSet<string> { "Contorno_campo.001", "Trilha_Oeste.001", "Passeio_lago.001", "Ligacao_portao_norte.001", "Trilha_bosque_circuito.001",
    "Trilha_Alameda_1.001", "Trilha_Alameda_2.001_zf", "Trilha_Sul.001", "Trilha_Palco.001", "Ligacao_lago_contorno.001", "Ligacao_portao_lago.001", "Ligacao_pavilhao.001" };
  var malhas = new List<Mesh>();
  foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Caminhos.asset")) if (o is Mesh m && nomes.Contains(m.name)) malhas.Add(m);
  foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/ReeloCity/Recortes/Trilha_Alameda_2.001_zf.asset")) if (o is Mesh m && nomes.Contains(m.name)) malhas.Add(m);
  int totalBaixo = 0;
  foreach (var m in malhas) {
    var V = m.vertices; int baixo = 0, topo = 0; float ymax = -9;
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s);
      for (int k = 0; k < t.Length; k += 3) { var a = V[t[k]]; var b = V[t[k + 1]]; var c = V[t[k + 2]];
        var g = Vector3.Cross(b - a, c - a).normalized;
        if (Mathf.Abs(g.y) > 0.9f && (a.y + b.y + c.y) / 3f > 0f) { topo++; if (g.y < 0) baixo++; ymax = Mathf.Max(ymax, a.y); } } }
    totalBaixo += baixo; sb.AppendLine($"  {m.name}: topo {topo} tri, para baixo {baixo}, topo y {ymax:F3}");
  }
  sb.AppendLine($"MALHAS: {malhas.Count}/12 lidas, triângulos de topo para baixo = {totalBaixo} (antes: 1376); Alameda_piso fica em y 0,080: trilha que entra nela tem que estar ABAIXO (0,055–0,07)");
  // 2) fotos
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
  var fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
  var vistas = new (float px, float pz, float tx, float tz, float d, string n)[] {
    (766, 286, 748, 330, 7, "A_alameda_trilha1"), (722, 306, 742, 333, 7, "B_alameda_bosque"),
    (760, 300, 752, 318, 4, "C_perto_curva"), (703, 300, 712, 338, 7, "D_trilha_bosque_grama") };
  float Chao(float x, float z) => Physics.Raycast(new Vector3(x, 300f, z), Vector3.down, out var h, 600f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
  IEnumerator R() {
    PipaVerse.CicloDiaNoite.DefinirHora(10f);
    jog.Teleportar(new Vector3(766, Chao(766, 286) + 0.05f, 286));
    for (float t = 0; t < 6f; t += Time.unscaledDeltaTime) yield return null;   // streaming do Parque
    foreach (var v in vistas) {
      jog.Teleportar(new Vector3(v.px, Chao(v.px, v.pz) + 0.05f, v.pz)); var alvo = new Vector3(v.tx, Chao(v.tx, v.tz), v.tz);
      for (float t = 0; t < 4f; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { alvo, false, v.d }); yield return null; }
      yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
      System.IO.File.WriteAllBytes(PASTA + "depois_" + v.n + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
    }
    fim?.Invoke(j, null);
    System.IO.File.AppendAllText(PASTA + "prova.txt", "fotos gravadas " + System.DateTime.Now.ToString("HH:mm:ss") + "\n");
  }
  System.IO.Directory.CreateDirectory(PASTA);
  System.IO.File.WriteAllText(PASTA + "prova.txt", sb.ToString());
  j.StartCoroutine(R());
  return sb.ToString().Replace("\n", " | ") + " -> fotos em ~35 s em " + PASTA;
} }
