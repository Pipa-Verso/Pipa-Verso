// T2 G123: captura de evidência; sem aprovar o telhado ou acionar controles de pipa.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Script
{
    const string OutputRoot = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t2_teto/evidencias_codex/runtime";
    const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly Vector3 Target = new Vector3(70.84f, 5.78f, 49.75f);
    static readonly Vector3 TestPosition = new Vector3(70.8f, 0.1f, 57.5f);
    static bool busy;

    sealed class Snapshot
    {
        public PipaVerse.Jogo game;
        public PipaVerse.Jogador player;
        public Scene scene;
        public bool semGravar;
        public Vector3 playerPosition;
        public Camera camera;
        public Vector3 cameraPosition;
        public Quaternion cameraRotation;
        public object rig;
        public FieldInfo yawField, pitchField, pointerLockedField;
        public float yaw, pitch;
        public PipaVerse.Entrada entrada;
        public bool pointerLocked, recapturarMouse, cursorVisible;
        public CursorLockMode cursorLock;
    }

    public static string Run()
    {
        if (busy) return "ABORTADO: já existe uma captura T2 G123 ativa; nenhuma ação executada.";
        if (!Application.isPlaying) return "ABORTADO: Unity não está em Play; nenhuma ação executada.";
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || active.name != "ReeloCity" || GameObject.Find("ReeloCityBairros") == null)
            return "ABORTADO: a cena ativa não é ReeloCity; nenhuma ação executada.";
        if (!PipaVerse.Demo.EstadoDemo.SemGravar)
            return "ABORTADO: SemGravar não estava ligado; nenhuma ação executada. Ative-o antes de iniciar.";

        var game = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
        var player = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
        if (game == null || player == null || game.gameObject.scene != active || player.gameObject.scene != active)
            return "ABORTADO: Jogo/Jogador ausente da cena ativa ReeloCity.";

        // Resolve and validates every reflected contract before any teleport, camera or cursor mutation.
        FieldInfo entradaField = typeof(PipaVerse.Jogo).GetField("entrada", InstanceFlags);
        FieldInfo rigField = typeof(PipaVerse.Jogo).GetField("rig", InstanceFlags);
        MethodInfo look = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", InstanceFlags, null,
            new[] { typeof(Vector3), typeof(bool), typeof(float) }, null);
        if (entradaField == null || entradaField.FieldType != typeof(PipaVerse.Entrada) ||
            rigField == null || look == null || look.ReturnType != typeof(void))
            return "ABORTADO: contrato de reflexão de Jogo/ConferirOlhar não corresponde à assinatura esperada.";

        var entrada = entradaField.GetValue(game) as PipaVerse.Entrada;
        object rig = rigField.GetValue(game);
        FieldInfo yawField = rig != null ? rig.GetType().GetField("yaw", InstanceFlags) : null;
        FieldInfo pitchField = rig != null ? rig.GetType().GetField("pitch", InstanceFlags) : null;
        FieldInfo pointerLockedField = typeof(PipaVerse.Entrada).GetField("pointerLocked", InstanceFlags);
        Camera camera = Camera.main;
        if (entrada == null || rig == null || yawField == null || yawField.FieldType != typeof(float) ||
            pitchField == null || pitchField.FieldType != typeof(float) || pointerLockedField == null ||
            pointerLockedField.FieldType != typeof(bool) || camera == null)
            return "ABORTADO: rig, entrada, câmera ou campos necessários à restauração não encontrados.";

        string runId = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture) + "_" + Guid.NewGuid().ToString("N");
        string runDir = Path.Combine(OutputRoot, runId);
        try
        {
            Directory.CreateDirectory(runDir);
            using (new FileStream(Path.Combine(runDir, "run.lock"), FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
        }
        catch (Exception e)
        {
            return "ABORTADO: não foi possível reservar diretório exclusivo de evidências (" + e.GetType().Name + ").";
        }

        var state = new Snapshot
        {
            game = game, player = player, scene = active, semGravar = PipaVerse.Demo.EstadoDemo.SemGravar,
            playerPosition = player.transform.position, camera = camera, cameraPosition = camera.transform.position,
            cameraRotation = camera.transform.rotation, rig = rig, yawField = yawField, pitchField = pitchField,
            yaw = (float)yawField.GetValue(rig), pitch = (float)pitchField.GetValue(rig), entrada = entrada,
            pointerLockedField = pointerLockedField, pointerLocked = (bool)pointerLockedField.GetValue(entrada),
            recapturarMouse = entrada.recapturarMouse, cursorLock = Cursor.lockState, cursorVisible = Cursor.visible
        };
        busy = true;
        try
        {
            game.StartCoroutine(Check(state, look, runDir));
        }
        catch (Exception e)
        {
            Restore(state);
            busy = false;
            return "ABORTADO: não foi possível iniciar a coroutine (" + e.GetType().Name + ").";
        }
        return "T2 G123 runtime iniciado; Play/ReeloCity/Jogo/Jogador/SemGravar confirmados; sem voo de pipa. Evidências: " + runDir;
    }

    static IEnumerator Check(Snapshot state, MethodInfo look, string runDir)
    {
        var log = new StringBuilder();
        try
        {
            if (!Guard(state)) { WriteUnique(runDir, "G123_rays_codex.txt", "ABORTADO antes do teleporte: guarda de cena mudou."); yield break; }
            state.entrada.TravarMouse();
            if (!Guard(state)) { WriteUnique(runDir, "G123_rays_codex.txt", "ABORTADO após preparar mouse: guarda de cena mudou."); yield break; }
            state.player.Teleportar(TestPosition);
            for (float t = 0f; t < 3f; t += Time.unscaledDeltaTime)
            {
                if (!Guard(state)) { log.AppendLine("ABORTADO: guarda de cena mudou durante enquadramento."); yield break; }
                try { look.Invoke(state.game, new object[] { Target, false, 8f }); }
                catch (Exception e) { log.AppendLine("ABORTADO: ConferirOlhar falhou: " + e.GetType().Name); yield break; }
                yield return null;
            }

            int total = 0, noHit = 0, roofHit = 0, firstBlocker = 0;
            float min = 999f, max = -999f;
            var wrong = new List<string>();
            for (float x = 66.51f; x <= 73.20f; x += 0.25f)
            for (float z = 47.47f; z <= 54.27f; z += 0.25f)
            {
                if (!Guard(state)) { log.AppendLine("ABORTADO: guarda de cena mudou durante matriz de raios."); yield break; }
                total++;
                var hits = Physics.RaycastAll(new Vector3(x, 20f, z), Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore);
                if (hits.Length == 0) { noHit++; continue; }
                Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                float y = hits[0].point.y;
                min = Mathf.Min(min, y); max = Mathf.Max(max, y);
                if (Mathf.Abs(y - 5.78f) <= 0.01f) firstBlocker++;
                bool hasRoof = false;
                foreach (var hit in hits)
                    if (hit.collider != null && hit.collider.name.Contains("G123_Laje") && Mathf.Abs(hit.point.y - 5.78f) <= 0.01f)
                    { hasRoof = true; break; }
                if (hasRoof) roofHit++;
                else if (wrong.Count < 100) wrong.Add(string.Format(CultureInfo.InvariantCulture,
                    "{0:F2},{1:F2} firstY={2:F3} collider={3}", x, z, y, hits[0].collider != null ? hits[0].collider.name : "missing"));
            }

            if (!Guard(state)) { log.AppendLine("ABORTADO: guarda de cena mudou antes das capturas."); yield break; }
            yield return new WaitForEndOfFrame();
            if (!Guard(state)) { log.AppendLine("ABORTADO: guarda de cena mudou no frame da captura."); yield break; }
            Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
            if (image == null) { log.AppendLine("CAPTURA_FALHOU: CaptureScreenshotAsTexture retornou null."); yield break; }
            try
            {
                WriteUniqueBytes(runDir, "G123_play_codex.png", image.EncodeToPNG());
            }
            catch (Exception e) { log.AppendLine("CAPTURA_FALHOU: " + e.GetType().Name); }
            finally { UnityEngine.Object.Destroy(image); }

            log.Insert(0, string.Format(CultureInfo.InvariantCulture,
                "scene=ReeloCity player={0} samples={1} first_hit_at_5_78={2} roof_collider_at_5_78={3} no_hit={4} hit_y_min={5:F3} hit_y_max={6:F3} SemGravar={7}\n",
                state.player != null ? state.player.Posicao.ToString() : "missing", total, firstBlocker, roofHit, noHit, min, max, PipaVerse.Demo.EstadoDemo.SemGravar));
            foreach (string item in wrong) log.AppendLine(item);
        }
        finally
        {
            try { Restore(state); }
            catch (Exception e) { log.AppendLine("RESTAURACAO_PARCIAL: " + e.GetType().Name); }
            try { WriteUnique(runDir, "G123_rays_codex.txt", log.ToString()); }
            catch (Exception e) { Debug.LogError("T2 G123: não foi possível salvar relatório exclusivo: " + e.GetType().Name); }
            busy = false;
        }
    }

    static bool Guard(Snapshot state)
    {
        Scene active = SceneManager.GetActiveScene();
        return Application.isPlaying && active == state.scene && active.name == "ReeloCity" &&
            GameObject.Find("ReeloCityBairros") != null && state.game != null && state.player != null &&
            state.game.gameObject.scene == active && state.player.gameObject.scene == active &&
            PipaVerse.Demo.EstadoDemo.SemGravar;
    }

    static void Restore(Snapshot state)
    {
        try
        {
            // Never teleport objects across scene changes or after Play has stopped.
            if (Application.isPlaying && SceneManager.GetActiveScene() == state.scene && state.scene.name == "ReeloCity" &&
                state.game != null && state.player != null && state.game.gameObject.scene == state.scene && state.player.gameObject.scene == state.scene)
            {
                try { state.player.Teleportar(state.playerPosition); }
                catch (Exception e) { Debug.LogError("T2 G123: restauração da posição falhou: " + e.GetType().Name); }
                try
                {
                    if (state.rig != null)
                    {
                        state.yawField.SetValue(state.rig, state.yaw);
                        state.pitchField.SetValue(state.rig, state.pitch);
                    }
                }
                catch (Exception e) { Debug.LogError("T2 G123: restauração do rig falhou: " + e.GetType().Name); }
                try
                {
                    if (state.camera != null && state.camera.gameObject.scene == state.scene)
                        state.camera.transform.SetPositionAndRotation(state.cameraPosition, state.cameraRotation);
                }
                catch (Exception e) { Debug.LogError("T2 G123: restauração da câmera falhou: " + e.GetType().Name); }
            }
        }
        finally
        {
            try
            {
                if (state.entrada != null && state.pointerLockedField != null &&
                    SceneManager.GetActiveScene() == state.scene && state.game != null && state.game.gameObject.scene == state.scene)
                {
                    state.pointerLockedField.SetValue(state.entrada, state.pointerLocked);
                    state.entrada.recapturarMouse = state.recapturarMouse;
                }
            }
            catch (Exception e) { Debug.LogError("T2 G123: restauração do estado de entrada falhou: " + e.GetType().Name); }
            try { Cursor.lockState = state.cursorLock; Cursor.visible = state.cursorVisible; }
            catch (Exception e) { Debug.LogError("T2 G123: restauração do cursor falhou: " + e.GetType().Name); }
            PipaVerse.Demo.EstadoDemo.SemGravar = state.semGravar;
        }
    }

    static void WriteUnique(string dir, string name, string value)
    {
        using (var stream = new FileStream(Path.Combine(dir, name), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false))) writer.Write(value);
    }

    static void WriteUniqueBytes(string dir, string name, byte[] bytes)
    {
        using (var stream = new FileStream(Path.Combine(dir, name), FileMode.CreateNew, FileAccess.Write, FileShare.None))
            stream.Write(bytes, 0, bytes.Length);
    }
}
