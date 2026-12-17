// T1 preflight: leitura somente. Executar imediatamente antes de um reteste,
// dentro de Play. Não altera estado do jogo, pipa, linha ou save.
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Script
{
    public static string Run()
    {
        bool play = false;
        string cena = "<indisponível>";
        bool semGravar = false;
        bool travaSessao = false;
        bool protecaoVerificada = false;
        bool pipaVerificada = false;
        string statusPipa = "<não inspecionada>";

        try
        {
            play = Application.isPlaying;
            cena = SceneManager.GetActiveScene().name;

            // SemGravar é a proteção em memória; SemGravarTeste comprova a
            // trava persistente da sessão do Editor (PV_SemGravarAte).
            semGravar = PipaVerse.Demo.EstadoDemo.SemGravar;
            travaSessao = PipaVerse.Demo.EstadoDemo.SemGravarTeste;
            // Exigir o bloqueio em memória e sua trava persistente da sessão;
            // o segundo comprova que a proteção sobrevive ao reload de domínio.
            protecaoVerificada = semGravar && travaSessao;

            var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
            if (jogo == null)
            {
                statusPipa = "Jogo ausente";
            }
            else
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var campo = typeof(PipaVerse.Jogo).GetField("pipa", flags);
                var pipa = campo != null ? campo.GetValue(jogo) as PipaVerse.Pipa : null;
                if (campo == null)
                    statusPipa = "campo Jogo.pipa não encontrado";
                else if (pipa == null)
                    statusPipa = "referência da pipa do jogador nula";
                else
                {
                    statusPipa = "state=" + pipa.state
                        + " active=" + pipa.Active
                        + " lineLength=" + pipa.lineLength.ToString("F2") + "m"
                        + " linhaSolta=" + pipa.linhaSolta.ToString("F2") + "m"
                        + " tension=" + pipa.tension.ToString("F3")
                        + " temTrechoMao=" + pipa.TemTrechoMao
                        + " trechoMao=" + (pipa.TrechoMao != null
                            ? pipa.TrechoMao.Comprimento.ToString("F2") + "m"
                            : "nulo");
                    pipaVerificada = true;
                }
            }
        }
        catch (Exception ex)
        {
            // Uma exceção durante a leitura nunca pode resultar em aprovação.
            return "T1_PREFLIGHT_ABORT: leitura falhou; protection=UNVERIFIED; erro="
                + ex.GetType().Name + ": " + ex.Message;
        }

        bool ok = play
            && string.Equals(cena, "ReeloCity", StringComparison.Ordinal)
            && semGravar
            && travaSessao
            && protecaoVerificada
            && pipaVerificada;

        string relatorio = "play=" + play
            + " scene=" + cena
            + " SemGravar=" + semGravar
            + " SemGravarTeste=" + travaSessao
            + " protection=" + (protecaoVerificada ? "CONFIRMED" : "UNVERIFIED")
            + " kiteStatus=" + (pipaVerificada ? "READ" : "UNAVAILABLE")
            + " kite={" + statusPipa + "}";

        return (ok ? "T1_PREFLIGHT_OK: " : "T1_PREFLIGHT_ABORT: ") + relatorio;
    }
}
