namespace PipaVerse.GTA4
{
    /// <summary>
    /// 03/11/2026 (Eduardo, vídeo "Cair no chão": "200 anos pra levantar", "tá muito travado", "tem que ser briga, bater rápido"):
    /// RITMO da luta e das quedas num bloco só. Os tempos medidos do GTA IV continuam em ParametrosQueda.tempos e na
    /// TabelaAcoesLuta (referência); aqui fica o quanto o Pipa Verse é mais ÁGIL que eles. Só tempo/velocidade: as poses e
    /// clipes aprovados são os mesmos (nenhuma junta passa da anatomia por isso — o caminho é o mesmo, só mais rápido).
    /// Valor 1 = como era antes. Estático para ajustar no Play (Inspector de debug / console) sem tocar em asset.
    /// </summary>
    public static class RitmoLuta
    {
        // ------------------------------------------------------------------ queda e levantar (CorpoAtivo)
        /// <summary>s deitado e PARADO antes de levantar (antes: 1,5–2,2 s do ParametrosQueda.tempos.tempoDeitado).</summary>
        public static float DeitadoMin = 0.30f, DeitadoMax = 0.45f;
        /// <summary>Nocaute (inconsciente) não acelera: usa o tempo medido do IV × este fator (antes ×2).</summary>
        public static float MultDeitadoNocaute = 2f;
        /// <summary>s sem se mexer para contar como "parado no chão" (antes 0,3 s).</summary>
        public static float LimiarParado = 0.15f;
        /// <summary>Teto do CatchFall (mãos ao chão) antes de poder levantar (antes 1,2 s = PCatchFall.tempoProteger).</summary>
        public static float ProtegerMax = 0.45f;
        /// <summary>Teto absoluto no chão sem conseguir parar (antes 8 s + deitado).</summary>
        public static float TetoNoChao = 3f;
        /// <summary>Mistura pose do ragdoll → 1º quadro do clipe de levantar (antes 0,4 s).</summary>
        public static float MisturaLevantar = 0.2f;
        /// <summary>Virar de lado para de bruços (antes 0,8 s).</summary>
        public static float VirarDeLado = 0.45f;
        /// <summary>Velocidade do clipe aprovado de levantar e do levantar provisório (antes 1×).</summary>
        public static float VelocidadeLevantar = 1.6f;
        /// <summary>Cambaleou e recuperou: volta para a animação em (antes 0,533 s).</summary>
        public static float MisturaRecuperar = 0.3f;

        // ------------------------------------------------------------------ golpes (LutadorGTA / Golpes / RevideNpc)
        /// <summary>Multiplicador do playback dos golpes do JOGADOR (antes 1×).</summary>
        public static float VelocidadeGolpeJogador = 1.5f;
        /// <summary>Multiplicador do playback dos golpes da IA (antes 1×; IA_* da tabela = 0,85 → ~1,19).</summary>
        public static float VelocidadeGolpeIA = 1.4f;
        /// <summary>Jogador: golpe na fila corta a volta do anterior este nº de quadros (30 q/s do clipe) depois do impacto.</summary>
        public static float CancelarQuadrosDepoisImpacto = 3f;
        /// <summary>Mistura do golpe cortado para o próximo (s).</summary>
        public static float MisturaCancelar = 0.08f;
        /// <summary>Mistura de entrada/saída da pose de luta (antes 0,12 s).</summary>
        public static float MisturaPoseLuta = 0.08f;
        /// <summary>Guarda viva depois do último golpe (antes 1,5 s).</summary>
        public static float GuardaDepois = 1.0f;
        /// <summary>Janela de combo da IA depois do golpe que acertou (antes 1,3 s).</summary>
        public static float RecoilIA = 0.8f;

        // ------------------------------------------------------------------ reações
        /// <summary>Velocidade da reacao_cambalear do jogador (antes 1×).</summary>
        public static float VelocidadeReacaoJogador = 1.4f;
        /// <summary>Multiplica InfoReacao.velocidade (gancho para as reações por quadrante).</summary>
        public static float VelocidadeReacao = 1.3f;
        /// <summary>Saída da reação para a guarda (antes 0,45 s).</summary>
        public static float SaidaReacao = 0.25f;
        /// <summary>Teto de segurança do estado Reagindo (antes 1,2 s).</summary>
        public static float MaxReacao = 0.8f;
        /// <summary>Duração da reação procedural (ReacaoGolpeRecuo) × (antes 1×).</summary>
        public static float MultDuracaoRecuo = 0.6f;

        // ------------------------------------------------------------------ cadência da IA (IALutaNpc)
        /// <summary>Aviso (troca de peso) antes do golpe da IA × (antes 0,2–0,3 s).</summary>
        public static float MultAvisoIA = 0.6f;
        /// <summary>Pausas em guarda da IA depois do golpe / bloqueio × (antes 0,8–1,5 s acertou; 0,25–0,7 errou).</summary>
        public static float MultPausaIA = 0.5f;
    }
}
