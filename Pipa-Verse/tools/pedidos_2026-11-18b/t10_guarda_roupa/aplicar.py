# T10 (18/11/2026) — guarda-roupa x espelho num menu só. Edições PONTUAIS (cada trecho antigo tem que existir 1 vez).
# Uso: python -I aplicar.py [--conferir]   (--conferir só verifica se todos os trechos batem, sem gravar)
import sys, io

S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts" + "\\"
ED = []   # (arquivo, antigo, novo)

def e(arq, antigo, novo): ED.append((arq, antigo, novo))

# ------------------------------------------------------------------ EstadoDemo.cs
e("Demo/EstadoDemo.cs",
"""        public string avatarGenies = "";
""",
"""        public string avatarGenies = "";
        /// <summary>
        /// 18/11/2026 (T10, Eduardo: "não faz sentido o jogador poder mudar as características físicas toda vez… é só na primeira
        /// vez que ele escolhe"): corpo, pele, cabelo e rosto já foram escolhidos (no espelho, uma vez). Daí em diante o espelho não
        /// abre mais o físico e o guarda-roupa abre direto nas roupas. Saves de antes do campo: ver <see cref="MigrarFisico"/>.
        /// </summary>
        public bool fisicoEscolhido;
""")
e("Demo/EstadoDemo.cs",
"""                e.diarias ??= new Diarias.EstadoDiarias();
""",
"""                e.diarias ??= new Diarias.EstadoDiarias();
                MigrarFisico(e, j);   // 18/11/2026 (T10): só na memória; o save não é regravado por isto
""")
e("Demo/EstadoDemo.cs",
"""        public static EstadoDemo Novo()
""",
"""        /// <summary>
        /// 18/11/2026 (T10): save sem o campo <see cref="fisicoEscolhido"/> (de antes do pedido): quem já tem avatar gravado ou já
        /// passou do Prólogo escolheu o físico e não é obrigado a escolher de novo.
        /// </summary>
        public static void MigrarFisico(EstadoDemo e, JObject j)
        {
            if (e == null || (j != null && j["fisicoEscolhido"] != null)) return;
            e.fisicoEscolhido = !string.IsNullOrEmpty(e.avatarGenies) || (e.campanha != null && e.campanha.prologoConcluido);
        }

        public static EstadoDemo Novo()
""")
e("Demo/EstadoDemo.cs",
"""            roupaCima = n.roupaCima; roupaBaixo = n.roupaBaixo; equip = n.equip; bike = n.bike; skate = n.skate; diarias = n.diarias;
""",
"""            roupaCima = n.roupaCima; roupaBaixo = n.roupaBaixo; equip = n.equip; bike = n.bike; skate = n.skate; diarias = n.diarias;
            fisicoEscolhido = false;   // 18/11/2026 (T10): jogo novo escolhe o físico de novo (no espelho do Prólogo)
""")

# ------------------------------------------------------------------ CriacaoGenies.cs
e("Demo/CriacaoGenies.cs",
"""        bool etapaRoupas;
        /// <summary>Aviso""",
"""        bool etapaRoupas;
        /// <summary>18/11/2026 (T10): a etapa aberta é o menu único da primeira vez (físico + roupas, todas as abas).</summary>
        bool etapaCompleta;
        /// <summary>Aviso""")
