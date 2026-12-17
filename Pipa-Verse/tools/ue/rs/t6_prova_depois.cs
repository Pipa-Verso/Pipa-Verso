// 18/11/2026 (T6, "mouse bugado no quarto"): prova no Play do quarto do Prólogo. Roda DENTRO de um Play já no quarto (Cena 1).
// A entrada é simulada no MESMO caminho que o jogo lê: o estado do Mouse/Keyboard do Input System é escrito no começo de cada
// update Dynamic (InputSystem.onBeforeUpdate + InputState.Change, como o a9_zb.cs) — clique, movimento (delta) e teclas E/Esc/1/Enter.
// O Jogo lê Mouse.current.leftButton.wasPressedThisFrame / mouse.delta / Keyboard.current como lê do mouse de verdade.
// ARG: "antes" (só o começo: fala da Cena 1) ou "depois" (caminho inteiro: fala, guarda-roupa, espelho, Esc, caderno, porta).
// Saída: production/qa/evidence/pedidos_2026-11-18/t6_mouse_quarto/<ARG>.txt e fotos <ARG>_NN_*.png
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class Script
{
    const string ARG = "depois";
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18/t6_mouse_quarto";
    static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    // ---- entrada simulada (escrita no começo de cada update Dynamic)
    static bool mouseLigado, esq; static Vector2 delta, pos;
    static Key[] teclas = new Key[0]; static bool tecladoLigado;

    static void Antes()
    {
        if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= Antes; return; }
        if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
        var m = Mouse.current;
        if (m != null && mouseLigado)
            InputState.Change(m, new MouseState { position = pos, delta = delta }.WithButton(MouseButton.Left, esq), InputUpdateType.Dynamic);
        var kb = Keyboard.current;
        if (kb != null && tecladoLigado)
        {
            InputState.Change(kb, teclas.Length > 0 ? new KeyboardState(teclas) : new KeyboardState(), InputUpdateType.Dynamic);
            if (teclas.Length == 0) tecladoLigado = false;
        }
    }

    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (j == null) return "sem Jogo";
        Directory.CreateDirectory(PASTA);
        InputSystem.onBeforeUpdate -= Antes; InputSystem.onBeforeUpdate += Antes;
        j.StartCoroutine(Teste(j, ARG));
        return "prova iniciada: " + ARG;
    }

    static object F(object o, string n) => o.GetType().GetField(n, BF)?.GetValue(o);
    static object P(object o, string n) => o.GetType().GetProperty(n, BF)?.GetValue(o);
    static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, BF)?.Invoke(o, a);

    static StringBuilder sb; static string arq; static int nFoto;
    static void L(string s) { sb.AppendLine(s); Debug.Log("[t6] " + s); File.WriteAllText(arq, sb.ToString(), Encoding.UTF8); }

    static string Estado(PipaVerse.Jogo j)
    {
        var rig = F(j, "rig"); var cam = Camera.main;
        var dlg = F(j, "dialogo") as PipaVerse.Demo.Dialogo;
        return $"lockState={Cursor.lockState} visible={Cursor.visible} | tela={F(j, "tela")} diálogo={(dlg != null && dlg.Ativo)}{(dlg != null && dlg.Perguntando ? " (pergunta)" : "")} | " +
               $"câmera yaw={(float)F(rig, "yaw") * Mathf.Rad2Deg:F1}° pitch={(float)F(rig, "pitch") * Mathf.Rad2Deg:F1}° frente={(cam != null ? cam.transform.forward.ToString("F3") : "-")}";
    }

    static IEnumerator Foto(string nome)
    {
        yield return new WaitForEndOfFrame();
        string f = $"{PASTA}/{ARG}_{++nFoto:00}_{nome}.png";
        ScreenCapture.CaptureScreenshot(f);
        L($"   foto {Path.GetFileName(f)}");
        yield return null; yield return null;
    }

    static IEnumerator Quadros(int n) { for (int i = 0; i < n; i++) yield return null; }

    /// <summary>Clique esquerdo no ponto (fração da tela): aperta num quadro e solta no seguinte.</summary>
    static IEnumerator Clicar(float fx = 0.5f, float fy = 0.62f)
    {
        mouseLigado = true; delta = Vector2.zero; pos = new Vector2(Screen.width * fx, Screen.height * fy);
        esq = false; yield return Quadros(2);
        esq = true; yield return Quadros(2);
        esq = false; yield return Quadros(3);
    }

    /// <summary>Mexe o mouse: <paramref name="d"/> px por quadro durante <paramref name="n"/> quadros.</summary>
    static IEnumerator Mexer(Vector2 d, int n)
    {
        mouseLigado = true; esq = false;
        for (int i = 0; i < n; i++) { delta = d; yield return null; }
        delta = Vector2.zero; yield return Quadros(3);
    }

    static IEnumerator Tecla(Key k)
    {
        teclas = new[] { k }; tecladoLigado = true; yield return Quadros(2);
        teclas = new Key[0]; tecladoLigado = true; yield return Quadros(3);
    }

    /// <summary>Clique + movimento, com medida antes e depois (o que o pedido manda provar).</summary>
    static IEnumerator CliqueEGiro(PipaVerse.Jogo j, string rot)
    {
        L($"[{rot}] antes do clique: {Estado(j)}");
        yield return Clicar();
        L($"[{rot}] depois do clique: {Estado(j)}");
        var rig = F(j, "rig"); var cam = Camera.main;
        float y0 = (float)F(rig, "yaw"), p0 = (float)F(rig, "pitch"); var f0 = cam != null ? cam.transform.forward : Vector3.zero;
        yield return Mexer(new Vector2(14f, 0f), 30);
        yield return Mexer(new Vector2(0f, 5f), 12);
        float y1 = (float)F(rig, "yaw"), p1 = (float)F(rig, "pitch"); var f1 = cam != null ? cam.transform.forward : Vector3.zero;
        L($"[{rot}] mouse mexido (30 quadros × 14 px para a direita, 12 × 5 px para cima): yaw {y0 * Mathf.Rad2Deg:F1}° → {y1 * Mathf.Rad2Deg:F1}° " +
          $"(Δ {(y1 - y0) * Mathf.Rad2Deg:F1}°), pitch {p0 * Mathf.Rad2Deg:F1}° → {p1 * Mathf.Rad2Deg:F1}° (Δ {(p1 - p0) * Mathf.Rad2Deg:F1}°), " +
          $"câmera girou {Vector3.Angle(f0, f1):F1}° | {Estado(j)}");
    }

    static IEnumerator PassarFalas(PipaVerse.Jogo j, int max = 12)
    {
        for (int k = 0; k < max && (bool)P(j, "TesteDialogoAtivo") && !(bool)P(j, "TestePerguntando"); k++)
        { yield return Tecla(Key.E); yield return Quadros(4); if ((bool)P(j, "TesteDialogoAtivo")) { yield return Tecla(Key.E); } yield return new WaitForSecondsRealtime(0.4f); }
    }

    static IEnumerator Teste(PipaVerse.Jogo j, string rotulo)
    {
        sb = new StringBuilder(); nFoto = 0; arq = $"{PASTA}/{rotulo}.txt";
        L($"{System.DateTime.Now:HH:mm:ss} T6 prova '{rotulo}' | cena {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} | tela {Screen.width}x{Screen.height} | " +
          $"editor com foco={Application.isFocused} | entrada simulada: Input System (onBeforeUpdate + InputState.Change, update Dynamic)");
        float t = 0f;
        while (!((bool)P(j, "TesteNoQuarto") && (bool)P(j, "TesteDialogoAtivo")) && t < 60f) { t += Time.unscaledDeltaTime; yield return null; }
        yield return new WaitForSecondsRealtime(1.5f);
        L($"no quarto, fala da Cena 1 na tela ({t:F1} s)");
        yield return Foto("fala_cena1_antes_do_clique");
        // 1) clique com a fala na tela (o caso do vídeo) e o mouse mexendo
        yield return CliqueEGiro(j, "fala da Cena 1");
        yield return Foto("fala_cena1_depois_clique_e_mouse");
        // 2) passa as falas (E) e repete sem fala
        yield return PassarFalas(j);
        yield return new WaitForSecondsRealtime(0.8f);
        L($"falas passadas com E: {Estado(j)}");
        yield return CliqueEGiro(j, "sem fala");
        yield return Foto("sem_fala_depois_clique_e_mouse");
        if (rotulo != "depois") { L("FIM (antes)"); mouseLigado = false; yield break; }

        // 3) o caminho do quarto do adulto até o da criança (caixa, foto, carretel), como o TesteGuardaRoupa
        t = 0f;
        while (!(bool)P(j, "TesteNoQuartoCrianca") && t < 240f)
        {
            if ((bool)P(j, "TesteDialogoAtivo")) { yield return Tecla(Key.E); }
            else if (M(j, "TestePrimeiroInterativo") is PipaVerse.Demo.Interativo i) { L("E em " + i.name + " (direto)"); i.aoInteragir?.Invoke(); }
            yield return new WaitForSecondsRealtime(1.2f); t += 1.2f;
        }
        L($"quarto da criança ({t:F0} s): {Estado(j)}");
        t = 0f;
        while (M(j, "TesteInterativo", true) == null && t < 60f) { if ((bool)P(j, "TesteDialogoAtivo")) yield return Tecla(Key.E); yield return new WaitForSecondsRealtime(1.2f); t += 1.2f; }
        yield return new WaitForSecondsRealtime(8f);   // avatar pronto para o guarda-roupa
        yield return CliqueEGiro(j, "quarto da criança");

        // 4) guarda-roupa: de frente, E (tecla simulada) → pergunta → 1 → abre as roupas (mouse solto) → Esc (Voltar) → preso de novo
        yield return GuardaRoupa(j, true, "guarda_roupa");
        // 5) espelho (os dois feitos: cada um tem o seu E)
        M(j, "TesteEspelhoFeito", true);
        yield return GuardaRoupa(j, false, "espelho");

        // 6) Esc solta (pausa), Esc fecha a pausa, clique prende
        yield return Clicar(); L($"[Esc] antes: {Estado(j)}");
        yield return Tecla(Key.Escape); yield return Quadros(5);
        L($"[Esc] depois do Esc (pausa): {Estado(j)}");
        yield return Foto("esc_pausa_mouse_solto");
        yield return Tecla(Key.Escape); yield return Quadros(5);
        L($"[Esc] depois do 2º Esc (pausa fechada): {Estado(j)}");
        yield return CliqueEGiro(j, "Esc → clique");
        yield return Foto("esc_depois_clique_preso");

        // 7) caderno: E na frente da mesa → cartão (mouse solto) → Enter → preso
        var cad = AcharInterativo("interativo_prologo_Caderno_Capa");
        if (cad == null) L("[caderno] FALHA: ponto de E do caderno não existe");
        else
        {
            Pôr(j, cad.transform.position);
            yield return new WaitForSecondsRealtime(1.2f);
            var perto = M(j, "InterativoDoE") as PipaVerse.Demo.Interativo;
            L($"[caderno] E pega: {(perto != null ? perto.name : "nada")}");
            yield return Tecla(Key.E); yield return new WaitForSecondsRealtime(0.8f);
            L($"[caderno] aberto={PipaVerse.Historia.CampoTextoUI.AlgumAberto}: {Estado(j)}");
            yield return Foto("caderno_aberto");
            yield return Tecla(Key.Enter); yield return new WaitForSecondsRealtime(0.8f);
            L($"[caderno] confirmado (Enter) aberto={PipaVerse.Historia.CampoTextoUI.AlgumAberto}: {Estado(j)}");
        }
        // voz de fora + apelido + "Alguém bate no portão" → porta
        t = 0f;
        while (AcharInterativo("interativo_prologo_Porta") == null && t < 60f)
        {
            if (PipaVerse.Historia.CampoTextoUI.AlgumAberto) { L($"[apelido] cartão aberto: {Estado(j)}"); yield return Tecla(Key.Enter); L($"[apelido] Enter: {Estado(j)}"); }
            else if ((bool)P(j, "TesteDialogoAtivo")) yield return Tecla(Key.E);
            yield return new WaitForSecondsRealtime(1f); t += 1f;
        }
        var porta = AcharInterativo("interativo_prologo_Porta");
        L($"[porta] ponto de E: {(porta != null ? porta.rotulo : "NÃO APARECEU")} | {Estado(j)}");
        yield return CliqueEGiro(j, "antes da porta");
        yield return Foto("porta_liberada");
        mouseLigado = false;
        if (porta != null && File.Exists(PASTA + "/_ir_cidade.txt"))
        {
            Pôr(j, porta.transform.position);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Tecla(Key.E);
            L("[porta] E na porta: vídeo P3 e a cidade (o resto segue no t6_mouse_cidade.cs)");
        }
        L("FIM (depois)");
    }

    static PipaVerse.Demo.Interativo AcharInterativo(string comeco)
    {
        foreach (var i in PipaVerse.Demo.Interativo.Todos) if (i != null && i.ativo && i.name.StartsWith(comeco)) return i;
        return null;
    }

    /// <summary>Jogador a 0,6 m do ponto de E, do lado de dentro do quarto, de frente para ele.</summary>
    static void Pôr(PipaVerse.Jogo j, Vector3 alvo)
    {
        var jog = (PipaVerse.Jogador)P(j, "TesteJogador");
        var cs = (Vector3)M(j, "TesteCentroDaSala");
        var dentro = new Vector3(cs.x - alvo.x, 0f, cs.z - alvo.z);
        var frente = alvo + (dentro.sqrMagnitude > 1e-4f ? dentro.normalized : Vector3.forward) * 0.6f;
        jog.Teleportar(new Vector3(frente.x, alvo.y, frente.z));
        jog.transform.rotation = Quaternion.LookRotation(-dentro); jog.facing = PipaVerse.Tri.YawDe(jog.transform.forward);
    }

    static IEnumerator GuardaRoupa(PipaVerse.Jogo j, bool roupas, string nome)
    {
        var alvo = M(j, "TesteInterativo", roupas) as PipaVerse.Demo.Interativo;
        if (alvo == null) { L($"[{nome}] FALHA: ponto de E não existe"); yield break; }
        Pôr(j, alvo.transform.position);
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Clicar();
        L($"[{nome}] na frente, antes do E: {Estado(j)}");
        yield return Tecla(Key.E); yield return new WaitForSecondsRealtime(1f);
        if ((bool)P(j, "TestePerguntando")) { L($"[{nome}] pergunta aberta (mouse tem que estar solto): {Estado(j)}"); yield return Foto(nome + "_pergunta"); yield return Tecla(roupas ? Key.Digit1 : Key.Digit2); }
        yield return new WaitForSecondsRealtime(2.5f);
        var c = P(j, "TesteCriacao") as PipaVerse.Demo.CriacaoGenies;
        L($"[{nome}] aberto={(c != null && c.EtapaAberta)} roupas={(c != null && c.EtapaDeRoupas)}: {Estado(j)}");
        yield return Foto(nome + "_aberto_mouse_solto");
        yield return Tecla(Key.Escape); yield return new WaitForSecondsRealtime(1f);
        L($"[{nome}] depois do Esc (Voltar): aberto={(c != null && c.EtapaAberta)}: {Estado(j)}");
        if (c != null && c.EtapaAberta) { c.TesteVoltar(); yield return new WaitForSecondsRealtime(1f); L($"[{nome}] Voltar pelo botão: {Estado(j)}"); }
        yield return PassarFalas(j);
        L($"[{nome}] fechado, falas passadas: {Estado(j)}");
        yield return CliqueEGiro(j, nome + " fechado");
        yield return Foto(nome + "_fechado_preso");
    }
}
