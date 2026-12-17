import os, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.path.join(AQUI, "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts")
N = os.path.join(AQUI, "novo")
for f in ["Historia/EscolhaUI.cs"]:
    shutil.copy(os.path.join(S, f), os.path.join(AQUI, "backup"))
    shutil.copy(os.path.join(S, f), N)


def ed(p, a, b, n=1):
    p = os.path.join(N, p)
    s = open(p, encoding="utf-8-sig").read()
    assert s.count(a) == n, (p, s.count(a), a[:70])
    open(p, "w", encoding="utf-8-sig").write(s.replace(a, b))


# ---------------- EstadoCampanha: onde a missão começou
ed("EstadoCampanha.cs", '''        public int passo;''', '''        public int passo;
        /// <summary>Onde o jogador estava ao começar a missão em andamento (vida zerada volta para cá — 16/10/2026).</summary>
        public UnityEngine.Vector3 inicioMissao;
        public float inicioYaw;
        public bool temInicioMissao;''')

# ---------------- Dialogo / EscolhaUI: cancelar (missão reiniciada no meio de uma fala ou pergunta)
ed("Dialogo.cs", '''        public bool Ativo => mostrando;''', '''        public bool Ativo => mostrando;

        /// <summary>Fecha a fala sem chamar o fim (a missão foi reiniciada — vida zerada).</summary>
        public void Cancelar()
        {
            fila.Clear(); aoTerminar = null; aoPular = null; aoOpcao1 = aoOpcao2 = null; perguntando = false;
            mostrando = false;
            if (painel != null) painel.gameObject.SetActive(false);
            if (balao != null) { balao.Esconder(); balao = null; }
        }''')
ed("EscolhaUI.cs", '''        public bool Ativa => painel != null && painel.gameObject.activeSelf;''', '''        public bool Ativa => painel != null && painel.gameObject.activeSelf;

        /// <summary>Fecha a pergunta sem responder (missão reiniciada).</summary>
        public void Cancelar() { aoEscolher = null; if (painel != null) painel.gameObject.SetActive(false); }''')

# ---------------- MotorHistoria: reiniciar a missão do começo
M = "MotorHistoria.cs"
ed(M, '''        /// <summary>Há missão da campanha em andamento (lutas e brigas de NPC ficam bloqueadas — decisão 15/10).</summary>''',
   '''        /// <summary>Há missão da campanha em andamento (16/10/2026: as lutas valem também durante a missão — regra do Eduardo).</summary>''')
ed(M, '''        public Func<Vector3> posJogador;''', '''        public Func<Vector3> posJogador;
        /// <summary>Direção do jogador (yaw do Tri), gravada com o ponto de início da missão.</summary>
        public Func<float> yawJogador;
        /// <summary>Sobe a cada começo/reinício: retornos de passos antigos (fala, evento, corrotina) são ignorados.</summary>
        int geracao;
        /// <summary>Missão da campanha em andamento neste motor.</summary>
        public bool TemMissao => emMissao && missaoAtual != null;
        /// <summary>A missão foi reiniciada (vida zerada): o Jogo limpa o que os eventos criaram.</summary>
        public event Action AoReiniciarMissao;''')
ed(M, '''            c.passo = passoInicial;
            estado.Salvar();
            emMissao = true;''', '''            c.passo = passoInicial;
            if (passoInicial == 0 || !c.temInicioMissao)
            {
                c.inicioMissao = posJogador != null ? posJogador() : Vector3.zero;
                c.inicioYaw = yawJogador != null ? yawJogador() : 0f;
                c.temInicioMissao = posJogador != null;
            }
            estado.Salvar();
            emMissao = true;
            geracao++;''')
