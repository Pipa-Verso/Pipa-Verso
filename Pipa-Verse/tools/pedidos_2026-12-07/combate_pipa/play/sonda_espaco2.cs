// 07/12/2026 combate de pipa — sonda no Play (ordem do Eduardo): recolher segurando o Espaço e puxada com toques.
// Instala um passo em EditorApplication.update que roda a sequência pelo relógio do jogo e grava em sonda_espaco.txt.
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static void Set(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static float minSolta0;
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-07/combate_pipa/play/sonda_espaco2.txt";
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, $"{Time.time:0.00} {s}\n"); }
  static float t0, proxToque; static int passo; static Jogo j; static Pipa p; static Jogador jog; static CarretelNaMao car;
  static float maxSoma, maxSolta; static int quadros;
  static EditorApplication.CallbackFunction cb;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    j = Object.FindFirstObjectByType<Jogo>(); jog = Object.FindFirstObjectByType<Jogador>();
    if (j == null || jog == null) return "sem Jogo/Jogador";
    p = (Pipa)Get(j, "pipa"); car = (CarretelNaMao)Get(j, "carretelJogador");
    System.IO.File.WriteAllText(ARQ, "");
    var cc = jog.GetComponent<CharacterController>(); cc.enabled = false; jog.transform.position = new Vector3(4f, 0.2f, 56.5f); cc.enabled = true;
    t0 = Time.time; passo = 0; quadros = 0; maxSoma = 0f;
    if (cb != null) EditorApplication.update -= cb;
    cb = Passo; EditorApplication.update += cb;
    return "sonda instalada t0=" + t0.ToString("0.0");
  }
  static string Est() {
    var e = (ControleEspacoPipa)Get(j, "espacoPipa");
    return $"pipa={p.state} linha={p.lineLength:0.00} solta={p.linhaSolta:0.00} max={p.maxLine:0} espaco={(e != null ? e.Estado.ToString() : "-")} puxoes={(e != null ? e.Puxoes : 0)} freq={(e != null ? e.Frequencia : 0):0.0} " +
           $"carretelNoChao={(car != null && car.noChao)} pousado={(car != null && car.CarretelPousado)} carretelY-pes={(car != null ? car.PosicaoNoChao.y - jog.transform.position.y : 0):0.00} " +
           $"pose={Get(j, "poseAnt")} fase={Get(j, "fasePuxar")} somPuxoes={PipaVerse.Audio.SomCarretel.Puxoes} somToques={PipaVerse.Audio.SomCarretel.Toques} giro={PipaVerse.Audio.SomCarretel.VolumeGiro:0.00} puxoesPipa={p.puxoesCombate}";
  }
  static void Passo() {
    if (!Application.isPlaying || p == null) { EditorApplication.update -= cb; cb = null; return; }
    float t = Time.time - t0;
    quadros++;
    if (p.state == EstadoPipa.Voando) { maxSoma = Mathf.Max(maxSoma, p.lineLength + p.linhaSolta - p.maxLine); maxSolta = Mathf.Max(maxSolta, p.linhaSolta); }
    switch (passo) {
      case 0: p.Lancar(jog.PosicaoMao()); Set(j, "empinando", true); Jogo.SoltarTeste = true; Log("LANCOU " + Est()); passo = 1; break;
      case 1: Jogo.SoltarTeste = p.taut > 0.5f ? true : (bool?)null; if (((int)(t * 2)) != ((int)((t - Time.deltaTime) * 2))) Log($"subindo taut={p.taut:0.00} alt={p.position.y - jog.transform.position.y:0.0} " + Est()); if (p.lineLength >= 45f || t >= 25f) { Jogo.SoltarTeste = null; Log("DEU LINHA: " + Est()); t0 += t - 12f; passo = 2; } break;
      case 2: if (t >= 13f) { Jogo.RecolherSegurandoTeste = true; Jogo.ToqueEspacoTeste = true; Log("SEGURA ESPACO: " + Est()); passo = 3; } break;
      case 3: if (t >= 13.15f) { Log("0,15 s segurando (ainda toque): " + Est()); passo = 4; } break;
      case 4: if (t >= 15f) { Log("2 s segurando: " + Est()); Jogo.RecolherSegurandoTeste = false; passo = 5; } break;
      case 5: if (t >= 15.5f) { Log("soltou 0,5 s: " + Est()); passo = 6; } break;
      case 6: if (t >= 17f) { Log("soltou 2 s (linha parada?): " + Est()); Jogo.RecolherSegurandoTeste = null; proxToque = t; passo = 7; } break;
      case 7:
        if (t >= proxToque && t < 21f) { Jogo.ToqueEspacoTeste = true; proxToque += 0.5f; }
        if (t >= 18.6f && t < 18.65f) Log("puxada 1,6 s: " + Est());
        if (t >= 21.05f) { Log("FIM DOS TOQUES (9 toques a 2/s): " + Est()); passo = 8; }
        break;
      case 8: if (t >= 22.6f) { Log("1,5 s sem tocar: " + Est()); passo = 9; } break;
      case 9: if (t >= 24.0f) { Log("3 s sem tocar: " + Est()); passo = 10; } break;
      case 10: if (t >= 25.8f) { Log("pegou o carretel? " + Est()); passo = 11; } break;
      case 11: if (t >= 27.5f) { Log("depois (linha solta enrolada?): " + Est()); passo = 12; } break;
      case 12: if (t >= 28f) { proxToque = t; passo = 13; } break;
      case 13:   // puxada + segurar = pega o carretel e recolhe (enrola o monte primeiro)
        if (t < 30f && t >= proxToque) { Jogo.ToqueEspacoTeste = true; proxToque += 0.4f; }
        if (t >= 30.1f && t < 30.15f) { Log("2ª puxada: " + Est()); Jogo.RecolherSegurandoTeste = true; Jogo.ToqueEspacoTeste = true; }
        if (t >= 31.0f && t < 31.05f) Log("segurando na puxada 0,9 s: " + Est());
        if (t >= 32.5f) { Log("segurando 2,4 s (pegou e recolhe): " + Est()); passo = 14; }
        break;
      case 14: if (t >= 34f) { Log("segurando 3,9 s: " + Est()); Jogo.RecolherSegurandoTeste = null; passo = 15; } break;
      case 15: if (t >= 35f) { Log($"FIM quadros={quadros} maxExcessoLinha(linha+solta-max)={maxSoma:0.000} maxSolta={maxSolta:0.00} " + Est()); EditorApplication.update -= cb; cb = null; passo = 99; } break;
    }
  }
}
