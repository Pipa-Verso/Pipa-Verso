using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// T2 runtime helper limitado à G123.
// O ACEITE tem coordenadas para os outros 26 telhados, mas não fornece o ponto/ângulo
// da vista de rua de cada um. Não inventar enquadramentos: a matriz completa fica pendente.
// Não aciona controles de pipa. Não ativa SemGravar; exige que já esteja ativo.
public static class Script
{
    const string OutputDir = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t2_teto/evidencias_codex/runtime";
    static string runOutputDir;
    static PipaVerse.Jogador runPlayer;
    static PipaVerse.Jogo runGame;
    static RunSnapshot runSnapshot;
    static bool busy;
    const float RoofY = 5.78f;
    const float HeightTolerance = 0.01f;
    const float GridStep = 0.25f;
    static readonly Vector3 RoofFocus = new Vector3(70.84f, RoofY, 49.75f);

    public static string Run()
    {
        if (busy) return "ABORTED: another T2 G123 evidence run is active; no action taken.";
        // Fail closed antes de teleporte, câmera, captura ou raycast.
        if (!Application.isPlaying)
            return "ABORTED: Unity is not in Play; no action was taken.";
        if (SceneManager.GetActiveScene().name != "ReeloCity" || GameObject.Find("ReeloCityBairros") == null)
            return "ABORTADO: cena ativa diferente de ReeloCity; nenhuma ação executada.";
        if (!PipaVerse.Demo.EstadoDemo.SemGravar)
            return "ABORTADO: SemGravar=false; nenhuma ação executada. Ative e confirme a trava antes.";

        var game = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
        var player = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
        if (game == null || player == null || game.gameObject.scene != SceneManager.GetActiveScene() ||
            player.gameObject.scene != SceneManager.GetActiveScene())
            return "ABORTADO: Jogo/Jogador da cena ReeloCity ausente.";

        var slab = FindG123Slab();
        if (slab == null || slab.sharedMesh == null)
            return "ABORTADO: MeshCollider da laje Casa_G123_Laje não encontrado; sem teleportes/capturas.";

        runOutputDir = Path.Combine(OutputDir, DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + Guid.NewGuid().ToString("N"));
        try
        {
            if (Directory.Exists(runOutputDir) || File.Exists(runOutputDir))
                return "ABORTED: evidence run folder already exists; nothing was overwritten.";
            Directory.CreateDirectory(runOutputDir);
        }
        catch (Exception e)
        {
            return "ABORTADO: não foi possível preparar a pasta de evidências: " + e.GetType().Name;
        }

        runPlayer = player;
        runGame = game;
        try { runSnapshot = RunSnapshot.Capture(game, player); }
        catch (Exception e) { runPlayer = null; runGame = null; return "ABORTED: cannot snapshot player/camera/mouse state: " + e.GetType().Name; }
        busy = true;
        try { game.StartCoroutine(RunMatrix(game, player, slab)); }
        catch (Exception e)
        {
            RestoreRunState();
            busy = false;
            runPlayer = null;
            runGame = null;
            runSnapshot = null;
            return "ABORTADO: n\u00e3o foi poss\u00edvel iniciar a coroutine de evid\u00eancia: " + e.GetType().Name;
        }
        return "T2 G123 started; Play/ReeloCity/Jogo/Jogador/SemGravar confirmed; no kite controls. Output: " + runOutputDir;
    }