e("Demo/CriacaoGenies.cs",
"""            bool visual = !modoEtapa || !etapaRoupas, roupas = !modoEtapa || etapaRoupas;
""",
"""            bool visual = !modoEtapa || etapaCompleta || !etapaRoupas, roupas = !modoEtapa || etapaCompleta || etapaRoupas;
""")
e("Demo/CriacaoGenies.cs",
"""        public bool EtapaDeRoupas => modoEtapa && etapaRoupas;
""",
"""        public bool EtapaDeRoupas => modoEtapa && etapaRoupas;
        /// <summary>18/11/2026 (T10, teste do guarda-roupa): a etapa aberta é o menu único da primeira vez (físico + roupas).</summary>
        public bool EtapaCompleta => modoEtapa && etapaCompleta;
""")
e("Demo/CriacaoGenies.cs",
"""        public void MostrarEtapa(string tituloEtapa, string textoBotao, bool roupas, Action aoPronto, Action aoCancelar = null)
        {
            Mostrar(true, "", false);
            modoEtapa = true;
            etapaRoupas = roupas;
""",
"""        /// 18/11/2026 (T10, Eduardo: "tem que abrir tudo em um só menu"): com <paramref name="completa"/> é o menu único da primeira
        /// vez — Corpo, Pele, Cabelo, Rosto e Roupas juntos, sem pergunta antes; depois o guarda-roupa abre só as Roupas.
        public void MostrarEtapa(string tituloEtapa, string textoBotao, bool roupas, Action aoPronto, Action aoCancelar = null, bool completa = false)
        {
            Mostrar(true, "", false);
            modoEtapa = true;
            etapaCompleta = completa;
            if (completa) roupas = false;   // todas as abas, começando no Corpo
            etapaRoupas = roupas;
""")
e("Demo/CriacaoGenies.cs",
"""            botoesAba[Aba.Roupas].gameObject.SetActive(roupas);
""",
"""            botoesAba[Aba.Roupas].gameObject.SetActive(roupas || completa);
""")
e("Demo/CriacaoGenies.cs",
"""            modoEtapa = false;
            aoEtapaPronta = null; aoEtapaCancelada = null;
""",
"""            modoEtapa = false;
            etapaCompleta = false;
            aoEtapaPronta = null; aoEtapaCancelada = null;
""")

# ------------------------------------------------------------------ JogoGuardaRoupa.cs
e("JogoGuardaRoupa.cs",
"""    ///  · No quarto do Prólogo os dois continuam no quarto depois de feitos (JogoPrologo.CriarFragmentos), até sair pela porta.
    ///  · No quarto da casa do jogador (Interiores/Interior_casa, mesmo guarda-roupa e espelho do Prólogo) os dois ficam para
    ///    sempre: "E trocar de roupa" no guarda-roupa e "E mudar o visual no espelho" no espelho; confirmar grava no save.
    /// </summary>""",
"""    ///  · 18/11/2026 (T10, Eduardo, vídeo "Guarda roupa": "tem que abrir tudo em um só menu… não faz sentido o jogador poder mudar
    ///    as características físicas toda vez… toda vez que for no guarda-roupa abre pra trocar as roupas, é só na primeira vez que
    ///    ele escolhe as características físicas"): o espelho fica na porta do guarda-roupa, então é UM ponto de E só, sem a
    ///    pergunta "1 roupa / 2 visual". Na primeira vez (EstadoDemo.fisicoEscolhido = false) ele é "olhar no espelho" e abre o
    ///    menu único (Corpo, Pele, Cabelo, Rosto e Roupas); confirmar marca o físico como escolhido. Daí em diante é "trocar de
    ///    roupa" e abre direto nas Roupas — no quarto do Prólogo e no quarto da casa (Interiores/Interior_casa).
    /// </summary>""")
e("JogoGuardaRoupa.cs",
"""        [Tooltip("O espelho do quarto da casa também muda o visual (corpo, pele, cabelo, rosto). Desligado: em casa só o guarda-roupa (roupas).")]
        public bool espelhoDaCasaMudaVisual = true;
""",
"""        /// <summary>18/11/2026 (T10): o ponto de E do guarda-roupa da casa (o rótulo muda depois da primeira vez).</summary>
        Interativo casaGuardaRoupa;
        /// <summary>18/11/2026 (T10): o físico (corpo, pele, cabelo, rosto) já foi escolhido — o guarda-roupa só troca roupa.</summary>
        public bool FisicoEscolhido => estado != null && estado.fisicoEscolhido;
""")
e("JogoGuardaRoupa.cs",
"""        bool AbrirGuardaRoupa(bool roupas, System.Action aoConfirmar, System.Action aoCancelar)
        {""",
"""        bool AbrirGuardaRoupa(bool roupas, System.Action aoConfirmar, System.Action aoCancelar, bool completa = false)
        {""")
