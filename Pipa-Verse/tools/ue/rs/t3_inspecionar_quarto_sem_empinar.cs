// T3: leitura do estado da UI de pipa no Quarto. Nenhum input ou ação de gameplay.
// Executar somente em Play, com Quarto ativa e Jogo.NoQuarto=true.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Script
{
    const string Pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t3_lobby/evidencias_quarto";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly Regex MarcadorPipa = new Regex(@"(empinar|soltar\s+(a\s+)?pipa|pipa_subir|kite\s*(toggle|button))", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string Run()
    {
        if (!Application.isPlaying) return "ABORTADO: Unity não está em Play.";

        var cena = SceneManager.GetActiveScene();
        var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (cena.name != "Quarto" || jogo == null || jogo.gameObject.scene != cena || !NoQuarto(jogo))
            return $"ABORTADO: esperado Play na cena Quarto e Jogo.NoQuarto=true; cena={cena.name}, jogo={(jogo != null)}, NoQuarto={(jogo != null && NoQuarto(jogo))}. Nenhum estado alterado.";

        // Bloqueia persistência do EstadoDemo; não ativa controles nem envia input.
        PipaVerse.Demo.EstadoDemo.SemGravar = true;
        if (!PipaVerse.Demo.EstadoDemo.SemGravar)
            return "ABORTADO: não foi possível confirmar EstadoDemo.SemGravar.";

        var hud = Campo(jogo, "hud") as PipaVerse.UI.HudUI;
        if (hud == null) return "ABORTADO: HUD não encontrado; nenhuma captura criada.";

        bool podeEmpinar = (bool)(Campo(hud, "podeEmpinar") ?? false);
        bool flyingUI = (bool)(Campo(hud, "flyingUI") ?? false);
        var botao = Campo(hud, "kiteToggleButton") as GameObject;
        var botoes = Campo(hud, "kiteButtons") as System.Collections.IEnumerable;
        var linhasBotoes = new List<string>();
        if (botao != null) linhasBotoes.Add(FatoControle("kiteToggleButton", botao));
        if (botoes != null)
        {
            int i = 0;
            foreach (var item in botoes)
            {
                var go = item as GameObject;
                linhasBotoes.Add(go == null ? $"kiteButtons[{i}]: objeto ausente" : FatoControle($"kiteButtons[{i}]", go));
                i++;
            }
        }

        var dica = Campo(jogo, "dicasPipa");
        string dicaId = Propriedade(dica, "Atual") as string ?? "";
        bool dicaVisivel = (bool)(Propriedade(dica, "Visivel") ?? false);
        var dicaControle = UnityEngine.Object.FindFirstObjectByType<PipaVerse.UI.DicaControle>();
        string dicaControleId = dicaControle != null ? dicaControle.Atual : "";
        bool dicaControleVisivel = dicaControle != null && dicaControle.Visivel;

        int textosInspecionados = 0, textosCorrespondentes = 0;
        var textos = new List<string>();
        foreach (var componente in Resources.FindObjectsOfTypeAll<Component>())
        {
            var comportamento = componente as Behaviour;
            if (componente == null || !componente.gameObject.scene.IsValid() || !componente.gameObject.activeInHierarchy ||
                (comportamento != null && !comportamento.enabled)) continue;
            string tipo = componente.GetType().FullName;
            if (tipo != "UnityEngine.UI.Text" && tipo != "TMPro.TMP_Text") continue;
            string texto = componente is Text uiText ? uiText.text : (Propriedade(componente, "text") as string);
            if (string.IsNullOrWhiteSpace(texto) || !GraficoVisivel(componente)) continue;
            textosInspecionados++;
            if (MarcadorPipa.IsMatch(texto))
            {
                textosCorrespondentes++;
                textos.Add("Texto correspondente medido: " + componente.transform.GetHierarchyPath() + " = " + Limitar(texto, 300));
            }
        }

        string carimbo = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        string imagem = null, relatorio = null;
        Texture2D captura = null;
        var criados = new List<string>();
        try
        {
            Directory.CreateDirectory(Pasta);
            // FileMode.CreateNew falha se o caminho existir; nunca substitui evidência anterior.
            for (int tentativa = 0; tentativa < 100; tentativa++)
            {
                string sufixo = tentativa == 0 ? carimbo : carimbo + "_" + tentativa;
                imagem = Path.Combine(Pasta, "quarto_sem_empinar_" + sufixo + ".png");
                relatorio = Path.Combine(Pasta, "quarto_sem_empinar_" + sufixo + ".txt");
                try
                {
                    using (new FileStream(imagem, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
                    criados.Add(imagem);
                    using (new FileStream(relatorio, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
                    criados.Add(relatorio);
                    break;
                }
                catch (IOException)
                {
                    if (File.Exists(imagem) && !criados.Contains(imagem)) continue;
                    throw;
                }
            }
            if (criados.Count != 2) throw new IOException("Não foi possível reservar nomes exclusivos para os dois arquivos de evidência.");

            captura = ScreenCapture.CaptureScreenshotAsTexture();
            if (captura == null) throw new IOException("Unity não retornou textura da captura.");
            byte[] png = captura.EncodeToPNG();
            File.WriteAllBytes(imagem, png);

            var sb = new StringBuilder();
            sb.AppendLine("Estado medido; captura não revisada visualmente.");
            sb.AppendLine("Data local: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz"));
            sb.AppendLine("Application.isPlaying=" + Application.isPlaying);
            sb.AppendLine("Cena=" + cena.name + "; Jogo.NoQuarto=" + NoQuarto(jogo));
            sb.AppendLine("EstadoDemo.SemGravar=" + PipaVerse.Demo.EstadoDemo.SemGravar);
            sb.AppendLine("HUD.podeEmpinar=" + podeEmpinar + "; HUD.flyingUI=" + flyingUI);
            foreach (string linha in linhasBotoes) sb.AppendLine(linha);
            sb.AppendLine("Dica da pipa: id='" + dicaId + "'; Visivel=" + dicaVisivel);
            sb.AppendLine("DicaControle: id='" + dicaControleId + "'; Visivel=" + dicaControleVisivel);
            sb.AppendLine("Textos UI inspecionados=" + textosInspecionados + "; correspondências medidas=" + textosCorrespondentes);
            foreach (string linha in textos) sb.AppendLine(linha);
            sb.AppendLine("Limitação: captura, visibilidade/renderização real e ícones exigem revisão visual; estado ativo/interactible não prova o que aparece na tela.");
            sb.AppendLine("Nenhum input ou ação de pipa foi enviado. Resultado: EVIDENCE_CAPTURED_REQUIRES_VISUAL_REVIEW");
            sb.AppendLine("Imagem=" + imagem);
            File.WriteAllText(relatorio, sb.ToString(), new UTF8Encoding(false));
        }
        catch (Exception e)
        {
            string parciais = criados.Count == 0 ? "nenhum arquivo criado" : string.Join("; ", criados);
            return "ERRO ao capturar/gravar evidência (" + e.GetType().Name + "): " + e.Message + ". Arquivo(s) parcial(is) deixado(s), sem apagar: " + parciais;
        }
        finally
        {
            if (captura != null) UnityEngine.Object.DestroyImmediate(captura);
        }

        return "EVIDENCE_CAPTURED_REQUIRES_VISUAL_REVIEW: " + relatorio + " | captura=" + imagem;
    }

    static string FatoControle(string nome, GameObject go)
    {
        var botoes = go.GetComponentsInChildren<Button>(true);
        var estados = new List<string>();
        foreach (var botao in botoes) estados.Add("Button.interactable=" + botao.interactable + "; ativo=" + botao.isActiveAndEnabled);
        int grupos = 0;
        for (Transform t = go.transform; t != null; t = t.parent)
            foreach (var grupo in t.GetComponents<CanvasGroup>())
            {
                grupos++;
                estados.Add("CanvasGroup(alpha=" + grupo.alpha + ", interactable=" + grupo.interactable + ", blocksRaycasts=" + grupo.blocksRaycasts + ")");
            }
        return nome + ": existe=true; activeInHierarchy=" + go.activeInHierarchy + "; Buttons=" + (botoes.Length == 0 ? "nenhum" : string.Join(" | ", estados)) + "; CanvasGroups=" + grupos;
    }

    static bool NoQuarto(object jogo)
    {
        var p = jogo.GetType().GetProperty("NoQuarto", Flags);
        return p != null && p.PropertyType == typeof(bool) && (bool)p.GetValue(jogo, null);
    }

    static object Campo(object alvo, string nome) => alvo == null ? null : alvo.GetType().GetField(nome, Flags)?.GetValue(alvo);
    static object Propriedade(object alvo, string nome) => alvo == null ? null : alvo.GetType().GetProperty(nome, Flags)?.GetValue(alvo, null);

    static bool GraficoVisivel(Component componente)
    {
        var g = componente as Graphic;
        if (g != null && g.color.a <= 0.01f) return false;
        for (Transform t = componente.transform; t != null; t = t.parent)
        {
            var grupo = t.GetComponent<CanvasGroup>();
            if (grupo != null && grupo.alpha <= 0.01f) return false;
        }
        return true;
    }

    static string Limitar(string texto, int max)
    {
        texto = texto.Replace("\r", " ").Replace("\n", " ").Trim();
        return texto.Length <= max ? texto : texto.Substring(0, max) + "…";
    }
}

static class T3TransformExtensao
{
    public static string GetHierarchyPath(this Transform transform)
    {
        var partes = new Stack<string>();
        for (var t = transform; t != null; t = t.parent) partes.Push(t.name);
        return string.Join("/", partes.ToArray());
    }
}