    static MeshCollider FindG123Slab()
    {
        foreach (var c in UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
            if (c != null && c.enabled && c.gameObject.scene.name == "ReeloCity" &&
                c.name.IndexOf("G123_Laje", StringComparison.OrdinalIgnoreCase) >= 0 && c.sharedMesh != null)
                return c;
        return null;
    }

    static IEnumerator RunMatrix(PipaVerse.Jogo game, PipaVerse.Jogador player, MeshCollider slab)
    {
        try
        {
        var log = new List<string>();
        log.Add("T2_RUNTIME_G123; scene=ReeloCity; SemGravar=" + PipaVerse.Demo.EstadoDemo.SemGravar);
        log.Add("scope=G123 only; other 26 omitted: acceptance has roof teleport coordinates but no street-view camera positions/angles for required second captures");
        log.Add("walking_diagonal=NOT_TESTED; helper does not synthesize player walking; a9_vigia is not used for foot-height evidence");
        log.Add("slab_collider=" + SlabPath(slab) + "; mesh=" + slab.sharedMesh.name + "; expected_top_y=" + RoofY.ToString("F2"));

        var captureState = new CaptureState();

        // G123-1: calçada, enquadramento da foto de referência.
        if (!CanContinue()) { WriteAbort(log, "before G123-1"); yield break; }
        player.Teleportar(new Vector3(70.8f, 0.1f, 57.5f));
        yield return SetLookAt(game, player, RoofFocus, 3f, captureState, "G123-1");
        if (captureState.failure != null) { WriteAbort(log, captureState.failure); yield break; }
        if (!CanContinue()) { WriteAbort(log, "after G123-1 look"); yield break; }
        yield return Capture("G123-1_calcada.png", captureState, new Vector3(70.8f, 0.1f, 57.5f), RoofFocus);
        if (captureState.failure != null) { WriteAbort(log, captureState.failure); yield break; }

        // G123-2: coordenada indicada no teto vizinho G124, olhando para a G123.
        if (!CanContinue()) { WriteAbort(log, "before G123-2"); yield break; }
        player.Teleportar(new Vector3(51.82f, 6.08f, 50.46f));
        yield return SetLookAt(game, player, RoofFocus, 3f, captureState, "G123-2");
        if (captureState.failure != null) { WriteAbort(log, captureState.failure); yield break; }
        if (!CanContinue()) { WriteAbort(log, "after G123-2 look"); yield break; }
        yield return Capture("G123-2_G124.png", captureState, new Vector3(51.82f, 6.08f, 50.46f), RoofFocus);
        if (captureState.failure != null) { WriteAbort(log, captureState.failure); yield break; }

        // G123-3: oito yaw previstos no aceite, mantendo posição e inclinação.
        if (!CanContinue()) { WriteAbort(log, "before G123-3"); yield break; }
        player.Teleportar(new Vector3(70.84f, 6.08f, 49.75f));
        var rigField = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic);
        var rig = rigField != null ? rigField.GetValue(game) : null;
        var pitchField = rig != null ? rig.GetType().GetField("pitch") : null;
        var yawField = rig != null ? rig.GetType().GetField("yaw") : null;
        if (pitchField == null || yawField == null)
        {
            log.Add("G123-3=NOT_CAPTURED; camera rig pitch/yaw fields unavailable");
        }
        else
        {
            const float requestedPitch = -0.70f;
            float effectivePitch = Mathf.Clamp(requestedPitch, -0.6f, 0.55f);
            int missingRoofRayViews = 0;
            pitchField.SetValue(rig, effectivePitch);
            log.Add("G123-3_pitch_requested=" + requestedPitch.ToString("F2") + "; effective_clamped=" + effectivePitch.ToString("F2") + " rad; camera.forward checked against effective rig yaw/pitch each view");
            for (int yawDeg = 0; yawDeg < 360; yawDeg += 45)
            {
                if (!CanContinue())
                {
                    log.Add("ABORTED_MIDRUN: cena/trava mudou antes do yaw " + yawDeg);
                    break;
                }
                yawField.SetValue(rig, yawDeg * Mathf.Deg2Rad);
                yield return new WaitForSecondsRealtime(0.5f);
                var camera = Camera.main;
                float yawRad = yawDeg * Mathf.Deg2Rad;
                Vector3 expectedForward = Forward(yawRad, effectivePitch);
                if (camera == null || Vector3.Dot(camera.transform.forward, expectedForward) < 0.995f)
                {
                    WriteAbort(log, "camera orientation could not be confirmed for G123-3 yaw=" + yawDeg);
                    yield break;
                }
                var captureCamera = Camera.main;
                if (captureCamera == null) { WriteAbort(log, "camera unavailable before G123-3 yaw=" + yawDeg); yield break; }
                if (expectedForward.y >= -0.01f ||
                    !slab.Raycast(new Ray(captureCamera.transform.position, expectedForward), out var roofHit, 50f))
                {
                    log.Add("G123-3_top_yaw_" + yawDeg.ToString("D3") + "=NOT_CAPTURED; camera ray missed G123 roof collider");
                    missingRoofRayViews++;
                    continue;
                }
                Vector3 expectedTarget = roofHit.point;
                log.Add("G123-3_yaw=" + yawDeg + "; roof_ray_hit=" + expectedTarget.ToString("F3"));
                yield return Capture("G123-3_top_yaw_" + yawDeg.ToString("D3") + ".png", captureState, new Vector3(70.84f, 6.08f, 49.75f), expectedTarget);
                if (captureState.failure != null) { WriteAbort(log, captureState.failure); yield break; }
            }
            log.Add("G123-3_missing_roof_ray_views=" + missingRoofRayViews + "; those views remain unverified and cannot pass acceptance");
        }

        // Ray grid includes only upward-facing world-space surfaces; underside faces are counted separately.
        if (!CanContinue()) { WriteAbort(log, "before roof ray matrix"); yield break; }
        var metrics = MeasureRoofFootprint(slab);
        log.Add("ray_grid_step_m=" + GridStep.ToString("F2") + "; samples_inside_upward_face_projection=" + metrics.total + "; upward_faces=" + metrics.upwardFaces + "; downward_faces_excluded=" + metrics.downwardFaces + "; vertical_or_degenerate_faces_excluded=" + metrics.verticalOrDegenerateFaces +
                "; first_hit_slab_at_expected_y=" + metrics.expectedSlab + "; first_hit_other=" + metrics.otherFirstHit +
                "; no_hit=" + metrics.noHit + "; first_hit_y_min=" + F(metrics.minY) +
                "; first_hit_y_max=" + F(metrics.maxY) + "; non_slab_samples=" + string.Join(" | ", metrics.samples));

        // G123-5: posição prevista na G44, câmera para a G123 (distância ~79 m).
        if (!CanContinue()) { WriteAbort(log, "before G123-5"); yield break; }
        player.Teleportar(new Vector3(71.75f, 14.88f, -29.38f));
        yield return LookFor(game, RoofFocus, 0f, 4f, captureState);
        if (captureState.failure != null) { WriteAbort(log, captureState.failure); yield break; }
        if (!CanContinue()) { WriteAbort(log, "after G123-5 look"); yield break; }
        yield return Capture("G123-5_longe_G44.png", captureState, new Vector3(71.75f, 14.88f, -29.38f), RoofFocus);
        if (captureState.failure != null) { WriteAbort(log, captureState.failure); yield break; }

        if (captureState.verifiedCaptures != 11)
        {
            WriteAbort(log, "capture count mismatch: verified=" + captureState.verifiedCaptures + "; expected=11");
            yield break;
        }
        log.Add("captures_verified=" + captureState.verifiedCaptures + "; expected=11; each file was absent before capture and confirmed non-empty afterward");
        log.Add("G123-4_diagonal=NOT_TESTED; required manual walking from (67.5,6.08,48.5) to (72.8,6.08,53.8), foot height 5.78 +/- 0.01 m; no movement controls were issued");
        log.Add("not_covered=26 other roofs; their top coordinates exist, but acceptance also requires street-view capture angles that are not specified");
        log.Add("verdict=EVIDENCE_ONLY_NOT_APPROVAL; inspect captures and require zero no-hit/other-first samples plus expected slab collider at roof elevation");
        File.WriteAllText(Path.Combine(runOutputDir, "G123_runtime_matrix_codex.txt"), string.Join("\n", log) + "\n");
        }
        finally
        {
            RestoreRunState();
            busy = false;
            runPlayer = null;
            runGame = null;
            runSnapshot = null;
        }
    }