e("JogoGuardaRoupa.cs",
"""            criacaoGenies.MostrarEtapa(roupas ? "O guarda-roupa" : "O espelho", roupas ? "Vou com essa" : "Era eu mesmo", roupas,
                () => { FecharGuardaRoupa(); aoConfirmar?.Invoke(); },""",
"""            // 18/11/2026 (T10): completa = o menu único da primeira vez (físico + roupas); senão só as roupas
            bool soRoupas = roupas && !completa;
            criacaoGenies.MostrarEtapa(soRoupas ? "O guarda-roupa" : "O espelho", soRoupas ? "Vou com essa" : "Era eu mesmo", soRoupas,
                () => { FecharGuardaRoupa(); aoConfirmar?.Invoke(); },""")
e("JogoGuardaRoupa.cs",
"""                    aoCancelar?.Invoke();
                });
            return true;""",
"""                    aoCancelar?.Invoke();
                }, completa);
            return true;""")
e("JogoGuardaRoupa.cs",
"""        /// <summary>Guarda-roupa e espelho do quarto da casa (chamado pelo PrepararCasa, com a sala ainda desligada).</summary>
        void PrepararGuardaRoupaCasa(Transform sala)
        {
            var pr = CentroNoChao(sala, "GuardaRoupa_Divisao") ?? CentroNoChao(sala, "GuardaRoupa");
            if (pr.HasValue) Interativos.Criar("casa_guarda_roupa", pr.Value, "trocar de roupa", alcanceGuardaRoupa, () => AbrirNaCasa(true));
            else Debug.LogWarning("[GuardaRoupa] guarda-roupa não encontrado no Interior_casa");
            if (!espelhoDaCasaMudaVisual) return;
            var pe = CentroNoChao(sala, "Espelho");
            if (pe.HasValue) Interativos.Criar("casa_espelho", pe.Value, "mudar o visual no espelho", alcanceEspelho, () => AbrirNaCasa(false));
        }

        /// <summary>Abre do quarto da casa; confirmar grava a ficha nova (e as roupas como ficaram) no save.</summary>
        public void AbrirNaCasa(bool roupas)
        {
            if (tela != TelaDemo.Jogo || dialogo.Ativo || inventario.Aberto) return;
            AbrirGuardaRoupa(roupas, () =>
            {
#if GENIES_SDK
                estado.avatarGenies = avatarJogador.Definicao();
#endif
                estado.Salvar();
            }, null);
        }
""",
"""        /// <summary>
        /// Guarda-roupa do quarto da casa (chamado pelo PrepararCasa, com a sala ainda desligada). 18/11/2026 (T10): um ponto de E
        /// só (o espelho fica na porta do guarda-roupa): "trocar de roupa" abre direto nas roupas; só quem ainda não escolheu o
        /// físico (save sem avatar) vê "olhar no espelho", que abre o menu único uma vez.
        /// </summary>
        void PrepararGuardaRoupaCasa(Transform sala)
        {
            var pr = CentroNoChao(sala, "GuardaRoupa_Divisao") ?? CentroNoChao(sala, "GuardaRoupa");
            if (pr.HasValue) casaGuardaRoupa = Interativos.Criar("casa_guarda_roupa", pr.Value, RotuloGuardaRoupaCasa, alcanceGuardaRoupa, () => AbrirNaCasa(true));
            else Debug.LogWarning("[GuardaRoupa] guarda-roupa não encontrado no Interior_casa");
        }

        string RotuloGuardaRoupaCasa => FisicoEscolhido ? "trocar de roupa" : "olhar no espelho";

        /// <summary>
        /// Abre do quarto da casa; confirmar grava a ficha nova (e as roupas como ficaram) no save. 18/11/2026 (T10): com o físico
        /// já escolhido abre SÓ as roupas (o espelho não muda mais o físico); sem ele, o menu único da primeira vez.
        /// </summary>
        public void AbrirNaCasa(bool roupas)
        {
            if (tela != TelaDemo.Jogo || dialogo.Ativo || inventario.Aberto) return;
            bool completa = !FisicoEscolhido;
            AbrirGuardaRoupa(true, () =>
            {
                if (completa) estado.fisicoEscolhido = true;
#if GENIES_SDK
                estado.avatarGenies = avatarJogador.Definicao();
#endif
                estado.Salvar();
                if (casaGuardaRoupa != null) casaGuardaRoupa.rotulo = RotuloGuardaRoupaCasa;
            }, null, completa);
        }
""")

