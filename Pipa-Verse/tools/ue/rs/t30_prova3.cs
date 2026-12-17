// 29/10 T30 — prova no Play da correção 3 (e de novo a 2), só leitura (estado do carro restaurado). Refaz o Varrer do jeito ORIGINAL,
// com todas as chamadas de verdade, e compara a chamada final Bloqueio(ini, fim, desvioAlvo) com o atalho (melhorB + obstaculoCarro do
// candidato escolhido), e o candidato 0 com o b0. Grava t07/prova_c3.txt
using UnityEngine; using UnityEditor; using System.Reflection; using PipaVerse;
public static class Script { static double fim; static int q, testes, finais, difB0, difObs0, difF, difObsF, comObs; static MethodInfo mB, mO, mC, mT; static FieldInfo fObs, fS, fMee, fMc, fDes, fDA, fSAbs, fTA, fEm;
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; var T = typeof(Motorista);
    mB = T.GetMethod("Bloqueio", F); mO = T.GetMethod("Ocupado", F); mC = T.GetMethod("Conflito", F); mT = T.GetMethod("CarroNoTraco", F);
    fObs = T.GetField("obstaculoCarro", F); fS = T.GetField("s", F); fMee = T.GetField("meioEntreEixos", F); fMc = T.GetField("meioComprimento", F);
    fDes = T.GetField("desvio", F); fDA = T.GetField("desvioAlvo", F); fSAbs = T.GetField("sAbs", F); fTA = T.GetField("travaAte", F); fEm = T.GetField("emergencia", F);
    foreach (var o in new object[] { mB, mO, mC, mT, fObs, fS, fMee, fMc, fDes, fDA, fSAbs, fTA, fEm }) if (o == null) return "reflexão falhou";
    q = testes = finais = difB0 = difObs0 = difF = difObsF = comObs = 0; fim = EditorApplication.timeSinceStartup + 12; EditorApplication.update -= P; EditorApplication.update += P; return "provando"; }
  static float Bl(Motorista m, float a, float b, float c) => (float)mB.Invoke(m, new object[] { a, b, c, 0.3f });
  static int ult = -1;
  static void P() { if (!Application.isPlaying) { EditorApplication.update -= P; return; } if (Time.frameCount == ult) return; ult = Time.frameCount; q++;
    foreach (var m in Object.FindObjectsByType<Motorista>(FindObjectsSortMode.None)) { if (m == null || !m.isActiveAndEnabled || m.Atual == null) continue;
      var guard = fObs.GetValue(m); float s = (float)fS.GetValue(m), mee = (float)fMee.GetValue(m), mc = (float)fMc.GetValue(m), desvio = (float)fDes.GetValue(m), desvioAlvo = (float)fDA.GetValue(m);
      bool travado = (float)fSAbs.GetValue(m) < (float)fTA.GetValue(m), emerg = (bool)fEm.GetValue(m);
      float alcance = Mathf.Max(20f, m.v * m.v / (2f * TrafegoCidade.AFreio) + mc + 16f); float ini = s + mee + 0.5f, fimD = s + alcance;
      fObs.SetValue(m, null); float b0 = Bl(m, ini, fimD, 0f); var obsB0 = fObs.GetValue(m); float ateConf = fimD;
      if (b0 < float.MaxValue) { float fo = b0; while (fo < b0 + 30f && (bool)mO.Invoke(m, new object[] { fo, 0f, 0.3f })) fo += 2f; ateConf = Mathf.Min(fimD, fo + mc + 3f); }
      float melhorAlvo = desvioAlvo, melhorB = -1f; object obsMelhor = null; bool tem = false;
      for (int i = 0; i < 14; i++) { float c = i == 0 ? 0f : i == 1 ? desvioAlvo : i < 11 ? 0.5f * (i - 1) : -0.5f * (i - 10);
        if (i == 0 && travado) continue; if (i == 1 && desvioAlvo == 0f) continue; if (i > 1 && Mathf.Abs(c - desvioAlvo) < 0.01f) continue;
        if ((c > 4.5f || c < -1.5f) && !(i == 1 && travado && emerg)) continue;
        var antes = fObs.GetValue(m); fObs.SetValue(m, null); float b = Bl(m, ini, fimD, c); var obsI = fObs.GetValue(m); if (obsI == null) fObs.SetValue(m, antes);   // chamada ORIGINAL (também a do candidato 0)
        if (i == 0) { testes++; if (b != b0) difB0++; if (!ReferenceEquals(obsI, obsB0)) difObs0++; }
        bool jaNaManobra = Mathf.Abs(desvio) > 1f && Mathf.Sign(desvio) == Mathf.Sign(c) && Mathf.Abs(c) >= Mathf.Abs(desvio) - 0.3f;
        bool vem = b == float.MaxValue && !jaNaManobra && (bool)mC.Invoke(m, new object[] { c, ateConf });
        bool livre = b == float.MaxValue && !vem && (Mathf.Abs(c - desvio) < 0.3f || !(bool)mT.Invoke(m, new object[] { ini, fimD, c }));
        if (livre) { melhorB = float.MaxValue; break; }
        if (b != float.MaxValue && b > melhorB && i <= 1) { melhorB = b; melhorAlvo = c; obsMelhor = obsI; tem = true; } }
      if (melhorB != float.MaxValue && tem) { finais++; var estado = fObs.GetValue(m); var obsNovo = obsMelhor ?? estado;
        float bf = Bl(m, ini, fimD, melhorAlvo); var obsOrig = fObs.GetValue(m); if (bf != melhorB) difF++; if (!ReferenceEquals(obsOrig, obsNovo)) difObsF++; if (obsOrig != null) comObs++; }
      fObs.SetValue(m, guard); }
    if (EditorApplication.timeSinceStartup < fim) return; EditorApplication.update -= P;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/prova_c3.txt", $"prova c3: {q} quadros | candidato 0 x b0: {testes} comparações, b diferente {difB0}, obstaculoCarro diferente {difObs0} | chamada final x atalho: {finais} casos (carro com algo à frente e sem caminho livre), b diferente {difF}, obstaculoCarro diferente {difObsF}, com carro travado {comObs}"); } }