    static IEnumerator LookFor(PipaVerse.Jogo game, Vector3 target, float distance, float settleSeconds, CaptureState state)
    {
        // JogoPercurso.cs declares ConferirOlhar on the partial type PipaVerse.Jogo.
        var look = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null,
            new[] { typeof(Vector3), typeof(bool), typeof(float) }, null);
        if (look == null) { state.failure = "camera orientation could not be confirmed: ConferirOlhar method missing"; yield break; }
        float elapsed = 0f;
        while (elapsed < settleSeconds)
        {
            if (!CanContinue()) yield break;
            string invokeError = null;
            try { look.Invoke(game, new object[] { target, false, distance }); }
            catch (Exception e) { invokeError = e.GetType().Name; }
            if (invokeError != null)
            {
                state.failure = "camera orientation could not be confirmed: ConferirOlhar failed (" + invokeError + ")";
                yield break;
            }
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        var camera = Camera.main;
        Vector3 toTarget = camera != null ? target - camera.transform.position : Vector3.zero;
        if (camera == null || toTarget.sqrMagnitude < 0.0001f || Vector3.Dot(camera.transform.forward, toTarget.normalized) < 0.995f)
            state.failure = "camera orientation could not be confirmed toward target=" + target;
    }

    static IEnumerator SetLookAt(PipaVerse.Jogo game, PipaVerse.Jogador player, Vector3 target, float settleSeconds, CaptureState state, string stage)
    {
        float dx = target.x - player.transform.position.x, dz = target.z - player.transform.position.z;
        float horizontal = Mathf.Max(0.5f, new Vector2(dx, dz).magnitude);
        float yaw = Mathf.Atan2(dx, -dz);
        float pitch = Mathf.Clamp(Mathf.Atan2(target.y - (player.transform.position.y + 1.55f), horizontal), -0.6f, 0.55f);
        yield return SetExplicitLook(game, yaw, pitch, settleSeconds, state, stage);
        if (state.failure == null) yield return LookFor(game, target, 0f, 0f, state);
    }