# ------------------------------------------------------------------ JogoPrologo.cs
e("JogoPrologo.cs",
"""                hud.Objetivo("Lembre quem você era: o espelho, o guarda-roupa e o caderno");
""",
"""                hud.Objetivo("Lembre quem você era: o espelho do guarda-roupa e o caderno");   // 18/11/2026 (T10): espelho e roupas num menu só
""")
e("JogoPrologo.cs",
"""            if (esp != null) esp.ativo = !(fragEspelho && !fragRoupa);
            if (roupa != null) roupa.ativo = !(fragRoupa && !fragEspelho);
""",
"""            // 18/11/2026 (T10): os dois pontos sempre viram um só (abaixo); o do espelho nunca fica ligado sozinho
""")
e("JogoPrologo.cs",
"""            // os dois disponíveis (nenhum feito ou os dois feitos): o espelho fica na porta do guarda-roupa e nenhuma distância
            // separa os dois de pé na frente (teste em Play 10/11: de frente para o guarda-roupa o E pegava o espelho). Um ponto de
            // E só, no meio dos dois, que pergunta: 1 roupas, 2 visual.
            if (esp != null && roupa != null && esp.ativo && roupa.ativo)
            {
                esp.ativo = false;
                roupa.transform.position = Vector3.Lerp(esp.transform.position, roupa.transform.position, 0.5f);
                roupa.alcance = ALCANCE_PERTO_MOVEL;
                roupa.rotulo = fragRoupa ? "trocar de roupa ou mudar o visual" : "abrir o guarda-roupa ou olhar no espelho";
                roupa.aoInteragir = () =>
                {
                    LimparInterativos();
                    dialogo.Perguntar("Guarda-roupa e espelho", "O que você quer fazer?",
                        fragRoupa ? "Trocar de roupa" : "Escolher a roupa", () => Fragmento(true),
                        fragEspelho ? "Mudar o visual" : "Montar o visual", () => Fragmento(false));
                };
            }
""",
"""            // o espelho fica na porta do guarda-roupa e nenhuma distância separa os dois de pé na frente (teste em Play 10/11). Um
            // ponto de E só, no meio dos dois. 18/11/2026 (T10, Eduardo: "não tem que escolher se vai escolher a roupa primeiro ou o
            // visual, tem que abrir tudo em um só menu"): SEM a pergunta 1 roupa / 2 visual. Primeira vez: "olhar no espelho" abre o
            // menu único (físico + roupas). Depois: "trocar de roupa" abre direto as roupas — o físico não se muda mais.
            var unico = roupa != null ? roupa : esp;
            if (unico != null)
            {
                if (esp != null && roupa != null)
                {
                    esp.ativo = false;
                    roupa.transform.position = Vector3.Lerp(esp.transform.position, roupa.transform.position, 0.5f);
                }
                bool primeira = !fragEspelho && !estado.fisicoEscolhido;
                unico.ativo = true;
                unico.alcance = ALCANCE_PERTO_MOVEL;
                unico.rotulo = primeira ? PassoDoQuarto("espelho").rotulo : PassoDoQuarto("guarda_roupa").rotuloRefazer;
                unico.aoInteragir = () => Fragmento(!primeira);
            }
""")
e("JogoPrologo.cs",
"""        internal void TesteEspelhoFeito(bool roupaTambem) { fragEspelho = true; fragRoupa = roupaTambem; CriarFragmentos(); }
""",
"""        internal void TesteEspelhoFeito(bool roupaTambem) { fragEspelho = true; fragRoupa = roupaTambem; estado.fisicoEscolhido = true; CriarFragmentos(); }
        /// <summary>18/11/2026 (T10, TesteGuardaRoupa): o físico já foi escolhido (EstadoDemo.fisicoEscolhido).</summary>
        internal bool TesteFisicoEscolhido => estado != null && estado.fisicoEscolhido;
""")
e("JogoPrologo.cs",
"""        void Fragmento(bool roupas)
        {
            Debug.Log($"[Prologo] E abriu {(roupas ? "o GUARDA-ROUPA (roupas)" : "o ESPELHO (aparência)")} com o jogador em {jogador.Posicao:F2}");
            LimparInterativos();
            bool abriu = AbrirGuardaRoupa(roupas, () =>
            {
                if (roupas) fragRoupa = true; else fragEspelho = true;
""",
"""        void Fragmento(bool roupas)
        {
            // 18/11/2026 (T10): o físico só na primeira vez — no espelho, num menu único com as roupas; depois, só as roupas
            bool completa = !fragEspelho && !estado.fisicoEscolhido;
            if (!completa) roupas = true;
            Debug.Log($"[Prologo] E abriu {(completa ? "o ESPELHO (menu único: físico + roupas, 1ª vez)" : "o GUARDA-ROUPA (roupas)")} com o jogador em {jogador.Posicao:F2}");
            LimparInterativos();
            bool abriu = AbrirGuardaRoupa(roupas, () =>
            {
                if (completa) { fragEspelho = fragRoupa = true; estado.fisicoEscolhido = true; }
                else fragRoupa = true;
""")
e("JogoPrologo.cs",
"""            }, CriarFragmentos);
            if (!abriu) CriarFragmentos();""",
"""            }, CriarFragmentos, completa);
            if (!abriu) CriarFragmentos();""")
