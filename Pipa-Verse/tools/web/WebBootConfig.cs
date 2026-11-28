#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PipaVerse.Web
{
    /// <summary>
    /// 05/11/2026 (plano de otimização, agente H "menu_ram_reinicio"): depois de cada build Windows/Android/Linux da cópia
    /// PipaVerse-Web, acrescenta ao <c>&lt;jogo&gt;_Data/boot.config</c> as opções <c>memorysetup-*</c> dos alocadores nativos da
    /// Unity 6 que fazem a RAM VOLTAR ao Windows quando a cidade sai (voltar ao menu leve).
    ///
    /// Por quê: medido na build de 04/11 (tools/agentes_2026-11-04/menu_ram_reinicio/medidas), os objetos saem
    /// ("Unloading 38515 unused Assets") mas o processo continua com ~4 GB: parte é memória que os alocadores nativos guardam
    /// depois do pico da carga da cidade (o alocador linear de jobs em segundo plano, que lê o disco na carga assíncrona, "só
    /// cresce" — doc. Unity 6.3, Native memory allocator examples → Thread-safe linear allocator: até 512 MB com o bloco padrão de
    /// 1 MB — e os blocos de 16 MB do alocador principal/Gfx, que ficam presos por qualquer alocação viva dentro deles).
    /// Blocos menores = alocações grandes vão direto à memória virtual e são devolvidas ao SO na hora em que saem.
    ///
    /// As mesmas opções valem na linha de comando (<c>-memorysetup-...=valor</c>), que foi como foram medidas antes de virar
    /// padrão. Uma chave que já esteja no boot.config (Project Settings &gt; Memory Settings) não é trocada.
    /// DESLIGADO POR PADRÃO (05/11/2026): medido com estes valores no boot.config da build de 04/11 (rodada C), o menu depois do
    /// reinício caiu de 4245→3673 MB de commit privado e 3462→1831 MB residentes, MAS a descarga da cidade levou 33,4 s (antes 0,8–1,0 s)
    /// numa máquina ocupada por outro editor; precisa de uma rodada limpa antes de virar padrão. Ligar: <c>PIPAVERSE_MEMORYSETUP=1</c>
    /// no ambiente do build. Tirar uma opção: apagar a linha em <see cref="Opcoes"/>.
    /// </summary>
    public class WebBootConfig : IPostprocessBuildWithReport
    {
        /// <summary>Opção → valor em bytes. Ver a doc. "Native memory allocators reference" (Unity 6.3) para o padrão de cada uma.</summary>
        public static readonly KeyValuePair<string, string>[] Opcoes =
        {
            // alocador linear dos jobs de fundo (carga assíncrona da cidade): padrão 1 MB → teto 512 MB que nunca volta; 256 KB → teto 128 MB
            new KeyValuePair<string, string>("memorysetup-job-temp-allocator-block-size-background", "262144"),
            // alocador principal e de Gfx (TLSF): padrão 16 MB por bloco; 4 MB → alocações ≥ 2 MB vão à memória virtual e voltam ao
            // SO quando liberadas, e um objeto vivo prende no máximo 4 MB (antes 16 MB) depois que a cidade sai
            new KeyValuePair<string, string>("memorysetup-main-allocator-block-size", "4194304"),
            new KeyValuePair<string, string>("memorysetup-thread-allocator-block-size", "4194304"),
            new KeyValuePair<string, string>("memorysetup-gfx-main-allocator-block-size", "4194304"),
            new KeyValuePair<string, string>("memorysetup-gfx-thread-allocator-block-size", "4194304"),
        };

        public int callbackOrder => 1000;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (System.Environment.GetEnvironmentVariable("PIPAVERSE_MEMORYSETUP") != "1") return;   // opt-in até a rodada limpa
            var alvo = report.summary.platform;
            if (alvo != BuildTarget.StandaloneWindows64 && alvo != BuildTarget.StandaloneWindows && alvo != BuildTarget.StandaloneLinux64) return;
            string saida = report.summary.outputPath;   // .../PipaVerse.exe
            string dados = Path.Combine(Path.GetDirectoryName(saida) ?? ".", Path.GetFileNameWithoutExtension(saida) + "_Data");
            Aplicar(Path.Combine(dados, "boot.config"));
        }

        /// <summary>Acrescenta ao boot.config as opções que faltam. Devolve quantas entraram.</summary>
        /// <example><code>WebBootConfig.Aplicar("D:/Pipa Verse/PipaVerse-Web/Build/Windows/PipaVerse_Data/boot.config");</code></example>
        public static int Aplicar(string bootConfig)
        {
            if (!File.Exists(bootConfig)) { Debug.LogWarning("[WebBootConfig] não achei " + bootConfig); return 0; }
            var linhas = new List<string>(File.ReadAllLines(bootConfig));
            var tem = new HashSet<string>();
            foreach (var l in linhas) { int i = l.IndexOf('='); if (i > 0) tem.Add(l.Substring(0, i).Trim()); }
            int n = 0;
            foreach (var kv in Opcoes)
                if (!tem.Contains(kv.Key)) { linhas.Add(kv.Key + "=" + kv.Value); n++; }
            File.WriteAllText(bootConfig, string.Join("\n", linhas) + "\n");   // o boot.config da Unity usa só \n
            Debug.Log($"[WebBootConfig] {n} opções memorysetup-* acrescentadas em {bootConfig}");
            return n;
        }
    }
}
#endif