    static Vector3 Forward(float yaw, float pitch) => new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), -Mathf.Cos(yaw) * Mathf.Cos(pitch));

    static void RestoreRunState()
    {
        var snapshot = runSnapshot;
        if (snapshot == null) return;
        try
        {
            if (runPlayer != null && runPlayer.gameObject.scene == snapshot.scene)
            {
                if (Application.isPlaying) runPlayer.Teleportar(snapshot.position);
                runPlayer.transform.rotation = snapshot.heading;
            }
            if (snapshot.rig != null)
            {
                snapshot.yawField.SetValue(snapshot.rig, snapshot.yaw);
                snapshot.pitchField.SetValue(snapshot.rig, snapshot.pitch);
                snapshot.distanceField.SetValue(snapshot.rig, snapshot.distance);
                snapshot.firstPersonField.SetValue(snapshot.rig, snapshot.firstPerson);
                snapshot.portraitField.SetValue(snapshot.rig, snapshot.portrait);
            }
            if (snapshot.cameraTransform != null)
            {
                snapshot.cameraTransform.position = snapshot.cameraPosition;
                snapshot.cameraTransform.rotation = snapshot.cameraRotation;
            }
        }
        catch (Exception e) { Debug.LogWarning("[T2] player/camera restore failed: " + e.GetType().Name); }
        finally { Cursor.lockState = snapshot.cursorLock; Cursor.visible = snapshot.cursorVisible; }
    }

    sealed class RunSnapshot
    {
        public Vector3 position; public Quaternion heading; public Scene scene; public object rig;
        public FieldInfo yawField, pitchField, distanceField, firstPersonField, portraitField;
        public object yaw, pitch, distance, firstPerson, portrait;
        public Transform cameraTransform; public Vector3 cameraPosition; public Quaternion cameraRotation;
        public CursorLockMode cursorLock; public bool cursorVisible;
        public static RunSnapshot Capture(PipaVerse.Jogo game, PipaVerse.Jogador player)
        {
            var s = new RunSnapshot { position = player.transform.position, heading = player.transform.rotation, scene = player.gameObject.scene,
                cursorLock = Cursor.lockState, cursorVisible = Cursor.visible };
            var camera = Camera.main;
            if (camera == null) throw new InvalidOperationException("main camera unavailable");
            s.cameraTransform = camera.transform; s.cameraPosition = camera.transform.position; s.cameraRotation = camera.transform.rotation;
            var rigInfo = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic);
            s.rig = rigInfo != null ? rigInfo.GetValue(game) : null;
            if (s.rig == null) throw new InvalidOperationException("camera rig unavailable");
            var t = s.rig.GetType();
            s.yawField = t.GetField("yaw"); s.pitchField = t.GetField("pitch"); s.distanceField = t.GetField("distancia");
            s.firstPersonField = t.GetField("primeiraPessoa"); s.portraitField = t.GetField("retrato");
            if (s.yawField == null || s.pitchField == null || s.distanceField == null || s.firstPersonField == null || s.portraitField == null)
                throw new InvalidOperationException("camera state fields unavailable");
            s.yaw = s.yawField.GetValue(s.rig); s.pitch = s.pitchField.GetValue(s.rig); s.distance = s.distanceField.GetValue(s.rig);
            s.firstPerson = s.firstPersonField.GetValue(s.rig); s.portrait = s.portraitField.GetValue(s.rig);
            return s;
        }
    }

    static IEnumerator SetExplicitLook(PipaVerse.Jogo game, float yaw, float pitch, float settleSeconds, CaptureState state, string stage)
    {
        var rigField = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic);
        var entradaField = typeof(PipaVerse.Jogo).GetField("entrada", BindingFlags.Instance | BindingFlags.NonPublic);
        var rig = rigField != null ? rigField.GetValue(game) : null;
        var entrada = entradaField != null ? entradaField.GetValue(game) as PipaVerse.Entrada : null;
        var pitchField = rig != null ? rig.GetType().GetField("pitch") : null;
        var yawField = rig != null ? rig.GetType().GetField("yaw") : null;
        if (pitchField == null || yawField == null || entrada == null)
        {
            state.failure = stage + ": camera rig ou Entrada.TravarMouse indisponível; orientação não confirmada";
            yield break;
        }

        entrada.TravarMouse();
        float elapsed = 0f;
        while (elapsed < settleSeconds)
        {
            if (!CanContinue())
            {
                state.failure = stage + ": cena/trava mudou durante ajuste da câmera";
                yield break;
            }
            pitchField.SetValue(rig, pitch);
            yawField.SetValue(rig, yaw);
            yield return null;
            elapsed += Time.unscaledDeltaTime;

            var camera = Camera.main;
            float effectivePitch = (float)pitchField.GetValue(rig);
            float effectiveYaw = (float)yawField.GetValue(rig);
            Vector3 expectedForward = Forward(effectiveYaw, effectivePitch);
            if (camera == null || Vector3.Dot(camera.transform.forward, expectedForward) < 0.995f)
            {
                state.failure = stage + ": camera.forward divergiu da orientação ACEITE (pitch=" + pitch.ToString("F2") + ", yaw=" + yaw.ToString("F2") + "); abortado fechado";
                yield break;
            }
        }
    }

    sealed class CaptureState { public string failure; public int verifiedCaptures; }

    static IEnumerator Capture(string file, CaptureState state, Vector3 expectedPosition, Vector3 target)
    {
        string path = Path.Combine(runOutputDir, file);
        if (File.Exists(path)) { state.failure = "capture refused because evidence file already exists; cannot confirm a fresh capture: " + file; yield break; }
        if (!CanContinue() || runPlayer == null || Vector3.Distance(runPlayer.transform.position, expectedPosition) > 0.5f)
        { state.failure = "capture aborted: scene/trava/player position validation failed: " + file; yield break; }
        yield return new WaitForEndOfFrame();
        var camera = Camera.main;
        Vector3 toTarget = camera != null ? target - camera.transform.position : Vector3.zero;
        if (!CanContinue() || camera == null || toTarget.sqrMagnitude < 0.0001f ||
            Vector3.Dot(camera.transform.forward, toTarget.normalized) < 0.9063f || runPlayer == null ||
            Vector3.Distance(runPlayer.transform.position, expectedPosition) > 0.5f)
        { state.failure = "capture aborted: camera/target/player position validation failed: " + file; yield break; }
        ScreenCapture.CaptureScreenshot(path);
        float deadline = Time.realtimeSinceStartup + 15f;
        while (Time.realtimeSinceStartup < deadline)
        {
            if (!CanContinue()) { state.failure = "capture aborted because scene/trava changed while writing: " + file; yield break; }
            if (File.Exists(path) && new FileInfo(path).Length > 0) { state.verifiedCaptures++; yield break; }
            yield return new WaitForSecondsRealtime(0.1f);
        }
        state.failure = "capture file missing or empty after 15 seconds: " + file;
    }

    static bool CanContinue()
    {
        var screen = runGame != null ? typeof(PipaVerse.Jogo).GetField("tela", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) : null;
        bool inGameScreen = screen != null && screen.GetValue(runGame).ToString() == "Jogo";
        return Application.isPlaying && SceneManager.GetActiveScene().name == "ReeloCity" &&
            GameObject.Find("ReeloCityBairros") != null && runPlayer != null &&
            runPlayer.gameObject.scene == SceneManager.GetActiveScene() && inGameScreen && PipaVerse.Demo.EstadoDemo.SemGravar;
    }

    static void WriteAbort(List<string> log, string stage)
    {
        log.Add("ABORTED: " + stage + "; nenhum parecer de aprovacao emitido nem etapa posterior executada");
        try { File.WriteAllText(Path.Combine(runOutputDir, "G123_runtime_matrix_codex.txt"), string.Join("\n", log) + "\n"); }
        catch { }
    }

    struct RayMetrics
    {
        public int total, expectedSlab, otherFirstHit, noHit, upwardFaces, downwardFaces, verticalOrDegenerateFaces;
        public float minY, maxY;
        public List<string> samples;
    }

    static RayMetrics MeasureRoofFootprint(MeshCollider slab)
    {
        var result = new RayMetrics { minY = float.PositiveInfinity, maxY = float.NegativeInfinity, samples = new List<string>() };
        var mesh = slab.sharedMesh;
        var vertices = mesh.vertices;
        var triangles = mesh.triangles;
        var matrix = slab.transform.localToWorldMatrix;
        var topTriangles = new List<Vector3[]>();
        float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
        float maxTopY = float.NegativeInfinity;
        float minZ = float.PositiveInfinity, maxZ = float.NegativeInfinity;

        for (int i = 0; i + 2 < triangles.Length; i += 3)
        {
            Vector3 a = matrix.MultiplyPoint3x4(vertices[triangles[i]]);
            Vector3 b = matrix.MultiplyPoint3x4(vertices[triangles[i + 1]]);
            Vector3 c = matrix.MultiplyPoint3x4(vertices[triangles[i + 2]]);
            float normalY = Vector3.Cross(b - a, c - a).normalized.y;
            if (Mathf.Abs(normalY) <= 0.01f) { result.verticalOrDegenerateFaces++; continue; }
            if (normalY < -0.01f) { result.downwardFaces++; continue; }
            result.upwardFaces++;
            topTriangles.Add(new[] { a, b, c });
            minX = Mathf.Min(minX, a.x, b.x, c.x); maxX = Mathf.Max(maxX, a.x, b.x, c.x);
            maxTopY = Mathf.Max(maxTopY, a.y, b.y, c.y);
            minZ = Mathf.Min(minZ, a.z, b.z, c.z); maxZ = Mathf.Max(maxZ, a.z, b.z, c.z);
        }

        if (topTriangles.Count == 0)
        {
            result.samples.Add("ABORT:no_nonvertical_triangles_in_mesh");
            return result;
        }

        float startX = Mathf.Ceil(minX / GridStep) * GridStep;
        float startZ = Mathf.Ceil(minZ / GridStep) * GridStep;
        for (float x = startX; x <= maxX + 0.0001f; x += GridStep)
        for (float z = startZ; z <= maxZ + 0.0001f; z += GridStep)
        {
            bool inside = false;
            foreach (var tri in topTriangles)
                if (InsideXZ(x, z, tri[0], tri[1], tri[2])) { inside = true; break; }
            if (!inside) continue; // Nunca amostrar fora da projeção das faces superiores da laje.

            result.total++;
            var hits = Physics.RaycastAll(new Vector3(x, maxTopY + 20f, z), Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            if (hits.Length == 0)
            {
                result.noHit++;
                if (result.samples.Count < 80) result.samples.Add(FXZ(x, z) + " first=NONE");
                continue;
            }
            var first = hits[0];
            result.minY = Mathf.Min(result.minY, first.point.y);
            result.maxY = Mathf.Max(result.maxY, first.point.y);
            bool correctCollider = first.collider == slab;
            bool correctElevation = Mathf.Abs(first.point.y - RoofY) <= HeightTolerance;
            if (correctCollider && correctElevation) result.expectedSlab++;
            else
            {
                result.otherFirstHit++;
                if (result.samples.Count < 80)
                    result.samples.Add(FXZ(x, z) + " first=" + first.collider.name + " y=" + first.point.y.ToString("F3") +
                                       " slab_in_hits=" + HasColliderAtRoof(hits, slab));
            }
        }
        if (result.total == 0) result.samples.Add("ABORT:no_grid_samples_inside_top_mesh");
        return result;
    }

    static bool HasColliderAtRoof(RaycastHit[] hits, Collider slab)
    {
        foreach (var h in hits) if (h.collider == slab && Mathf.Abs(h.point.y - RoofY) <= HeightTolerance) return true;
        return false;
    }

    static bool InsideXZ(float x, float z, Vector3 a, Vector3 b, Vector3 c)
    {
        float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
        if (Mathf.Abs(d) < 1e-7f) return false;
        float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
        float v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
        float w = 1f - u - v;
        return u >= -1e-4f && v >= -1e-4f && w >= -1e-4f;
    }

    static string SlabPath(MeshCollider c)
    {
        var names = new Stack<string>();
        for (var t = c.transform; t != null; t = t.parent) names.Push(t.name);
        return string.Join("/", names.ToArray());
    }
    static string FXZ(float x, float z) => x.ToString("F2") + "," + z.ToString("F2");
    static string F(float v) => float.IsInfinity(v) ? "n/a" : v.ToString("F3");
}