e("JogoPrologo.cs",
"""            int feitos = 0; int atual = -1;
            for (int i = 0; i < PassosQuarto.Length; i++)
            {
                if (PassoQuartoFeito(PassosQuarto[i].id)) feitos++;
                else if (atual < 0) atual = i;
            }
""",
"""            // 18/11/2026 (T10): o guarda-roupa da primeira vez é o mesmo menu do espelho — não é um passo à parte na legenda
            int feitos = 0; int atual = -1; int total = 0;
            for (int i = 0; i < PassosQuarto.Length; i++)
            {
                if (PassosQuarto[i].id == "guarda_roupa") continue;
                total++;
                if (PassoQuartoFeito(PassosQuarto[i].id)) feitos++;
                else if (atual < 0) atual = i;
            }
""")
e("JogoPrologo.cs",
"""            passosQuartoUI.Definir(feitos + 1, PassosQuarto.Length, p.legenda, alvo);
""",
"""            passosQuartoUI.Definir(feitos + 1, total, p.legenda, alvo);
""")
e("JogoPrologo.cs",
"""            new PassoQuarto("espelho", "Espelho", "olhar no espelho", "mudar o visual no espelho", "Olhe no espelho e monte o seu visual (E)"),
""",
"""            new PassoQuarto("espelho", "Espelho", "olhar no espelho", "trocar de roupa", "Olhe no espelho e monte o seu visual e a sua roupa (E)"),
""")

