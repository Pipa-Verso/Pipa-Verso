#if TESTE_CENARIO_ANDROID
namespace PipaVerse.Mundo
{
    public static class PoliticaCenarioAndroidTeste
    {
        static void Exigir(bool vale, string caso)
        {
            if (!vale) throw new System.Exception(caso);
        }

        public static void Executar()
        {
            var p = new PoliticaCenarioAndroid();
            Exigir(p.Antecipar(12, 50) == 30 && p.Antecipar(0, 50) == 0, "corredor");
            Exigir(p.Antecipar(61, 50) == 0, "teleporte");
            for (int i = 1; i <= 20; i++) p.Utilizavel(i);
            Exigir(p.P95 == 19 && p.Antecipar(12, 50) == 100, "p95 e limite");
            Exigir(p.Admitir(768, 32, 32, false) && !p.Admitir(769, 32, 32, false), "regime");
            Exigir(p.Admitir(936, 32, 32, true) && !p.Admitir(937, 32, 32, true), "pico");
            Exigir(p.Admitir(0, 32, 32, true) && !p.Admitir(0, 32, 32, false), "sem PSS");
            p.Memoria(1, 600, 256);
            Exigir(p.Pressao && !p.Admitir(600, 32, 32, false), "texturas");
            p.Aviso(2);
            p.Memoria(31, 600, 200);
            Exigir(p.Pressao, "lowMemory");
            p.Memoria(33, 600, 200);
            Exigir(!p.Pressao, "estabilização");
            p.Memoria(34, 800, 200);
            p.Memoria(35, 780, 200);
            Exigir(p.Pressao && p.Admitir(780, 32, 32, true), "histerese preserva piso");
            p.Memoria(36, 750, 200);
            p.Janela(15, 15, true);
            Exigir(p.Cpu == 0 && p.Gpu == 0, "janela isolada");
            p.Janela(15, 15, true);
            Exigir(p.Cpu == 1 && p.Gpu == 1, "duas janelas");
            for (int i = 0; i < 6; i++) p.Janela(10, 10, false);
            for (int i = 0; i < 5; i++) p.Janela(10, 10, true);
            Exigir(p.Gpu == 1, "folga insuficiente");
            p.Janela(10, 10, true);
            Exigir(p.Gpu == 0 && p.Cpu == 0, "recuperação");
            p.Janela(10, 15, true);
            p.Janela(10, 15, true);
            for (int i = 0; i < 6; i++) p.Janela(10, 0, true);
            Exigir(p.Gpu == 1 && p.Cpu == 0, "GPU independente e sem restauração sem amostra");
        }
    }
}
#endif
