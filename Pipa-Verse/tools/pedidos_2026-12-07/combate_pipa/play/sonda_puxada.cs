// 07/12/2026: com a pipa do jogador no ar (piloto), testa a puxada no Espaço, a pose das duas mãos, a linha solta no chão, o carretel
// no chão, a volta sozinho e o recolher segurando. Grava sonda_puxada.txt.
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-07/combate_pipa/play/sonda_puxada.txt";
  static float t0, prox, proxLog; static int passo; static Jogo j; static Pipa p; static Jogador jog; static CarretelNaMao car; static EditorApplication.CallbackFunction cb;
  static float maxSolta, linha0, minDistCarretel = 99f; static int quadrosPose;
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, $"{Time.time - t0:0.00} {s}\n"); }
  static string Est() {
    var e = (ControleEspacoPipa)Get(j, "espacoPipa");
    return $"pipa={p.state} alt={p.position.y - jog.transform.position.y:0.0} linha={p.lineLength:0.00} solta={p.linhaSolta:0.00} max={p.maxLine:0} puxando={p.Puxando} espaco={(e != null ? e.Estado.ToString() : "-")} freqMedida={(e != null ? e.Frequencia : 0):0.0} freqPipa={p.frequenciaPuxoes:0.0} " +
           $"carretelNoChao={car.noChao} pousado={car.CarretelPousado} pose={Get(j, "poseAnt")} fasePux={(float)Get(j, "fasePuxar"):0.00} puxoesCombate={p.puxoesCombate} sons(puxao={PipaVerse.Audio.SomCarretel.Puxoes} toc={PipaVerse.Audio.SomCarretel.Toques} giro={PipaVerse.Audio.SomCarretel.VolumeGiro:0.00})";
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    j = Object.FindFirstObjectByType<Jogo>(); jog = Object.FindFirstObjectByType<Jogador>(); p = (Pipa)Get(j, "pipa"); car = (CarretelNaMao)Get(j, "carretelJogador");
    if (p.state != EstadoPipa.Voando) return "pipa não está voando: " + p.state;
    System.IO.File.WriteAllText(ARQ, "");
    t0 = Time.time; passo = 0; prox = 0f; proxLog = 0f; maxSolta = 0f; quadrosPose = 0; linha0 = p.lineLength;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb;
    Log("INICIO " + Est());
    return "sonda instalada";
  }
  static void Passo() {
    if (!Application.isPlaying || p == null) { EditorApplication.update -= cb; cb = null; return; }
    float t = Time.time - t0;
    maxSolta = Mathf.Max(maxSolta, p.linhaSolta);
    if ((string)Get(j, "poseAnt") == "pose_reu_puxar") quadrosPose++;
    if (car.noChao) minDistCarretel = Mathf.Min(minDistCarretel, car.PosicaoNoChao.y - jog.transform.position.y);
    bool logar = t >= proxLog; if (logar) proxLog += 0.5f;
    switch (passo) {
      case 0: Jogo.ToqueEspacoTeste = true; Log("1º toque"); passo = 1; break;
      case 1: if (t >= 0.3f) { Jogo.ToqueEspacoTeste = true; Log("2º toque (0,3 s)"); prox = t + 0.33f; passo = 2; } break;
      case 2:   // toques a 3/s por 8 s
        if (t >= prox && t < 8.3f) { Jogo.ToqueEspacoTeste = true; prox += 0.333f; }
        if (logar) Log("puxando 3/s: " + Est());
        if (t >= 8.3f) { Log("PAROU DE TOCAR " + Est()); passo = 3; } break;
      case 3: if (logar) Log("sem tocar: " + Est()); if (t >= 14f) { Log("DEPOIS DE 5,7 s SEM TOCAR (pegou o carretel, enrolou a solta?) " + Est()); passo = 4; } break;
      case 4: Jogo.ToqueEspacoTeste = true; Jogo.RecolherSegurandoTeste = true; Log("APERTA E SEGURA " + Est()); linha0 = p.lineLength; passo = 5; break;
      case 5: if (logar) Log("segurando: " + Est()); if (t >= 17f) { Jogo.RecolherSegurandoTeste = false; Log($"SOLTOU após 3 s: recolheu {linha0 - p.lineLength:0.00} m " + Est()); passo = 6; } break;
      case 6: if (t >= 18f) { Log("1 s depois de soltar (parou?) " + Est()); Jogo.RecolherSegurandoTeste = null; passo = 7; } break;
      case 7: if (t >= 19f) { Log($"FIM maxSolta={maxSolta:0.00} quadrosPosePuxar={quadrosPose} carretelChaoY-pes(min)={minDistCarretel:0.00} " + Est()); EditorApplication.update -= cb; cb = null; } break;
    }
  }
}