# ------------------------------------------------------------------ TesteGuardaRoupa.cs
e("TesteGuardaRoupa.cs",
"""            // caso A: nada feito, E na frente do guarda-roupa → pergunta → 1 = ROUPAS (Voltar)
            yield return Caso(j, "A_nada_feito_E_no_guarda_roupa", true, true);
            // caso 0: E no espelho abre a APARÊNCIA; confirma de verdade (como o Eduardo: "configuro a aparência")
            yield return Caso(j, "0_E_no_espelho_confirma", false, false, true);
            // caso 1 (o do Eduardo): aparência feita, roupa não; E em frente ao guarda-roupa tem que abrir as ROUPAS
            yield return Caso(j, "1_aparencia_feita_E_no_guarda_roupa", true, true);
            // caso 2: os dois feitos; E em frente ao guarda-roupa = roupas; em frente ao espelho = aparência
            j.TesteEspelhoFeito(true);
            yield return Caso(j, "2_dois_feitos_E_no_guarda_roupa", true, true);
            j.TesteEspelhoFeito(true);
            yield return Caso(j, "3_dois_feitos_E_no_espelho", false, false);
            Linha(falhas == 0 ? "RESULTADO: PASSOU (5 de 5)" : $"RESULTADO: FALHOU ({falhas} de 5)");
""",
"""            // 18/11/2026 (T10, Eduardo: "tudo em um só menu… só na primeira vez ele escolhe as características físicas"):
            // nunca a pergunta 1 roupa / 2 visual; 1ª vez = menu único (físico + roupas); depois = só roupas, no espelho também.
            // caso A: nada feito, E na frente do guarda-roupa → MENU ÚNICO direto (Voltar: nada fica escolhido)
            yield return Caso(j, "A_1a_vez_E_no_guarda_roupa_menu_unico", true, Abre.Completo);
            // caso 0: nada feito, E na frente do espelho → MENU ÚNICO; confirma (físico escolhido, como o jogador de verdade)
            yield return Caso(j, "0_1a_vez_E_no_espelho_menu_unico_confirma", false, Abre.Completo, true);
            Linha($"físico escolhido depois do menu único: {j.TesteFisicoEscolhido}");
            if (!j.TesteFisicoEscolhido) { falhas++; Linha("FALHA: confirmar o menu único não marcou o físico como escolhido"); }
            // caso 1: 2ª ida, E em frente ao guarda-roupa → SÓ ROUPAS (sem pergunta); confirma
            yield return Caso(j, "1_2a_vez_E_no_guarda_roupa_so_roupas", true, Abre.Roupas, true);
            // caso 2: 3ª ida ao guarda-roupa → SÓ ROUPAS
            yield return Caso(j, "2_3a_vez_E_no_guarda_roupa_so_roupas", true, Abre.Roupas);
            // caso 3: depois da 1ª vez o espelho também não abre mais o físico → SÓ ROUPAS
            yield return Caso(j, "3_2a_vez_E_no_espelho_so_roupas", false, Abre.Roupas);
            Linha(falhas == 0 ? "RESULTADO: PASSOU (5 de 5)" : $"RESULTADO: FALHOU ({falhas} de 5)");
""")
e("TesteGuardaRoupa.cs",
"""        /// <summary>Põe o jogador no ponto de E de <paramref name="frenteDoGuardaRoupa"/> (guarda-roupa ou espelho), aperta o E do
        /// jeito do jogo (o interativo mais próximo) e confere se abriu a tela de roupas (<paramref name="esperaRoupas"/>).</summary>
        IEnumerator Caso(Jogo j, string nome, bool frenteDoGuardaRoupa, bool esperaRoupas, bool confirmar = false, int resposta = 0)
        {""",
"""        /// <summary>18/11/2026 (T10): o que o E tem que abrir — o menu único da 1ª vez (físico + roupas) ou só as roupas.</summary>
        enum Abre { Completo, Roupas }

        /// <summary>Põe o jogador no ponto de E de <paramref name="frenteDoGuardaRoupa"/> (guarda-roupa ou espelho), aperta o E do
        /// jeito do jogo (o interativo mais próximo) e confere qual tela abriu (<paramref name="espera"/>). 18/11/2026 (T10): abrir
        /// a pergunta "1 roupa / 2 visual" é FALHA (o Eduardo quer um menu só).</summary>
        IEnumerator Caso(Jogo j, string nome, bool frenteDoGuardaRoupa, Abre espera, bool confirmar = false)
        {""")
