using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>LUT-06: ramo para o próximo golpe (BranchAction + janela início:fim, em s dentro do resultado atual).</summary>
    [Serializable]
    public class RamoLuta
    {
        public BotaoLuta botao;
        public string acao;          // nome da AcaoLuta que este ramo libera
        public float inicio;         // s (jogador 0; IA "tough" 0,3–1,1)
        public float fim = 10f;      // s (jogador 10 = todo o recoil)
    }

    /// <summary>
    /// LUT-01: Resultado (as 43 colunas de Resultado do action_table.csv, só as que o Pipa Verse usa).
    /// A animação é SEMPRE um dos golpes aprovados (pose_kb_*): nada de pose nova.
    /// </summary>
    [Serializable]
    public class ResultadoLuta
    {
        public string nome;
        public TipoResultado tipo = TipoResultado.Golpe;
        [Tooltip("Clipe aprovado (PoseCalculadaGenies). Vazio = só lógica, precisa de animação.")]
        public string clipe;
        public float velocidade = 1f;            // Playback Rate (IA 0,65–0,9 — LUT-19)
        public float multVelocidadeJogador = 1f; // PlayerPlaybackMult
        public float quadroImpacto = 6f;         // frame crítico a 30 q/s (Golpes.Impacto)
        public float blendEntrada = 0.15f;       // LUT-10: s (ataques 0,12–0,25; reação 0)
        public float blendSaida = 0.45f;         // LUT-10: s (reação sai em 0,4–0,5)
        public bool somenteTronco;               // LUT-15: soco correndo (Avatar Mask do tronco)
        // LUT-05 encaixe (homing)
        public float anguloHoming = 60f;         // AngleRange ±60°
        public float giroGrausPorS = 600f;       // DesiredAngleAndRate (jogador 600, IA tough 900, taco 1440)
        public float distanciaIdeal = 1.0f;      // DesiredDistanceAndRate (jab 1,0; gancho 0,9; uppercut 0,8; joelhada 0,7)
        public float taxaDistancia = 30f;        // taxa do IV (30 jab, 55 gancho, 40 uppercut, 10 joelhada, 80 contra)
        public bool pararNoImpacto = true;       // stopOnCritFrame
        public float pararDepoisDe = 0f;         // stopTime (contra-ataque 0,3 s); 0 = não usa
        // LUT-07 / LUT-08 dano e acerto
        public float dano = 6f;                  // OnHitDamage
        public float empurrao = 0.5f;            // AppliedPedMoveMomentum
        public HumanBodyBones ossoAcerto0 = HumanBodyBones.LeftHand;   // StrikeBone0
        public float raio0 = 0.05f;
        public HumanBodyBones ossoAcerto1 = HumanBodyBones.LastBone;   // StrikeBone1 (LastBone = nenhum)
        public float raio1 = 0.05f;
        public float multDanoObjeto = 0.3f;      // ObjectDamageMult
        public bool forcarReacaoImediata;        // ForceImmediateReaction (contra-ataque)
        public bool derrubar;                    // contra KO / golpe no chão (PreferRagdoll)
        public bool largarArma;                  // DropWeapon (soco de atordoar — LUT-21)
        public bool desarmarOponente;            // DisarmOpponent (ARM-01)
        // LUT-12 esquiva: janela dentro DESTA animação em que a vítima pode esquivar
        public float esquivaInicio = 0f, esquivaFim = 0.4f;
        public LadoDefesa ladoEsquiva = LadoDefesa.Direita;
        public LadoDefesa ladoBloqueio = LadoDefesa.Frente;   // LUT-11: DAM_Block_Front/Left/Right
        public SomGolpe som = SomGolpe.Jab;                    // LUT-25
        public bool forte;                                     // LUT-25: tremor forte (uppercut/circular/KO)
        public float custoEstamina = 8f;                       // Pipa Verse (não existe no IV)
        public List<RamoLuta> ramos = new List<RamoLuta>();   // LUT-06

        public float Duracao(float quadros) => quadros / 30f / Mathf.Max(0.05f, velocidade);
        public float TempoImpacto => quadroImpacto / 30f / Mathf.Max(0.05f, velocidade);
    }

    /// <summary>LUT-01: Ação (as 42 colunas de Ação — condições). Vence a de maior prioridade; empate sorteia pelo bias.</summary>
    [Serializable]
    public class AcaoLuta
    {
        public string nome;
        public bool habilitada = true;
        public int prioridade = 10;
        public float bias = 1f;
        public TipoAcao tipo = TipoAcao.Luta;
        public FiltroLutador filtro = FiltroLutador.Todos;
        public bool disponivelDoNeutro = true;   // AvailableFromIdle (gancho/uppercut = 0: só em combo — LUT-02)
        public bool exigeBloqueando;             // MustBeBlocking
        public bool exigeAcertoAnterior;         // MustHaveJustStruckSomething (LUT-06)
        public Vector2 faixaVida = new Vector2(0f, 1f);        // HealthRange (fração 0–1 da própria vida)
        public Vector2 faixaMultAtaque = new Vector2(0f, 10f); // attackMultRange (LUT-20)
        public Vector2 faixaMultDefesa = new Vector2(0f, 10f); // defenseMultRange
        public ClasseArma arma = ClasseArma.Punhos;            // WeaponClass
        public BotaoLuta botao = BotaoLuta.Nenhum;             // Impulse
        public EstadoBotao estadoBotao = EstadoBotao.Apertado; // ImpulseState
        public BotaoLuta botaoOu = BotaoLuta.Nenhum;           // ImpulseOp=or
        public float intervaloBotao = 0.2f;                    // ImpulseInterval (buffer)
        public bool exigeAlvo = true;            // RequireTarget
        public bool exigeTrava;                  // RequireLockOn
        public bool exigeCorrendo;               // analogFromCenter (LUT-15, LUT-18)
        public string resultadoOponente;         // RequiredOpponentRes ("" = qualquer)
        public Vector2 tempoOponente = new Vector2(0f, 99f);   // OpponentAnimTime (s)
        public Vector2 faixaAngulo = new Vector2(-90f, 90f);   // AngleRange (graus, alvo em relação à minha frente)
        public Vector2 faixaDistancia = new Vector2(0f, 99f);  // DistanceRange (m)
        public Vector2 faixaAltura = new Vector2(-2f, 2f);     // HeightRange (m, peito do alvo − meu peito)
        // testes especiais (SpecialTest do IV, por nome)
        public bool exigeAlvoCaido;              // LUT-14
        public bool exigeAlvoFugindo;            // LUT-18 (correndo e se afastando)
        public bool exigeAlvoDeCostas;           // LUT-18 (flee)
        public bool exigeAlvoAtordoado;          // LUT-21
        public bool exigeAlvoMachucado;          // Test_is_char_hurt_enough (LUT-13): perdeu ≥30%
        public bool exigeAlvoInteiro;            // contrário (contra normal: perdeu <30%)
        public bool exigeAlvoArmado;             // ARM-01 desarme
        public string resultado;                 // Move (nome do ResultadoLuta)
        public bool preferirRagdoll;             // PreferRagdoll (LUT-22)
    }

    /// <summary>
    /// LUT-01 / EXE-19: a tabela de ações (ACTIONTABLE do IV) em ScriptableObject. Crie pelo menu
    /// Assets ▸ Create ▸ PipaVerse ▸ GTA4 ▸ Tabela de Ações de Luta; vazia, usa <see cref="Padrao"/> (números do GTA IV).
    /// </summary>
    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Tabela de Ações de Luta", fileName = "TabelaAcoesLuta")]
    public class TabelaAcoesLuta : ScriptableObject
    {
        public List<AcaoLuta> acoes = new List<AcaoLuta>();
        public List<ResultadoLuta> resultados = new List<ResultadoLuta>();

        Dictionary<string, ResultadoLuta> indice;
        Dictionary<string, AcaoLuta> indiceAcao;

        public ResultadoLuta Resultado(string nome)
        {
            if (string.IsNullOrEmpty(nome)) return null;
            if (indice == null) { indice = new Dictionary<string, ResultadoLuta>(); foreach (var r in resultados) if (r != null && r.nome != null) indice[r.nome] = r; }
            return indice.TryGetValue(nome, out var x) ? x : null;
        }

        public AcaoLuta Acao(string nome)
        {
            if (string.IsNullOrEmpty(nome)) return null;
            if (indiceAcao == null) { indiceAcao = new Dictionary<string, AcaoLuta>(); foreach (var a in acoes) if (a != null && a.nome != null) indiceAcao[a.nome] = a; }
            return indiceAcao.TryGetValue(nome, out var x) ? x : null;
        }

        void OnValidate() { indice = null; indiceAcao = null; }

        void OnEnable() { if (acoes.Count == 0 && resultados.Count == 0) PreencherPadrao(this); }

        static TabelaAcoesLuta padrao;
        /// <summary>Tabela com os números do GTA IV adaptados aos 7 golpes aprovados (usada quando nenhuma foi atribuída).</summary>
        public static TabelaAcoesLuta Padrao
        {
            get
            {
                if (padrao == null) { padrao = CreateInstance<TabelaAcoesLuta>(); padrao.name = "TabelaAcoesLuta_PadraoGTA4"; padrao.hideFlags = HideFlags.DontSave; if (padrao.acoes.Count == 0) PreencherPadrao(padrao); }
                return padrao;
            }
        }

        // ------------------------------------------------------------------ dados padrão (números do GTA IV)
        // Clipes aprovados (Golpes.cs): quadro de impacto a 30 q/s.
        public const string JAB = "pose_kb_jab", DIRETO = "pose_kb_direto", GANCHO = "pose_kb_gancho", UPPERCUT = "pose_kb_uppercut",
                            CIRCULAR = "pose_kb_circular", TEEP = "pose_kb_teep", JOELHADA = "pose_kb_joelhada", GUARDA = "pose_kb_guarda";

        static ResultadoLuta R(string nome, string clipe, float imp, float dano, float emp, HumanBodyBones osso, float raio,
                               float distIdeal, float taxa, SomGolpe som, LadoDefesa esq, LadoDefesa blq, float esqFim = 0.4f, bool forte = false, float custo = 8f)
            => new ResultadoLuta { nome = nome, clipe = clipe, quadroImpacto = imp, dano = dano, empurrao = emp, ossoAcerto0 = osso, raio0 = raio,
                                   distanciaIdeal = distIdeal, taxaDistancia = taxa, som = som, ladoEsquiva = esq, ladoBloqueio = blq,
                                   esquivaFim = esqFim, forte = forte, custoEstamina = custo };

        static AcaoLuta A(string nome, BotaoLuta b, int prio, float dMin, float dMax, string res, FiltroLutador f = FiltroLutador.Jogador, bool doNeutro = true)
            => new AcaoLuta { nome = nome, botao = b, prioridade = prio, faixaDistancia = new Vector2(dMin, dMax), resultado = res, filtro = f, disponivelDoNeutro = doNeutro };

        public static void PreencherPadrao(TabelaAcoesLuta t)
        {
            t.acoes.Clear(); t.resultados.Clear(); t.indice = null; t.indiceAcao = null;
            var L = HumanBodyBones.LeftHand; var Rm = HumanBodyBones.RightHand;
            var Pe = HumanBodyBones.RightFoot; var Can = HumanBodyBones.RightLowerLeg;

            // ---------------- RESULTADOS DO JOGADOR (LUT-07: dano e empurrão; LUT-05: distância/taxa; LUT-12: janela de esquiva)
            var jab = R("Jab", JAB, 6, 6, 0.5f, L, 0.05f, 1.0f, 30, SomGolpe.Jab, LadoDefesa.Direita, LadoDefesa.Frente);
            var direto = R("Direto", DIRETO, 6, 6, 0.4f, Rm, 0.05f, 1.0f, 30, SomGolpe.Jab, LadoDefesa.Direita, LadoDefesa.Esquerda);
            var gancho = R("Gancho", GANCHO, 6, 7, 0.5f, Rm, 0.05f, 0.9f, 55, SomGolpe.Gancho, LadoDefesa.Direita, LadoDefesa.Esquerda);
            var upper = R("Uppercut", UPPERCUT, 7, 9, 0.5f, L, 0.05f, 0.8f, 40, SomGolpe.Uppercut, LadoDefesa.Tras, LadoDefesa.Frente, 0.4f, true, 12f);
            var circ = R("Circular", CIRCULAR, 10, 10, 0.6f, Pe, 0.07f, 1.1f, 30, SomGolpe.Chute, LadoDefesa.Tras, LadoDefesa.Esquerda, 0.4f, true, 15f);
            var teep = R("Teep", TEEP, 9, 4, 1.0f, Pe, 0.07f, 1.1f, 30, SomGolpe.Chute, LadoDefesa.Tras, LadoDefesa.Esquerda, 0.4f, false, 12f);   // chute: pouco dano, muito empurrão
            var joel = R("Joelhada", JOELHADA, 9, 8, 0.6f, Can, 0.07f, 0.7f, 10, SomGolpe.Joelho, LadoDefesa.Tras, LadoDefesa.Esquerda, 0.4f, false, 12f);
            var diretoLongo = R("DiretoLongo", DIRETO, 6, 5, 0.4f, Rm, 0.05f, 1.5f, 30, SomGolpe.Jab, LadoDefesa.Longe, LadoDefesa.Esquerda, 0.33f);   // Hook_long: avança até 1,5 m
            var ganchoLongo = R("GanchoLongo", GANCHO, 6, 5, 0.5f, Rm, 0.05f, 1.5f, 30, SomGolpe.Gancho, LadoDefesa.Longe, LadoDefesa.Esquerda, 0.33f);
            var correndo = R("SocoCorrendo", JAB, 6, 3, 0.3f, L, 0.10f, 1.0f, 30, SomGolpe.Empurrao, LadoDefesa.Direita, LadoDefesa.Frente, 0.3f, false, 4f);
            correndo.somenteTronco = true;                                                   // LUT-15
            var contra = R("Contra", UPPERCUT, 7, 9, 0.5f, L, 0.05f, 1.0f, 80, SomGolpe.Uppercut, LadoDefesa.Tras, LadoDefesa.Frente, 0f, true, 6f);
            contra.tipo = TipoResultado.Contra; contra.forcarReacaoImediata = true; contra.pararDepoisDe = 0.3f; contra.blendEntrada = 0.05f;
            var contraKO = R("ContraNocaute", CIRCULAR, 10, 20, 0.8f, Pe, 0.07f, 1.0f, 80, SomGolpe.Chute, LadoDefesa.Tras, LadoDefesa.Frente, 0f, true, 6f);
            contraKO.tipo = TipoResultado.ContraNocaute; contraKO.forcarReacaoImediata = true; contraKO.derrubar = true; contraKO.pararDepoisDe = 0.3f;
            var chao = R("ChuteNoChao", "pose_kb_chute_chao", 9, 20, 0.2f,   // 19/11/2026 (T21): o chute no chão próprio (antes o teep)
                 Pe, 0.11f, 0.6f, 30, SomGolpe.Chute, LadoDefesa.Tras, LadoDefesa.Frente, 0f, false, 10f);
            chao.derrubar = true;                                                             // LUT-14 (PreferRagdoll)
            // 22/11/2026 (T23, Eduardo: "Pisão aprovado, leva os dois pro Unity"): pisão no tronco de quem está deitado, alternando com o
            // chute de bico (Golpes). Mesmo dano e mesma reação do ChuteNoChao (20; continua deitado); empurrão quase zero: o pisão é
            // de cima para baixo (a sola fica parada no alvo do q9 ao q12), não joga o corpo para o lado
            var pisao = R("PisaoNoChao", "pose_kb_pisao_chao", 9, 20, 0.05f,
                 Pe, 0.11f, 0.6f, 30, SomGolpe.Chute, LadoDefesa.Tras, LadoDefesa.Frente, 0f, false, 10f);
            pisao.derrubar = true;
            var atordoar = R("SocoAtordoar", DIRETO, 6, 10, 0.75f, Rm, 0.05f, 1.0f, 30, SomGolpe.Gancho, LadoDefesa.Tras, LadoDefesa.Frente, 0f, true, 8f);
            atordoar.velocidade = 0.4f; atordoar.giroGrausPorS = 1440f; atordoar.largarArma = true; atordoar.blendEntrada = 0f;   // LUT-21 stun_punch_A
            var bloq = new ResultadoLuta { nome = "Bloqueio", tipo = TipoResultado.Bloqueio, clipe = GUARDA, dano = 0f, empurrao = 0f, blendEntrada = 0.3f, blendSaida = 0.37f, ossoAcerto0 = HumanBodyBones.RightLowerArm, raio0 = 0.07f, som = SomGolpe.Bloqueio, custoEstamina = 0f };
            var esquiva = new ResultadoLuta { nome = "Esquiva", tipo = TipoResultado.Esquiva, clipe = "", dano = 0f, empurrao = 0f, blendEntrada = 0.125f, blendSaida = 0.125f, distanciaIdeal = 1.0f, custoEstamina = 6f };
            esquiva.ramos.Add(new RamoLuta { botao = BotaoLuta.Ataque, acao = "Contra", inicio = 0.6f, fim = 1.4f });
            esquiva.ramos.Add(new RamoLuta { botao = BotaoLuta.Ataque2, acao = "ContraNocaute", inicio = 0.6f, fim = 1.4f });
            esquiva.ramos.Add(new RamoLuta { botao = BotaoLuta.Chute, acao = "ContraNocaute", inicio = 0.6f, fim = 1.4f });
            esquiva.ramos.Add(new RamoLuta { botao = BotaoLuta.Ataque2, acao = "Desarme", inicio = 0.6f, fim = 1.4f });
            var desarme = R("Desarme", DIRETO, 6, 0, 0.3f, Rm, 0.06f, 1.0f, 80, SomGolpe.Bloqueio, LadoDefesa.Frente, LadoDefesa.Frente, 0f);
            desarme.tipo = TipoResultado.Desarme; desarme.desarmarOponente = true;            // ARM-01 (precisa de animação própria)
            // armas (ARM-01/02): reaproveitam os golpes aprovados; dano do action_table
            var tacoG = R("TacoGancho", GANCHO, 6, 30, 0.7f, Rm, 0.07f, 1.2f, 30, SomGolpe.Taco, LadoDefesa.Direita, LadoDefesa.Esquerda, 0.4f, true, 12f); tacoG.giroGrausPorS = 1440f;
            var tacoU = R("TacoUppercut", UPPERCUT, 7, 40, 0.7f, Rm, 0.07f, 1.2f, 30, SomGolpe.Taco, LadoDefesa.Tras, LadoDefesa.Frente, 0.792f, true, 15f); tacoU.giroGrausPorS = 1440f;
            var faca = R("Facada", DIRETO, 6, 22, 0.3f, Rm, 0.06f, 1.0f, 30, SomGolpe.Faca, LadoDefesa.Direita, LadoDefesa.Frente, 0.4f, false, 8f);
            var coronha = R("Coronhada", DIRETO, 6, 20, 0.7f, Rm, 0.05f, 1.0f, 5, SomGolpe.Taco, LadoDefesa.Tras, LadoDefesa.Frente, 0.6f, true, 10f);
            coronha.esquivaInicio = 0.3f;                                                      // ARM-02: esquiva 0,30–0,6 s

            // LUT-06: cadeias pelo recoil (jogador: janela 0–10 s = todo o recoil)
            jab.ramos.Add(new RamoLuta { botao = BotaoLuta.Ataque, acao = "Combo_Gancho" });
            gancho.ramos.Add(new RamoLuta { botao = BotaoLuta.Ataque, acao = "Combo_Uppercut" });
            direto.ramos.Add(new RamoLuta { botao = BotaoLuta.Ataque2, acao = "Combo_Circular" });
            direto.ramos.Add(new RamoLuta { botao = BotaoLuta.Chute, acao = "Combo_Circular" });
            circ.ramos.Add(new RamoLuta { botao = BotaoLuta.Ataque2, acao = "Combo_Joelhada" });
            circ.ramos.Add(new RamoLuta { botao = BotaoLuta.Chute, acao = "Combo_Joelhada" });
            tacoG.ramos.Add(new RamoLuta { botao = BotaoLuta.Ataque, acao = "Combo_TacoUppercut" });

            t.resultados.AddRange(new[] { jab, direto, gancho, upper, circ, teep, joel, diretoLongo, ganchoLongo, correndo, contra, contraKO, chao, pisao,
                                          atordoar, bloq, esquiva, desarme, tacoG, tacoU, faca, coronha });

            // ---------------- RESULTADOS DA IA (LUT-19: 0,8–0,9×, dano ×0,6; LUT-06: janelas de combo tardias; LUT-12: esquiva começa em 0,2 s)
            foreach (var baseR in new[] { jab, direto, gancho, upper, teep, circ, joel })
            {
                var ia = Copiar(baseR, "IA_" + baseR.nome);
                ia.velocidade = 0.85f; ia.dano = Mathf.Round(baseR.dano * 0.6f); ia.giroGrausPorS = 900f;
                ia.esquivaInicio = 0.2f; ia.esquivaFim = Mathf.Max(0.45f, baseR.esquivaFim + 0.05f);
                ia.ramos.Clear();
                t.resultados.Add(ia);
            }
            t.Resultado("IA_Jab").ramos.Add(new RamoLuta { botao = BotaoLuta.Ataque, acao = "IA_Combo_Gancho", inicio = 0.3f });
            t.Resultado("IA_Gancho").ramos.Add(new RamoLuta { botao = BotaoLuta.Ataque, acao = "IA_Combo_Uppercut", inicio = 0.5f });
            t.Resultado("IA_Direto").ramos.Add(new RamoLuta { botao = BotaoLuta.Ataque2, acao = "IA_Combo_Circular", inicio = 0.1f });
            var punirCostas = Copiar(direto, "IA_PunirFuga"); punirCostas.velocidade = 0.9f; punirCostas.dano = 7f; punirCostas.distanciaIdeal = 1.2f; punirCostas.taxaDistancia = 40f;  // Gang_hook_back_away
            var punirFlee = Copiar(jab, "IA_PunirCostas"); punirFlee.velocidade = 0.9f; punirFlee.dano = 8f;                                                                            // Gang_hook_flee
            var empurrar = new ResultadoLuta { nome = "IA_Empurrao", tipo = TipoResultado.Empurrao, clipe = "", dano = 0f, empurrao = 0.4f, som = SomGolpe.Empurrao, custoEstamina = 4f };
            var deLado = new ResultadoLuta { nome = "IA_PassoDeLado", tipo = TipoResultado.PassoDeLado, clipe = "", dano = 0f, empurrao = 0f, distanciaIdeal = 1.2f };
            var provocar = new ResultadoLuta { nome = "IA_Provocacao", tipo = TipoResultado.Provocacao, clipe = "", dano = 0f, empurrao = 0f };
            var iaBloq = Copiar(bloq, "IA_Bloqueio");
            t.resultados.AddRange(new[] { punirCostas, punirFlee, empurrar, deLado, provocar, iaBloq });

            // ---------------- AÇÕES DO JOGADOR (LUT-04: distância escolhe o golpe; ângulo −90…+90)
            t.acoes.Add(A("Jab", BotaoLuta.Ataque, 12, 0.0f, 1.6f, "Jab"));
            t.acoes.Add(A("DiretoLongo", BotaoLuta.Ataque, 10, 1.6f, 4.0f, "DiretoLongo"));
            t.acoes.Add(A("Direto", BotaoLuta.Ataque2, 12, 0.0f, 1.6f, "Direto"));
            t.acoes.Add(A("GanchoLongo", BotaoLuta.Ataque2, 10, 1.6f, 4.0f, "GanchoLongo"));
            t.acoes.Add(A("Joelhada", BotaoLuta.Chute, 14, 0.4f, 1.1f, "Joelhada"));
            t.acoes.Add(A("Teep", BotaoLuta.Chute, 13, 1.1f, 1.8f, "Teep"));
            t.acoes.Add(A("Circular", BotaoLuta.Chute, 12, 1.5f, 5.0f, "Circular"));
            // sem alvo: golpe na direção da câmera (On_Foot / no_lock)
            var semAlvo = A("JabSemAlvo", BotaoLuta.Ataque, 5, 0f, 99f, "Jab"); semAlvo.exigeAlvo = false; t.acoes.Add(semAlvo);
            var semAlvo2 = A("DiretoSemAlvo", BotaoLuta.Ataque2, 5, 0f, 99f, "Direto"); semAlvo2.exigeAlvo = false; t.acoes.Add(semAlvo2);
            var semAlvo3 = A("TeepSemAlvo", BotaoLuta.Chute, 5, 0f, 99f, "Teep"); semAlvo3.exigeAlvo = false; t.acoes.Add(semAlvo3);
            // LUT-06 combos (AvailableFromIdle=0, MustHaveJustStruck=1)
            foreach (var (n, r) in new[] { ("Combo_Gancho", "Gancho"), ("Combo_Uppercut", "Uppercut"), ("Combo_Circular", "Circular"), ("Combo_Joelhada", "Joelhada"), ("Combo_TacoUppercut", "TacoUppercut") })
            {
                var c = A(n, BotaoLuta.Nenhum, 16, 0f, 4.0f, r, FiltroLutador.Jogador, false); c.exigeAcertoAnterior = true; c.exigeAlvo = false;
                if (n == "Combo_TacoUppercut") c.arma = ClasseArma.Taco;
                t.acoes.Add(c);
            }
            // LUT-15 soco correndo (P30, FromOnFoot)
            var corr = A("SocoCorrendo", BotaoLuta.Ataque, 30, 0.4f, 1.4f, "SocoCorrendo"); corr.tipo = TipoAcao.APe; corr.exigeCorrendo = true; t.acoes.Add(corr);
            // LUT-14 golpe no chão (P22) — 16/10 (Eduardo): NÃO entra (fica desligado)
            var noChao = A("ChuteNoChao", BotaoLuta.Chute, 22, 0f, 0.6f, "ChuteNoChao"); noChao.botaoOu = BotaoLuta.Ataque; noChao.exigeAlvoCaido = true;
            noChao.faixaAngulo = new Vector2(-180f, 180f); noChao.faixaAltura = new Vector2(-1.10f, -0.45f); noChao.habilitada = false; t.acoes.Add(noChao);
            // LUT-21 soco de atordoar (alvo grogue, ±70°, 0–1,4 m, altura ±0,5)
            var atord = A("SocoAtordoar", BotaoLuta.Ataque2, 35, 0f, 1.4f, "SocoAtordoar"); atord.exigeAlvoAtordoado = true; atord.faixaAngulo = new Vector2(-70f, 70f); atord.faixaAltura = new Vector2(-0.5f, 0.5f); t.acoes.Add(atord);
            // LUT-11 bloqueio (segurar)
            var bq = A("Bloqueio", BotaoLuta.Bloquear, 8, 0f, 99f, "Bloqueio"); bq.estadoBotao = EstadoBotao.Segurado; bq.exigeAlvo = false; bq.filtro = FiltroLutador.Todos; t.acoes.Add(bq);
            // LUT-12 esquiva (toque no bloquear com o oponente dentro da janela; ≤1,8 m, altura ±0,3)
            var esq = A("Esquiva", BotaoLuta.Bloquear, 40, 0f, 1.8f, "Esquiva"); esq.resultadoOponente = "*golpe*"; esq.faixaAltura = new Vector2(-0.3f, 0.3f); esq.filtro = FiltroLutador.Todos; t.acoes.Add(esq);
            // LUT-13 contra-ataques (só pelos ramos da esquiva; P50 normal se o alvo está inteiro, P40 KO se machucado)
            var ct = A("Contra", BotaoLuta.Nenhum, 50, 0.4f, 2.5f, "Contra", FiltroLutador.Jogador, false); ct.exigeAlvoInteiro = true; t.acoes.Add(ct);
            var ko = A("ContraNocaute", BotaoLuta.Nenhum, 40, 0.4f, 2.5f, "ContraNocaute", FiltroLutador.Jogador, false); ko.exigeAlvoMachucado = true; t.acoes.Add(ko);
            var ds = A("Desarme", BotaoLuta.Nenhum, 60, 0f, 1.6f, "Desarme", FiltroLutador.Jogador, false); ds.exigeAlvoArmado = true; t.acoes.Add(ds);
            // ARM-01 taco / faca, ARM-02 coronhada (P49, attack3, 0–1,2 m)
            var tg = A("TacoGancho", BotaoLuta.Ataque, 24, 0f, 2.0f, "TacoGancho"); tg.arma = ClasseArma.Taco; t.acoes.Add(tg);
            var tf = A("Facada", BotaoLuta.Ataque, 24, 0.4f, 1.9f, "Facada"); tf.arma = ClasseArma.Faca; t.acoes.Add(tf);
            var cr = A("Coronhada", BotaoLuta.Ataque3, 49, 0f, 1.2f, "Coronhada"); cr.arma = ClasseArma.ArmaDeFogo; cr.tipo = TipoAcao.APe; t.acoes.Add(cr);

            // ---------------- AÇÕES DA IA (a IA "aperta" botões virtuais — IALutaNpc)
            t.acoes.Add(A("IA_Jab", BotaoLuta.Ataque, 12, 0f, 1.6f, "IA_Jab", FiltroLutador.IA));
            t.acoes.Add(A("IA_Direto", BotaoLuta.Ataque2, 12, 0f, 1.6f, "IA_Direto", FiltroLutador.IA));
            t.acoes.Add(A("IA_Teep", BotaoLuta.Chute, 13, 1.0f, 1.8f, "IA_Teep", FiltroLutador.IA));
            t.acoes.Add(A("IA_Joelhada", BotaoLuta.Chute, 14, 0.4f, 1.0f, "IA_Joelhada", FiltroLutador.IA));
            foreach (var (n, r) in new[] { ("IA_Combo_Gancho", "IA_Gancho"), ("IA_Combo_Uppercut", "IA_Uppercut"), ("IA_Combo_Circular", "IA_Circular") })
            { var c = A(n, BotaoLuta.Nenhum, 16, 0f, 2.5f, r, FiltroLutador.IA, false); c.exigeAcertoAnterior = true; c.exigeAlvo = false; t.acoes.Add(c); }
            // LUT-18 punir fuga (P31 recuando a ≤2,5 m; P32 de costas a ≤3 m)
            var pf = A("IA_PunirFuga", BotaoLuta.Nenhum, 31, 0f, 2.5f, "IA_PunirFuga", FiltroLutador.IA); pf.exigeAlvoFugindo = true; pf.faixaAngulo = new Vector2(-180f, 180f); pf.faixaAltura = new Vector2(-1f, 1f); t.acoes.Add(pf);
            var pc = A("IA_PunirCostas", BotaoLuta.Nenhum, 32, 0f, 3.0f, "IA_PunirCostas", FiltroLutador.IA); pc.exigeAlvoDeCostas = true; pc.exigeAlvoFugindo = true; pc.faixaAngulo = new Vector2(-180f, 180f); t.acoes.Add(pc);
            // LUT-17 espaçamento (P30): colado a 0,4–0,7 → empurra; 0,4–0,9 → passo de lado
            var emp = A("IA_Empurrao", BotaoLuta.Nenhum, 30, 0.0f, 0.7f, "IA_Empurrao", FiltroLutador.IA); emp.bias = 1f; t.acoes.Add(emp);
            var lado = A("IA_PassoDeLado", BotaoLuta.Nenhum, 30, 0.0f, 0.9f, "IA_PassoDeLado", FiltroLutador.IA); lado.bias = 1f; t.acoes.Add(lado);
            // LUT-17 provocação (backup: vida ≥75% (150/200), 3–10 m, ±45°)
            var prov = A("IA_Provocacao", BotaoLuta.Nenhum, 9, 3f, 10f, "IA_Provocacao", FiltroLutador.IA); prov.faixaVida = new Vector2(0.75f, 1f); prov.faixaAngulo = new Vector2(-45f, 45f); t.acoes.Add(prov);
            // LUT-17 bloqueio da IA contra chute/joelhada: bias 5 (bloquear) × 1 (levar) = 83%
            var ib = A("IA_BloqueioChute", BotaoLuta.Nenhum, 40, 0f, 3f, "IA_Bloqueio", FiltroLutador.IA); ib.resultadoOponente = "*chute*"; ib.bias = 5f; t.acoes.Add(ib);
            var il = A("IA_LevarChute", BotaoLuta.Nenhum, 40, 0f, 3f, "", FiltroLutador.IA); il.resultadoOponente = "*chute*"; il.bias = 1f; t.acoes.Add(il);
            // bloqueio comum (Tough_Block_High_Intro P12, 0,4–1,4 m): a chance vem da personalidade (IALutaNpc)
            var ibs = A("IA_BloqueioSoco", BotaoLuta.Bloquear, 12, 0.4f, 1.4f, "IA_Bloqueio", FiltroLutador.IA); ibs.resultadoOponente = "*golpe*"; t.acoes.Add(ibs);
            t.indice = null; t.indiceAcao = null;
        }

        static ResultadoLuta Copiar(ResultadoLuta r, string nome)
        {
            var c = JsonUtility.FromJson<ResultadoLuta>(JsonUtility.ToJson(r));
            c.nome = nome; return c;
        }

        /// <summary>O clipe é um chute (para o bloqueio 83% da IA — LUT-17).</summary>
        public static bool EhChute(string clipe) => clipe == CIRCULAR || clipe == TEEP || clipe == JOELHADA;
    }
}
