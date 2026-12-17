using UnityEditor;

namespace PipaVerse.GTA4
{
    /// <summary>Chuva, etapa 1 (18/10/2026): menu de teste do clima — só em Play. Mesmo efeito das teclas F1–F5, F10 e F12.</summary>
    public static class ClimaMenu
    {
        const string M = "PipaVerse/Clima/";
        static bool EmPlay() => EditorApplication.isPlaying && ChuvaClima.Instancia != null;

        [MenuItem(M + "Limpo (F1)")] static void Limpo() => ChuvaClima.Forcar(ChuvaClima.Teste.Limpo);
        [MenuItem(M + "Nublado (F2)")] static void Nublado() => ChuvaClima.Forcar(ChuvaClima.Teste.Nublado);
        [MenuItem(M + "Garoa (F3)")] static void Garoa() => ChuvaClima.Forcar(ChuvaClima.Teste.Garoa);
        [MenuItem(M + "Chuva (F4)")] static void Chuva() => ChuvaClima.Forcar(ChuvaClima.Teste.Chuva);
        [MenuItem(M + "Tempestade (F5)")] static void Tempestade() => ChuvaClima.Forcar(ChuvaClima.Teste.Tempestade);
        [MenuItem(M + "Sequência completa agora (F10)")] static void Agora() => ChuvaClima.ChuvaAgora();
        [MenuItem(M + "Voltar ao sorteio (F12)")] static void Sorteio() => ChuvaClima.VoltarAoSorteio();

        [MenuItem(M + "Limpo (F1)", true)] [MenuItem(M + "Nublado (F2)", true)] [MenuItem(M + "Garoa (F3)", true)]
        [MenuItem(M + "Chuva (F4)", true)] [MenuItem(M + "Tempestade (F5)", true)]
        [MenuItem(M + "Sequência completa agora (F10)", true)] [MenuItem(M + "Voltar ao sorteio (F12)", true)]
        static bool Validar() => EmPlay();
    }
}
