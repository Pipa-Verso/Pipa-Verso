// 09/10: planando, W inclina para cima (desce devagar), S para baixo (desce rápido), A/D curva. Teclas simuladas no Input System.
using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var pl = j.GetComponent<PipaVerse.Planador>();
    var sb = new System.Text.StringBuilder(); string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_inclinar/";
    void Teclas(params Key[] k) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k)); }
    float Pitch() { var f = j.PoseRot * Vector3.forward; return Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg; }
    System.Collections.IEnumerator Fase(string nome, float dur, Key[] k, bool foto)
    {
        Teclas(k);
        float t0 = Time.time, ult = -1, y0 = j.Posicao.y, yaw0 = j.facing;
        while (Time.time - t0 < dur && pl.Ativo)
        {
            float t = Time.time - t0;
            if (t - ult > 0.25f) { ult = t; var v = j.GetComponent<CharacterController>().velocity;
                sb.AppendLine($"{nome} {t:F2} clipe={j.PoseClipe} q={j.PoseQuadro:F1} y={j.Posicao.y:F1} vy={v.y:F2} vh={new Vector2(v.x, v.z).magnitude:F2} bico={Pitch():F1}°"); }
            yield return null;
        }
        if (foto) ScreenCapture.CaptureScreenshot(F + nome + ".png");
        sb.AppendLine($"== {nome}: desceu {y0 - j.Posicao.y:F1} m em {Time.time - t0:F1} s, giro {Mathf.DeltaAngle(yaw0 * Mathf.Rad2Deg, j.facing * Mathf.Rad2Deg):F0}°");
    }
    System.Collections.IEnumerator Rec()
    {
        var spawn = j.Posicao;
        Teclas();
        j.Teleportar(spawn + Vector3.up * 60f);
        float t0 = Time.time;
        while (!(pl.Ativo && j.PoseClipe == "pose_planar") && Time.time - t0 < 6f) yield return null;
        sb.AppendLine($"planando? {pl.Ativo} {j.PoseClipe}");
        yield return Fase("neutro", 2f, new Key[0], true);
        yield return Fase("W", 3f, new[] { Key.W }, true);
        yield return Fase("solto", 1f, new Key[0], false);
        yield return Fase("A", 1.5f, new[] { Key.A }, false);
        yield return Fase("S", 2.5f, new[] { Key.S }, true);
        yield return Fase("ate_chao", 12f, new[] { Key.S }, false);
        Teclas();
        yield return new WaitForSeconds(2f);
        sb.AppendLine($"fim ativo={pl.Ativo} chao={j.grounded} clipe={j.PoseClipe}");
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_inclinar.txt", sb.ToString());
    }
    j.StartCoroutine(Rec());
    return "teste inclinar iniciado";
} }
