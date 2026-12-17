// T2 runtime evidence only. Run inside Play with the ReeloCity scene loaded.
// Never approves a roof, changes save data, or sends kite/player input.
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Script
{
    const string Root = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedido-2026-12-14/t2_runtime_remaining_roofs_codex";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    sealed class House
    {
        public string Id; public Vector3 Roof; public Vector3 Street; public bool ApproxStreet;
        public House(string id, float x, float y, float z, float sx, float sy, float sz, bool approx = false)
        { Id = id; Roof = new Vector3(x,y,z); Street = new Vector3(sx,sy,sz); ApproxStreet = approx; }
    }
    static readonly House[] Houses = {
        new House("G4",-4.82f,12.28f,-51.97f,-19.5f,6.06f,-40f),
        new House("G7",-46.89f,17.88f,-51.39f,-40.9f,9.06f,-44.1f),
        new House("G15",35.67f,16.28f,-85.55f,32.9f,13.06f,-77.1f),
        new House("G33",-70.54f,15.08f,-74.57f,-71.8f,9.1f,-67f),
        new House("G34",-75.07f,14.88f,0.84f,-67.7f,3.1f,7.6f),
        new House("G37",-26.59f,14.88f,1.97f,-26.6f,6.06f,8.7f),
        new House("G38",-50.30f,9.28f,1.98f,-42.6f,6.06f,7.3f),
        new House("G44",71.75f,14.88f,-29.38f,57.8f,6.06f,-22.8f),
        new House("G50",48.35f,12.28f,-49.94f,46.6f,9.06f,-43.7f),
        new House("G58",47.89f,12.28f,-75.08f,46.3f,9.1f,-67.9f),
        new House("G66",-15.26f,12.08f,-8.81f,-17.4f,6.06f,-1.9f),
        new House("G71",53.74f,12.08f,-19.36f,53.4f,6.06f,-11.2f),
        new House("G72",23.70f,9.28f,-19.72f,14.3f,6.06f,-13.3f),
        new House("G78",35.31f,11.88f,37.89f,37.7f,3.06f,44f),
        new House("G85",72.72f,11.88f,0.75f,79.7f,3.1f,7.3f),
        new House("G97",71.09f,9.28f,-18.43f,77.7f,6.06f,-12.2f),
        new House("G104",64.05f,6.28f,37.76f,59.7f,3.06f,44f),
        new House("G105",42.26f,6.28f,38.44f,50.2f,3.06f,43f),
        new House("G124",51.82f,6.08f,50.46f,51.3f,0.06f,57.9f),
        new House("G125",-18.35f,3.28f,50.68f,-30.2f,0.1f,55.8f),
        new House("G5",-76.43f,9.28f,-44.46f,-84.43f,4.58f,-36.46f,true),
        new House("G75",76.45f,12.08f,-40.24f,84.45f,7.38f,-32.24f,true),
        new House("G96",-77.14f,9.28f,-36.25f,-85.14f,4.58f,-28.25f,true),
        new House("G101",17.53f,9.28f,-28.86f,25.53f,4.58f,-20.86f,true),
        new House("G130",59.59f,3.28f,50.54f,67.59f,0.1f,58.54f,true),
        new House("G133",-71.56f,3.28f,50.84f,-79.56f,0.1f,58.84f,true)
    };
    static PipaVerse.Jogo jogo;
    static PipaVerse.Jogador jogador;
    static MethodInfo olhar;
    static string pasta;
    static StringBuilder log;
    static bool busy;
    static bool stateCaptured;
    static bool captureFailed;
    static object originalRig;
    static FieldInfo rigYawField, rigPitchField;
    static float originalRigYaw, originalRigPitch;
    static Vector3 originalPlayerPosition;
    static Camera originalCamera;
    static Vector3 originalCameraPosition;
    static Quaternion originalCameraRotation;
    static CursorLockMode originalCursorLock;
    static bool originalCursorVisible;
    static bool originalSemGravar;
    static Scene originalScene;

    public static string Run()
    {
        if (busy) return "ABORTED: another T2 roof evidence run is active; no action taken.";
        jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
        jogador = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
        if (!Guard("startup")) return "ABORTED: Play/ReeloCity/player/SemGravar guard failed; no state changed.";
        // JogoPercurso.cs is a partial declaration of PipaVerse.Jogo; ConferirOlhar belongs to that type.
        olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", Flags, null,
            new[] { typeof(Vector3), typeof(bool), typeof(float) }, null);
        if (jogo == null || jogador == null || olhar == null ||
            jogo.gameObject.scene != SceneManager.GetActiveScene() || jogador.gameObject.scene != SceneManager.GetActiveScene())
            return "ABORTED: ReeloCity Jogo/Jogador or ConferirOlhar(Vector3,bool,float) missing/outside active scene.";
        Camera cam = Camera.main;
        if (cam == null) return "ABORTED: Camera.main missing; no state changed.";
        FieldInfo rigField = typeof(PipaVerse.Jogo).GetField("rig", Flags);
        originalRig = rigField != null ? rigField.GetValue(jogo) : null;
        rigYawField = originalRig != null ? originalRig.GetType().GetField("yaw", Flags) : null;
        rigPitchField = originalRig != null ? originalRig.GetType().GetField("pitch", Flags) : null;
        if (rigYawField == null || rigYawField.FieldType != typeof(float) ||
            rigPitchField == null || rigPitchField.FieldType != typeof(float))
            return "ABORTED: CameraRig yaw/pitch fields missing; no state changed.";
        originalRigYaw = (float)rigYawField.GetValue(originalRig);
        originalRigPitch = (float)rigPitchField.GetValue(originalRig);
        originalScene = SceneManager.GetActiveScene();
        originalPlayerPosition = jogador.transform.position;
        originalCamera = cam;
        originalCameraPosition = cam.transform.position;
        originalCameraRotation = cam.transform.rotation;
        originalCursorLock = Cursor.lockState;
        originalCursorVisible = Cursor.visible;
        originalSemGravar = PipaVerse.Demo.EstadoDemo.SemGravar;
        stateCaptured = true;
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture) + "_" + Guid.NewGuid().ToString("N");
        pasta = Path.Combine(Root, stamp);
        if (Directory.Exists(pasta) || File.Exists(pasta)) return "ABORTED: evidence folder already exists: " + pasta;
        try
        {
            Directory.CreateDirectory(pasta);
            // CreateNew claims this run's log atomically; an existing path is never truncated.
            using (new FileStream(Path.Combine(pasta, "run.log"), FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
        }
        catch (IOException)
        {
            RestoreState();
            return "ABORTED: evidence directory/log already exists or cannot be claimed; no evidence overwritten: " + pasta;
        }
        log = new StringBuilder();
        log.AppendLine("T2 runtime roof evidence | " + DateTime.Now.ToString("o"));
        log.AppendLine("Conclusion=EVIDENCE_ONLY_NOT_APPROVAL; VISUAL_REVIEW_REQUIRED for every capture; walk/collision=NOT_TESTED (not measured).");
        log.AppendLine("Six approximate street points: G5,G75,G96,G101,G130,G133; APPROXIMATE_POINT_REQUIRES_VISUAL_REVIEW; not verified and not approval.");
        log.AppendLine("Camera pitch request=-0.7 rad; Jogo.ConferirOlhar clamps pitch to [-0.6,0.55] rad.");
        busy = true;
        captureFailed = false;
        try { jogo.StartCoroutine(CaptureAll()); }
        catch (Exception e)
        {
            busy = false;
            RestoreState();
            return "ABORTED: could not start evidence coroutine (" + e.GetType().Name + ").";
        }
        return "Started evidence-only capture; log=" + Path.Combine(pasta, "run.log");
    }

    static bool Guard(string phase)
    {
        bool playing = Application.isPlaying;
        bool city = SceneManager.GetActiveScene().name == "ReeloCity" && GameObject.Find("ReeloCityBairros") != null;
        bool objectsInCity = jogo != null && jogo.gameObject.scene == SceneManager.GetActiveScene() &&
            jogador != null && jogador.gameObject.scene == SceneManager.GetActiveScene();
        var screenField = jogo != null ? typeof(PipaVerse.Jogo).GetField("tela", Flags) : null;
        bool inGameScreen = screenField != null && screenField.GetValue(jogo).ToString() == "Jogo";
        bool safe = PipaVerse.Demo.EstadoDemo.SemGravar;
        if (!playing || !city || !objectsInCity || !inGameScreen || !safe)
            LogLine("ABORT " + phase + " playing=" + playing + " city=" + city + " objectsInCity=" + objectsInCity + " gameScreen=" + inGameScreen + " SemGravar=" + safe);
        return playing && city && objectsInCity && inGameScreen && safe;
    }
    static void LogLine(string value)
    {
        if (log == null) return;
        log.AppendLine(DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + value);
        string path = Path.Combine(pasta, "run.log");
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.Read))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
        {
            stream.SetLength(0);
            writer.Write(log.ToString());
        }
    }
    static IEnumerator CaptureAll()
    {
        try
        {
            foreach (House h in Houses)
            {
                if (!Guard(h.Id + " top phase")) yield break;
                Vector3 topTarget = h.Roof + new Vector3(0f, -0.35f, 2f);
                yield return RunCapture(h, "top", h.Roof, topTarget, false);
                if (captureFailed) yield break;
                if (!h.ApproxStreet)
                {
                    if (!Guard(h.Id + " external phase")) yield break;
                    yield return RunCapture(h, "street", h.Street, h.Roof, false);
                    if (captureFailed) yield break;
                }
                else
                {
                    if (!Guard(h.Id + " approximate external phase")) yield break;
                    yield return RunCapture(h, "external_candidate_NOT_VERIFIED", h.Street, h.Roof, true);
                    if (captureFailed) yield break;
                }
            }
            LogLine("FINAL EVIDENCE_ONLY_NOT_APPROVAL; VISUAL_REVIEW_REQUIRED for every capture; approximate street points remain unverified; walking/collision NOT_TESTED (not measured).");
        }
        finally { RestoreState(); busy = false; }
    }
    static IEnumerator RunCapture(House h, string view, Vector3 from, Vector3 target, bool candidate)
    {
        IEnumerator capture = Capture(h, view, from, target, candidate);
        while (true)
        {
            bool hasNext;
            object current = null;
            string error = null;
            try { hasNext = capture.MoveNext(); if (hasNext) current = capture.Current; }
            catch (Exception e)
            {
                hasNext = false;
                error = e.GetType().Name;
            }
            if (error != null) { LogLine(h.Id + " " + view + " ABORT unexpected capture error: " + error); captureFailed = true; yield break; }
            if (!hasNext) yield break;
            yield return current;
        }
    }
    static IEnumerator Capture(House h, string view, Vector3 from, Vector3 target, bool candidate)
    {
        string name = h.Id + "_" + view + ".png";
        string path = Path.Combine(pasta, name);
        string status = candidate
            ? "APPROXIMATE_POINT_REQUIRES_VISUAL_REVIEW_NOT_VERIFIED_NOT_APPROVAL"
            : "CAPTURE_REQUIRES_VISUAL_REVIEW_EVIDENCE_ONLY_NOT_APPROVAL";
        if (File.Exists(path)) { LogLine(h.Id + " " + view + " REFUSED_OVERWRITE " + path); captureFailed = true; yield break; }
        if (!Guard(h.Id + " " + view + " before teleport")) { captureFailed = true; yield break; }
        jogador.Teleportar(from);
        Vector3 positionAfterTeleport = jogador != null ? jogador.transform.position : Vector3.zero;
        float teleportDelta = Vector3.Distance(positionAfterTeleport, from);
        LogLine(h.Id + " " + view + " position_after_teleport expected=" + from.ToString("F3") +
            " actual=" + positionAfterTeleport.ToString("F3") + " deltaM=" + teleportDelta.ToString("F3", CultureInfo.InvariantCulture));
        if (teleportDelta > 0.5f)
        {
            LogLine(h.Id + " " + view + " ABORT position mismatch immediately after teleport; expected=" + from.ToString("F3") +
                " actual=" + positionAfterTeleport.ToString("F3") + " deltaM=" + teleportDelta.ToString("F3", CultureInfo.InvariantCulture));
            captureFailed = true;
            yield break;
        }
        if (!Guard(h.Id + " " + view + " before camera")) { captureFailed = true; yield break; }
        for (int i = 0; i < 120; i++)
        {
            if (!Guard(h.Id + " " + view + " camera frame " + i)) { captureFailed = true; yield break; }
            string invokeError = null;
            try { olhar.Invoke(jogo, new object[] { target, false, 0f }); }
            catch (Exception e) { invokeError = e.GetType().Name; }
            if (invokeError != null)
            {
                LogLine(h.Id + " " + view + " ABORT ConferirOlhar invocation failed: " + invokeError);
                captureFailed = true;
                yield break;
            }
            yield return null;
            Camera currentCamera = Camera.main;
            if (currentCamera != null && Vector3.Angle(currentCamera.transform.forward, target - currentCamera.transform.position) <= 25f)
                break;
        }
        if (!Guard(h.Id + " " + view + " before camera validation")) { captureFailed = true; yield break; }
        Camera cam = Camera.main;
        float angle = cam ? Vector3.Angle(cam.transform.forward, target - cam.transform.position) : 180f;
        Vector3 positionAtValidation = jogador != null ? jogador.transform.position : Vector3.zero;
        float positionDelta = Vector3.Distance(positionAtValidation, from);
        bool positionOk = jogador != null && jogador.gameObject.scene == SceneManager.GetActiveScene() && positionDelta <= 0.5f;
        bool cameraOk = cam != null && angle <= 25f;
        if (!positionOk || !cameraOk)
        {
            LogLine(h.Id + " " + view + " ABORT validation failed; positionOk=" + positionOk + " cameraOk=" + cameraOk +
                " angleDeg=" + angle.ToString("F1", CultureInfo.InvariantCulture) + " expected=" + from.ToString("F3") +
                " actual=" + positionAtValidation.ToString("F3") + " deltaM=" + positionDelta.ToString("F3", CultureInfo.InvariantCulture));
            captureFailed = true;
            yield break;
        }
        if (!Guard(h.Id + " " + view + " before capture")) { captureFailed = true; yield break; }
        yield return new WaitForEndOfFrame();
        if (!Guard(h.Id + " " + view + " capture frame")) { captureFailed = true; yield break; }
        try { ScreenCapture.CaptureScreenshot(path); }
        catch (Exception e) { LogLine(h.Id + " " + view + " CAPTURE_FAILED " + e.GetType().Name); captureFailed = true; yield break; }
        float writeDeadline = Time.realtimeSinceStartup + 15f;
        while (Time.realtimeSinceStartup < writeDeadline)
        {
            if (!Guard(h.Id + " " + view + " waiting for screenshot")) { captureFailed = true; yield break; }
            if (File.Exists(path) && new FileInfo(path).Length > 8) break;
            yield return new WaitForSecondsRealtime(0.1f);
        }
        bool fileOk = File.Exists(path) && new FileInfo(path).Length > 8;
        if (!fileOk) { LogLine(h.Id + " " + view + " ABORT capture file missing/empty"); captureFailed = true; yield break; }
        string imageError = ValidateRenderedPng(path);
        if (imageError != null)
        {
            LogLine(h.Id + " " + view + " ABORT capture is not usable visual evidence: " + imageError + " file=" + path);
            captureFailed = true;
            yield break;
        }
        LogLine(h.Id + " " + view + " status=" + status + " file=" + path + " fileVerified=" + fileOk +
            " camera=" + cameraOk + " angleDeg=" + angle.ToString("F1", CultureInfo.InvariantCulture) +
            " position=" + from.ToString("F2") + " target=" + target.ToString("F2") +
            (h.ApproxStreet ? " externalPoint=APPROXIMATE" : ""));
    }

    // A non-empty PNG can still be a full-frame black capture. Sample the decoded
    // image at a grid and require visible color/brightness variation before logging it.
    static string ValidateRenderedPng(string path)
    {
        Texture2D decoded = null;
        try
        {
            decoded = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (!decoded.LoadImage(File.ReadAllBytes(path), false)) return "PNG decode failed";
            if (decoded.width < 16 || decoded.height < 16) return "PNG dimensions too small: " + decoded.width + "x" + decoded.height;
            int minLuma = 255, maxLuma = 0, varied = 0;
            Color32 previous = new Color32(0, 0, 0, 0);
            bool havePrevious = false;
            for (int iy = 1; iy <= 4; iy++)
            for (int ix = 1; ix <= 4; ix++)
            {
                int x = decoded.width * ix / 5;
                int y = decoded.height * iy / 5;
                Color32 c = decoded.GetPixel(x, y);
                int luma = (c.r * 299 + c.g * 587 + c.b * 114) / 1000;
                minLuma = Math.Min(minLuma, luma);
                maxLuma = Math.Max(maxLuma, luma);
                if (havePrevious && (Math.Abs(c.r - previous.r) + Math.Abs(c.g - previous.g) + Math.Abs(c.b - previous.b)) >= 12) varied++;
                previous = c;
                havePrevious = true;
            }
            if (maxLuma <= 3) return "sampled frame is black (max luma=" + maxLuma + ")";
            if (maxLuma - minLuma < 8 || varied < 3)
                return "sampled frame lacks rendered variation (luma=" + minLuma + ".." + maxLuma + ", variedSamples=" + varied + ")";
            return null;
        }
        catch (Exception e) { return "PNG validation failed: " + e.GetType().Name; }
        finally { if (decoded != null) UnityEngine.Object.Destroy(decoded); }
    }

    static void RestoreState()
    {
        if (!stateCaptured) return;
        try
        {
            if (jogador != null && originalScene.IsValid() && jogador.gameObject.scene == originalScene)
                jogador.Teleportar(originalPlayerPosition);
            if (originalCamera != null && originalScene.IsValid() && originalCamera.gameObject.scene == originalScene)
            {
                originalCamera.transform.SetPositionAndRotation(originalCameraPosition, originalCameraRotation);
            }
            if (originalRig != null)
            {
                rigYawField.SetValue(originalRig, originalRigYaw);
                rigPitchField.SetValue(originalRig, originalRigPitch);
            }
        }
        catch (Exception e) { LogLine("RESTORE_POSITION_CAMERA_ERROR " + e.GetType().Name); }
        try
        {
            Cursor.lockState = originalCursorLock;
            Cursor.visible = originalCursorVisible;
            PipaVerse.Demo.EstadoDemo.SemGravar = originalSemGravar;
        }
        catch (Exception e) { LogLine("RESTORE_CURSOR_OR_SEMGRAVAR_ERROR " + e.GetType().Name); }
        stateCaptured = false;
    }
}
