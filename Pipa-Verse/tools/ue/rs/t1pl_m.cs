// T1 (18/11/2026, pipas longe): medição no Play. decolar 0:
//   rec               -> (re)liga os gravadores de tempo (quadro, PV.Missao.Pipas, triângulos), 300 quadros
//   flag 0|1          -> Missao.DescarregarLonge (0 = como era antes: toda pipa carregada; 1 = descarga por distância)
//   ir X Z            -> leva o jogador ao ponto (Jogo.ConferirPor) e segura os setores
//   medir NOME        -> contagem de pipas/linhas/corpos/triângulos e ms; grava uma linha em medidas.txt
using UnityEngine; using Unity.Profiling; using System.Reflection; using System.Collections; using System.Globalization; using System.Linq;
public static class Script {
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static readonly string[] NOMES = { "quadro", "pipas", "tris", "batches" };
  static ProfilerRecorder Novo(int i) {
    switch (i) {
      case 0: return ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 300);
      case 1: return ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "PV.Missao.Pipas", 300);
      case 2: return ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 300);
      default: return ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 300);
    }
  }
  static double Media(ProfilerRecorder r) { int n = r.Count; if (n == 0) return -1; double s = 0; for (int i = 0; i < n; i++) s += r.GetSample(i).Value; return s / n; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "decolar 0"; var a = arg.Split(' ');
    if (a[0] == "rec") {
      for (int i = 0; i < NOMES.Length; i++) { var k = "t1pl_" + NOMES[i]; if (System.AppDomain.CurrentDomain.GetData(k) is ProfilerRecorder v) v.Dispose(); System.AppDomain.CurrentDomain.SetData(k, Novo(i)); }
      return "gravadores ligados";
    }
    // decolar 1 = toda pipa calculada mesmo fora da tela (como numa sessão longa, em que o jogador já passou por todo lado e as
    // pipas de toda a cidade subiram); decolar 0 = o padrão do jogo
    if (a[0] == "decolar") { PipaVerse.Demo.Missao.PararForaDaTela = a[1] != "1"; return "PararForaDaTela=" + PipaVerse.Demo.Missao.PararForaDaTela; }
    if (a[0] == "flag") { PipaVerse.Demo.Missao.DescarregarLonge = a[1] == "1"; return "DescarregarLonge=" + PipaVerse.Demo.Missao.DescarregarLonge; }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    if (a[0] == "ir") {
      var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", BF);
      var r = mi.Invoke(j, new object[] { new Vector3(float.Parse(a[1], CultureInfo.InvariantCulture), float.NaN, float.Parse(a[2], CultureInfo.InvariantCulture)) });
      return "jogador em " + r;
    }
    if (a[0] == "qual") { var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jd == null) return "sem Jogo";
      typeof(PipaVerse.Jogo).GetMethod("Qualidade", BF, null, new[] { typeof(int) }, null).Invoke(jd, new object[] { int.Parse(a[1]) });
      return $"qualidade {a[1]}: StreamingSetores.Nivel={PipaVerse.Mundo.StreamingSetores.Nivel} Medio={PipaVerse.Mundo.StreamingSetores.Medio} corte={PipaVerse.Mundo.Horizonte.Corte:0} fraca={PipaVerse.Demo.MenuInicial.MaquinaFraca} minimo={PipaVerse.Mundo.OrcamentoVideo.Minimo} raio pipas={PipaVerse.Demo.Missao.PipasRaioEntra}"; }
    if (a[0] == "hora") { PipaVerse.CicloDiaNoite.DefinirHora(float.Parse(a[1], CultureInfo.InvariantCulture)); return "hora=" + PipaVerse.CicloDiaNoite.Hora.ToString("0.0"); }
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); if (mis == null) return "sem Missao";
    var lista = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", BF).GetValue(mis);
    if (a[0] == "alvo") {
      // centro das mãos e das pipas no ar dos empinadores a até 70 m de (X, Z): "mx my mz px py pz n"
      var o = new Vector3(float.Parse(a[1], CultureInfo.InvariantCulture), 0f, float.Parse(a[2], CultureInfo.InvariantCulture));
      Vector3 sm = Vector3.zero, sp = Vector3.zero; int n = 0;
      foreach (var e in lista) {
        var go = (GameObject)e.GetType().GetField("go", BF).GetValue(e); var k = (PipaVerse.Pipa)e.GetType().GetField("kite", BF).GetValue(e);
        var gp = go.transform.position; if (new Vector2(gp.x - o.x, gp.z - o.z).magnitude > 70f || !k.Active) continue;
        sm += gp; sp += k.position; n++;
      }
      if (n == 0) return "ninguém no ar perto de " + o;
      sm /= n; sp /= n;
      return string.Format(CultureInfo.InvariantCulture, "{0:0.0} {1:0.0} {2:0.0} {3:0.0} {4:0.0} {5:0.0} {6}", sm.x, sm.y, sm.z, sp.x, sp.y, sp.z, n);
    }
    if (a[0] != "medir") return "arg? " + arg;
    int total = 0, carregadas = 0, noAr = 0, noArCarregadas = 0, corpos = 0, linhasAtivas = 0, linhasVisiveis = 0, rends = 0, rendsVis = 0; long trisVis = 0;
    var cam = Camera.main; var c = cam != null ? cam.transform.position : Vector3.zero; float longeMax = 0f, longeMaxVis = 0f;
    System.Action<PipaVerse.Pipa> conta = null;
    conta = k => {
      var raiz = k.Linha != null ? k.Linha.transform.parent : null; if (raiz == null) return;
      bool desc = k.Descarregada; if (!desc) carregadas++;
      if (k.Active) { noAr++; if (!desc) noArCarregadas++; }
      if (k.ComCorpo) corpos++;
      foreach (var rd in raiz.GetComponentsInChildren<Renderer>(false)) {
        if (!rd.enabled || !rd.gameObject.activeInHierarchy) continue; rends++;
        bool vis = rd.isVisible; if (vis) rendsVis++;
        if (rd is LineRenderer lr) { linhasAtivas += rd.name == "Linha" ? 1 : 0; if (vis) { trisVis += 2 * Mathf.Max(0, lr.positionCount - 1); if (rd.name == "Linha") { linhasVisiveis++; float d = Vector3.Distance(c, k.position); longeMaxVis = Mathf.Max(longeMaxVis, d); } } }
        else if (vis && rd is MeshRenderer) { var mf = rd.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) trisVis += mf.sharedMesh.triangles.Length / 3; }
        else if (vis && rd is SkinnedMeshRenderer sm && sm.sharedMesh != null) trisVis += sm.sharedMesh.triangles.Length / 3;
      }
      if (!desc && k.Active) longeMax = Mathf.Max(longeMax, Vector3.Distance(c, k.position));
    };
    foreach (var e in lista) { total++; var k = (PipaVerse.Pipa)e.GetType().GetField("kite", BF).GetValue(e); conta(k); }
    int enr = 0, enrCarregadas = 0; foreach (var p in PipaVerse.PipasEnroscadas.Todas) { enr++; if (!p.Descarregada) enrCarregadas++; }
    var pref = typeof(PipaVerse.PipasModelos).GetField("prefabs", BF)?.GetValue(null) as IDictionary;
    string t(int i) { var k = "t1pl_" + NOMES[i]; return System.AppDomain.CurrentDomain.GetData(k) is ProfilerRecorder v ? Media(v).ToString("0", CultureInfo.InvariantCulture) : "-"; }
    double q = System.AppDomain.CurrentDomain.GetData("t1pl_quadro") is ProfilerRecorder rq ? Media(rq) / 1e6 : -1, pp = System.AppDomain.CurrentDomain.GetData("t1pl_pipas") is ProfilerRecorder rp ? Media(rp) / 1e6 : -1;
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", BF).GetValue(j);
    string s = string.Format(CultureInfo.InvariantCulture,
      "{0} {1:HH:mm:ss} flag={2} jogador=({3:0},{4:0}) | pipas NPC {5}: carregadas {6}, no ar {7} (carregadas no ar {8}), corpos montados {9}, prefabs de pipa na memória {10} | linhas ativas {11}, linhas visíveis {12} | renderizadores de pipa ativos {13}, visíveis {14}, triângulos de pipa visíveis {15} | enroscadas {16} (carregadas {17}) | mais longe carregada no ar {18:0} m, linha visível mais longe {19:0} m | quadro {20:0.00} ms, PV.Missao.Pipas {21:0.000} ms, triângulos da tela {22}, batches {23} | UnityStats tris {24} batches {25} | raio entra {26:0} m",
      a.Length > 1 ? a[1] : "-", System.DateTime.Now, PipaVerse.Demo.Missao.DescarregarLonge, jog.Posicao.x, jog.Posicao.z, total, carregadas, noAr, noArCarregadas, corpos, pref != null ? pref.Count : -1,
      linhasAtivas, linhasVisiveis, rends, rendsVis, trisVis, enr, enrCarregadas, longeMax, longeMaxVis, q, pp, t(2), t(3), UnityEditor.UnityStats.triangles, UnityEditor.UnityStats.batches, PipaVerse.Demo.Missao.PipasRaioEntra);
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t1_pipas_longe/medidas.txt", s + "\n");
    return s;
  }
}