ed(M, '''        // ------------------------------------------------------------------ passos
        void RodarPasso(JObject p)
        {
            string tipo = (string)p["tipo"];''', '''        // ------------------------------------------------------------------ vida zerada (16/10/2026)
        /// <summary>Onde o jogador volta quando a vida zera: o ponto "inicio" da missão ou onde ele estava ao começá-la.</summary>
        public bool PontoDeReinicio(out Vector3 volta, out float yaw)
        {
            volta = Vector3.zero; yaw = 0f;
            if (!TemMissao) return false;
            var c = estado.campanha;
            var p = missaoAtual["inicio"] != null ? resolverPonto(missaoAtual["inicio"]) : null;
            if (p != null) { volta = p.Value; yaw = c.inicioYaw; return true; }
            if (!c.temInicioMissao) return false;
            volta = c.inicioMissao; yaw = c.inicioYaw;
            return true;
        }

        /// <summary>Começa a missão atual de novo, do primeiro passo (chamar depois de pôr o jogador no ponto de reinício).</summary>
        public void ReiniciarMissao()
        {
            if (!TemMissao) return;
            geracao++;
            passoAtivo = null;
            if (interativo != null) { Destroy(interativo.gameObject); interativo = null; }
            dialogo?.Cancelar();
            escolhaUI?.Cancelar();
            gps?.Limpar();
            hud?.Objetivo("");
            AoReiniciarMissao?.Invoke();
            Debug.Log($"[Historia] missão {estado.campanha.missao} reiniciada (vida zerada)");
            Comecar(capAtual, missaoAtual, 0);
        }

        // ------------------------------------------------------------------ passos
        void RodarPasso(JObject p)
        {
            string tipo = (string)p["tipo"];
            int g = geracao;
            Action seguir = () => { if (g == geracao) Avancar(); };   // retorno de um passo de antes do reinício não avança''')
ed(M, '''                    dialogo.Falar(() => Avancar(), falas.ToArray());''', '''                    dialogo.Falar(seguir, falas.ToArray());''')
ed(M, '''                    interativo = Interativos.Criar("historia", alvo.Value, Texto((string)p["rotulo"] ?? "interagir"), (float?)p["raio"] ?? 2.6f, () => Avancar());''',
   '''                    interativo = Interativos.Criar("historia", alvo.Value, Texto((string)p["rotulo"] ?? "interagir"), (float?)p["raio"] ?? 2.6f, seguir);''')
ed(M, '''                    escolhaUI.Perguntar(Texto((string)p["quem"] ?? ""), Texto((string)p["pergunta"] ?? ""), textos, k =>
                    {''', '''                    escolhaUI.Perguntar(Texto((string)p["quem"] ?? ""), Texto((string)p["pergunta"] ?? ""), textos, k =>
                    {
                        if (g != geracao) return;''')
ed(M, '''                    if (eventos.TryGetValue(nome, out var ev)) ev(p, () => Avancar());''', '''                    if (eventos.TryGetValue(nome, out var ev)) ev(p, seguir);''')

# ---------------- lutas liberadas na campanha (regra nova do Eduardo, 16/10/2026)
ed("Golpes.cs", '''            if (PipaVerse.Historia.MotorHistoria.EmMissao) return false;   // 15/10/2026: na campanha o conflito é no céu (Bíblia Mestra)
''', '')
ed("VidaNpc.cs", '''                if (PipaVerse.Historia.MotorHistoria.EmMissao) return false;   // 15/10/2026: sem briga durante missão da campanha
''', '')
# dano do golpe recebido: conta mesmo quando a reação não pode tocar (no ar, escalando)
ed("Golpes.cs", '''        public bool Apanhar(Vector3 atacante)
        {''', '''        public bool Apanhar(Vector3 atacante)
        {
            if (GetComponent<Jogador>() != null && FindFirstObjectByType<Jogo>() is Jogo jogo) jogo.LevouGolpe();   // barra de vida (16/10/2026)''')

# ---------------- Jogo: liga a vida junto do equipamento
ed("JogoEquipamento.cs", '''            inventario.emBatalha = () => rival != null;''', '''            inventario.emBatalha = () => rival != null;
            ConfigurarVida();
            historia.yawJogador = () => jogador.facing;''')
ed("JogoEquipamento.cs", '''        void AtualizarCasa()
        {''', '''        void AtualizarCasa()
        {
            AtualizarVida();''')
print("ok")
