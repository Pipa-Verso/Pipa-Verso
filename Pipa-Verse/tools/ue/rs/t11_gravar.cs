// 18/11/2026 (T11, sons da cidade): grava a SAÍDA do AudioListener no Play (AudioListener.GetOutputData a cada quadro, emendando
// os blocos pela sobreposição exata das amostras) e mede RMS/pico. ARG = "rotulo|x|z": leva o jogador a (x,z), põe 11h, espera 8 s
// e grava 20 s da mistura inteira (wav 16 bits) + 7 s de cada grupo SOLO (os outros mudos): Ambiente, Criancas, Gente, Animais,
// Veiculos, Outros. Saída: production/qa/evidence/pedidos_2026-11-18b/t11_<rotulo>.wav e t11_<rotulo>.txt; status em
// tools/pedidos_2026-11-18b/t11_sons_cidade/gravar_status.txt ("FIM" ao acabar). Não grava save (EstadoDemo.SemGravar).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

public static class Script
{
    const string ARG = "@ARG@";
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b";
    const string STATUS = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18b/t11_sons_cidade/gravar_status.txt";
    const int N = 8192, K = 32;
    static readonly string[] Grupos = { "Ambiente", "Criancas", "Gente", "Animais", "Veiculos", "Outros" };

    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        PipaVerse.Demo.EstadoDemo.SemGravar = true;
        var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (j == null) return "sem Jogo";
        var a = ARG.Split('|');
        Directory.CreateDirectory(PASTA);
        File.WriteAllText(STATUS, "iniciando " + ARG);
        j.StartCoroutine(Teste(j, a[0], float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture)));
        return "gravação iniciada: " + ARG;
    }

    public static string Grupo(AudioSource s)
    {
        if (s == null) return "Outros";
        if (s.gameObject.name == "VozNpc") return "Gente";
        var c = s.clip != null ? s.clip.name : s.gameObject.name;
        if (c.StartsWith("Voice_")) return "Gente";
        if (c.StartsWith("Crowd") || c.StartsWith("criancas")) return "Criancas";
        if (c.StartsWith("City Ambience") || c.StartsWith("cidade_dia") || c.StartsWith("Ambiance_") || c.StartsWith("passaros") || c.StartsWith("Rain")
            || c.StartsWith("Thunder") || c.StartsWith("Underwater")) return "Ambiente";
        if (c.StartsWith("Vehicle_")) return "Veiculos";
        if (c.StartsWith("Cat_") || c.StartsWith("chicken") || c.StartsWith("pidgeon") || c.Contains("_M_") || c.Contains("Dog")) return "Animais";
        return "Outros";
    }

    static void Solo(string g)
    {
        foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            s.mute = g != null && Grupo(s) != g;
    }

    // ---------------- captura
    static float[] pl = new float[N], pr = new float[N], nl = new float[N], nr = new float[N];
    static bool temAnterior; static double dspAnt; static int buracos;
    static void Capturar(List<float> saida)
    {
        int sr = AudioSettings.outputSampleRate;
        AudioListener.GetOutputData(nl, 0); AudioListener.GetOutputData(nr, 1);
        double dsp = AudioSettings.dspTime;
        int novas;
        if (!temAnterior) novas = 0;
        else
        {
            novas = -1; bool silencio = true;
            for (int i = N - K; i < N; i++) if (Mathf.Abs(pl[i]) > 1e-7f) { silencio = false; break; }
            if (!silencio)
                for (int sft = 0; sft <= N - K; sft++)
                {
                    int jj = N - K - sft; bool ok = true;
                    for (int i = 0; i < K; i++) if (nl[jj + i] != pl[N - K + i]) { ok = false; break; }
                    if (ok) { novas = sft; break; }
                }
            if (novas < 0)
            {
                int est = (int)System.Math.Round((dsp - dspAnt) * sr);
                if (!silencio) buracos++;
                novas = Mathf.Clamp(est, 0, N);
            }
        }
        for (int i = N - novas; i < N; i++) { saida.Add(nl[i]); saida.Add(nr[i]); }
        System.Array.Copy(nl, pl, N); System.Array.Copy(nr, pr, N);
        temAnterior = true; dspAnt = dsp;
    }

    static IEnumerator Gravar(List<float> saida, float segundos, string solo)
    {
        temAnterior = false; buracos = 0;
        int sr = AudioSettings.outputSampleRate;
        int alvo = (int)(segundos * sr) * 2;
        float tSolo = 0f;
        Solo(solo);
        while (saida.Count < alvo)
        {
            Capturar(saida);
            tSolo += Time.unscaledDeltaTime;
            if (tSolo > 0.5f) { tSolo = 0f; Solo(solo); }   // fontes novas (vozes, bichos) também obedecem ao solo
            yield return null;
        }
        Solo(null);
    }

    static string Medir(List<float> x, int sr, out double rmsDb, out double picoDb)
    {
        double soma = 0; float pico = 0; int acima = 0; float lim = Mathf.Pow(10f, -1f / 20f);
        for (int i = 0; i < x.Count; i++) { float v = Mathf.Abs(x[i]); soma += v * v; if (v > pico) pico = v; if (v > lim) acima++; }
        rmsDb = 10 * System.Math.Log10(System.Math.Max(soma / System.Math.Max(1, x.Count), 1e-12));
        picoDb = 20 * System.Math.Log10(System.Math.Max(pico, 1e-9));
        // RMS de janelas de 50 ms: percentil 95 (o "estouro" curto)
        int w = sr / 20 * 2; var jan = new List<double>();
        for (int i = 0; i + w <= x.Count; i += w) { double s2 = 0; for (int k = 0; k < w; k++) s2 += x[i + k] * x[i + k]; jan.Add(10 * System.Math.Log10(System.Math.Max(s2 / w, 1e-12))); }
        jan.Sort(); double p95 = jan.Count > 0 ? jan[(int)(jan.Count * 0.95)] : -120;
        return $"RMS {rmsDb:F1} dBFS | pico {picoDb:F1} dBFS | RMS50ms p95 {p95:F1} dBFS | amostras > -1 dBFS: {acima} | {x.Count / 2 / (float)sr:F1} s | emendas perdidas {buracos}";
    }

    static void Wav(string arq, List<float> x, int sr)
    {
        using (var f = new BinaryWriter(File.Create(arq)))
        {
        int n = x.Count;
        f.Write(Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + n * 2); f.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(sr); f.Write(sr * 4); f.Write((short)4); f.Write((short)16);
        f.Write(Encoding.ASCII.GetBytes("data")); f.Write(n * 2);
        for (int i = 0; i < n; i++) f.Write((short)Mathf.Clamp(Mathf.RoundToInt(x[i] * 32767f), -32768, 32767));
        }
    }

    static string Limitador()
    {
        var t = System.Type.GetType("PipaVerse.Audio.LimitadorSaida, Assembly-CSharp");
        if (t == null) return "LimitadorSaida: não existe (antes)";
        var ouv = Object.FindAnyObjectByType<AudioListener>();
        bool tem = ouvido != null && ouvido.GetComponent(t) != null;
        object P(string n) => t.GetProperty(n, BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
        return $"LimitadorSaida no ouvinte={tem} picoEntrada={20 * Mathf.Log10(Mathf.Max((float)P("PicoEntrada"), 1e-9f)):F1} dBFS picoSaida={20 * Mathf.Log10(Mathf.Max((float)P("PicoSaida"), 1e-9f)):F1} dBFS reduçãoMax={(float)P("ReducaoMaxDb"):F1} dB blocos={P("Blocos")}";
    }

    static bool seguindo; static int corrigidas; static AudioListener ouvCam; static GameObject ouvido;
    /// <summary>No Play de teste a câmera fica parada longe do jogador (CameraPrincipal presa em ~(5;1,3;59)): o ouvinte da câmera
    /// é desligado e um ouvinte de teste vai na cabeça do jogador (com o LimitadorSaida, se existir — o mesmo que o SonsCidade põe).</summary>
    static IEnumerator Seguir(PipaVerse.Jogador jog)
    {
        ouvCam = Object.FindAnyObjectByType<AudioListener>();
        if (ouvCam != null) ouvCam.enabled = false;
        ouvido = new GameObject("t11_ouvido"); ouvido.AddComponent<AudioListener>();
        var lt = System.Type.GetType("PipaVerse.Audio.LimitadorSaida, Assembly-CSharp");
        if (lt != null) ouvido.AddComponent(lt);
        while (seguindo)
        {
            if (jog != null) { ouvido.transform.position = jog.Posicao + Vector3.up * 1.6f; ouvido.transform.rotation = Quaternion.LookRotation(jog.transform.forward); corrigidas++; }
            yield return null;
        }
        Object.Destroy(ouvido);
        if (ouvCam != null) ouvCam.enabled = true;
    }

    static IEnumerator Teste(PipaVerse.Jogo j, string rotulo, float x, float z)
    {
        var sb = new StringBuilder();
        void L(string s) { sb.AppendLine(s); Debug.Log("[t11] " + s); File.WriteAllText(STATUS, sb.ToString()); }
        var BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", BF).GetValue(j);
        var p = new Vector3(x, 120f, z);
        if (Physics.Raycast(p, Vector3.down, out var h, 200f)) p = h.point + Vector3.up * 0.1f; else p.y = 2f;
        jog.Teleportar(p);
        seguindo = true; corrigidas = 0; j.StartCoroutine(Seguir(jog));
        PipaVerse.CicloDiaNoite.DefinirHora(11f);
        L($"T11 gravação '{rotulo}' em {p} | hora {PipaVerse.CicloDiaNoite.Hora:F1} noite {PipaVerse.CicloDiaNoite.Noite:F2} chuva {PipaVerse.GTA4.ClimaHorario.Chuva:F2} | {System.DateTime.Now:HH:mm:ss}");
        yield return new WaitForSecondsRealtime(4f);
        if (Physics.Raycast(new Vector3(x, 120f, z), Vector3.down, out h, 200f)) { jog.Teleportar(h.point + Vector3.up * 0.1f); L("chão depois da carga: " + h.point); }
        yield return new WaitForSecondsRealtime(4f);
        var lt = System.Type.GetType("PipaVerse.Audio.LimitadorSaida, Assembly-CSharp");
        lt?.GetMethod("Zerar")?.Invoke(null, null);
        int sr = AudioSettings.outputSampleRate;
        // fontes tocando agora (inventário)
        var cont = new Dictionary<string, int>();
        foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (s.isPlaying) { var g = Grupo(s); cont[g] = (cont.TryGetValue(g, out var c) ? c : 0) + 1; }
        var inv = new StringBuilder(); foreach (var kv in cont) inv.Append($"{kv.Key}={kv.Value} ");
        L($"fontes tocando: {inv} | mixer={(System.Type.GetType("PipaVerse.Audio.MixSom, Assembly-CSharp") != null ? "MixSom" : "não")} | taxa {sr} Hz");

        var tudo = new List<float>(sr * 2 * 21);
        yield return Gravar(tudo, 20f, null);
        Wav($"{PASTA}/t11_{rotulo}.wav", tudo, sr);
        L("MISTURA 20 s: " + Medir(tudo, sr, out _, out _));
        L(Limitador());
        foreach (var g in Grupos)
        {
            var seg = new List<float>(sr * 2 * 8);
            yield return Gravar(seg, 7f, g);
            L($"  solo {g,-9}: " + Medir(seg, sr, out _, out _));
        }
        var ms = System.Type.GetType("PipaVerse.Audio.MixSom, Assembly-CSharp");
        if (ms != null) L($"MixSom: vozes de gente liberadas {ms.GetProperty("Liberadas").GetValue(null)} barradas {ms.GetProperty("Barradas").GetValue(null)}");
        L(Limitador());
        seguindo = false;
        L($"ouvinte em {ouvido.transform.position} (ouvinte de teste na cabeça do jogador, {corrigidas} quadros)");
        File.WriteAllText($"{PASTA}/t11_{rotulo}.txt", sb.ToString(), Encoding.UTF8);
        L("FIM");
    }
}