e("TesteGuardaRoupa.cs",
"""            if (j.TestePerguntando) { Linha($"{nome}: pergunta aberta, resposta {(resposta > 0 ? resposta : (esperaRoupas ? 1 : 2))}"); j.TesteEscolher(resposta > 0 ? resposta : (esperaRoupas ? 1 : 2)); }
            yield return new WaitForSecondsRealtime(2f);
            var c = j.TesteCriacao;
            bool aberta = c != null && c.EtapaAberta, roupas = c != null && c.EtapaDeRoupas;
            string foto = Path.Combine(pasta, "teste_guarda_roupa_" + nome + ".png");
            ScreenCapture.CaptureScreenshot(foto);
            yield return new WaitForSecondsRealtime(1f);
            bool ok = aberta && roupas == esperaRoupas;
            if (!ok) falhas++;
            Linha($"{nome}: {(ok ? "OK" : "FALHA")} — abriu {(aberta ? (roupas ? "ROUPAS" : "APARÊNCIA") : "nada")} (aba {(c != null ? c.AbaAtual : "-")}), esperado {(esperaRoupas ? "ROUPAS" : "APARÊNCIA")} | {info} | foto {Path.GetFileName(foto)}");""",
"""            bool perguntou = j.TestePerguntando;
            if (perguntou) { Linha($"{nome}: FALHA — abriu a pergunta (roupa ou visual) em vez do menu"); j.TesteEscolher(1); yield return new WaitForSecondsRealtime(1f); }
            yield return new WaitForSecondsRealtime(2f);
            var c = j.TesteCriacao;
            bool aberta = c != null && c.EtapaAberta, roupas = c != null && c.EtapaDeRoupas, completa = c != null && c.EtapaCompleta;
            string abriu = !aberta ? "nada" : completa ? "MENU ÚNICO (físico + roupas)" : roupas ? "SÓ ROUPAS" : "SÓ FÍSICO";
            string foto = Path.Combine(pasta, "teste_guarda_roupa_" + nome + ".png");
            ScreenCapture.CaptureScreenshot(foto);
            yield return new WaitForSecondsRealtime(1f);
            bool ok = !perguntou && aberta && (espera == Abre.Completo ? completa : roupas && !completa);
            if (!ok) falhas++;
            Linha($"{nome}: {(ok ? "OK" : "FALHA")} — abriu {abriu} (aba {(c != null ? c.AbaAtual : "-")}), esperado {(espera == Abre.Completo ? "MENU ÚNICO (físico + roupas)" : "SÓ ROUPAS")} | {info} | foto {Path.GetFileName(foto)}");""")


def main():
    conferir = "--conferir" in sys.argv
    txt = {}
    erros = 0
    for arq, a, n in ED:
        if arq not in txt:
            with io.open(S + arq, "r", encoding="utf-8", newline="") as f: txt[arq] = f.read()
        if "\r\n" in txt[arq]:   # arquivo com CRLF: os trechos também
            a = a.replace("\n", "\r\n"); n = n.replace("\n", "\r\n")
        k = txt[arq].count(a)
        if k != 1:
            erros += 1; print(f"ERRO {arq}: trecho aparece {k} vezes: {a[:90]!r}"); continue
        txt[arq] = txt[arq].replace(a, n)
    if erros: print(f"{erros} erro(s): nada gravado"); sys.exit(1)
    if conferir: print(f"OK: {len(ED)} trechos batem em {len(txt)} arquivos (nada gravado)"); return
    for arq, t in txt.items():
        with io.open(S + arq, "w", encoding="utf-8", newline="") as f: f.write(t)
        print("gravado", arq)

main()
