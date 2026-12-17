// Safe T1 runtime runner. Prepared only; never implies ACEITE approval.
// Start the existing read-only t1_vigia.cs with the unique label returned by Run().
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.IO;

public static class Script
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const int N = 10;
    const double SETUP_TIMEOUT = 90.0;
    const double CROSS_TIMEOUT = 60.0;
    const double CUT_TIMEOUT = 30.0;
    const double LOST_TIMEOUT = 90.0;
    const double REEL_TIMEOUT = 45.0;
    const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t1_linha_fatear/vigia/";

    static int i, cortesPar0, cortesPar, playerLossesStopped;
    static string fase, runId, reportPath, vigiaLabel;
    static double t0, tCross, tRecovery;
    static bool empinandoOriginal, approachStarted;
    static PipaVerse.Pipa alvo, pj;
    static PipaVerse.CombateLinha cb;
    static PipaVerse.Jogo j;
    static PipaVerse.Jogador jog;
    static FieldInfo pipaField, jogadorField, missaoField, empinandoField;
    static PropertyInfo noQuartoProperty;
    static readonly System.Text.StringBuilder log = new System.Text.StringBuilder();
    static readonly Dictionary<PipaVerse.Pipa, bool> canCutOriginal = new Dictionary<PipaVerse.Pipa, bool>();
    static string donoJogador, donoAlvo;
    static int idJogador, idAlvo;

    // Counters include unrelated NPC activity. Attribute [Corte] by exact runtime pair IDs.
    static void OnLogMessage(string message, string stackTrace, LogType type)
    {
        const string marker = "[Corte] venc=";
        if (string.IsNullOrEmpty(message) || !message.StartsWith(marker, System.StringComparison.Ordinal)) return;
        int idV = ReadInt(message, "idV="), idP = ReadInt(message, "idP=");
        if (idV == 0 || idP == 0) return;
        if ((idV == idJogador && idP == idAlvo) || (idV == idAlvo && idP == idJogador)) cortesPar++;
    }

    static int ReadInt(string message, string key)
    {
        int start = message.IndexOf(key, System.StringComparison.Ordinal);
        if (start < 0) return 0;
        start += key.Length;
        int end = start;
        if (end < message.Length && message[end] == '-') end++;
        while (end < message.Length && char.IsDigit(message[end])) end++;
        return int.TryParse(message.Substring(start, end - start), out int value) ? value : 0;
    }

    // Pure parser check; does not touch Unity gameplay, scenes, saves, or the active run.
    public static string VerifyLogAttribution()
    {
        int oldPlayer = idJogador, oldTarget = idAlvo, oldCuts = cortesPar;
        try
        {
            idJogador = 77; idAlvo = 501; cortesPar = 0;
            OnLogMessage("[Corte] venc=Rival perd=Você idV=501 idP=77 linhaV=50 linhaP=50", "", LogType.Log);
            int matched = cortesPar;
            OnLogMessage("[Corte] venc=Rival perd=Você idV=502 idP=77 linhaV=50 linhaP=50", "", LogType.Log);
            int afterOtherRival = cortesPar;
            OnLogMessage("[Corte] venc=Você perd=Rival idV=77 idP=501 linhaV=50 linhaP=50", "", LogType.Log);
            int reversed = cortesPar;
            return "same-owner exact-pair parser: first=" + matched + "/1; unrelated Rival ignored=" + (afterOtherRival == matched) + "; reversed pair=" + (reversed == 2) + "; overall=" + (matched == 1 && afterOtherRival == 1 && reversed == 2 ? "PASS" : "FAIL");
        }
        finally { idJogador = oldPlayer; idAlvo = oldTarget; cortesPar = oldCuts; }
    }

    static string CheckGuard()
    {
        if (!Application.isPlaying) return "Play inativo";
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || scene.name != "ReeloCity") return "cena ativa nao e ReeloCity";
        if (!PipaVerse.Demo.EstadoDemo.SemGravar || !PipaVerse.Demo.EstadoDemo.SemGravarTeste) return "protecao SemGravar/SemGravarTeste ausente";
        if (j == null || !j || !j.isActiveAndEnabled || j.gameObject.scene != scene) return "Jogo fora da cena ativa";
        if (noQuartoProperty == null || (bool)noQuartoProperty.GetValue(j, null)) return "Jogo.NoQuarto ativo/indisponivel";
        if (Object.FindFirstObjectByType<PipaVerse.Jogo>() != j) return "instancia Jogo mudou";
        if (pipaField == null || jogadorField == null || missaoField == null || empinandoField == null) return "contratos privados do Jogo indisponiveis";
        if (!System.Object.ReferenceEquals(pipaField.GetValue(j), pj) || !System.Object.ReferenceEquals(jogadorField.GetValue(j), jog)) return "pipa/jogador do Jogo mudou";
        if (jog == null || !jog || !jog.isActiveAndEnabled || jog.gameObject.scene != scene) return "Jogador fora da cena ativa";
        if (pj == null) return "pipa do jogador nula";
        var rootField = typeof(PipaVerse.Pipa).GetField("raiz", F);
        var root = rootField != null ? rootField.GetValue(pj) as GameObject : null;
        if (root == null || root.scene != scene) return "raiz da pipa fora da cena ativa";
        var line = pj.Linha;
        if (line == null || line.gameObject.scene != scene) return "LineRenderer da pipa fora da cena ativa";
        if (cb == null || missaoField.GetValue(j) == null) return "missao/combate indisponivel";
        if (JogoFlagsPiloto()) return "estado de piloto de teste inesperado";
        return null;
    }

    // Pilot flags are allowed to be set only by this runner while it is active.
    static bool JogoFlagsPiloto()
    {
        if (fase == "subir" || fase == "ir" || fase == "cruz" || fase == "recolher") return false;
        return PipaVerse.Jogo.PilotoTeste || PipaVerse.Jogo.AlvoPilotoTeste != null;
    }

    static bool Guard(string action)
    {
        string why = CheckGuard();
        if (why == null) return true;
        Abort("GUARD_LOST before " + action + ": " + why);
        return false;
    }

    public static string Run() => RunFrom(0);
    public static string ResumeAtTrial7() => RunFrom(6);

    static string RunFrom(int firstTrial)
    {
        // Resolve/validate everything before changing controls, registering callbacks, or launching.
        if (!Application.isPlaying) return PreflightAbort("Play inativo");
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || scene.name != "ReeloCity") return PreflightAbort("cena ativa nao e ReeloCity");
        if (!PipaVerse.Demo.EstadoDemo.SemGravar || !PipaVerse.Demo.EstadoDemo.SemGravarTeste) return PreflightAbort("protecao SemGravar/SemGravarTeste ausente");

        var candidate = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (candidate == null || !candidate || candidate.gameObject.scene != scene || !candidate.isActiveAndEnabled) return PreflightAbort("Jogo invalido/fora da cena ativa");
        var t = typeof(PipaVerse.Jogo);
        var pf = t.GetField("pipa", F); var jf = t.GetField("jogador", F); var mf = t.GetField("missao", F); var ef = t.GetField("empinando", F);
        var nq = t.GetProperty("NoQuarto", F);
        if (pf == null || jf == null || mf == null || ef == null || nq == null || (bool)nq.GetValue(candidate, null)) return PreflightAbort("contrato do Jogo incompleto ou NoQuarto ativo");
        var kite = pf.GetValue(candidate) as PipaVerse.Pipa;
        var player = jf.GetValue(candidate) as PipaVerse.Jogador;
        var mission = mf.GetValue(candidate);
        if (player == null || !player || !player.isActiveAndEnabled || player.gameObject.scene != scene) return PreflightAbort("Jogador invalido/fora da cena ativa");
        if (kite == null || mission == null) return PreflightAbort("pipa ou missao invalida");
        var rootField = typeof(PipaVerse.Pipa).GetField("raiz", F);
        var root = rootField != null ? rootField.GetValue(kite) as GameObject : null;
        if (root == null || root.scene != scene || kite.Linha == null || kite.Linha.gameObject.scene != scene) return PreflightAbort("pipa/linha nao pertence a cena ativa");
        var cf = mission.GetType().GetField("combate", F);
        if (cf == null || !(cf.GetValue(mission) is PipaVerse.CombateLinha combat)) return PreflightAbort("combate indisponivel");
        if (PipaVerse.Jogo.PilotoTeste || PipaVerse.Jogo.AlvoPilotoTeste != null || PipaVerse.Jogo.RecolherSegurandoTeste != null || PipaVerse.Jogo.SoltarTeste != null) return PreflightAbort("flags estaticas de teste ja estao ocupadas");

        j = candidate; pj = kite; jog = player; cb = combat; pipaField = pf; jogadorField = jf; missaoField = mf; empinandoField = ef; noQuartoProperty = nq;
        empinandoOriginal = (bool)ef.GetValue(candidate);
        string reserveError = ReserveReports();
        if (reserveError != null) { ClearRefs(); return PreflightAbort(reserveError); }
        donoJogador = pj.owner; donoAlvo = null; idJogador = pj.Linha.GetInstanceID(); idAlvo = 0;
        if (!HasUniqueSceneOwner(donoJogador)) { ClearRefs(); return PreflightAbort("owner do jogador vazio/duplicado na cena; atribuiÃ§Ã£o indisponÃ­vel"); }
        if (string.IsNullOrEmpty(donoJogador)) { ClearRefs(); return PreflightAbort("owner da pipa do jogador vazio; atribuiÃ§Ã£o de corte indisponÃ­vel"); }
        log.Clear(); i = firstTrial; playerLossesStopped = 0; cortesPar = 0;
        Append("STATUS=RUNNING_INCOMPLETE; trials=0/10; no ACEITE decision is produced.");
        Append("Scene=ReeloCity; modes=5 stopped + 5 reeling, alternating; measurement label=" + vigiaLabel);
        Append("Measurement only: start existing t1_vigia.cs with ARG `2400 codex_" + runId + "`; inspect its separate vigia file. This runner does not duplicate vigia measurements.");
        if (!Guard("register runner callback")) return "T1_ABORTED; see " + reportPath;
        Application.logMessageReceived += OnLogMessage;
        EditorApplication.update -= U;
        EditorApplication.update += U;
        fase = "preparar"; t0 = Now;
        Append("Runner armed after full preflight.");
        return "T1 runner armed for exactly 10 trials; status remains review-required; report=" + reportPath + "; vigiaLabel=codex_" + runId;
    }

    static string PreflightAbort(string why)
    {
        string result = "T1_PREFLIGHT_ABORT; no gameplay action taken; completed=0/10; approval=NOT_EVALUATED; reason=" + why;
        string reserveError = ReserveReports();
        if (reserveError == null)
        {
            try { File.AppendAllText(reportPath, System.DateTime.Now.ToString("HH:mm:ss.fff") + " | STATUS=INCOMPLETE_PREFLIGHT_ABORT; " + result + System.Environment.NewLine); }
            catch { }
            result += "; report=" + reportPath;
        }
        else result += "; report unavailable: " + reserveError;
        return result;
    }

    static string ReserveReports()
    {
        try
        {
            Directory.CreateDirectory(DIR);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                runId = System.DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff") + "_" + System.Guid.NewGuid().ToString("N").Substring(0, 8);
                reportPath = DIR + "runner_t1_10x_" + runId + ".txt";
                vigiaLabel = "codex_" + runId;
                string watcherPath = DIR + "vigia_" + vigiaLabel + ".txt";
                if (File.Exists(watcherPath)) continue;
                using (var fs = new FileStream(reportPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) { }
                return null;
            }
            return "nao foi possivel reservar caminhos unicos de relatorio";
        }
        catch (System.Exception ex) { return "nao foi possivel reservar relatorio: " + ex.GetType().Name; }
    }

    static double Now => EditorApplication.timeSinceStartup;

    static void Append(string text)
    {
        log.AppendLine(System.DateTime.Now.ToString("HH:mm:ss.fff") + " | " + text);
        if (!string.IsNullOrEmpty(reportPath))
        {
            try { File.AppendAllText(reportPath, log.ToString()); }
            catch { /* Never let report I/O failure resume gameplay or recurse through the abort path. */ }
        }
        log.Clear();
    }

    static bool SetReel(bool? value, string why)
    {
        if (!Guard("reel control " + why)) return false;
        PipaVerse.Jogo.RecolherSegurandoTeste = value;
        return true;
    }

    static bool SetRelease(bool? value, string why)
    {
        if (!Guard("release control " + why)) return false;
        PipaVerse.Jogo.SoltarTeste = value;
        return true;
    }

    static bool SetPilot(bool enabled, PipaVerse.Pipa target, string why)
    {
        if (!Guard("pilot target " + why)) return false;
        PipaVerse.Jogo.AlvoPilotoTeste = target;
        if (!Guard("pilot control " + why)) return false;
        PipaVerse.Jogo.PilotoTeste = enabled;
        return true;
    }

    static bool SetEmpinando(bool value, string why)
    {
        if (!Guard("kite control " + why)) return false;
        empinandoField.SetValue(j, value);
        return true;
    }

    static bool Launch(string why)
    {
        if (!Guard("launch " + why)) return false;
        if (alvo == null || alvo.state != PipaVerse.EstadoPipa.Voando) alvo = SelectTarget();
        if (alvo == null) return Fail("nenhuma pipa alvo valida antes da subida");
        if (!IsolateCutPair()) return false;
        if (pj.TrechoMao != null && !pj.TrechoMao.Acabou) return Fail("internal preflight: hand-line recovery must finish before launch");
        if (pj.state == PipaVerse.EstadoPipa.Perdida)
        {
            if (!Guard("recover lost kite " + why)) return false;
            pj.Pegar();
        }
        if (pj.state == PipaVerse.EstadoPipa.Caida)
        {
            if (!Guard("reset fallen kite " + why)) return false;
            pj.Guardar();
        }
        if (pj.state == PipaVerse.EstadoPipa.Cortada || pj.state == PipaVerse.EstadoPipa.Perdida) return Fail("pipa nao recuperavel para novo ensaio: " + pj.state);
        // Snapshot the exact-pair log count before this trial's first physical step.
        // A crossing can register while the player is feeding line, before phase "ir".
        cortesPar0 = cortesPar;
        if (!Guard("launch kite " + why)) return false;
        pj.Lancar(jog.PosicaoMao());
        approachStarted = false;
        if (!SetRelease(true, "feed line after launch")) return false;
        if (!SetPilot(true, alvo, "pilot during setup")) return false;
        if (!SetEmpinando(true, why)) return false;
        Append("trial " + (i + 1) + ": launch; mode=" + Mode(i));
        Append("trial " + (i + 1) + ": isolated cut pair=" + donoJogador + "/" + (alvo != null ? alvo.owner : "<none>") + "; other scene kites retain original settings for restoration");
        return true;
    }

    // Keep unrelated NPCs from cutting the player before the controlled pair crosses.
    // Original values are captured once and restored on every normal or error exit.
    static bool IsolateCutPair()
    {
        try
        {
            foreach (var kite in PipaVerse.Pipa.Todas)
            {
                if (kite == null) continue;
                if (!canCutOriginal.ContainsKey(kite)) canCutOriginal.Add(kite, kite.canCutLines);
            }
            foreach (var pair in canCutOriginal)
                if (pair.Key != null) pair.Key.canCutLines = pair.Value && (pair.Key == pj || pair.Key == alvo);
            return true;
        }
        catch (System.Exception ex) { return Fail("could not isolate controlled cut pair: " + ex.GetType().Name); }
    }

    static void RestoreCutSettings()
    {
        foreach (var pair in canCutOriginal)
            try { if (pair.Key != null) pair.Key.canCutLines = pair.Value; } catch { }
        canCutOriginal.Clear();
    }

    static string Mode(int index) => (index & 1) == 0 ? "stopped" : "reeling";

    static PipaVerse.Pipa SelectTarget()
    {
        var mission = missaoField.GetValue(j);
        var listField = mission.GetType().GetField("praca_", F);
        if (listField == null || !(listField.GetValue(mission) is IList list)) return null;
        PipaVerse.Pipa best = null; float bestDistance = float.MaxValue;
        foreach (var item in list)
        {
            if (item == null) continue;
            var kf = item.GetType().GetField("kite", F);
            var candidate = kf != null ? kf.GetValue(item) as PipaVerse.Pipa : null;
            if (candidate == null || candidate.state != PipaVerse.EstadoPipa.Voando || candidate.lineLength < 15f ||
                !candidate.canCutLines || !candidate.canBeCut || candidate.Linha == null) continue;
            var rootField = typeof(PipaVerse.Pipa).GetField("raiz", F);
            var root = rootField != null ? rootField.GetValue(candidate) as GameObject : null;
            if (root == null || root.scene != SceneManager.GetActiveScene()) continue;
            float d = Vector3.Distance(candidate.Ancora, jog.Posicao);
            if (d < bestDistance) { bestDistance = d; best = candidate; }
        }
        return best;
    }

    static bool HasUniqueSceneOwner(string owner)
    {
        if (string.IsNullOrEmpty(owner)) return false;
        int matches = 0;
        var rootField = typeof(PipaVerse.Pipa).GetField("raiz", F);
        foreach (var kite in PipaVerse.Pipa.Todas)
        {
            if (kite == null || kite.owner != owner) continue;
            var root = rootField != null ? rootField.GetValue(kite) as GameObject : null;
            if (root == null || root.scene != SceneManager.GetActiveScene()) continue;
            if (++matches > 1) return false;
        }
        return matches == 1;
    }

    static bool IsCrossed()
    {
        if (pj == null || alvo == null || pj == alvo) return false;
        var field = typeof(PipaVerse.CombateLinha).GetField("cruzados", F);
        if (field == null) return false;
        var entries = field.GetValue(cb) as IDictionary;
        if (entries == null) return false;
        foreach (DictionaryEntry entry in entries)
        {
            if (entry.Value == null) continue;
            var ct = entry.Value.GetType();
            var top = ct.GetField("top", F)?.GetValue(entry.Value);
            var bottom = ct.GetField("baixo", F)?.GetValue(entry.Value);
            if ((top == pj && bottom == alvo) || (top == alvo && bottom == pj)) return true;
        }
        return false;
    }

    static bool Fail(string reason)
    {
        Abort("TEST_ERROR: " + reason);
        return false;
    }

    static void Abort(string reason)
    {
        EditorApplication.update -= U;
        Application.logMessageReceived -= OnLogMessage;
        RestoreCutSettings();
        // Neutralize only test overrides; these assignments cannot launch or move a kite.
        PipaVerse.Jogo.PilotoTeste = false;
        PipaVerse.Jogo.AlvoPilotoTeste = null;
        PipaVerse.Jogo.RecolherSegurandoTeste = null;
        PipaVerse.Jogo.SoltarTeste = null;
        try
        {
            if (j != null && j && empinandoField != null && j.gameObject.scene == SceneManager.GetActiveScene())
                empinandoField.SetValue(j, empinandoOriginal);
        }
        catch { /* Guard loss must not let best-effort cleanup touch an unloaded scene. */ }
        Append("STATUS=INCOMPLETE_ABORTED; completed=" + i + "/10; reason=" + reason + "; approval=NOT_EVALUATED");
        ClearRefs();
    }

    static void Complete()
    {
        EditorApplication.update -= U;
        Application.logMessageReceived -= OnLogMessage;
        if (!Guard("complete cleanup")) return;
        RestoreCutSettings();
        if (!SetPilot(false, null, "complete")) return;
        if (!SetReel(null, "complete")) return;
        if (!SetRelease(null, "complete cleanup")) return;
        if (!SetEmpinando(empinandoOriginal, "complete")) return;
        string status = i == N ? "COMPLETE_10_TRIALS_REVIEW_REQUIRED" : "INCOMPLETE_ABORTED";
        Append("STATUS=" + status + "; completed=" + i + "/10; playerLossesInStopped=" + playerLossesStopped + "; approval=NOT_EVALUATED; ACEITE coverage=NOT_CLAIMED");
        ClearRefs();
    }

    static void ClearRefs()
    {
        j = null; jog = null; pj = null; alvo = null; cb = null; fase = null; donoJogador = donoAlvo = null; idJogador = idAlvo = 0;
        pipaField = jogadorField = missaoField = empinandoField = null; noQuartoProperty = null;
    }

    static void U()
    {
        try
        {
            if (!Guard("update")) return;
            if (fase == "subir" || fase == "ir" || fase == "cruz")
                if (!IsolateCutPair()) return;
            double elapsed = Now - t0;
            bool reelingTrial = (i & 1) == 1;
            switch (fase)
            {
                case "preparar":
                    if (i >= N) { Complete(); return; }
                    if (pj.state == PipaVerse.EstadoPipa.Cortada)
                    {
                        if (elapsed > LOST_TIMEOUT) { Fail("cut kite did not reach Perdida before the next trial"); return; }
                        return;
                    }
                    if (pj.TrechoMao != null && !pj.TrechoMao.Acabou)
                    {
                        if (elapsed > REEL_TIMEOUT) { Fail("residual hand-line recovery exceeded " + REEL_TIMEOUT + "s"); return; }
                        if (!SetReel(true, "recover residual hand-line before next trial")) return;
                        return;
                    }
                    if (!SetReel(null, "no residual hand-line")) return;
                    // The live city creates its NPC kites asynchronously after IniciarLivre.
                    // Wait for the real prerequisite; never fail before the world is populated.
                    if (SelectTarget() == null)
                    {
                        if (elapsed > SETUP_TIMEOUT) Fail("nenhum alvo elegivel apos aguardar populacao do ceu por " + SETUP_TIMEOUT + "s");
                        return;
                    }
                    if (pj.state == PipaVerse.EstadoPipa.Perdida)
                    {
                        fase = "subir";
                        if (!Launch("trial " + (i + 1))) return;
                        t0 = Now; return;
                    }
                    if (pj.state == PipaVerse.EstadoPipa.Caida)
                    {
                        fase = "subir";
                        if (!Launch("recover fallen kite before trial " + (i + 1))) return;
                        t0 = Now; return;
                    }
                    if (!pj.Active)
                    {
                        fase = "subir";
                        if (!Launch("trial " + (i + 1))) return;
                        t0 = Now; return;
                    }
                    if (pj.state != PipaVerse.EstadoPipa.Voando) { Fail("player kite is not Voando before trial: " + pj.state); return; }
                    if (alvo == null)
                    {
                        alvo = SelectTarget();
                        if (alvo == null)
                        {
                            if (elapsed > SETUP_TIMEOUT) Fail("nenhum alvo voando para continuar o ensaio");
                            return;
                        }
                        donoAlvo = alvo.owner; idAlvo = alvo.Linha.GetInstanceID();
                        if (!IsolateCutPair() || !SetPilot(true, alvo, "continue airborne trial")) return;
                        Append("trial " + (i + 1) + ": continuing existing airborne player kite; target id=" + idAlvo + "; no relaunch or teleport");
                    }
                    fase = "subir"; t0 = Now; return;

                case "subir":
                    if (pj.state != PipaVerse.EstadoPipa.Voando) { Fail("player kite left Voando during setup: " + pj.state); return; }                    if (IsCrossed())
                    {
                        if (!Guard("setup crossing controls")) return;
                        tCross = Now; fase = "cruz";
                        if (!SetPilot(false, null, "registered setup crossing")) return;
                        if (!SetReel(reelingTrial, "registered setup crossing mode " + Mode(i))) return;
                        Append("trial " + (i + 1) + ": actual registered crossing during setup; mode=" + Mode(i) + "; lineLength=" + pj.lineLength.ToString("F1") + "; target=" + donoAlvo);
                        return;
                    }
                    if (elapsed > SETUP_TIMEOUT) { Fail("setup excedeu " + SETUP_TIMEOUT + "s"); return; }
                    if (pj.lineLength < 25.5f)
                    {
                        if (!SetRelease(true, "setup line length")) return;
                        return;
                    }
                    if (!SetRelease(false, "hold setup length")) return;
                    if (!SetPilot(true, alvo, "approach target")) return;
                    if (!SetReel(false, "hold stopped before crossing")) return;
                    if (elapsed < 6.0) return;
                    if (!approachStarted)
                    {
                        if (alvo == null || alvo.state != PipaVerse.EstadoPipa.Voando) alvo = SelectTarget();
                        if (alvo == null) { Fail("nenhuma pipa alvo valida na praca"); return; }
                        donoAlvo = alvo.owner; idAlvo = alvo.Linha.GetInstanceID();
                        if (string.IsNullOrEmpty(donoAlvo) || donoAlvo == donoJogador || !alvo.canCutLines)
                        { Fail("owner ou permissÃ£o de corte do alvo invÃ¡lida"); return; }
                        foreach (var kite in PipaVerse.Pipa.Todas)
                            if (kite != null && kite != pj && kite != alvo && kite.canCutLines)
                            { Fail("corte externo permaneceu habilitado durante isolamento"); return; }
                        if (!SetPilot(true, alvo, "approach target")) return;
                        approachStarted = true;
                        Append("trial " + (i + 1) + ": controlled approach; target id=" + idAlvo + " owner=" + donoAlvo + "; player position unchanged; mode=" + Mode(i));
                        t0 = Now; return;
                    }
                    if (elapsed < 6.0) return;
                    cortesPar0 = cortesPar;
                    fase = "ir"; t0 = Now; return;

                case "ir":
                    if (IsCrossed())
                    {
                        if (!Guard("crossing controls")) return;
                        tCross = Now; fase = "cruz";
                        if (!SetPilot(false, null, "crossing registered")) return;
                        if (!SetReel(reelingTrial, "trial mode " + Mode(i))) return;
                        Append("trial " + (i + 1) + ": actual registered crossing; mode=" + Mode(i));
                        return;
                    }
                    if (pj.state != PipaVerse.EstadoPipa.Voando) { Fail("player kite left Voando before a registered crossing: " + pj.state); return; }
                    if (alvo == null || alvo.state != PipaVerse.EstadoPipa.Voando)
                    {
                        var antigo = alvo;
                        alvo = SelectTarget();
                        if (alvo != null)
                        {
                            donoAlvo = alvo.owner; idAlvo = alvo.Linha.GetInstanceID(); cortesPar0 = cortesPar;
                            if (!IsolateCutPair() || !SetPilot(true, alvo, "replace inactive target")) return;
                            Append("trial " + (i + 1) + ": replaced non-flying target id=" + (antigo != null && antigo.Linha != null ? antigo.Linha.GetInstanceID().ToString() : "none") + " with id=" + idAlvo);
                        }
                        else if (elapsed > CROSS_TIMEOUT) { Fail("no eligible flying target before cross timeout"); return; }
                        return;
                    }
                    if (elapsed > CROSS_TIMEOUT) { Fail("no registered crossing within " + CROSS_TIMEOUT + "s"); return; }
                    if (fase == "ir" && !PipaVerse.Jogo.PilotoTeste)
                    {
                        if (!SetPilot(true, alvo, "begin trial " + (i + 1))) return;
                    }
                    return;

                case "cruz":
                    if (IsCrossed())
                    {
                        if (Now - tCross > CUT_TIMEOUT) { Fail("crossing did not end in a cut within " + CUT_TIMEOUT + "s"); return; }
                        return;
                    }
                    int cutDelta = cortesPar - cortesPar0;
                    bool playerCut = pj.state == PipaVerse.EstadoPipa.Cortada || pj.state == PipaVerse.EstadoPipa.Perdida;
                    bool targetCut = alvo != null && (alvo.state == PipaVerse.EstadoPipa.Cortada || alvo.state == PipaVerse.EstadoPipa.Perdida);
                    if (cutDelta != 1 || playerCut == targetCut)
                    {
                        Fail("attempt pair did not produce exactly one attributed cut with exactly one participant cut; pair=" + donoJogador + "/" + donoAlvo + " pairCuts=" + cutDelta + " playerCut=" + playerCut + " targetCut=" + targetCut); return;
                    }
                    if (!reelingTrial && playerCut) playerLossesStopped++;
                    Append("trial " + (i + 1) + " recorded: duration=" + (Now - tCross).ToString("F2") + "s; pair=" + donoJogador + "/" + donoAlvo + "; loser=" + (playerCut ? "player" : "target") + "; attributedPairCuts=1; globalNpcCountersIgnored; acceptance=not evaluated");
                    i++;
                    alvo = null;
                    if (!SetPilot(false, null, "trial end")) return;
                    if (playerCut)
                    {
                        if (!SetReel(true, "recover cut hand-line")) return;
                        fase = "recolher"; tRecovery = Now; return;
                    }
                    if (!SetReel(null, "trial end")) return;
                    fase = "preparar"; t0 = Now; return;

                case "recolher":
                    if (pj.state != PipaVerse.EstadoPipa.Cortada && pj.state != PipaVerse.EstadoPipa.Perdida)
                    {
                        Fail("cut kite changed unexpectedly during hand-line recovery: " + pj.state); return;
                    }
                    if (pj.TrechoMao != null && !pj.TrechoMao.Acabou)
                    {
                        if (Now - tRecovery > REEL_TIMEOUT) { Fail("hand-line recovery did not finish within " + REEL_TIMEOUT + "s"); return; }
                        if (!SetReel(true, "continue hand-line recovery")) return;
                        return;
                    }
                    if (!SetReel(null, "hand-line recovery complete")) return;
                    fase = "aguardar_perdida"; t0 = Now; return;

                case "aguardar_perdida":
                    if (pj.state == PipaVerse.EstadoPipa.Perdida) { fase = "preparar"; t0 = Now; return; }
                    if (pj.state != PipaVerse.EstadoPipa.Cortada) { Fail("unexpected state while waiting for cut kite to land: " + pj.state); return; }
                    if (elapsed > LOST_TIMEOUT) { Fail("cut kite did not reach Perdida within " + LOST_TIMEOUT + "s; completed=" + i + "/10"); return; }
                    return;
            }
            Fail("unknown runner phase: " + (fase ?? "null"));
        }
        catch (System.Exception ex) { Fail("exception " + ex.GetType().Name + ": " + ex.Message); }
    }
}




