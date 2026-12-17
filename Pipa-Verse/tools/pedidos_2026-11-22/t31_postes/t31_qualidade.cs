// T31 (22/11/2026): em Play (sem gravar), põe a qualidade escolhida à mão (ARG = 0 Baixa, 1 Média, 2 Alta — o Eduardo joga na Alta,
// "nível 2 (manual)" no Player.log) e diz o que ficou no asset URP (GPU Resident Drawer, tamanho mínimo, sombras). Não grava PlayerPrefs
// (EstadoDemo.SemGravar). Escreve "fim" em andamento_t31_qualidade.txt.
using UnityEngine; using System.Reflection;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var menu = typeof(PipaVerse.Jogo).GetField("menu", F)?.GetValue(j) as PipaVerse.Demo.MenuInicial; if (menu == null) return "sem menu";
    int q = int.Parse("@ARG@");
    menu.escolhaManual = true;
    typeof(PipaVerse.Demo.MenuInicial).GetField("qual", F).SetValue(menu, q);
    typeof(PipaVerse.Demo.MenuInicial).GetMethod("Atualizar", F).Invoke(menu, null);
    var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
    string r = $"qualidade {menu.Qualidade} manual={menu.escolhaManual} GRD={urp.gpuResidentDrawerMode} telaMin={urp.smallMeshScreenPercentage} sombra={urp.shadowDistance} cascatas={urp.shadowCascadeCount} lodBias={QualitySettings.lodBias}";
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t31_postes/andamento_t31_qualidade.txt", r + "\nfim\n");
    return r;
  }
}
