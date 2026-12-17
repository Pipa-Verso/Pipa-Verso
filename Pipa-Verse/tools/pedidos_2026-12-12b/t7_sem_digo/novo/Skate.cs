using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Andar de skate (bloco 3 do plano "Esportes e rodas", 14/10/2026). Física calibrada pela engenharia reversa do Skater XL
    /// (extracao_re_skaterxl_bmxstreets.md, 13/10/2026), adaptada ao CharacterController do jogador (sem Rigidbody):
    /// • chão por 4 raycasts, um em cada roda, com 5 cm de curso (<see cref="Skateboard.NoChao"/>); a média dá o plano do chão;
    /// • rolamento com atrito 0,01 (boardPhysicsMaterial) e a gravidade ao longo da rampa (desce sozinho, sobe perdendo);
    /// • remada (SHIFT, 15/10): só com Shift segurado, no tempo do clipe do Skater XL (entra 0,47 s → ciclo 1,37 s → sai 0,7 s);
    ///   o skate só ganha velocidade nos quadros em que o pé de trás está no chão (curva 1,4 → 1,0, pushCurve), teto 8 m/s;
    /// • trucks: inclinar o shape (A/D) vira as rodas pelo kingpin a 35° (TruckSettings.Angle 145°): tan δ = tan(inclinação)·sin 35°,
    ///   os dois trucks viram em sentidos opostos → ω = 2·v·tan δ / entre-eixos, limitado pela aderência lateral (0,8 g);
    /// • freio (S): pé no chão — material 1,30 do Skater XL com ~40% do peso no pé (6 m/s²); o skate não anda de ré;
    /// • ollie (Espaço): a mesma troca de velocidade do BMX Streets (normal do solo × para cima, 50/50) para 0,35 m em chão plano;
    /// • meio-fio (> 4,5 cm, duas vezes o raio da roda) de frente: o skate para (roda de 44 mm não sobe degrau).
    /// E perto de um <see cref="Skateboard"/> sobe, E no skate freia e desce (pelo lado dos dedos). Qualquer teleporte do jogador
    /// (missão, R/T) desmonta na hora (Jogador.Teleportar).
    /// 15/10/2026: CORPO = CLIPES DO SKATER XL (amostrados no esqueleto Genies, Resources/pose_skate_*.json) e o lugar do shape em
    /// cada quadro (Resources/skate_*.json): andar (Riding, laço), curva esq./dir. (TurnLeft/Right, misturada pela inclinação),
    /// remar entra/ciclo/sai (Shift), frear (Idle2Brake, S e ao descer), ollie (= trecho APROVADO da demonstração do Blender, Pop
    /// + Extend contínuos com o shape seguindo os pés: q0–3 no tempo real até o pop, q3–14 esticados no tempo do voo da física). A origem do corpo é posta para o shape ficar onde o jogo o deixa.
    /// </summary>
    public class Skate : MonoBehaviour, IAjusteDepoisDaPose
    {
        // ---- Skater XL (PushSettings, PhysicsMaterials, TruckSettings)
        const float VEL_MAX_REMADA = 8.0f, REMADA = 7.0f, REMADA_FORTE = 1.8f, REMADA_DUR = 0.5f, REMADA_PAUSA = 0.45f;
        const float REMADA_CURVA_INICIO = 1.4f, REMADA_CURVA_FIM = 1.0f;
        const float ATRITO_ROLAR = 0.01f, FREIO_PE = 6.0f, ARRASTO = 0.004f, VEL_MAX = 12f;
        const float KINGPIN = 35f, INCLINA_MAX = 18f, INCLINA_TEMPO = 0.15f, ADERENCIA_G = 0.8f;
        // ---- BMX Streets (HopData.IntegrateFixed), para o ollie
        const float ALTURA_OLLIE = 0.35f, HOP_REL = 0.5f;
        // ---- animação (clipes do Skater XL); quadros do ciclo de remada em que o pé de trás empurra o chão (medido no Blender)
        const float Q_SAI_REMADA = 25f;   // quadro da remada que casa com o 1º quadro do Push2Idle (medido nos clipes do jogo)
        const float Q_POUSO = 14f, FOLGA_VOO = 0.008f;   // clipe do ollie: q0–3 pop, q3–14 voo, q14–20 pouso (emenda no andar q6, como na demonstração)
        const float TRANS = 0.2f, Q_POP = 3f, Q_PE_INI = 5f, Q_PE_FIM = 13f, REMADA_PE = REMADA * REMADA_DUR / ((Q_PE_FIM - Q_PE_INI) / 30f);
        enum Anim { Andar, RemarEntra, Remar, RemarSai, Frear, FrearVolta, Pop, Ar, Pouso, Manual, Grind }
        class Clipe
        {
            public string nome; public int n; public Vector3[] pos; public Quaternion[] rot;
            /// <summary>Manobra no ar (17/10): quadro do pop e do pouso; ao pousar o shape fica virado (shove-it 180) e/ou o corpo
            /// meia volta (180, bigspin: segue de fakie).</summary>
            public float qPop = 3f, qPouso = 14f; public bool virado, corpo;
            /// <summary>18/10/2026: manobra ASSADA no Blender (aprovada pelo Eduardo): o shape de cada quadro já vem calculado em
            /// relação ao corpo (giro do flip, descida mínima, pegada) — nada é recalculado aqui. apoio = ponto do shape que toca o
            /// chão (manual/casper) ou o ponto de cima do corrimão (grind); trilhoDir = direção do corrimão no espaço do corpo.</summary>
            public bool assado; public Vector3[] apoio; public Vector3 trilhoDir = Vector3.forward;
            [System.Serializable] class J { public int quadros; public float[] pos; public float[] rot; public int q_pop, q_pouso, virado, corpo, assado; public float[] apoio, trilho_dir; }
            public static Clipe Ler(string nome)
            {
                var c = new Clipe { nome = "pose_skate_" + nome };
                var ta = Resources.Load<TextAsset>("skate_" + nome);
                var j = ta != null ? JsonUtility.FromJson<J>(ta.text) : null;
                if (j != null && j.q_pouso > 0) { c.qPop = j.q_pop; c.qPouso = j.q_pouso; c.virado = j.virado != 0; c.corpo = j.corpo != 0; }
                c.n = j != null ? j.quadros : 1; c.pos = new Vector3[c.n]; c.rot = new Quaternion[c.n];
                if (j != null && j.assado != 0)
                {
                    c.assado = true;
                    if (j.apoio != null && j.apoio.Length >= c.n * 3)
                    {
                        c.apoio = new Vector3[c.n];
                        for (int i = 0; i < c.n; i++) c.apoio[i] = new Vector3(j.apoio[i * 3], j.apoio[i * 3 + 1], j.apoio[i * 3 + 2]);
                    }
                    if (j.trilho_dir != null && j.trilho_dir.Length == 3) c.trilhoDir = new Vector3(j.trilho_dir[0], j.trilho_dir[1], j.trilho_dir[2]);
                }
                for (int i = 0; i < c.n; i++)
                {
                    c.pos[i] = j != null ? new Vector3(j.pos[i * 3], j.pos[i * 3 + 1], j.pos[i * 3 + 2]) : Vector3.zero;
                    c.rot[i] = j != null ? new Quaternion(j.rot[i * 4], j.rot[i * 4 + 1], j.rot[i * 4 + 2], j.rot[i * 4 + 3]) : Quaternion.identity;
                }
                return c;
            }
            public Vector3 Pos(float q) { q = Mathf.Clamp(q, 0f, n - 1); int a = (int)q, b = Mathf.Min(a + 1, n - 1); return Vector3.Lerp(pos[a], pos[b], q - a); }
            public Quaternion Rot(float q) { q = Mathf.Clamp(q, 0f, n - 1); int a = (int)q, b = Mathf.Min(a + 1, n - 1); return Quaternion.Slerp(rot[a], rot[b], q - a); }
            public Vector3 Apoio(float q) { if (apoio == null) return Pos(q); q = Mathf.Clamp(q, 0f, n - 1); int a = (int)q, b = Mathf.Min(a + 1, n - 1); return Vector3.Lerp(apoio[a], apoio[b], q - a); }
        }
        static Clipe cAndar, cCurvaE, cCurvaD, cEntra, cRemar, cSai, cFrear, cOllie;
        Anim anim; float qFrearSaida; float tAnim, tAndar, tTrans = 99f, qAnt, dtAnim, tVoo = 0.4f, yChaoOllie; Clipe clipeAnt; bool decolou;

        // ---- MANOBRAS DA REELO SKATE (17/10/2026): as 4 vagas equipadas nas teclas Q E R T (20/10/2026; eram 1–4) (Bíblia P1: até quatro equipadas; Espaço =
        // ollie, fora das vagas). Clipes do Skater XL convertidos no Genies (Resources/pose_skate_mn_<id> + skate_mn_<id>).
        /// <summary>Vaga pedida neste quadro (0–3; −1 = nenhuma). O Jogo preenche com as teclas Q E R T (JogoManobras, 20/10/2026) enquanto o skate está ativo.</summary>
        [System.NonSerialized] public int vaga = -1;
        /// <summary>Manobra equipada na vaga (id do catálogo da LojaSkate) ou null.</summary>
        public static System.Func<int, string> ManobraNaVaga;
        static readonly System.Collections.Generic.Dictionary<string, Clipe> manobras = new System.Collections.Generic.Dictionary<string, Clipe>();
        static Clipe Manobra(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!manobras.TryGetValue(id, out var c)) { c = Resources.Load<TextAsset>("skate_mn_" + id) != null ? Clipe.Ler("mn_" + id) : null; manobras[id] = c; }
            return c;
        }
        /// <summary>
        /// 17/10 (método rápido, pedido do Eduardo): manobras do AR = corpo do OLLIE APROVADO + giro calculado do shape (graus):
        /// flip = eixo do comprimento (− kickflip, + heelflip), shuv = eixo da normal (+ backside), impossible = em pé em volta do
        /// truck de trás, corpo = o corpo gira junto (180/bigspin: segue de fakie).
        /// </summary>
        static readonly System.Collections.Generic.Dictionary<string, Vector4> GIROS = new System.Collections.Generic.Dictionary<string, Vector4>
        {
            { "nollie", new Vector4(0, 0, 0, 0) }, { "kickflip", new Vector4(-360, 0, 0, 0) }, { "heelflip", new Vector4(360, 0, 0, 0) },
            { "pop_shove_it", new Vector4(0, 180, 0, 0) }, { "shove_360", new Vector4(0, 360, 0, 0) },
            { "varial_kickflip", new Vector4(-360, 180, 0, 0) }, { "varial_heelflip", new Vector4(360, -180, 0, 0) },
            { "hardflip", new Vector4(-360, -180, 0, 0) }, { "inward_heelflip", new Vector4(360, 180, 0, 0) },
            { "tre_flip", new Vector4(-360, 360, 0, 0) }, { "laser_flip", new Vector4(360, -360, 0, 0) }, { "double_kickflip", new Vector4(-720, 0, 0, 0) },
            { "impossible", new Vector4(0, 0, 360, 0) }, { "fs_180", new Vector4(0, -180, 0, -180) }, { "bs_180", new Vector4(0, 180, 0, 180) },
            { "bigspin", new Vector4(0, 360, 0, 180) },
        };
        string giroPedido, giroAtual;
        static readonly string[] GRINDS = { "grind_50_50", "boardslide", "grind_5_0", "nosegrind", "lipslide", "tailslide", "smith", "feeble", "crooked", "darkslide", "kickflip_boardslide" };
        static readonly string[] NO_CHAO = { "manual", "nose_manual", "casper", "fakie" };
        /// <summary>Clipe do pulo em curso (ollie pelo Espaço ou a manobra da vaga) e o pedido deste quadro.</summary>
        Clipe cPulo, cPuloPedido, cChao;
        /// <summary>Andando de fakie (corpo e shape meia volta em relação ao sentido em que o skate anda) e shape virado (nose atrás).</summary>
        bool fakie, shapeVirado;
        string grindArmado; float tArmado;
        /// <summary>22/11/2026 (T33, Eduardo: "quando eu pulo no corrimão deveria fazer a manobra de deslizar no corrimão mesmo que eu
        /// não tenha essa manobra no inventário, tem que ser uma manobra básica do corrimão"): todo ollie pelo Espaço arma o GRIND
        /// BÁSICO (50-50 se o skate chega quase na linha do corrimão, boardslide se chega atravessado — as duas animações aprovadas
        /// em 18/10 e já no Unity). Antes o grind só existia com uma manobra de grind comprada e equipada numa vaga.
        /// Desarma ao tocar o chão; uma manobra de grind da vaga tem prioridade.</summary>
        public bool grindBasico = true;
        bool armadoBasico;
        /// <summary>Ângulo máximo (graus) entre o skate e o corrimão para o básico ser 50-50; acima disso é boardslide.</summary>
        public float grindBasico5050Graus = 50f;
        /// <summary>No grind básico, fração da velocidade horizontal da chegada que segue ao longo do corrimão (chegando de lado
        /// a componente ao longo dele era pequena e o skate parava no meio).</summary>
        public float grindBasicoVelRetem = 0.85f;
        /// <summary>22/11 (T33): o grind básico só encaixa em trilho com até 12° de inclinação (barra, ledge, borda, coping, corrimão de
        /// ponte). As animações de grind aprovadas foram feitas num corrimão RETO: num corrimão de escada (30°+) o shape ficava reto e
        /// entrava no ferro (−38…−61 mm na prova) e o topo fica a 0,9–1 m da plataforma, acima do ollie de 0,35 m.</summary>
        const float GRIND_BASICO_INCL_SEN = 0.2079f;   // sen 12°
        const float GRIND_BASICO_VEL_MIN = 2.5f;   // m/s: com o atrito do ferro (0,25 g) desliza ≥ 1,3 m
        // grind em curso: trilho (a→b), posição e velocidade ao longo dele, manobra
        bool grindando; Vector3 gA, gB; float gS, gV; string gId; Clipe cGrind; Quaternion rotBoardSaida; float tSaidaGrind = 99f;
        const float GRIND_ATRITO = 0.25f * 9.81f, GRIND_VEL_MIN = 1.5f, GRIND_ALCANCE = 0.45f, GRIND_SOBE = 0.30f, GRIND_DESCE = 0.35f;
        // 19/10: encaixe no trilho em 0,1 s (antes: salto de até 45 cm num quadro, que o QuedaBicicleta lia como batida e derrubava)
        // e contato na MALHA no jogo: perfil de cima do corrimão medido na malha dele (barra quadrada, tubo, coping, ledge) × malha do
        // shape/trucks/rodas → a parte mais baixa fica a 0,5 mm do ferro, nem dentro nem flutuando
        const float AJUDA_ALCANCE = 0.7f, AJUDA_VEL = 2f, AJUDA_ALVO = 0.2f, GRIND_SOBE_BATIDA = 0.45f;
        const float GRIND_ENCAIXE = 0.1f, GRIND_FOLGA = 0.0005f, PERFIL_MEIO = 0.08f, PERFIL_PASSO = 0.0025f;
        Vector3 gEncaixe; float tEncaixe; float[] perfil; Mesh malhaTmp;
        /// <summary>Deslizando num trilho (o QuedaBicicleta não confere batida no grind: a posição vem do trilho).</summary>
        public bool Grindando => grindando;
        /// <summary>Último contato medido no grind: menor distância malha do skate × perfil do trilho (m; NaN = sem perfil).</summary>
        public float ContatoGrind { get; private set; } = float.NaN;
        const float ALCANCE_MONTAR = 1.6f, AGUA_MAX = 0.12f, DEGRAU_MAX = 0.045f, LADO_DESCER = 0.5f;

        // ================================================================ CONTATO QUE NÃO PRENDE (03/11/2026)
        // Eduardo (vídeo): "ele encosta, não tem como sair", "como é que eu saio daqui?", "pulando para frente deveria continuar
        // indo para frente", "quando cai demora para levantar", "apertei J e não fez a manobra". Valores ajustáveis no Inspector.
        /// <summary>03/11/2026: meio-fio mais alto que DEGRAU_MAX (4,5 cm) e até isto (m) o skate sobe rolando: o shape sobe por
        /// uma rampa invisível ANTES do nariz chegar na quina (nada entra no degrau). Mais alto que isto = parede (desliza/rebate).</summary>
        [Header("Degrau / meio-fio (03/11/2026)")] public float degrauSobeMax = 0.22f;
        /// <summary>23/11/2026 (P01, Eduardo: "pra subir essa rampinha aqui ele não tem força, tem que vir muito embalado"): gravidade
        /// (m/s²) da componente AO LONGO do chão quando o skate rola (chão inclinado, funbox, quarter, bowl). Era a gravidade do pulo
        /// do jogo (Jogador.gravidade = 22, 2,24× a real, para o pulo ser rápido): uma rampinha de 0,8 m "custava" como uma de 1,8 m
        /// (precisava de 5,9 m/s só para chegar ao topo). Rolando vale a real; no ar continua a do jogo.</summary>
        [Header("Rampa (P01 23/11/2026)")] public float gravidadeRolar = 9.81f;
        /// <summary>23/11/2026 (P01): face inclinada mais curta que isto (m) logo antes de um topo plano é chanfro do degrau (conta na
        /// altura dele); mais comprida é rampa (o topo dela NÃO é degrau). Antes o topo plano da funbox, visto da rampa, virava um
        /// "degrau" de 10–18 cm: o shape subia por uma rampa invisível acima da malha e perdia até 15% da velocidade.</summary>
        public float degrauChanfroMax = 0.25f;
        /// <summary>03/11/2026: tempo (s) de antecipação da subida do degrau na velocidade atual, e distância mínima da rampa (m).</summary>
        public float degrauAntecipa = 0.12f, degrauRampaMin = 0.12f;
        /// <summary>03/11/2026: passo (m) da sonda que procura o degrau à frente da roda.</summary>
        public float degrauPasso = 0.04f;
        /// <summary>03/11/2026: fração da velocidade que sobra depois de subir um degrau inteiro.</summary>
        public float degrauRetem = 0.85f;
        /// <summary>03/11/2026: quanto o nariz do shape passa da roda da frente (m): o degrau tem que estar subido aqui.</summary>
        public float degrauNariz = 0.17f;
        /// <summary>01/12/2026 (bug do meio-fio, vídeo do Eduardo: encosta no meio-fio, o corpo "deita" e o skate segue AO LONGO da
        /// borda em vez de subir): o meio-fio (até degrauSobeMax) só é subido rolando com pelo menos degrauVelMin m/s e chegando a
        /// pelo menos degrauAnguloMin graus da borda (0 = paralelo). Devagar ou de raspão ele é parede (desliza/rebate). A subida
        /// já começada vai até o fim.</summary>
        public float degrauVelMin = 1.5f, degrauAnguloMin = 25f;
        /// <summary>01/12/2026: a sonda do degrau corre em TRÊS linhas — centro e as duas linhas das rodas (meia-bitola + esta folga, m).
        /// Antes só a linha do meio: chegando em ângulo a roda do lado batia antes de a subida começar.</summary>
        public float degrauLinhaFolga = 0.015f;
        /// <summary>01/12/2026 (bug 3, "obstáculo invisível" na orla): a sonda do degrau ignora o que estiver mais de isto (m) acima da
        /// última amostra de chão, a menos que um raio na horizontal, rente ao chão, confirme a parede de verdade.</summary>
        public float degrauSondaAcima = 0.25f;
        /// <summary>01/12/2026: batida de FRENTE (acima de paredeDeslizaAng) num degrau que o skate não sobe, até quedaDegrauAltMax m
        /// de altura, a mais de quedaDegrauVel m/s contra ele: as rodas param e o skatista cai de verdade (QuedaBicicleta.CairAgora),
        /// no máximo uma vez a cada quedaDegrauIntervalo s. Paredes altas seguem a regra do T08 (velQuedaFrontal).</summary>
        [Header("Queda no degrau (01/12/2026)")] public float quedaDegrauVel = 3f;
        public float quedaDegrauAltMax = 0.45f, quedaDegrauIntervalo = 2f;
        /// <summary>01/12/2026: o corpo inclina com o chão suave (constante de tempo em s e giro máximo em graus/s) e, fora da rampa de
        /// transição, no máximo corpoInclinaMax graus da vertical. Antes girava com a normal do shape no mesmo quadro.</summary>
        [Header("Corpo inclinado (01/12/2026)")] public float corpoInclinaTempo = 0.1f;
        public float corpoInclinaVel = 180f, corpoInclinaMax = 20f;
        /// <summary>01/12/2026 (bug 3): escreve no Console (no máximo 1 linha por segundo, prefixo [Skate]) quem o skate tratou como
        /// degrau, parede ou água — nome, pai, camada, cena e se tem malha visível — para achar o culpado da orla.</summary>
        public static bool logObstaculos = true;
        /// <summary>03/11/2026: batida de raspão até este ângulo (graus, 0 = paralelo à parede): o skate vira junto da parede e
        /// segue deslizando; acima disto rebate. Antes: QUALQUER encostar de lado multiplicava a velocidade por 0,3 todo quadro.</summary>
        [Header("Parede (03/11/2026)")] public float paredeDeslizaAng = 55f;
        /// <summary>03/11/2026: giro máximo (graus/s) do skate para alinhar com a parede no raspão.</summary>
        public float paredeGiroVel = 720f;
        /// <summary>03/11/2026: batida de frente: volta com esta fração da velocidade (rola para trás; a > 5 m/s o QuedaBicicleta derruba).</summary>
        public float paredeRebote = 0.3f;
        /// <summary>03/11/2026: contato com normal.y abaixo disto é parede (acima é chão/rampa).</summary>
        public float paredeNormalY = 0.6f;
        /// <summary>26/11/2026 (T08, Eduardo: "só de encostar nas placas e nos carros tá caindo muito fácil"): só é batida de verdade
        /// (o QuedaBicicleta pode derrubar) se a velocidade CONTRA o obstáculo (m/s, |v|·sen da incidência) passar disto numa batida
        /// de frente (incidência acima de paredeDeslizaAng). 7 m/s = 25 km/h: abaixo disso o skatista desce correndo/pulando.
        /// Remada normal vai a 8 m/s e o Shift a 12 m/s (VEL_MAX_REMADA × shiftTeto): de frente a toda, cai; raspando, nunca.</summary>
        [Header("Queda (T08 26/11/2026)")] public float velQuedaFrontal = 7f;
        /// <summary>26/11/2026 (T08): Time.time da última batida de frente forte (o QuedaBicicleta só derruba logo depois dela).</summary>
        public float UltimoImpactoReal { get; private set; } = -9f;
        /// <summary>03/11/2026: com W/Shift seguro, andando menos que presoVel (m/s) por mais que presoTempo (s) encostado em
        /// algo → empurra presoEmpurrao (m) para fora pela normal do contato e alinha o skate com a parede.</summary>
        [Header("Destravar (03/11/2026)")] public float presoTempo = 0.4f, presoVel = 0.15f, presoEmpurrao = 0.15f;
        /// <summary>03/11/2026: parado, A/D gira o skate no lugar (tic-tac), graus/s — antes parado não virava e ficava preso.</summary>
        public float giroParado = 150f;
        /// <summary>03/11/2026: só a cápsula apoiada (rodas sem chão embaixo, ex.: shape montado numa quina): desce a esta
        /// velocidade (m/s) e conta como chão — dá para remar e pular para sair (antes ficava "no ar" para sempre).</summary>
        public float apoioCapsulaDesce = 1.0f;
        /// <summary>03/11/2026: segurando W no pulo, o skate sai pelo menos a esta velocidade para frente (m/s).</summary>
        [Header("Ollie e manobras (03/11/2026)")] public float ollieVelMinFrente = 2.5f;
        /// <summary>03/11/2026: manobra do ar pedida no ar (Q E R T) fica guardada este tempo (s) e sai no próximo pulo do chão.</summary>
        public float truqueBuffer = 0.35f;
        /// <summary>03/11/2026: entrar no manual devagar dá este empurrão (m/s) para a manobra acontecer; sai abaixo de manualVelSai.</summary>
        public float manualVelMin = 1.5f, manualVelSai = 0.3f;
        /// <summary>19/11/2026 (Eduardo: "mesmo se apertar shift ou soltar ele não acelera e nem diminui"): desde 20/10 o W também
        /// rema, com o mesmo ritmo e o mesmo teto do Shift, então o Shift não somava nada. Com o Shift seguro, a remada toca shiftRitmo×
        /// mais rápida (mais remadas por segundo), cada empurrão rende shiftForca× e o teto sobe shiftTeto×. Tudo entra e sai em
        /// shiftTransicao segundos. Ao soltar, a remada volta ao ritmo normal e, acima do teto normal (em chão plano ou subida), o skate
        /// perde shiftDesacel m/s² além do atrito até voltar ao teto normal. Acima do teto normal cada empurrão rende só
        /// shiftAcimaDoNormal do empurrão cheio, para o ganho vir aos poucos (≈ 1 m/s por remada), sem tranco.</summary>
        [Header("Shift = remada forte (19/11/2026)")] public float shiftRitmo = 1.4f, shiftForca = 1.5f, shiftTeto = 1.5f, shiftDesacel = 0.8f, shiftTransicao = 0.5f, shiftAcimaDoNormal = 0.3f;
        /// <summary>03/11/2026: queda do skate — tempo deitado (s) e começo do rolar (s) que o CorpoAtivo usa (ver CaiuAgora).</summary>
        public static float QuedaDeitado = 0.15f, QuedaRolar = 0.3f;
        /// <summary>03/11/2026: true se este jogador desceu do skate há menos de 0,3 s (o CorpoAtivo.CairDaBicicleta usa para
        /// levantar rápido só nas quedas do skate).</summary>
        public static bool CaiuAgora(GameObject g) { var s = g != null ? g.GetComponent<Skate>() : null; return s != null && Time.time - s.TempoDesceu < 0.3f; }
        /// <summary>Time.time em que desceu do skate pela última vez.</summary>
        public float TempoDesceu { get; private set; } = -99f;
        /// <summary>Medidas para o teste (03/11/2026): menor folga roda × chão embaixo (m, negativo = dentro), e o colisor que o
        /// volume do shape (trucks à lixa) encosta neste quadro ("" = nenhum).</summary>
        public float FolgaRodas { get; private set; } = float.NaN;
        public string ShapeDentroDe { get; private set; } = "";
        /// <summary>Contadores para o teste: batidas de raspão, rebotes, destravadas, degraus subidos.</summary>
        public int Raspoes, Rebotes, Destravadas, DegrausSubidos;
        CollisionFlags flagsAnt; bool temContato; Vector3 nContato, nUltimo; float tContato = 99f, tPreso, extraAnt, hDegrau;
        string truquePendente; float tPendente = 99f;
        static readonly Collider[] sobrepoe = new Collider[8];
        /// <summary>01/12/2026: colisor do último contato de lado do CharacterController (para o log) e Time.time da última queda no degrau.</summary>
        Collider colContato; float tQuedaDegrau = -99f;
        /// <summary>01/12/2026 (bug 3): o que conta como parede no contato do CharacterController — cenário sólido (máscara do ChaoMundo)
        /// e gente; pipa/linha, panorama, malha só da câmera, o jogador e o corpo físico (camada 13) não.</summary>
        static readonly int MascaraParede = ChaoMundo.Mascara | (1 << Tri.CamadaMoradores);

        /// <summary>03/11/2026: o CharacterController avisa cada contato do Move; guarda a normal das paredes (lado).</summary>
        void OnControllerColliderHit(ControllerColliderHit h)
        {
            if (!Ativo || h.normal.y > paredeNormalY || h.collider == null || h.collider.isTrigger || h.collider.GetComponentInParent<Skateboard>() != null) return;
            if (((1 << h.collider.gameObject.layer) & MascaraParede) == 0) return;               // 01/12/2026: filtro de camada
            // 01/12/2026: contato na altura de meio-fio (até degrauSobeMax acima do chão do shape) quem decide é a sonda do degrau
            // (sobe ou bate), não a cápsula
            if (h.point.y - (transform.position.y - board.AlturaShape - extraAnt) <= degrauSobeMax + 0.03f) return;
            var n = h.normal; n.y = 0f; if (n.sqrMagnitude < 1e-4f) return;
            nContato = temContato ? nContato + n.normalized : n.normalized; temContato = true; colContato = h.collider;
        }

        /// <summary>01/12/2026 (bug 3): no máximo 1 linha por segundo no Console dizendo QUEM o skate achou como degrau/parede/água.</summary>
        static float tLogObstaculo = -9f;
        void LogObstaculo(string oque, Collider c, float h)
        {
            if (!logObstaculos || Time.unscaledTime - tLogObstaculo < 1f) return;
            tLogObstaculo = Time.unscaledTime;
            string nome = "?", pai = "", camada = "?", cena = "?"; bool semMalha = false, nucleo = false;
            if (c != null)
            {
                nome = c.name; pai = c.transform.parent != null ? c.transform.parent.name : "";
                camada = LayerMask.LayerToName(c.gameObject.layer) + " (" + c.gameObject.layer + ")"; cena = c.gameObject.scene.name;
                semMalha = c.GetComponentInChildren<Renderer>() == null && c.GetComponentInParent<Renderer>() == null;
                nucleo = PipaVerse.Mundo.ColisorSetor.De(c) != null;
            }
            var p = transform.position;
            Debug.Log($"[Skate] {oque}: '{nome}' (pai '{pai}', camada {camada}, cena {cena}{(nucleo ? ", colisor separado no núcleo" : "")}{(semMalha ? ", SEM MALHA VISÍVEL" : "")}) h={h:F2} m v={v:F1} m/s em ({p.x:F1}, {p.y:F1}, {p.z:F1})");
        }

        /// <summary>03/11/2026: raspão → gira junto da parede e segue (perde só o cosseno do que girou); de frente → rebate.
        /// 01/12/2026: quem/fonte só para o log do obstáculo.</summary>
        void BaterParede(Vector3 n, float dt, Collider quem = null, string fonte = "parede", float hObst = 0f)
        {
            n.y = 0f; if (n.sqrMagnitude < 1e-4f) return; n.Normalize();
            nUltimo = n; tContato = 0f;                                                           // o destravar usa mesmo parado
            if (Mathf.Abs(v) < 0.01f) return;
            float s = Mathf.Sign(v); var dir = Tri.Frente(yaw) * s;
            float d = Vector3.Dot(dir, n); if (d > -0.02f) return;                                // já indo para longe
            LogObstaculo(fonte, quem, hObst);
            float incid = Mathf.Asin(Mathf.Clamp01(-d)) * Mathf.Rad2Deg;
            if (incid <= paredeDeslizaAng)
            {
                var tang = (dir - n * d).normalized;
                float alvo = Tri.YawDe(tang * s), dif = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, alvo * Mathf.Rad2Deg);
                float gira = Mathf.Clamp(dif, -paredeGiroVel * dt, paredeGiroVel * dt);
                yaw += gira * Mathf.Deg2Rad; v *= Mathf.Cos(gira * Mathf.Deg2Rad); Raspoes++;
            }
            else { if (Mathf.Abs(v) * -d >= velQuedaFrontal) UltimoImpactoReal = Time.time; v = -v * paredeRebote; Rebotes++; }   // T08 26/11: -d = sen(incidência)
        }

        /// <summary>01/12/2026: resultado da sonda do degrau numa linha (centro ou linha das rodas).</summary>
        struct DegrauLinha
        {
            /// <summary>achou = degrau (acima de DEGRAU_MAX) à frente; alto = mais alto que degrauSobeMax a menos de um nariz (parede).</summary>
            public bool achou, alto;
            /// <summary>extra = quanto o shape já deve estar subido aqui; h = altura do degrau; s = da roda da frente até a quina; baseY = chão de baixo.</summary>
            public float extra, h, s, baseY;
            /// <summary>Ponto da linha embaixo do centro do skate e o colisor do topo do degrau.</summary>
            public Vector3 origem; public Collider col;
        }
        readonly DegrauLinha[] linhasDegrau = new DegrauLinha[3];
        Collider degrauCol;

        /// <summary>01/12/2026 (bug 3): chão da sonda do degrau em q (a partir de yRef, a última amostra de chão). O que estiver mais de
        /// degrauSondaAcima acima de yRef só conta (como parede) se um raio na horizontal, rente ao chão, saindo de 'de' na direção f,
        /// achar a face dela em até 'dist' m; senão vale o chão de baixo.</summary>
        bool ChaoSonda(Vector3 q, float yRef, Vector3 de, Vector3 f, float dist, out float y, out Vector3 n, out Collider col)
        {
            q.y = yRef;
            bool ok = Skateboard.ChaoAte(q, degrauSondaAcima, out y, out n, out col, out float yAlto, out var colAlto);
            if (colAlto == null) return ok;
            var o = new Vector3(de.x, yRef + DEGRAU_MAX + 0.03f, de.z);
            if (Physics.Raycast(o, f, out var hit, dist + degrauPasso + 0.05f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore) && hit.normal.y < paredeNormalY
                && hit.collider.GetComponentInParent<Skateboard>() == null && hit.collider.GetComponentInParent<Jogador>() == null)
            { y = yAlto; n = Vector3.up; col = colAlto; return true; }                           // parede de verdade
            return ok;
        }

        /// <summary>01/12/2026: normal (na horizontal) da face do degrau da linha d, por um raio a meia altura dele; false = sem face
        /// (quina chanfrada), n = −f.</summary>
        bool FaceDegrau(DegrauLinha d, Vector3 f, out Vector3 n, out Collider col)
        {
            n = -f; col = d.col;
            float roda = board.EntreEixos * 0.5f + board.RaioRoda;
            var o = new Vector3(d.origem.x, d.baseY + Mathf.Clamp(d.h * 0.5f, 0.02f, DEGRAU_MAX + 0.03f), d.origem.z);
            // T01 26/11/2026: chão/obstáculo do skate = máscara do ChaoMundo (cenário SEM a camada 13 do corpo físico CorpoAtivo).
            if (!Physics.Raycast(o, f, out var hit, roda + d.s + 0.2f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore) || hit.normal.y >= paredeNormalY
                || hit.collider.GetComponentInParent<Skateboard>() != null || hit.collider.GetComponentInParent<Jogador>() != null) return false;
            var h = hit.normal; h.y = 0f; if (h.sqrMagnitude < 1e-4f) return false;
            n = h.normalized; col = hit.collider; return true;
        }

        /// <summary>03/11/2026: degrau à frente da roda (sondas para baixo a cada degrauPasso). Devolve quanto o shape já deve
        /// estar subido NESTE ponto (rampa invisível que termina antes do nariz chegar à quina); parede = degrau alto demais
        /// a menos de um nariz de distância (normal dele em nParede).
        /// 01/12/2026 (bug do meio-fio): a sonda corre em TRÊS linhas (centro e as duas linhas das rodas) e a que pede mais subida manda
        /// (o shape é rígido); o meio-fio só é subido com |v| ≥ degrauVelMin e chegando a ≥ degrauAnguloMin graus da borda — devagar ou
        /// de raspão ele é parede (a subida já começada vai até o fim). hParede/colParede = altura e colisor da parede (queda e log).</summary>
        float SubidaDegrau(Vector3 centro, float dt, out bool parede, out Vector3 nParede, out float hParede, out Collider colParede)
        {
            parede = false; nParede = Vector3.zero; hParede = 0f; colParede = null;
            float sg = Mathf.Sign(v); var f = Tri.Frente(yaw) * sg;
            var lado = new Vector3(f.z, 0f, -f.x);                                                // direita do rumo
            float off = board.MeiaBitola + degrauLinhaFolga;
            for (int k = 0; k < 3; k++) linhasDegrau[k] = SondarLinha(centro + lado * ((k - 1) * off), f, dt);
            // degrau alto demais a menos de um nariz em qualquer linha: parede (o mais perto)
            int iAlto = -1;
            for (int k = 0; k < 3; k++) if (linhasDegrau[k].alto && (iAlto < 0 || linhasDegrau[k].s < linhasDegrau[iAlto].s)) iAlto = k;
            if (iAlto >= 0)
            {
                var da = linhasDegrau[iAlto];
                parede = true; FaceDegrau(da, f, out nParede, out colParede); hParede = da.h;
                return 0f;
            }
            // meio-fio que dá para subir: a linha que pede mais subida agora manda; a mais perto decide se sobe
            int iSobe = -1, iPerto = -1;
            for (int k = 0; k < 3; k++)
            {
                if (!linhasDegrau[k].achou) continue;
                if (iSobe < 0 || linhasDegrau[k].extra > linhasDegrau[iSobe].extra) iSobe = k;
                if (iPerto < 0 || linhasDegrau[k].s < linhasDegrau[iPerto].s) iPerto = k;
            }
            if (iSobe < 0) return 0f;
            if (extraAnt <= 0f)                                                                   // subida já começada vai até o fim
            {
                var dp = linhasDegrau[iPerto];
                bool temFace = FaceDegrau(dp, f, out var nFace, out var colFace);
                float ang = 90f;                                                                  // 0 = paralelo à borda
                if (temFace) ang = Mathf.Asin(Mathf.Clamp01(-Vector3.Dot(f, nFace))) * Mathf.Rad2Deg;
                else if (linhasDegrau[0].achou && linhasDegrau[2].achou)                          // quina chanfrada: pela diferença entre as rodas
                    ang = 90f - Mathf.Atan2(Mathf.Abs(linhasDegrau[0].s - linhasDegrau[2].s), 2f * off) * Mathf.Rad2Deg;
                if (Mathf.Abs(v) < degrauVelMin || ang < degrauAnguloMin)
                {
                    // devagar ou de raspão: o meio-fio é parede quando o nariz chega nele (raspão desliza ao longo, de frente rebate)
                    if (dp.s <= degrauNariz + Mathf.Abs(v) * dt + degrauPasso) { parede = true; nParede = nFace; colParede = colFace; hParede = dp.h; }
                    return 0f;
                }
            }
            var ds = linhasDegrau[iSobe];
            hDegrau = ds.h; degrauCol = ds.col;
            return ds.extra;
        }

        /// <summary>03/11/2026 (era o SubidaDegrau): sonda de UMA linha — 01/12/2026: devolve o degrau achado em vez de decidir.</summary>
        DegrauLinha SondarLinha(Vector3 centro, Vector3 f, float dt)
        {
            var r = new DegrauLinha { origem = centro };
            float roda = board.EntreEixos * 0.5f + board.RaioRoda, L = Mathf.Max(degrauRampaMin, Mathf.Abs(v) * degrauAntecipa);
            // P01 23/11: altura do chão da sonda anterior (yAnt) e começo da face inclinada atual (yIni/sIni). Com a roda já na rampa
            // (funbox, bank) a face começa "antes" (sIni = −99): o topo plano dela não é degrau.
            float yAnt = centro.y, yIni = float.NaN, sIni = 0f;
            float s0 = Mathf.Max(0f, roda - degrauPasso);
            if (ChaoSonda(centro + f * s0, centro.y, centro, f, s0, out float y0, out var n0, out _)) { yAnt = y0; if (n0.y < 0.97f) { yIni = y0; sIni = -99f; } }
            for (float s = 0f; s <= degrauNariz + L + 1e-4f; s += degrauPasso)
            {
                if (!ChaoSonda(centro + f * (roda + s), yAnt, centro, f, roda + s, out float yN, out var nDeg, out var colDeg)) continue;
                // T32 22/11: superfície inclinada à frente é RAMPA (o pé de um quarter/bank), não degrau: a física da rampa sobe por ela.
                // Antes o pé da curva (sobe > 22 cm num palmo) era lido como parede e o skate rebatia a 30% (vídeo do Eduardo).
                if (nDeg.y < 0.97f) { if (float.IsNaN(yIni)) { yIni = yAnt; sIni = s; } yAnt = yN; continue; }
                // P01 23/11: a altura do degrau é o salto desde a sonda anterior; um chanfro curto (≤ degrauChanfroMax) antes do topo
                // conta junto. Antes era a altura acima da roda: no fim da rampa da funbox o topo plano virava degrau.
                float baseY = yAnt;
                if (!float.IsNaN(yIni)) { if (s - sIni <= degrauChanfroMax) baseY = yIni; yIni = float.NaN; }
                yAnt = yN;
                float h = yN - baseY; if (h <= DEGRAU_MAX || h > 0.6f) continue;
                r.achou = true; r.h = h; r.s = s; r.baseY = baseY; r.col = colDeg;
                if (h > degrauSobeMax)
                {
                    if (s > degrauNariz + Mathf.Abs(v) * dt + degrauPasso) { r.achou = false; return r; }   // longe ainda: nada (como antes)
                    r.alto = true; return r;                                                     // a normal da face vem do FaceDegrau
                }
                r.extra = h * Mathf.Clamp01(1f - (s - degrauNariz) / L);
                return r;
            }
            return r;
        }

        /// <summary>01/12/2026 (bug do meio-fio): batida de FRENTE (acima de paredeDeslizaAng) num degrau que o skate não sobe
        /// (degrauSobeMax a quedaDegrauAltMax m) a mais de quedaDegrauVel m/s contra ele: as rodas param e o skatista cai de verdade
        /// (QuedaBicicleta.CairAgora — uma queda inteira, nunca 1 quadro), no máximo uma a cada quedaDegrauIntervalo s.
        /// Devolve true se caiu (o skate já foi largado: quem chama sai do Update).</summary>
        bool QuedaNoDegrau(Vector3 n, float h, Collider quem)
        {
            if (h <= degrauSobeMax || h > quedaDegrauAltMax || Time.time - tQuedaDegrau < quedaDegrauIntervalo) return false;
            n.y = 0f; if (n.sqrMagnitude < 1e-4f) return false; n.Normalize();
            var dir = Tri.Frente(yaw) * Mathf.Sign(v); float d = -Vector3.Dot(dir, n);         // d = sen(incidência)
            if (Mathf.Asin(Mathf.Clamp01(d)) * Mathf.Rad2Deg <= paredeDeslizaAng || Mathf.Abs(v) * d < quedaDegrauVel) return false;
            if (!TryGetComponent<PipaVerse.GTA4.QuedaBicicleta>(out var queda)) return false;
            tQuedaDegrau = Time.time; UltimoImpactoReal = Time.time; Rebotes++;
            tLogObstaculo = -9f; LogObstaculo("QUEDA batendo de frente no degrau", quem, h);
            queda.CairAgora(dir * Mathf.Abs(v));
            return !Ativo;
        }

        /// <summary>03/11/2026: mede a folga das 4 rodas até o chão embaixo e se o volume do shape (de 3 cm acima do chão das
        /// rodas até a lixa) encosta em algum colisor do cenário — para o teste "nada entra em nada".</summary>
        void MedirContatos()
        {
            if (board == null) return;
            var bt = board.transform; var baseChao = bt.position - bt.up * board.AlturaOrigem; float menor = float.PositiveInfinity;
            foreach (var pr in board.PosRodas)
            {
                var r = baseChao + bt.rotation * pr;
                if (Skateboard.Chao(r, out float y, out _)) menor = Mathf.Min(menor, r.y - y);
            }
            FolgaRodas = float.IsPositiveInfinity(menor) ? float.NaN : menor;
            float alt = Mathf.Max(0.01f, board.AlturaShape - 0.03f);
            var meio = baseChao + bt.up * (0.03f + alt * 0.5f);
            int k = Physics.OverlapBoxNonAlloc(meio, new Vector3(board.MeiaBitola + 0.03f, alt * 0.5f, board.EntreEixos * 0.5f + 0.15f), sobrepoe, bt.rotation, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
            ShapeDentroDe = "";
            for (int i = 0; i < k; i++) { var c = sobrepoe[i]; if (c == null || c.GetComponentInParent<Skateboard>() != null || c.GetComponentInParent<Jogador>() != null) continue; ShapeDentroDe = c.name; break; }
        }
        /// <summary>O Jogo passa as teclas a cada quadro: frente (W/S), lado (A/D), correr (Shift) e Espaço.</summary>
        [System.NonSerialized] public float frente, lado; [System.NonSerialized] public bool correr, pular;
        /// <summary>Testes automáticos: quando definidos, valem no lugar das teclas.</summary>
        public static float? FrenteTeste, LadoTeste; public static bool? CorrerTeste; public static bool PularTeste;

        enum Fase { Andando, Descendo }
        Jogador j; CharacterController cc;
        Skateboard board; Fase fase;
        /// <summary>
        /// 17/10/2026 (Reelo Skate): multiplicador da peça instalada no skate montado ("shape", "rolamentos", "rodas", "trucks",
        /// "lixa"); o Jogo responde 1 para os skates públicos e o nível comprado para o skate do jogador.
        /// </summary>
        public static System.Func<Skateboard, string, float> MultPeca;
        float Mp(string id) => MultPeca != null && board != null ? MultPeca(board, id) : 1f;
        float VelMaxRemada => VEL_MAX_REMADA * Mp("rolamentos");
        /// <summary>19/11/2026: 0 = remada normal, 1 = Shift seguro (sobe/desce em shiftTransicao s).</summary>
        float turbo;
        /// <summary>19/11/2026: teto da remada agora (normal → ×shiftTeto com o Shift).</summary>
        float TetoRemada => VelMaxRemada * Mathf.Lerp(1f, shiftTeto, turbo);
        /// <summary>19/11/2026: quanto do Shift está valendo (0–1), para a câmera e o som.</summary>
        public float RemadaForte => turbo;
        float yaw, v, vy, inclina, inclinaVel, rodas, tRemada = -1f, tAr;
        bool noAr; Vector3 normalSolo = Vector3.up; Quaternion rotSolo = Quaternion.identity; int rodasNoChao;

        public bool Ativo => board != null;
        /// <summary>Subindo/descendo (sem animação por enquanto: nunca).</summary>
        public bool Animando => false;
        public bool NoAr => noAr;
        /// <summary>
        /// Fazendo manobra (pop, ar, pouso, manual, grind). 19/11/2026 (T17, Eduardo: "não precisa mudar a câmera, mantém a câmera, ele só
        /// pula e faz a manobra"): a câmera NÃO usa mais isto; o enquadramento de corpo inteiro de 19/10 foi apagado. Fica para testes/estado.
        /// </summary>
        public bool EmManobra => Ativo && (noAr || grindando || anim == Anim.Pop || anim == Anim.Ar || anim == Anim.Pouso || anim == Anim.Manual || anim == Anim.Grind);
        public float Velocidade => v;
        /// <summary>Inclinação do shape (graus, + = esquerda).</summary>
        public float Inclinacao => inclina;
        /// <summary>Remando neste instante (pé no chão), para a animação futura e o som.</summary>
        public bool Remando => anim == Anim.Remar && PeEmpurrando;
        bool PeEmpurrando { get { float q = Mathf.Repeat(tAnim * 30f, cRemar.n - 1); return q >= Q_PE_INI && q < Q_PE_FIM; } }

        void Awake()
        {
            j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>();
            if (cAndar == null)
            {
                cAndar = Clipe.Ler("andar"); cCurvaE = Clipe.Ler("curva_esq"); cCurvaD = Clipe.Ler("curva_dir"); cEntra = Clipe.Ler("remar_entra");
                cRemar = Clipe.Ler("remar"); cSai = Clipe.Ler("remar_sai"); cFrear = Clipe.Ler("frear"); cOllie = Clipe.Ler("ollie");
            }
        }

        /// <summary>Distância (no chão) até o skate livre mais perto ao alcance do E; infinito se nenhum.</summary>
        public float DistanciaSkate()
        {
            if (Ativo || j == null || j.congelado || !j.grounded) return float.PositiveInfinity;
            MaisPerto(out float d);
            return d;
        }

        /// <summary>E: desce se está no skate; sobe se há um skate perto. Devolve true se usou a tecla.</summary>
        public bool AlternarMontar(bool podeMontar)
        {
            if (Ativo) { if (fase == Fase.Andando) fase = Fase.Descendo; return true; }
            if (!podeMontar || j == null || j.congelado || !j.grounded) return false;
            var b = MaisPerto(out _);
            if (b == null) return false;
            Montar(b);
            return true;
        }

        Skateboard MaisPerto(out float dist)
        {
            Skateboard melhor = null; dist = float.PositiveInfinity;
            foreach (var b in Skateboard.Todos)
            {
                if (b.Montado) continue;
                float x = Vector3.Distance(new Vector3(b.transform.position.x, 0f, b.transform.position.z), new Vector3(transform.position.x, 0f, transform.position.z));
                if (x < ALCANCE_MONTAR && x < dist && Mathf.Abs(b.transform.position.y - transform.position.y) < 1.2f) { dist = x; melhor = b; }
            }
            return melhor;
        }

        void Montar(Skateboard b)
        {
            yaw = Tri.YawDe(b.transform.forward);
            board = b; board.Montar(true);
            v = 0f; vy = 0f; inclina = 0f; inclinaVel = 0f; rodas = 0f; tRemada = -1f; noAr = false; fase = Fase.Andando; naRampa = false; rampaVert = false; giroVis = 0f;
            anim = Anim.Andar; tAnim = 0f; tTrans = 99f; clipeAnt = null; decolou = false; dtAnim = 0f;
            fakie = false; shapeVirado = false; grindando = false; grindArmado = null; cPulo = cOllie; cPuloPedido = null; cChao = null; tSaidaGrind = 99f;
            flagsAnt = CollisionFlags.None; temContato = false; tContato = 99f; tPreso = 0f; extraAnt = 0f; truquePendente = null; tPendente = 99f;   // 03/11/2026
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 1f;
            preparar = 3; ajustePe = 0f;                                                          // sola dos pés: depois que a pose do skate assentar
            // pés em cima do shape, assentado no chão de verdade embaixo das 4 rodas
            board.NoChao(b.transform.position, Tri.Rot(yaw), out var noChao, out rotSolo, out normalSolo);
            normalCorpo = Vector3.RotateTowards(Vector3.up, normalSolo, corpoInclinaMax * Mathf.Deg2Rad, 0f); tQuedaDegrau = -99f;   // 01/12/2026
            MoverJogador(noChao - normalSolo * board.AlturaOrigem + normalSolo * board.AlturaShape);
            Colocar();
        }

        /// <summary>Desce na hora, sem animação (teleporte): o skate fica parado no lugar, o jogador ao lado.</summary>
        public void Desmontar() => Soltar();

        void Soltar()
        {
            if (!Ativo) return;
            var b = board; board = null; grindando = false; grindArmado = null; TempoDesceu = Time.time; extraAnt = 0f; tPreso = 0f; truquePendente = null; naRampa = false; rampaVert = false; giroVis = 0f;
            b.Montar(false);
            var chao = transform.position - Vector3.up * b.AlturaShape;
            if (Skateboard.Chao(transform.position, out float yChao, out _)) chao.y = yChao;
            b.Estacionar(chao, yaw);
            j.FimPoseCena(); j.PesoCena = 1f; j.poseFixa = null; j.congelado = false;
            j.Teleportar(chao + Tri.Rot(yaw) * Vector3.right * LADO_DESCER);   // desce pelo lado dos dedos (base regular; direita = Rot(yaw)*right, como no Pedalar)
            j.facing = yaw - Mathf.PI / 2f;
        }

        void Update()
        {
            if (!Ativo) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f); tSaidaGrind += dt;
            giroVis = Mathf.MoveTowards(giroVis, 0f, giroVisVel * dt);                        // 02/12 (item 01): meia-volta visível
            float fr = FrenteTeste ?? frente, ld = LadoTeste ?? lado; bool rp = CorrerTeste ?? correr;
            bool descendo = fase == Fase.Descendo;
            if (descendo) { fr = -1f; ld = 0f; }                                              // E: freia com o pé e desce parado
            turbo = Mathf.MoveTowards(turbo, rp && !descendo && fr > -0.1f ? 1f : 0f, dt / Mathf.Max(0.01f, shiftTransicao));   // 19/11: Shift
            bool quer = pular || PularTeste; pular = false; PularTeste = false;
            float g = j.gravidade;
            cPuloPedido = quer ? cOllie : null; if (quer) giroPedido = null;
            // ---- vaga 1–4 (teclas Q E R T): manobra do ar (pulo com o clipe dela), do chão (manual/fakie) ou grind (arma; no chão já sai no ollie)
            int vg = vaga; vaga = -1;
            string mid = vg >= 0 && ManobraNaVaga != null && !descendo ? ManobraNaVaga(vg) : null;
            if (grindando) { AtualizarGrind(dt, g, quer); return; }
            if (naRampa) { tPuloRampa = quer ? 0f : tPuloRampa + dt; AtualizarRampa(dt, g, ld); return; }   // T32 22/11: colado na rampa de transição (P01: Espaço guardado p/ o lábio)
            // 03/11/2026: manobra do ar pedida no ar / no meio do pulo fica guardada e sai no próximo pulo (antes era ignorada)
            tPendente += dt;
            bool noPulo = noAr || anim == Anim.Pop || anim == Anim.Ar;
            if (string.IsNullOrEmpty(mid) && truquePendente != null && !noPulo && tPendente <= truqueBuffer) { mid = truquePendente; truquePendente = null; }
            if (tPendente > truqueBuffer) truquePendente = null;
            // 03/11/2026: o manual/fakie entram de qualquer estado rolando no chão (antes só do Andar/RemarSai: com W seguro o
            // skate fica no Remar e o J não fazia nada — vídeo do Eduardo, 64 s)
            bool rolando = !noAr && (anim == Anim.Andar || anim == Anim.RemarEntra || anim == Anim.Remar || anim == Anim.RemarSai || anim == Anim.FrearVolta || anim == Anim.Pouso);
            if (!string.IsNullOrEmpty(mid))
            {
                if (System.Array.IndexOf(GRINDS, mid) >= 0)
                {
                    grindArmado = mid; tArmado = 0f; armadoBasico = false;
                    if (!noAr && anim != Anim.Pop) { quer = true; cPuloPedido = cOllie; giroPedido = mid == "kickflip_boardslide" ? "kickflip" : null; }
                }
                else if (System.Array.IndexOf(NO_CHAO, mid) >= 0)
                {
                    if (mid == "fakie") { if (rolando) { fakie = !fakie; Trocar(Anim.Andar); } }
                    else if (anim == Anim.Manual) Trocar(Anim.Andar);
                    else if (rolando && (cChao = Manobra(mid)) != null)
                    {
                        if (v >= -0.05f && v < manualVelMin) v = manualVelMin;                        // parado: um empurrão para a manobra acontecer
                        Trocar(Anim.Manual);
                    }
                }
                else if (GIROS.ContainsKey(mid))
                {
                    if (noPulo) { truquePendente = mid; tPendente = 0f; }
                    else { quer = true; cPuloPedido = Manobra(mid) ?? cOllie; giroPedido = mid; }   // 18/10: corpo do Skater XL da própria manobra (assada)
                }
            }
            if (grindArmado != null && !noAr && anim != Anim.Pop && (tArmado += dt) > 0.8f) grindArmado = null;   // pousou sem trilho: desarma
            if (armadoBasico && !noAr && anim != Anim.Pop) { grindArmado = null; armadoBasico = false; }   // 22/11 (T33): o básico desarma ao tocar o chão

            // ---- chão embaixo das 4 rodas (Skater XL): quantas tocam, plano médio
            var rotYaw = Tri.Rot(yaw);
            // 03/11/2026: subindo um degrau pela rampa invisível o corpo está extraAnt acima do chão de verdade
            var pChao = transform.position - Vector3.up * (board.AlturaShape + (noAr ? 0f : extraAnt));
            rodasNoChao = board.NoChao(pChao, rotYaw, out var noChao, out var rotCaimento, out var normal);
            // grind: no ar com uma manobra de grind armada e o shape perto de um trilho (Grind_*) → encaixa ANTES de contar como pouso
            // (as rodas tocam o próprio trilho)
            if (noAr && grindArmado != null && TentarGrind(pChao)) { dtAnim = dt; Colocar(); return; }
            // 03/11/2026: só a cápsula apoiada (rodas sem chão: shape numa quina, banco, meio-fio entre os eixos) conta como chão —
            // antes ficava "no ar" para sempre, sem remar nem pular ("como é que eu saio daqui?")
            bool soCapsula = (flagsAnt & CollisionFlags.Below) != 0 && rodasNoChao < 2 && (noAr || rodasNoChao == 0) && vy <= 0f && (!noAr || tAr > 0.05f);
            bool noChaoAgora = (rodasNoChao >= 2 || soCapsula) && (!noAr || vy <= 0f);
            if (noAr && noChaoAgora) { noAr = false; vy = 0f; }                              // pousou
            if (!noAr && rodasNoChao == 0 && !soCapsula) { noAr = true; vy = Mathf.Min(vy, 0f); tAr = 0f; extraAnt = 0f; }   // saiu do chão (beirada)
            bool chao = !noAr;
            if (chao) { normalSolo = soCapsula ? Vector3.up : normal; rotSolo = soCapsula ? rotYaw : rotCaimento; }
            // T32 22/11: chão a mais de ~26° embaixo das rodas (quarter/half-pipe) → anda colado na superfície (AtualizarRampa)
            if (chao && !soCapsula && rodasNoChao >= 2 && anim != Anim.Pop && anim != Anim.Ar && anim != Anim.Manual && Mathf.Abs(v) > 0.05f
                && (normal.y < RampaSuperficie.ENTRA_NY || ((normal.y < RampaSuperficie.ENTRA_PE_NY || RampaSuperficie.RampaAFrente(transform.position, Tri.Frente(yaw) * Mathf.Sign(v), 0.3f + Mathf.Abs(v) * Mathf.Max(dt, 0.1f), RampaSuperficie.ENTRA_PE_NY))
                    && RampaSuperficie.RampaAFrente(transform.position, Tri.Frente(yaw) * Mathf.Sign(v), 2.0f, 0.92f)))   // T32 23/11: entra já no quadro antes do pé (sem quadro solto da malha)
                // 01/12/2026 (bug do meio-fio): só rampa DE VERDADE (face inclinada de ≥ 0,3 m de altura ou comprimento). Antes o shape
                // inclinado por uma roda no meio-fio, ou o chanfro da quina, entrava no modo rampa, que vira o rumo "morro abaixo" e o
                // skate seguia ao longo da borda
                && RampaSuperficie.RampaDeVerdade(transform.position, Tri.Frente(yaw) * Mathf.Sign(v))
                && EntrarRampa(noChao - normal * board.AlturaOrigem, normal)) { AtualizarRampa(dt, g, ld); return; }
            var frentePlano = rotSolo * Vector3.forward;                                      // frente ao longo da rampa

            // ---- velocidade ao longo do shape
            float vyMedia = vy;
            if (chao)
            {
                v += -gravidadeRolar * frentePlano.y * dt;                                    // gravidade ao longo da rampa (P01: a real)
                v = Mathf.MoveTowards(v, 0f, ATRITO_ROLAR * g * dt);                          // atrito de rolamento 0,01
                v -= ARRASTO * v * Mathf.Abs(v) * dt;                                         // ar
                // remada (Shift): só nos quadros do ciclo em que o pé de trás está no chão (curva 1,4 → 1,0)
                // 19/11/2026: com o Shift o empurrão rende shiftForca× e o teto é TetoRemada (ver shiftRitmo/shiftTeto)
                float teto = TetoRemada;
                if (anim == Anim.Remar && PeEmpurrando && v < teto)
                {
                    float u = (Mathf.Repeat(tAnim * 30f, cRemar.n - 1) - Q_PE_INI) / (Q_PE_FIM - Q_PE_INI);
                    float ganho = REMADA_PE * Mathf.Lerp(1f, shiftForca, turbo) * Mathf.Lerp(REMADA_CURVA_INICIO, REMADA_CURVA_FIM, u);
                    if (v >= VelMaxRemada) ganho *= shiftAcimaDoNormal;                       // acima do teto normal: ganho aos poucos
                    v = Mathf.Min(teto, v + ganho * dt);
                }
                // 19/11/2026: soltou o Shift → acima do teto normal perde velocidade aos poucos (só no plano/subida; ladeira abaixo não)
                else if (v > teto && v <= VelMaxRemada * shiftTeto + 0.1f && frentePlano.y >= -0.02f) v = Mathf.MoveTowards(v, teto, shiftDesacel * dt);
                if (fr < -0.1f) v = Mathf.MoveTowards(v, 0f, FREIO_PE * dt);                 // pé no chão: só freia, nunca ré
                v = Mathf.Clamp(v, -VEL_MAX, Mathf.Max(VEL_MAX, teto));
            }
            else
            {
                tRemada = -1f; float vy0 = vy; vy -= g * dt; tAr += dt; vyMedia = 0.5f * (vy0 + vy);   // trapézio
                // P01 23/11: no ar fora do ollie/manobra (saiu de uma borda, do lábio da rampa) o shape vai nivelando em ~0,3 s
                if (anim != Anim.Pop && anim != Anim.Ar) { rotSolo = Quaternion.Slerp(rotSolo, Tri.Rot(yaw), Mathf.Clamp01(dt / 0.3f)); normalSolo = rotSolo * Vector3.up; }
            }

            // ---- trucks: inclinar vira (kingpin 35°), só com o skate andando no chão
            float inclinaAlvo = chao && Mathf.Abs(v) > 0.05f ? -ld * INCLINA_MAX : 0f;       // + = esquerda
            inclina = Mathf.SmoothDamp(inclina, inclinaAlvo, ref inclinaVel, INCLINA_TEMPO, Mathf.Infinity, dt);
            if (chao && Mathf.Abs(v) > 0.05f && Mathf.Abs(inclina) > 0.01f)
            {
                float delta = Mathf.Atan(Mathf.Tan(Mathf.Abs(inclina) * Mathf.Deg2Rad) * Mathf.Sin(KINGPIN * Mathf.Deg2Rad)) * Mp("trucks");
                float omega = 2f * Mathf.Abs(v) * Mathf.Tan(delta) / board.EntreEixos;           // rad/s, os dois trucks viram
                omega = Mathf.Min(omega, ADERENCIA_G * Mp("rodas") * g / Mathf.Max(Mathf.Abs(v), 0.5f));       // aderência lateral: v·ω ≤ 0,8 g
                yaw += Mathf.Sign(inclina) * Mathf.Sign(v) * omega * dt;
            }
            // 03/11/2026: parado, A/D gira no lugar (tic-tac) — de frente para uma parede dava para sair só girando
            if (chao && !descendo && Mathf.Abs(v) <= 0.05f && Mathf.Abs(ld) > 0.1f) yaw += -ld * giroParado * Mathf.Deg2Rad * dt;

            // ---- água funda à frente: para na beira
            if (Mathf.Abs(v) > 0.01f)
            {
                var adiante = transform.position + Tri.Frente(yaw) * (Mathf.Sign(v) * 0.8f + v * dt);
                var nivel = AguaMundo.Nivel(adiante);
                // 01/12/2026 (bug 3, parava "no nada" na orla): só para se o chão LÁ na frente também está debaixo d'água (ou não há
                // chão); a grade da água é de 1 m e a célula da beira contava como água mesmo com a calçada seca acima dela
                if (nivel.HasValue && nivel.Value - (transform.position.y - board.AlturaShape) > AGUA_MAX
                    && (!Skateboard.Chao(adiante, out float yAdiante, out _) || nivel.Value - yAdiante > AGUA_MAX))
                { v = 0f; LogObstaculo("parou: água funda à frente", null, nivel.Value - (transform.position.y - board.AlturaShape)); }
            }
            // ---- meio-fio de frente. 03/11/2026: antes qualquer degrau > 4,5 cm zerava a velocidade (o skate travava no meio-fio,
            // não virava parado e a > 5 m/s o QuedaBicicleta derrubava). Agora: até degrauSobeMax sobe rolando (rampa invisível,
            // nada entra na quina); mais alto é parede (raspão desliza, de frente rebate)
            float extra = 0f; paredeQuadro = false; planoDestino = false;
            if (chao && !soCapsula && (Mathf.Abs(v) > 0.05f || extraAnt > 0f))   // parado no meio da subida: segura a altura
            {
                var centro = noChao - normalSolo * board.AlturaOrigem;
                extra = SubidaDegrau(centro, dt, out bool parede, out var nParede, out float hParede, out var colParede);
                if (parede)
                {
                    if (QuedaNoDegrau(nParede, hParede, colParede)) return;                   // 01/12/2026: caiu de verdade (skate já largado)
                    BaterParede(nParede, dt, colParede, hParede > degrauSobeMax ? "degrau alto (parede)" : "meio-fio devagar/de raspão (parede)", hParede);
                }
                paredeQuadro = parede;                                                       // P01: com parede não assenta no destino
                float sobeAgora = Mathf.Max(0f, extra - extraAnt);
                if (sobeAgora > 0f && hDegrau > 0.01f) v *= 1f - (1f - degrauRetem) * Mathf.Clamp01(sobeAgora / hDegrau);
                if (extra > 0f && extraAnt <= 0f) { DegrausSubidos++; LogObstaculo("subindo degrau", degrauCol, hDegrau); }
            }
            if (noAr) extra = 0f;

            // ---- ollie: troca de velocidade do BMX Streets (normal do solo × para cima, 50/50)
            if (quer && chao && !descendo && anim != Anim.Pop && anim != Anim.Ar) { cPulo = cPuloPedido ?? cOllie; giroAtual = giroPedido; giroPedido = null; Trocar(Anim.Pop, false); decolou = false; yChaoOllie = transform.position.y - board.AlturaShape;
                if (grindBasico && grindArmado == null && cPulo == cOllie) { grindArmado = "grind_50_50"; tArmado = 0f; armadoBasico = true; } }   // 22/11 (T33): ollie arma o grind básico
            if (anim == Anim.Pop && !decolou && chao && tAnim * 30f >= cPulo.qPop)            // pop do clipe (q3): o skate sai do chão
            {
                decolou = true;
                float forca = Mathf.Sqrt(2f * g * ALTURA_OLLIE * Mp("shape"));
                var vJ = normalSolo * (forca * HOP_REL) + Vector3.up * (forca * (1f - HOP_REL));
                float vy0 = vJ.y; vy = vy0 - g * dt; vyMedia = 0.5f * (vy0 + vy);               // gravidade já no quadro do ollie
                v += Vector3.Dot(vJ, Tri.Frente(yaw)); noAr = true; tAr = dt; chao = false; tRemada = -1f; extra = 0f;
                // 03/11/2026 (Eduardo: "apertando para frente, quando pulo deveria continuar indo para frente"): W seguro no pulo →
                // sai pelo menos a ollieVelMinFrente; a velocidade horizontal é mantida no ar inteiro
                if (fr > 0.5f && !fakie && v < ollieVelMinFrente) v = ollieVelMinFrente;
                tVoo = Mathf.Max(0.2f, 2f * vy0 / g); Trocar(Anim.Ar, false);
            }

            // ---- movimento: no chão os pés ficam no topo do shape sobre o plano médio das 4 rodas; no ar, gravidade
            Vector3 desl;
            if (chao && soCapsula) desl = Tri.Frente(yaw) * v * dt + Vector3.down * apoioCapsulaDesce * dt;   // 03/11/2026: só a cápsula apoia
            else if (chao)
            {
                var centro = noChao - normalSolo * board.AlturaOrigem;
                // 22/11/2026 (T30, Eduardo: "tô em cima do skate parado e ele tá andando sozinho"): o centro do apoio vinha da média
                // das 4 rodas, que fica CentroRodas (8 mm à frente) da origem do skate e, em chão inclinado, AlturaShape·sen(incl.) para
                // o lado da descida — o corpo ia para lá TODO quadro (0,15 m/s parado no plano, mesmo com S). Agora só a altura vem do
                // plano das rodas: o ponto do plano embaixo do corpo (ao longo da normal) e o avanço é só v·dt.
                var sob = transform.position - normalSolo * board.AlturaShape;
                if (normalSolo.y > 0.2f) centro = new Vector3(sob.x, centro.y - (normalSolo.x * (sob.x - centro.x) + normalSolo.z * (sob.z - centro.z)) / normalSolo.y, sob.z);
                var alvo = centro + normalSolo * board.AlturaShape + frentePlano * v * dt + Vector3.up * extra;   // + rampa do degrau
                // P01 23/11: assenta no chão do FIM do passo. A altura vinha do chão do começo: a 7–8 m/s (35–40 cm por quadro no
                // editor) as rodas da frente entravam até 148 mm no pé da funbox por um quadro e, na base da descida, o shape entrava
                // no piso. Relê as 4 rodas no destino; só vale para o chão contínuo (de 10 cm abaixo a 25 cm acima). Degrau (extra)
                // segue a rampa invisível de sempre; queda maior que 10 cm é ar, como antes.
                if (extra <= 0f && extraAnt <= 0f && !paredeQuadro && board.NoChao(alvo - Vector3.up * board.AlturaShape, rotYaw, out var ncD, out var rcD, out var nD) >= 2 && nD.y > 0.2f)
                {
                    var pD = ncD - nD * board.AlturaOrigem; var sobD = alvo - nD * board.AlturaShape;
                    float yD = pD.y - (nD.x * (sobD.x - pD.x) + nD.z * (sobD.z - pD.z)) / nD.y;
                    float dy = yD - sobD.y;
                    if (dy > -0.10f && dy < 0.25f) { alvo = new Vector3(sobD.x, yD, sobD.z) + nD * board.AlturaShape; normalSolo = nD; rotSolo = rcD; planoDestino = true; planoP = pD; planoN = nD; }
                }
                desl = alvo - transform.position;
            }
            else desl = Tri.Frente(yaw) * v * dt + Vector3.up * vyMedia * dt;
            // P01 23/11: pouso NO quadro em que o shape chega ao chão: se neste passo de queda as rodas alcançam (ou passariam) o
            // chão, assenta nele agora com o caimento dele. Antes o pouso só era visto no quadro seguinte e, neste, o shape ainda
            // inclinado entrava no chão (64 mm no topo da funbox a 10 m/s; 177 mm descendo a escada da plataforma).
            if (!chao && vyMedia <= 0f && grindArmado == null)
            {
                var destP = transform.position + desl;
                int tocaP = board.NoChao(destP - Vector3.up * board.AlturaShape, Tri.Rot(yaw), out var ncP, out var rcP, out var nP);
                // P01 24/11: caindo numa superfície íngreme (borda do bowl, lábio/curva do quarter) entra na rampa de transição com a
                // velocidade projetada nela — antes o pouso só aceitava chão com normal.y > 0,5 e o shape atravessava a parede
                if (tocaP >= 1 && nP.y <= 0.5f && nP.y > -0.2f && RampaSuperficie.Sondar(ncP - nP * board.AlturaOrigem, nP, out var pRp, out var nRp)
                    && Vector3.Dot(destP - board.AlturaShape * nRp - pRp, nRp) <= 0.02f)
                {
                    var vel3 = Tri.Frente(yaw) * v + Vector3.up * vyMedia; var tR = Vector3.ProjectOnPlane(Tri.Frente(yaw), nRp);
                    if (tR.sqrMagnitude > 1e-4f) { v = Vector3.Dot(vel3, tR.normalized); if (EntrarRampa(pRp + nRp * 0.001f, nRp)) { AtualizarRampa(dt, g, ld); return; } }
                }
                if (tocaP >= 1 && nP.y > 0.5f)
                {
                    var pP = ncP - nP * board.AlturaOrigem; var sobP = destP - nP * board.AlturaShape;
                    float yP = pP.y - (nP.x * (sobP.x - pP.x) + nP.z * (sobP.z - pP.z)) / nP.y;
                    if (yP >= sobP.y - 0.002f && yP - sobP.y < 0.3f) { desl = new Vector3(sobP.x, yP, sobP.z) + nP * board.AlturaShape - transform.position; rotSolo = rcP; normalSolo = nP; }
                }
            }
            if (!chao && grindArmado != null) desl += AjudaGrind(g) * dt;                       // 19/10: mira do grind no ar
            // ---- grind: no ar com uma manobra de grind armada, o shape perto de um trilho (Grind_*) → encaixa nele
            if (noAr && grindArmado != null && TentarGrind(transform.position + desl - Vector3.up * board.AlturaShape)) { dtAnim = dt; Colocar(); return; }
            // 19/10: com o grind armado no ar, ENCOSTAR na barra é entrar no grind (Skater XL: o contato do skate com o ferro é o
            // grind), não batida: se o corpo vai tocar algo com um trilho a até o raio do corpo + 20 cm, encaixa (aceita o skate até
            // 45 cm abaixo do topo do ferro) — antes cortava a velocidade a 30 % ou derrubava (QuedaBicicleta)
            if (noAr && grindArmado != null && desl.sqrMagnitude > 1e-8f)
            {
                var cen = transform.TransformPoint(cc.center); float meia = Mathf.Max(0f, cc.height * 0.5f - cc.radius);
                if (Physics.CapsuleCast(cen + Vector3.up * meia, cen - Vector3.up * meia, cc.radius, desl.normalized, out _, desl.magnitude + cc.skinWidth + 0.05f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)
                    && TentarGrind(transform.position + desl - Vector3.up * board.AlturaShape, cc.radius + 0.2f, GRIND_SOBE_BATIDA)) { dtAnim = dt; Colocar(); return; }
            }
            // 03/11/2026: antes qualquer contato de lado fazia v *= 0,3 TODO quadro (encostou = parou, e parado não virava →
            // preso; a > 5 m/s o QuedaBicicleta derrubava no raspão). Agora a normal do contato decide: raspão desliza, frente rebate
            var antes = transform.position; temContato = false;
            var flags = cc.Move(desl); flagsAnt = flags; extraAnt = extra; tContato += dt;
            if ((chao && !soCapsula) || noAr) AssentarDepoisDoMove();                         // P01 V3: no ar também (quina do topo)                                    // P01 V2: corpo e rodas no chão do destino
            if ((flags & CollisionFlags.Sides) != 0 && temContato) BaterParede(nContato, dt, colContato, "parede (contato da cápsula)");
            // destravar: W/Shift seguro, encostado em algo e sem sair do lugar por presoTempo → empurra para fora pela normal
            var mov = transform.position - antes; mov.y = 0f;
            bool querIr = (fr > 0.1f || rp) && !descendo;
            if (querIr && tContato < 0.25f && mov.magnitude < presoVel * dt) tPreso += dt; else tPreso = 0f;
            if (tPreso > presoTempo)
            {
                var n = nUltimo.sqrMagnitude > 0.5f ? nUltimo : -Tri.Frente(yaw);
                cc.Move(n * presoEmpurrao + Vector3.up * 0.03f);
                var dirY = Tri.Frente(yaw); var tang = dirY - n * Vector3.Dot(dirY, n);
                yaw = tang.sqrMagnitude > 0.04f ? Tri.YawDe(tang.normalized) : yaw + Mathf.PI * 0.5f;   // de frente: vira de lado para a parede
                v = 0f; tPreso = 0f; Destravadas++;
            }
            rodas += v / board.RaioRoda * dt;

            // ---- descer: só parado de vez
            if (descendo && Mathf.Abs(v) < 0.05f && chao) { Soltar(); return; }
            dtAnim = dt; Colocar();
            if (medirContatos) MedirContatos();                                                   // 03/11/2026: FolgaRodas / ShapeDentroDe
        }
        /// <summary>03/11/2026: mede a cada quadro a folga roda × chão e o volume do shape × cenário (para o teste; barato).</summary>
        public bool medirContatos = true;

        // ================================================================ RAMPA DE TRANSIÇÃO (T32, 22/11/2026)
        // Eduardo: "não dá pra andar direito na rampa da pista nem de skate e nem de bike ... ele deveria, quando vir na rampa, subir
        // a rampa e descer na mesma rampa". Causa: o chão era lido por raios VERTICAIS a partir do pé (o curso de 5 cm medido na
        // vertical: acima de ~45° as rodas "saíam do chão") e o movimento era o do CharacterController em pé (a cápsula bate na
        // curva como numa parede). Agora, com o chão a mais de ~26°, o skate anda COLADO na superfície (RampaSuperficie): sonda
        // pela normal da rampa, rodas de trás e da frente assentadas na malha, gravidade ao longo da rampa (perde velocidade
        // subindo), a componente de lado curva o rumo para baixo; parou no alto → volta de costas pela mesma rampa (fakie, como
        // no skate de verdade); passou do lábio → sobe reto e cai de volta na rampa (vert). Abaixo de ~18° volta à física de sempre.
        // 02/12/2026 (item 01, Eduardo: "a animação do skate na pista ali na rampa tá bugada, não tá tendo o giro, aí ela rema pra
        // frente mas tá indo pra trás"): parar no alto (ou voltar do vert) NÃO vira mais fakie (descia de costas e, no chão, remava
        // para o lado contrário ao que o skate andava). Agora é meia-volta de 180° (shape e corpo juntos), como a bike (Pedalar.cs):
        // giroVis (graus) é quanto falta girar, em volta da normal do shape; vai a 0 em GIRO_RAMPA s (no vert, no tempo do voo).
        const float GIRO_RAMPA = 0.3f;
        float giroVis, giroVisVel = 180f / GIRO_RAMPA;
        /// <summary>02/12 (item 01): começa a meia-volta visível (o rumo físico já foi virado); tempo = duração (s).</summary>
        void MeiaVolta(float tempo) { giroVis = 180f; giroVisVel = 180f / Mathf.Max(GIRO_RAMPA, tempo); }
        /// <summary>02/12/2026 (item 09): duração (s) da meia-volta do corpo e do shape depois do 180/bigspin, para terminar de
        /// frente para onde o skate anda (ajustável no Inspector).</summary>
        public float viraCorpo180Tempo = 0.45f;
        /// <summary>02/12 (item 01): parte da meia-volta que ainda falta (local, em volta do "cima" do shape).</summary>
        Quaternion GiroLocal => giroVis > 0.01f ? Quaternion.AngleAxis(giroVis, Vector3.up) : Quaternion.identity;
        bool naRampa, rampaVert; Vector3 rP, rN = Vector3.up, rT = Vector3.forward, lipP, lipN, lipT, lipRaiz; float rVy, rH, rVh;

        /// <summary>P01 23/11: no vert acima do lábio, com o Espaço: se o baixo do shape (as duas pontas, já de pé) está acima do chão
        /// que há à frente (deck do quarter, borda do bowl), sai do vert para o ar de sempre indo para lá, com a parte horizontal da
        /// velocidade de quando passou do lábio (mín. 1,5 m/s) e a vertical de agora.</summary>
        bool SairDoVert()
        {
            var fS = lipT; fS.y = 0f; if (fS.sqrMagnitude < 1e-4f) return false; fS.Normalize();
            var p = lipRaiz + Vector3.up * rH; float baixo = p.y - board.AlturaShape, meioS = board.EntreEixos * 0.5f + 0.25f;
            for (int k = 0; k <= 2; k++)
                if (Skateboard.Chao(p + fS * (meioS * k), out float yC, out _) && yC > baixo - 0.02f) return false;   // ainda abaixo da borda
            naRampa = false; rampaVert = false; tPuloRampa = 99f; giroVis = 0f; yaw = Tri.YawDe(fS);
            v = Mathf.Max(1.5f, rVh); vy = rVy; noAr = true; tAr = 0f; rotSolo = Tri.Rot(yaw); normalSolo = Vector3.up;
            MoverJogador(p); dtAnim = 0f; Colocar();
            return true;
        }
        /// <summary>P01 23/11: tempo (s) desde o último Espaço na rampa; até RAMPA_PULO_BUFFER antes do lábio vira ollie para fora.</summary>
        float tPuloRampa = 99f; const float RAMPA_PULO_BUFFER = 0.4f, RAMPA_POP = 1.5f;
        bool paredeQuadro; bool planoDestino; Vector3 planoP, planoN = Vector3.up;   // P01 V2: plano do chão do fim do passo
        static readonly RaycastHit[] hitsAssentar = new RaycastHit[8];
        /// <summary>P01 24/11 (V2): depois do cc.Move — (a) o corpo não fica abaixo do plano do chão do destino no x/z em que o CC parou
        /// (num passo grande contra a rampa o CC não sobe tudo); (b) as 4 rodas, EXATAMENTE onde o Colocar vai pô-las (shape descido pela
        /// normal a partir do corpo, com o caimento rotSolo), não ficam abaixo do chão na vertical. Só sobe, até 30 cm.</summary>
        void AssentarDepoisDoMove()
        {
            if (planoDestino && planoN.y > 0.2f)
            {
                var X = transform.position; var Q = X - planoN * board.AlturaShape;
                float yQ = planoP.y - (planoN.x * (Q.x - planoP.x) + planoN.z * (Q.z - planoP.z)) / planoN.y;
                float falta = (yQ + planoN.y * board.AlturaShape) - X.y;
                if (falta > 0.0005f && falta < 0.3f) MoverJogador(X + Vector3.up * falta);
            }
            var rot = rotSolo * (fakie != shapeVirado ? MEIA_VOLTA : Quaternion.identity);
            var baseRodas = transform.position - rot * Vector3.up * board.AlturaShape; float sobe = 0f;
            foreach (var pr in board.PosRodas)
            {
                var w = baseRodas + rot * pr;
                int m = Physics.RaycastNonAlloc(w + Vector3.up * 0.3f, Vector3.down, hitsAssentar, 0.35f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < m; i++)
                {
                    var h = hitsAssentar[i]; if (h.collider == null || h.distance <= 0f || h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;
                    sobe = Mathf.Max(sobe, h.point.y - w.y);
                }
            }
            // P01 V4: o baixo do shape (entre os eixos e além) também não entra no chão — quina convexa do topo da funbox
            {
                float meioE = board.EntreEixos * 0.5f; var cr = board.CentroRodas;
                for (int lx = -1; lx <= 1; lx++)
                for (int k = -8; k <= 8; k++)
                {
                    float z = cr.z + k * (meioE + 0.2f) / 8f, alem = Mathf.Max(0f, Mathf.Abs(z - cr.z) - meioE - 0.05f);
                    var q = baseRodas + rot * new Vector3(lx * 0.08f, 0.03f + alem * 0.364f, z);
                    int m = Physics.RaycastNonAlloc(q + Vector3.up * 0.3f, Vector3.down, hitsAssentar, 0.35f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < m; i++)
                    {
                        var h = hitsAssentar[i]; if (h.collider == null || h.distance <= 0f || h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;
                        sobe = Mathf.Max(sobe, h.point.y - q.y);
                    }
                }
            }
            if (sobe > 0.0005f && sobe < 0.3f) MoverJogador(transform.position + Vector3.up * (sobe + 0.0005f));
        }   // P01 23/11: o SubidaDegrau achou parede (degrau alto/escada) neste quadro
        /// <summary>T32: andando colado numa rampa de transição (ou no ar reto acima do lábio dela).</summary>
        public bool NaRampa => naRampa;
        /// <summary>T32: no ar reto acima do lábio da rampa (vert).</summary>
        public bool NoVert => naRampa && rampaVert;

        bool EntrarRampa(Vector3 centro, Vector3 normal)
        {
            if (!RampaSuperficie.Sondar(centro, normal, out var p, out var n)) return false;
            if (v < 0f) { yaw += Mathf.PI; v = -v; MeiaVolta(GIRO_RAMPA); }                   // entrou rolando de costas: meia-volta e segue de frente (02/12, item 01)
            var t = Vector3.ProjectOnPlane(Tri.Frente(yaw), n); if (t.sqrMagnitude < 1e-4f) return false;
            rP = p; rN = n; rT = t.normalized; naRampa = true; rampaVert = false; extraAnt = 0f; tRemada = -1f; noAr = false; vy = 0f;
            if (anim != Anim.Andar) Trocar(Anim.Andar, anim != Anim.Remar && anim != Anim.RemarEntra && anim != Anim.RemarSai);   // P01 V2: vindo da remada, sem mistura (o pé que empurrava atravessava o shape)
            return true;
        }

        void AtualizarRampa(float dt, float g, float ld)
        {
            if (rampaVert)
            {
                float vy0 = rVy; rVy -= g * dt; rH += 0.5f * (vy0 + rVy) * dt;
                if (rH > 0f || rVy >= 0f)
                {
                    // P01 23/11: Espaço (guardado) no vert = sai para o deck/borda — só quando o baixo do shape já passou do chão de lá
                    if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f && SairDoVert()) return;
                    rotSolo = RampaSuperficie.RotVert(-lipT, lipN, giroVis, rH); normalSolo = rotSolo * Vector3.up;   // endireita conforme sobe e gira 180° no ar (02/12, item 01)
                    { float czV = board.CentroRodas.z, meV = board.EntreEixos * 0.5f; var baseV = lipRaiz + Vector3.up * rH - normalSolo * board.AlturaShape;   // P01 skate/bowl: no vert o shape sai da malha (coping)
                      baseV = RampaSuperficie.TirarRodasDaMalha(baseV, rotSolo, czV - meV, czV + meV, board.RaioRoda, 0.03f); MoverJogador(baseV + normalSolo * board.AlturaShape); }
                    dtAnim = dt; Colocar(); return;
                }
                // voltou ao lábio: já girou 180° no ar — desce a mesma rampa DE FRENTE, com a velocidade da subida (02/12, item 01:
                // antes alternava o fakie e descia de costas)
                rampaVert = false; rH = 0f; giroVis = 0f; v = -rVy / Mathf.Max(0.3f, lipT.y); rP = lipP; rN = lipN; rT = -lipT;
                yaw += Mathf.PI;
            }
            // trucks: inclinar vira também na rampa (kingpin 35°, mesma conta do chão)
            float inclinaAlvo = v > 0.05f ? -ld * INCLINA_MAX : 0f;
            inclina = Mathf.SmoothDamp(inclina, inclinaAlvo, ref inclinaVel, INCLINA_TEMPO, Mathf.Infinity, dt);
            float giroTruck = 0f;
            if (v > 0.05f && Mathf.Abs(inclina) > 0.01f)
            {
                float delta = Mathf.Atan(Mathf.Tan(Mathf.Abs(inclina) * Mathf.Deg2Rad) * Mathf.Sin(KINGPIN * Mathf.Deg2Rad)) * Mp("trucks");
                float omega = Mathf.Min(2f * v * Mathf.Tan(delta) / board.EntreEixos, ADERENCIA_G * Mp("rodas") * g / Mathf.Max(v, 0.5f));
                giroTruck = -Mathf.Sign(inclina) * omega;                                    // inclinação + = esquerda; giro + = direita
            }
            int r = RampaSuperficie.Passo(ref rP, ref rN, ref rT, ref v, gravidadeRolar, ATRITO_ROLAR * g / Mathf.Max(0.1f, gravidadeRolar), ARRASTO, giroTruck, dt, out bool inverteu);   // P01: gravidade real ao longo da rampa
            if (inverteu) { yaw += Mathf.PI; MeiaVolta(GIRO_RAMPA); }                          // parou no alto: meia-volta e desce de frente (02/12, item 01; era fakie, de costas)
            if (r == 1)
            {   // passou do lábio subindo: sobe reto e volta para a rampa (o rumo para o deck fica de fora)
                lipP = rP; lipN = rN; lipT = rT; lipRaiz = transform.position; rVy = v * rT.y; rH = 0f; rampaVert = true;
                rVh = v * Mathf.Sqrt(Mathf.Max(0f, 1f - rT.y * rT.y));                       // P01: a parte horizontal, para a saída com o Espaço
                if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f) rVy += RAMPA_POP;                // P01: Espaço no lábio = pop do ollie (ollie out)
                MeiaVolta(2f * Mathf.Max(0f, rVy) / Mathf.Max(0.1f, g));                     // 02/12 (item 01): gira 180° no tempo do voo do vert
                dtAnim = dt; Colocar(); return;
            }
            if (r == 2)
            {   // perdeu a superfície pela beirada (lado da rampa): segue no ar de sempre
                naRampa = false; giroVis = 0f; var h = rT; h.y = 0f;
                if (h.sqrMagnitude > 0.01f) yaw = Tri.YawDe(h.normalized);
                vy = v * rT.y; v *= h.magnitude; noAr = true; tAr = 0f; normalSolo = Vector3.up; rotSolo = Tri.Rot(yaw);
                dtAnim = dt; Colocar(); return;
            }
            // rodas de trás e da frente na malha (centro de cada roda a um raio dela)
            float cz = board.CentroRodas.z, meio = board.EntreEixos * 0.5f;
            var tVis = giroVis > 0.01f ? Quaternion.AngleAxis(giroVis, rN) * rT : rT;          // 02/12 (item 01): meia-volta visível (rodas assentadas no rumo em que o shape está)
            RampaSuperficie.Assentar(rP, tVis, rN, cz - meio, cz + meio, board.RaioRoda, out var baseRodas, out var rot, 0.03f);   // P01: baixo do shape a 3 cm do plano das rodas
            rotSolo = rot; normalSolo = rot * Vector3.up;
            var hz = rT; hz.y = 0f; if (hz.sqrMagnitude > 0.01f) yaw = Tri.YawDe(hz.normalized);
            MoverJogador(baseRodas + normalSolo * board.AlturaShape);
            rodas += v / board.RaioRoda * dt;
            if (rN.y >= RampaSuperficie.SAI_NY && giroVis <= 0.5f && !RampaSuperficie.RampaAFrente(transform.position, rT, 0.3f + v * Mathf.Max(dt, 0.1f), RampaSuperficie.ENTRA_PE_NY))
            { naRampa = false; planoDestino = false; AssentarDepoisDoMove(); }                    // de volta ao chão (P01 skate/bowl: rodas conferidas já neste quadro)
            dtAnim = dt; Colocar();
            if (medirContatos) MedirContatos();
        }

        /// <summary>Move o jogador sem passar pelo Teleportar (que desmonta).</summary>
        void MoverJogador(Vector3 p) { bool on = cc.enabled; cc.enabled = false; transform.position = p; cc.enabled = on; }

        /// <summary>Meia volta em torno da normal do shape (fakie / shape virado: o shape é simétrico, só a estampa muda de lado).</summary>
        static readonly Quaternion MEIA_VOLTA = Quaternion.AngleAxis(180f, Vector3.up);
        float YawCorpo => yaw + (fakie ? Mathf.PI : 0f);

        void Colocar()
        {
            float facing = YawCorpo - Mathf.PI / 2f;                                         // base regular: peito para a direita (Frente(yaw-90°) = Rot(yaw)*right)
            j.facing = facing; transform.rotation = Tri.Rot(facing);
            if (grindando) { board.Girar(rodas); Animar(); return; }                           // no trilho o Animar põe o shape
            // o shape fica embaixo dos pés (o jogador pode ter sido barrado por uma parede no Move), com o caimento do chão
            var rot = rotSolo * (fakie != shapeVirado ? MEIA_VOLTA : Quaternion.identity);
            if (!naRampa) rot *= GiroLocal;                                                   // 02/12 (item 01): meia-volta visível (na rampa já vem no rotSolo)
            if (tSaidaGrind < TRANS) rot = Quaternion.Slerp(rotBoardSaida, rot, tSaidaGrind / TRANS);   // saiu do trilho: o shape volta a andar reto em 0,2 s
            var pos = transform.position - rot * Vector3.up * (board.AlturaShape - board.AlturaOrigem);
            board.transform.SetPositionAndRotation(pos, rot);
            board.Girar(rodas);
            board.Inclinar(inclina);
            Animar();
        }

        void Trocar(Anim nova, bool misturar = true)
        {
            if (misturar) { Atual(out clipeAnt, out qAnt); tTrans = 0f; } else { clipeAnt = null; tTrans = 99f; }
            anim = nova; tAnim = 0f;
        }

        /// <summary>Clipe e quadro do estado atual.</summary>
        void Atual(out Clipe c, out float q)
        {
            switch (anim)
            {
                case Anim.RemarEntra: c = cEntra; q = Mathf.Min(tAnim * 30f, c.n - 1); break;
                case Anim.Remar: c = cRemar; q = Mathf.Repeat(tAnim * 30f, c.n - 1); break;
                case Anim.RemarSai: c = cSai; q = Mathf.Min(tAnim * 30f, c.n - 1); break;
                case Anim.Frear: c = cFrear; q = Mathf.Min(tAnim * 30f, c.n - 1); break;
                case Anim.FrearVolta: c = cFrear; q = Mathf.Max(0f, qFrearSaida - tAnim * 30f * 3f); break;   // o pé sobe pelo mesmo caminho
                case Anim.Pop: c = cPulo ?? cOllie; q = Mathf.Min(tAnim * 30f, c.qPop); break;
                case Anim.Ar: c = cPulo ?? cOllie; q = c.qPop + Mathf.Clamp01(tAr / tVoo) * (c.qPouso - c.qPop); break;   // voo esticado no tempo da física
                case Anim.Pouso: c = cPulo ?? cOllie; q = Mathf.Min(c.qPouso + tAnim * 30f, c.n - 1); break;
                case Anim.Manual: c = cChao ?? cAndar; q = Mathf.Repeat(tAnim * 30f, c.n - 1); break;
                case Anim.Grind: c = cGrind ?? cAndar; q = Mathf.Repeat(tAnim * 30f, c.n - 1); break;
                default: c = cAndar; q = Mathf.Repeat(tAndar * 30f, c.n - 1); break;
            }
        }

        /// <summary>Corpo no clipe do Skater XL do estado atual (com a transição de 0,2 s do anterior e a curva misturada pela
        /// inclinação); a origem do corpo vai para o shape ficar onde o clipe o deixa. No voo o shape segue o clipe.</summary>
        /// <summary>01/12/2026 (bug do meio-fio): "cima" do corpo — segue a normal do shape suave (corpoInclinaTempo, até corpoInclinaVel
        /// graus/s) e, fora da rampa de transição, a no máximo corpoInclinaMax graus da vertical.</summary>
        Vector3 normalCorpo = Vector3.up;

        void Animar()
        {
            float dt = dtAnim; dtAnim = 0f; tAndar += dt; tTrans += dt;
            // 01/12/2026 (bug do meio-fio, vídeo do Eduardo: o corpo "deita" 1–3 quadros e volta): antes o corpo inteiro girava com a
            // normal do shape NO MESMO QUADRO — uma roda no meio-fio (até 56° de rolagem) deitava o skatista. Agora a inclinação do corpo
            // vem suave e, fora da rampa de transição (onde o corpo vai exatamente com o shape, como antes), limitada a ±corpoInclinaMax.
            if (naRampa || grindando) normalCorpo = normalSolo;
            else
            {
                var alvoN = Vector3.RotateTowards(Vector3.up, normalSolo, corpoInclinaMax * Mathf.Deg2Rad, 0f);
                float angN = Vector3.Angle(normalCorpo, alvoN);
                float passoN = Mathf.Min(angN * (1f - Mathf.Exp(-dt / Mathf.Max(0.001f, corpoInclinaTempo))), corpoInclinaVel * dt);
                normalCorpo = Vector3.RotateTowards(normalCorpo, alvoN, passoN * Mathf.Deg2Rad, 0f);
            }
            // 19/11/2026: com o Shift a remada (entra/ciclo/sai) toca mais rápida = mais remadas por segundo
            if (anim == Anim.RemarEntra || anim == Anim.Remar || anim == Anim.RemarSai) dt *= Mathf.Lerp(1f, shiftRitmo, turbo);
            tAnim += dt;
            // 20/10/2026 (Eduardo: "não consigo andar de skate"): só o Shift remava e o W sozinho deixava o skate parado; agora o W
            // (frente) também rema — o Shift continua remando como antes
            float fr = FrenteTeste ?? frente; bool rp = (CorrerTeste ?? correr) || fr > 0.5f; bool desc = fase == Fase.Descendo;
            if (desc) fr = -1f;
            switch (anim)
            {
                case Anim.Andar:
                    if (!noAr && !naRampa && fr < -0.1f && Mathf.Abs(v) > 0.3f) Trocar(Anim.Frear);          // T32: na rampa não freia com o pé
                    else if (!noAr && !naRampa && rp && !desc && v < TetoRemada)                              // T32: nem rema
                    {
                        // 02/12 (item 01): de fakie o clipe da remada empurra para o lado contrário ao que o skate anda ("rema pra
                        // frente mas tá indo pra trás") — primeiro meia-volta (shape e corpo juntos), depois rema de frente
                        if (fakie) { fakie = false; MeiaVolta(GIRO_RAMPA); }
                        else if (giroVis <= 0.5f) Trocar(Anim.RemarEntra);
                    }
                    break;
                case Anim.RemarEntra: if (tAnim * 30f >= cEntra.n - 1) Trocar(Anim.Remar, false); break;
                case Anim.Remar:
                {
                    if (noAr) { Trocar(Anim.Andar); break; }
                    // soltou o Shift (ou chegou no teto): termina a remada no quadro em que o Push2Idle do jogo começa (q25)
                    float qa = Mathf.Repeat((tAnim - dt) * 30f, cRemar.n - 1), qn = Mathf.Repeat(tAnim * 30f, cRemar.n - 1);
                    bool passou = qa < Q_SAI_REMADA ? qn >= Q_SAI_REMADA || qn < qa : false;
                    if (passou && !(rp && !desc && v < TetoRemada)) Trocar(Anim.RemarSai);
                    break;
                }
                case Anim.RemarSai: if (tAnim * 30f >= cSai.n - 1) Trocar(Anim.Andar); break;
                case Anim.Frear:
                    // soltou o S: o clipe do freio volta de trás para frente (3×) até o quadro 0 (= pose do andar), sem atravessar o shape
                    if (noAr) Trocar(Anim.Andar);
                    else if (fr >= -0.1f && !desc) { qFrearSaida = Mathf.Min(tAnim * 30f, cFrear.n - 1); Trocar(Anim.FrearVolta, false); }
                    break;
                case Anim.FrearVolta:
                    if (noAr || qFrearSaida - tAnim * 30f * 3f <= 0f) Trocar(Anim.Andar);
                    else if (fr < -0.1f && Mathf.Abs(v) > 0.3f) { float qv = qFrearSaida - tAnim * 30f * 3f; Trocar(Anim.Frear, false); tAnim = qv / 30f; }
                    break;
                case Anim.Pop: if (!decolou && tAnim > 0.6f) Trocar(Anim.Andar); break;
                case Anim.Ar: if (!noAr) { Trocar(Anim.Pouso, false); yChaoOllie = transform.position.y - board.AlturaShape; } break;
                case Anim.Pouso:
                {
                    var cp = cPulo ?? cOllie;
                    if (noAr || cp.qPouso + tAnim * 30f >= cp.n - 1)
                    {
                        // o clipe termina com o shape virado (shove-it 180) e/ou o corpo meia volta (180, bigspin): segue assim
                        if (cp.virado) shapeVirado = !shapeVirado;
                        bool viraCorpo = cp.corpo;                                             // corpo e shape giraram juntos (180, bigspin)
                        if (giroAtual != null && GIROS.TryGetValue(giroAtual, out var gv))
                        {
                            if (Mathf.Abs(gv.w) > 1f) viraCorpo = !viraCorpo;
                            else if (Mathf.Abs(Mathf.Repeat(gv.y, 360f) - 180f) < 1f) shapeVirado = !shapeVirado;
                        }
                        // VIRA_CORPO_180 — 02/12/2026 (item 09, aprovado pelo Eduardo: "a manobra termina sempre com o corpo de frente para a
                        // direção em que o skate anda"): antes o 180 deixava o skatista em fakie (corpo de costas para o rumo, W andava
                        // "de costas"). Agora: se já vinha de fakie, o giro do ar o deixa de frente (fakie = false); se vinha de frente, o
                        // corpo gira junto com o shape a meia-volta visível do item 01 (giroVis) até ficar de frente para o rumo.
                        if (viraCorpo) { if (fakie) fakie = false; else MeiaVolta(viraCorpo180Tempo); }
                        giroAtual = null;
                        Trocar(Anim.Andar, false); tAndar = (cp.n - 1 - cp.qPouso) / 30f; cPulo = cOllie;
                    }
                    break;
                }
                case Anim.Manual:
                    // 03/11/2026: W/Shift seguro não tira mais do manual (saía no mesmo quadro em que entrava); sai com J de novo, S,
                    // no ar ou devagar (manualVelSai)
                    if (noAr || (fr < -0.1f && Mathf.Abs(v) > 0.3f) || Mathf.Abs(v) < manualVelSai) Trocar(Anim.Andar);
                    break;
            }
            Atual(out var c, out float q);
            // T32 22/11: na rampa o corpo vai no referencial do shape assentado (rumo × normal), como no chão
            var rotCorpo = naRampa ? rotSolo * (fakie ? MEIA_VOLTA : Quaternion.identity) : Quaternion.FromToRotation(Vector3.up, normalCorpo) * Tri.Rot(YawCorpo);   // 01/12: normalCorpo (suave, ±20°)
            if (!naRampa && !grindando) rotCorpo *= GiroLocal;                                // 02/12 (item 01): meia-volta visível (na rampa já vem no rotSolo)
            var centroChao = transform.position - normalSolo * board.AlturaShape;
            var virada = shapeVirado ? MEIA_VOLTA : Quaternion.identity;
            Vector3 origem;
            if (anim == Anim.Pop || anim == Anim.Ar || anim == Anim.Pouso)
            {
                // ollie e manobras: corpo e shape como no clipe (altura do clipe, a partir do chão da decolagem); só o avanço vem da física
                // giro da manobra: 0 no pop → 1 aos 60% do voo (os pés pegam o shape de volta); no pouso já completo
                float u = anim == Anim.Pop ? 0f : anim == Anim.Pouso ? 1f : Mathf.Clamp01((q - c.qPop - 0.5f) / ((c.qPouso - c.qPop) * 0.6f));
                float e = u * u * (3f - 2f * u);
                Vector4 gv = giroAtual != null && GIROS.TryGetValue(giroAtual, out var g4) ? g4 : Vector4.zero;
                // 02/12/2026 (item 09, Eduardo: "quando eu faço a manobra de 180 ele não termina a animação e fico bugado"): o clipe
                // ASSADO aprovado (vm_fs_180/bs_180/bigspin) já gira o corpo ~180° no quadril; este giro calculado só vale para o
                // clipe NÃO assado (corpo do ollie). Antes os dois somavam: o corpo "desgirava" no ar e virava de costas no fim.
                if (!c.assado && Mathf.Abs(gv.w) > 1f) rotCorpo = Quaternion.AngleAxis(gv.w * e, normalSolo) * rotCorpo;      // 180 / bigspin: corpo junto
                // 02/12/2026 (item 12, Eduardo: "quando eu faço a manobra e vou pra subir ali no desnivel q tem da calçada para a grama
                // tem um bug e o skate entra do chao"): no POP e no POUSO (rodas no chão) a altura do clipe acompanha o chão de AGORA.
                // Antes ficava presa ao chão do quadro em que começou/pousou: rolando para a grama mais alta nesse meio tempo, o shape
                // ficava no nível da calçada, dentro da grama.
                if ((anim == Anim.Pouso || anim == Anim.Pop) && !noAr) yChaoOllie = transform.position.y - board.AlturaShape;
                origem = new Vector3(centroChao.x, yChaoOllie, centroChao.z) - rotCorpo * c.Pos(0f);
                var rb = rotCorpo * c.Rot(q) * virada; float folga = anim == Anim.Ar ? FOLGA_VOO : 0f;   // no voo o Unity interpola quadros rápidos: 8 mm de folga sob a sola
                var pb = origem + rotCorpo * c.Pos(q) + rb * Vector3.up * (board.AlturaOrigem - folga);
                if (!c.assado && (gv.x != 0f || gv.y != 0f || gv.z != 0f))                          // assada: o giro já vem no clipe
                {
                    // o shape gira em volta do próprio centro (impossible: do truck de trás) e desce enquanto gira, longe dos pés
                    var centro = pb + rb * Vector3.up * (0.059f - board.AlturaOrigem); var pivo = centro;
                    var giro = Quaternion.AngleAxis(gv.y * e, rb * Vector3.up) * Quaternion.AngleAxis(gv.x * e, rb * Vector3.forward);
                    if (gv.z != 0f) { pivo = centro - rb * Vector3.forward * board.EntreEixos * 0.5f; giro = Quaternion.AngleAxis(-gv.z * e, rb * Vector3.right) * giro; }
                    float desce = (gv.x != 0f || gv.z != 0f ? 0.17f : 0.04f) * Mathf.Sin(Mathf.PI * u);
                    pb = pivo + giro * (pb - pivo) - normalSolo * desce; rb = giro * rb;
                }
                // 02/12/2026 (item 12): no voo e no pouso o clipe desenha o shape a partir do chão da DECOLAGEM; pulando da calçada
                // para a grama (desnível) o shape descia até o nível da calçada, dentro da grama. Objetos sólidos: se qualquer ponto
                // do shape (rodas, baixo e lixa, também virado no flip) fica abaixo do chão real embaixo dele, corpo e shape sobem
                // juntos o necessário (os pés continuam no shape).
                if (anim != Anim.Pop)
                {
                    float sobeChao = SobeAcimaDoChao(pb, rb);
                    if (sobeChao > 0f) { pb += Vector3.up * sobeChao; origem += Vector3.up * sobeChao; }
                }
                board.transform.SetPositionAndRotation(pb, rb);
            }
            else if (anim == Anim.Manual)
            {
                // manual / nose manual / casper: o shape inclina como no clipe, com a roda que fica no chão sobre o chão
                var rb = rotCorpo * c.Rot(q) * virada;
                if (c.assado) origem = centroChao - rotCorpo * c.Apoio(q);                          // assada: o ponto do shape que toca o chão fica no chão
                else
                {
                    float sobe = Mathf.Abs(Mathf.Sin(Vector3.Angle(rb * Vector3.up, normalSolo) * Mathf.Deg2Rad)) * board.EntreEixos * 0.5f;
                    origem = centroChao + normalSolo * sobe - rotCorpo * c.Pos(q);
                }
                board.transform.SetPositionAndRotation(origem + rotCorpo * c.Pos(q) + rb * (Vector3.up * board.AlturaOrigem - (c.assado ? board.CentroRodas : Vector3.zero)), rb);
            }
            else if (anim == Anim.Grind) origem = PosicionarNoTrilho(c, q);
            else origem = centroChao - rotCorpo * c.Pos(q);                                       // shape onde o clipe o deixa
            float pesoAnt = clipeAnt != null && tTrans < TRANS ? 1f - tTrans / TRANS : 0f;
            if (preparar > 0 && --preparar == 0) PrepararSola();                                   // 19/10: sola dos pés (pé na lixa)
            var sobePe = Vector3.zero;                                                             // o ajuste do pé vem depois da pose (AjustarDepoisDaPose)
            if (pesoAnt > 0f)
            {
                origem = Vector3.Lerp(origem, centroChao - rotCorpo * clipeAnt.Pos(qAnt), pesoAnt);
                j.PoseCenaTransicao(c.nome, q, origem + sobePe, rotCorpo, clipeAnt.nome, qAnt, pesoAnt);
            }
            else if (anim == Anim.Andar && Mathf.Abs(inclina) > 0.3f)
            {
                var cc_ = inclina > 0f ? cCurvaE : cCurvaD; float qc = Mathf.Repeat(tAndar * 30f, cc_.n - 1);
                float w = Mathf.Clamp01(Mathf.Abs(inclina) / INCLINA_MAX);
                origem = Vector3.Lerp(origem, centroChao - rotCorpo * cc_.Pos(qc), w);
                j.PoseCenaTransicao(cc_.nome, qc, origem + sobePe, rotCorpo, c.nome, q, 1f - w);
            }
            else j.PoseCena(c.nome, q, origem + sobePe, rotCorpo);
        }

        /// <summary>02/12/2026 (item 12): quanto (m) o shape desenhado em pb/rb (origem do prefab e rotação, no voo/pouso) está abaixo
        /// do chão real embaixo dele: as 4 rodas e, ao longo do shape (3 linhas × 9 pontos, pontas levantadas como no P01 V4), o baixo
        /// e a lixa — no flip a lixa fica para baixo. Raios de cima para baixo na máscara do ChaoMundo, janela de 30 cm acima de cada
        /// ponto (a mesma do AssentarDepoisDoMove). 0 = nada dentro do chão.</summary>
        /// <summary>02/12/2026 (item 12): altura (m) do topo plano da lixa acima do chão das rodas (medido 15/10: 0,070; AlturaShape é a caixa com as pontas).</summary>
        const float LIXA_PLANA = 0.07f;
        float SobeAcimaDoChao(Vector3 pb, Quaternion rb)
        {
            var baseS = pb - rb * Vector3.up * board.AlturaOrigem; float sobe = 0f;
            foreach (var pr in board.PosRodas) sobe = Mathf.Max(sobe, AbaixoDoChao(baseS + rb * pr));
            float meioE = board.EntreEixos * 0.5f; var cr = board.CentroRodas;
            for (int lx = -1; lx <= 1; lx++)
            for (int k = -4; k <= 4; k++)
            {
                float z = cr.z + k * (meioE + 0.2f) / 4f, ponta = Mathf.Max(0f, Mathf.Abs(z - cr.z) - meioE - 0.05f) * 0.364f;
                sobe = Mathf.Max(sobe, AbaixoDoChao(baseS + rb * new Vector3(lx * 0.08f, 0.03f + ponta, z)));                  // baixo do shape
                sobe = Mathf.Max(sobe, AbaixoDoChao(baseS + rb * new Vector3(lx * 0.08f, Mathf.Min(board.AlturaShape, LIXA_PLANA + ponta), z)));   // lixa
            }
            return sobe > 0.0005f ? Mathf.Min(sobe, 0.3f) + 0.0005f : 0f;
        }

        /// <summary>02/12/2026 (item 12): quanto (m) o ponto w está abaixo da superfície de chão logo acima dele (até 30 cm); 0 = fora do chão.</summary>
        float AbaixoDoChao(Vector3 w)
        {
            float sobe = 0f;
            int m = Physics.RaycastNonAlloc(w + Vector3.up * 0.3f, Vector3.down, hitsAssentar, 0.3f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < m; i++)
            {
                var h = hitsAssentar[i]; if (h.collider == null || h.distance <= 0f || h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;
                sobe = Mathf.Max(sobe, h.point.y - w.y);
            }
            return sobe;
        }

        // ================================================================ PÉ NA LIXA (19/10/2026)
        // Eduardo: "o avatar tá flutuando no shape quando tá só andando". Medido na malha (teste_skate_pes.cs): na pose de andar o pé
        // ficava 9–13 mm acima da lixa e remando entrava até 4 mm. Ao montar, guarda a SOLA inteira de cada pé (malha do avatar, presa
        // aos ossos do pé/dedos) e, a cada quadro, o RELEVO de cima do shape (malha assada com a curva, grade de 5 mm); andando no chão (andar, remar,
        // frear, curva), logo depois da pose do quadro o pé apoiado vai a 1 mm da lixa: o quadril sobe/desce o
        // necessário (até ±3 cm).
        const float PE_SOBE_MAX = 0.06f;   // P01 23/11: o pé sai de dentro do shape no mesmo quadro (até 6 cm)
        const float PE_FOLGA = 0.001f, PE_AJUSTE_MAX = 0.03f, PE_PERTO = 0.03f, LIXA_PASSO = 0.005f, LIXA_X = 0.13f;
        // sola de cada pé = índices de vértices da malha do avatar (renderer, vértice); a cada quadro a malha é assada e os pontos
        // lidos de verdade (a pele do pé se deforma entre os ossos do pé e dos dedos — preso a um osso só errava ~3 mm na curva)
        readonly System.Collections.Generic.List<(int r, int i)>[] sola = { new System.Collections.Generic.List<(int, int)>(), new System.Collections.Generic.List<(int, int)>() };
        readonly System.Collections.Generic.List<SkinnedMeshRenderer> corpoSola = new System.Collections.Generic.List<SkinnedMeshRenderer>();
        readonly System.Collections.Generic.List<Vector3>[] solaMundo = { new System.Collections.Generic.List<Vector3>(), new System.Collections.Generic.List<Vector3>() };
        Mesh[] malhaCorpo;
        float ajustePe, lixaZ0; int preparar, lixaNx, lixaNz; float[] lixa;   // relevo de cima do shape (côncavo e pontas), em grade de 5 mm
        /// <summary>Última folga medida sola × lixa (m) do pé apoiado; NaN = nenhum pé sobre o shape.</summary>
        public float FolgaPe { get; private set; } = float.NaN;
        /// <summary>Folga de cada pé (0 esq., 1 dir.) no fim do ajuste deste quadro (m; +∞ = fora do shape) — para os testes.</summary>
        public readonly float[] FolgaPes = { float.NaN, float.NaN };
        /// <summary>Quadro (Time.frameCount) em que o ajuste do pé rodou por último — para os testes.</summary>
        public int QuadroAjuste { get; private set; } = -1;

        Transform OssoJogador(string n) { foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == n) return t; return null; }

        /// <summary>Ponto do mundo no espaço do skate (x lado, y cima, z frente; metros).</summary>
        Vector3 NoSkate(Vector3 mundo) { var bt = board.transform; var r = mundo - bt.position; return new Vector3(Vector3.Dot(r, bt.right), Vector3.Dot(r, bt.up), Vector3.Dot(r, bt.forward)); }

        Mesh malhaLixa; readonly System.Collections.Generic.List<Vector3> vsLixa = new System.Collections.Generic.List<Vector3>();
        readonly System.Collections.Generic.List<int> triLixa = new System.Collections.Generic.List<int>(); Vector3[] locLixa;
        /// <summary>Relevo de cima do shape NESTE quadro: a malha do Skating_Board assada (já com a inclinação da curva), rasterizada
        /// em grade de 5 mm no espaço do skate (x lado, z frente; guarda o y mais alto de cada nó).</summary>
        void MontarLixa()
        {
            var sr = board != null ? board.GetComponentInChildren<SkinnedMeshRenderer>() : null; if (sr == null) { lixa = null; return; }
            if (malhaLixa == null) malhaLixa = new Mesh();
            sr.BakeMesh(malhaLixa, false); malhaLixa.GetVertices(vsLixa); var M = Matrix4x4.TRS(sr.transform.position, sr.transform.rotation, Vector3.one);
            if (locLixa == null || locLixa.Length < vsLixa.Count) locLixa = new Vector3[vsLixa.Count];
            float z0 = 9f, z1 = -9f;
            for (int k = 0; k < vsLixa.Count; k++) { locLixa[k] = NoSkate(M.MultiplyPoint3x4(vsLixa[k])); z0 = Mathf.Min(z0, locLixa[k].z); z1 = Mathf.Max(z1, locLixa[k].z); }
            lixaZ0 = z0; lixaNx = Mathf.RoundToInt(2f * LIXA_X / LIXA_PASSO) + 1; lixaNz = Mathf.CeilToInt((z1 - z0) / LIXA_PASSO) + 1;
            if (lixa == null || lixa.Length != lixaNx * lixaNz) lixa = new float[lixaNx * lixaNz];
            for (int k = 0; k < lixa.Length; k++) lixa[k] = float.NaN;
            var loc = locLixa;
            for (int sm = 0; sm < malhaLixa.subMeshCount; sm++)
            {
                malhaLixa.GetTriangles(triLixa, sm); var tri = triLixa;
                for (int t = 0; t < tri.Count; t += 3)
                {
                    Vector3 A = loc[tri[t]], B = loc[tri[t + 1]], C = loc[tri[t + 2]];
                    float den = (B.z - C.z) * (A.x - C.x) + (C.x - B.x) * (A.z - C.z); if (Mathf.Abs(den) < 1e-10f) continue;
                    int x0 = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(A.x, Mathf.Min(B.x, C.x)) + LIXA_X) / LIXA_PASSO)), x1 = Mathf.Min(lixaNx - 1, Mathf.FloorToInt((Mathf.Max(A.x, Mathf.Max(B.x, C.x)) + LIXA_X) / LIXA_PASSO));
                    int q0 = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(A.z, Mathf.Min(B.z, C.z)) - z0) / LIXA_PASSO)), q1 = Mathf.Min(lixaNz - 1, Mathf.FloorToInt((Mathf.Max(A.z, Mathf.Max(B.z, C.z)) - z0) / LIXA_PASSO));
                    for (int w = q0; w <= q1; w++) for (int u = x0; u <= x1; u++)
                    {
                        float x = -LIXA_X + u * LIXA_PASSO, z = z0 + w * LIXA_PASSO;
                        float l1 = ((B.z - C.z) * (x - C.x) + (C.x - B.x) * (z - C.z)) / den, l2 = ((C.z - A.z) * (x - C.x) + (A.x - C.x) * (z - C.z)) / den, l3 = 1f - l1 - l2;
                        if (l1 < -1e-4f || l2 < -1e-4f || l3 < -1e-4f) continue;
                        float y = l1 * A.y + l2 * B.y + l3 * C.y; int k = w * lixaNx + u;
                        if (float.IsNaN(lixa[k]) || y > lixa[k]) lixa[k] = y;
                    }
                }
            }
        }

        /// <summary>Altura de cima do shape no ponto (x, z) do skate: interpolada entre os 4 nós vizinhos da grade (na curva a lixa
        /// fica inclinada e o "mais alto dos 4" punha o pé até 2 mm acima); na borda, com nó faltando, interpolada só entre os que há; NaN fora.</summary>
        float AlturaLixa(float x, float z)
        {
            if (lixa == null) return float.NaN;
            float fx = (x + LIXA_X) / LIXA_PASSO, fz = (z - lixaZ0) / LIXA_PASSO; int ix = Mathf.FloorToInt(fx), iz = Mathf.FloorToInt(fz);
            // fora do shape (o nó mais perto não tem lixa): não conta — a parte do pé que passa da borda fica no ar, não apoia
            { int un = Mathf.RoundToInt(fx), wn = Mathf.RoundToInt(fz); if (un < 0 || wn < 0 || un >= lixaNx || wn >= lixaNz || float.IsNaN(lixa[wn * lixaNx + un])) return float.NaN; }
            float tx = fx - ix, tz = fz - iz, h = float.NaN, soma = 0f, peso = 0f;
            for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++)
            {
                int u = ix + a, w = iz + b; float v = u < 0 || w < 0 || u >= lixaNx || w >= lixaNz ? float.NaN : lixa[w * lixaNx + u];
                if (float.IsNaN(v)) continue;
                if (float.IsNaN(h) || v > h) h = v;
                float pw = (a == 0 ? 1f - tx : tx) * (b == 0 ? 1f - tz : tz); soma += v * pw; peso += pw;
            }
            return peso > 1e-6f ? soma / peso : h;                                                     // na borda: só os nós que existem (a lixa arredonda para baixo ali)
        }

        /// <summary>Monta o relevo de cima do shape e guarda a sola INTEIRA de cada pé (vértices da malha do avatar abaixo do tornozelo, presos ao osso do pé ou dos
        /// dedos): com o calcanhar levantado quem encosta é outra parte da sola.</summary>
        void PrepararSola()
        {
            sola[0].Clear(); sola[1].Clear(); lixa = null;
            if (board == null) return;
            var tmp = new Mesh(); var vs = new System.Collections.Generic.List<Vector3>();
            MontarLixa();
            // sola: vértices do avatar a até 16 cm do meio do pé (o mais perto dos dois) e até 8 cm acima do osso do pé
            corpoSola.Clear();
            var corpo = new System.Collections.Generic.List<SkinnedMeshRenderer>();
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.enabled && r.gameObject.activeInHierarchy && r.GetComponentInParent<Skateboard>() == null) corpo.Add(r);
            string[] lados = { "Left", "Right" };
            var meios = new Vector3[2]; var pes = new Transform[2];
            for (int k = 0; k < 2; k++) { pes[k] = OssoJogador(lados[k] + "Foot"); var dedo = OssoJogador(lados[k] + "ToeBase"); if (pes[k] != null && dedo != null) meios[k] = (pes[k].position + dedo.position) * 0.5f; else pes[k] = null; }
            var cima = board.transform.up;
            foreach (var r in corpo)
            {
                r.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
                int ir = -1;
                for (int vi = 0; vi < vs.Count; vi++)
                {
                    var p = M.MultiplyPoint3x4(vs[vi]);
                    // do pé mais perto (com os pés juntos a esfera de um pegava o outro); o pé inteiro até 8 cm acima do tornozelo: na curva o
                    // pé gira e quem fica embaixo é outra parte dele
                    int kk = -1; float melhor = 0.16f * 0.16f;
                    for (int k = 0; k < 2; k++) { if (pes[k] == null) continue; float d2 = (p - meios[k]).sqrMagnitude; if (d2 < melhor) { melhor = d2; kk = k; } }
                    if (kk < 0 || Vector3.Dot(p - pes[kk].position, cima) > 0.08f) continue;
                    if (ir < 0) { ir = corpoSola.Count; corpoSola.Add(r); }
                    sola[kk].Add((ir, vi));
                }
            }
            malhaCorpo = new Mesh[corpoSola.Count]; for (int k = 0; k < malhaCorpo.Length; k++) malhaCorpo[k] = new Mesh();
            Object.Destroy(tmp);
        }

        /// <summary>Assa as malhas do avatar que têm a sola e lê os pontos da sola de cada pé no mundo (pose deste quadro).</summary>
        void LerSola()
        {
            solaMundo[0].Clear(); solaMundo[1].Clear(); if (malhaCorpo == null) return;
            var porR = new System.Collections.Generic.List<Vector3>[corpoSola.Count]; var Ms = new Matrix4x4[corpoSola.Count];
            for (int r = 0; r < corpoSola.Count; r++)
            {
                if (corpoSola[r] == null) continue;
                corpoSola[r].BakeMesh(malhaCorpo[r], false); porR[r] = new System.Collections.Generic.List<Vector3>(); malhaCorpo[r].GetVertices(porR[r]);
                Ms[r] = Matrix4x4.TRS(corpoSola[r].transform.position, corpoSola[r].transform.rotation, Vector3.one);
            }
            for (int k = 0; k < 2; k++) foreach (var (r, i) in sola[k]) if (porR[r] != null && i < porR[r].Count) solaMundo[k].Add(Ms[r].MultiplyPoint3x4(porR[r][i]));
        }

        /// <summary>Folga (m) da sola de um pé (0 = esquerdo, 1 = direito, pontos lidos neste quadro) até o relevo do shape logo
        /// embaixo; +∞ fora do shape.</summary>
        /// <summary>P01 23/11: distância mínima (m) entre as linhas tornozelo → ponta dos dois pés (≈ a largura de um tênis + folga).</summary>
        public float pesDistMin = 0.12f;
        /// <summary>P01 V2: quantas vezes o AfastarPes abriu a perna (para o teste).</summary>
        public int PesAfastados;
        Transform[] ossoPonta;
        static Vector3 PontoMaisPerto(Vector3 a, Vector3 b, Vector3 p) { var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); return a + ab * t; }
        /// <summary>P01 23–24/11 (LEI: nenhum membro entra no corpo; solução definitiva por ordem do Eduardo em 24/11 — a remada não
        /// será refeita no Blender): na remada, se os pés ficam a menos de pesDistMin, a perna do pé que está FORA do shape (o que
        /// empurra) abre pela coxa só o que falta (abdução de no máx. 8°, de poucos graus na prática). O tornozelo não é tocado (o pé
        /// gira junto com a perna, sem torção), e o pé que está no shape não se mexe (sola × lixa continua ≤ 1 mm).</summary>
        void AfastarPes()
        {
            if (ossoPerna == null || ossoPerna[0] == null || ossoPerna[3] == null) return;
            if (ossoPonta == null) ossoPonta = new[] { OssoJogador("LeftToeBase"), OssoJogador("RightToeBase") };
            if (ossoPonta[0] == null || ossoPonta[1] == null) return;
            // o pé que mexe é o que NÃO apoia: fora do shape, ou (os dois sobre o shape) o mais alto acima da lixa
            float f0 = float.IsNaN(FolgaPes[0]) ? float.PositiveInfinity : FolgaPes[0], f1 = float.IsNaN(FolgaPes[1]) ? float.PositiveInfinity : FolgaPes[1];
            int fora = f0 > f1 + 0.01f ? 0 : f1 > f0 + 0.01f ? 1 : -1;
            bool ambos = fora < 0;   // P01 V3: os dois no shape também se tocavam (linhas a 88–92 mm; pele a ~105 mm): afasta os dois, metade cada
            for (int it = 0; it < 3; it++)
            {
                Vector3 La = ossoPerna[2].position, Lb = ossoPonta[0].position + (ossoPonta[0].position - ossoPerna[2].position).normalized * 0.06f;
                Vector3 Ra = ossoPerna[5].position, Rb = ossoPonta[1].position + (ossoPonta[1].position - ossoPerna[5].position).normalized * 0.06f;
                // menor distância entre os dois segmentos (amostrada)
                float d = float.MaxValue; Vector3 pL = La, pR = Ra;
                for (int k = 0; k <= 8; k++) { var a = Vector3.Lerp(La, Lb, k / 8f); var b = PontoMaisPerto(Ra, Rb, a); float dd = (a - b).magnitude; if (dd < d) { d = dd; pL = a; pR = b; } }
                // P01 V4: cada pé contra a CANELA da outra perna (joelho→tornozelo); se for a mais perto, abre só a perna daquele pé
                int peCanela = -1; Vector3 pPe = La, pCan = Ra;
                for (int sP = 0; sP < 2; sP++)
                {
                    Vector3 Fa = sP == 0 ? La : Ra, Fb = sP == 0 ? Lb : Rb, J = ossoPerna[(1 - sP) * 3 + 1].position, T = ossoPerna[(1 - sP) * 3 + 2].position;
                    for (int k = 0; k <= 8; k++) { var a = Vector3.Lerp(Fa, Fb, k / 8f); var b = PontoMaisPerto(J, T, a); float dd = (a - b).magnitude; if (dd < d) { d = dd; peCanela = sP; pPe = a; pCan = b; } }
                }
                if (d >= pesDistMin) return;
                bool doisLados = ambos && peCanela < 0;
                for (int q = 0; q < (doisLados ? 2 : 1); q++)
                {
                    int lado = peCanela >= 0 ? peCanela : ambos ? q : fora;
                    var coxa = ossoPerna[lado * 3]; var peFora = peCanela >= 0 ? pPe : lado == 0 ? pL : pR; var peOutro = peCanela >= 0 ? pCan : lado == 0 ? pR : pL;
                    var sai = peFora - peOutro; sai -= board.transform.up * Vector3.Dot(sai, board.transform.up);   // para o lado, no plano do shape
                    if (sai.sqrMagnitude < 1e-8f) sai = (lado == 0 ? -1f : 1f) * board.transform.right;
                    var quadrilPe = peFora - coxa.position; float L = Mathf.Max(0.3f, quadrilPe.magnitude);
                    var eixo = Vector3.Cross(quadrilPe, sai.normalized); if (eixo.sqrMagnitude < 1e-8f) return;
                    float ang = Mathf.Min(10f, (pesDistMin - d + 0.002f) * (doisLados ? 0.5f : 1f) / L * Mathf.Rad2Deg);
                    coxa.rotation = Quaternion.AngleAxis(ang, eixo.normalized) * coxa.rotation; PesAfastados++;
                }
            }
        }

        float FolgaDoPe(int k)
        {
            float m = float.PositiveInfinity;
            foreach (var w in solaMundo[k])
            {
                var q = NoSkate(w); float h = AlturaLixa(q.x, q.z); if (float.IsNaN(h)) continue;
                if (q.y - h < m) { m = q.y - h; PontoPe[k] = w; }
            }
            return m;
        }
        /// <summary>Ponto da sola de cada pé que ficou mais perto da lixa no último ajuste (mundo) — para os testes.</summary>
        public readonly Vector3[] PontoPe = new Vector3[2];
        /// <summary>Ossos da perna (coxa, canela, pé) de cada lado, para os testes conferirem se algo mexeu depois do ajuste.</summary>
        public Vector3[] OssosDepoisDoAjuste = new Vector3[6];

        /// <summary>Move os pontos lidos da sola (o corpo/a perna se mexeu depois da leitura).</summary>
        void MoverSola(int k, Vector3 d) { var l = solaMundo[k]; for (int i = 0; i < l.Count; i++) l[i] += d; }

        /// <summary>Menor folga (m) entre a sola dos pés que estão sobre o shape e o relevo de cima do shape logo embaixo.</summary>
        public float MedirFolgaPe()
        {
            if (lixa == null || board == null) return float.NaN;
            float menor = float.PositiveInfinity;
            for (int k = 0; k < 2; k++) { float m = FolgaDoPe(k); if (m < PE_PERTO) menor = Mathf.Min(menor, m); }   // pé apoiado (o que rema fica fora)
            return float.IsPositiveInfinity(menor) ? float.NaN : menor;
        }

        /// <summary>Desce um pé até a lixa mexendo coxa e canela (IK de 2 ossos no plano do joelho; o pé mantém a rotação). Só para
        /// pé a menos de 5 cm andando/na curva, ou de 2 cm remando (peso cheio até 8 mm, some até 2 cm): o pé que rema continua como no clipe.</summary>
        void EncostarPe(int k)
        {
            if (lixa == null) return;
            // andando/curva (sem remar) os dois pés ficam SEMPRE no shape: desce até 5 cm; remando, o pé que empurra sai e volta → só
            // até 2 cm (some aos poucos de 8 mm a 2 cm)
            bool remando = anim == Anim.RemarEntra || anim == Anim.Remar || anim == Anim.RemarSai;
            float lim = remando ? 0.02f : 0.05f;
            float g = FolgaDoPe(k); if (float.IsInfinity(g) || g <= PE_FOLGA + 0.0003f || g >= lim) return;
            float w = remando ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.008f, 0.02f, g)) : 1f;
            var coxa = ossoPerna[k * 3]; var canela = ossoPerna[k * 3 + 1]; var pe = ossoPerna[k * 3 + 2];
            if (coxa == null || canela == null || pe == null) return;
            Vector3 H = coxa.position, K = canela.position, A = pe.position, T = A - board.transform.up * ((g - PE_FOLGA) * w);
            float a = (K - H).magnitude, b = (A - K).magnitude, c = Mathf.Clamp((T - H).magnitude, Mathf.Abs(a - b) + 1e-4f, a + b - 1e-4f);
            var dHT = (T - H).normalized; var pol = (K - H) - dHT * Vector3.Dot(K - H, dHT); if (pol.sqrMagnitude < 1e-10f) return; pol.Normalize();
            float cosA = Mathf.Clamp((a * a + c * c - b * b) / (2f * a * c), -1f, 1f);
            var K2 = H + dHT * (a * cosA) + pol * (a * Mathf.Sqrt(1f - cosA * cosA));
            var rotPe = pe.rotation; var antes = pe.position;
            coxa.rotation = Quaternion.FromToRotation(K - H, K2 - H) * coxa.rotation;
            canela.rotation = Quaternion.FromToRotation(pe.position - canela.position, T - canela.position) * canela.rotation;
            pe.rotation = rotPe; MoverSola(k, pe.position - antes);                               // o pé desceu inteiro (mesma rotação)
        }
        Transform[] ossoPerna;

        /// <summary>Chamado pela PoseCalculadaGenies logo depois de posar os ossos neste quadro: andando no chão, o pé apoiado vai
        /// a 1 mm da lixa (o quadril sobe/desce o que falta, até ±3 cm; os filhos vão junto). Sem atraso e sem tranco: é a
        /// medida do próprio quadro.</summary>
        public void AjustarDepoisDaPose(Transform quadril)
        {
            FolgaPe = float.NaN; ajustePe = 0f; FolgaPes[0] = FolgaPes[1] = float.NaN; QuadroAjuste = Time.frameCount;
            if (!Ativo || preparar > 0 || quadril == null) return;
            bool noChaoAndando = !noAr && !grindando && (anim == Anim.Andar || anim == Anim.RemarEntra || anim == Anim.Remar || anim == Anim.RemarSai || anim == Anim.Frear || anim == Anim.FrearVolta);
            if (!noChaoAndando) return;
            MontarLixa();                                                                          // relevo do shape deste quadro (com a curva)
            LerSola();                                                                             // sola deste quadro (malha de verdade)
            float f = MedirFolgaPe(); if (float.IsNaN(f)) return;
            // P01 23/11: para baixo no máx. 3 cm por quadro (sem tranco); para CIMA o que for preciso até 6 cm: o pé nunca fica dentro do
            // shape (no 1º quadro da rampa de transição ficava até 40 mm dentro e o limite de 3 cm deixava 10 mm)
            ajustePe = Mathf.Clamp(PE_FOLGA - f, -PE_AJUSTE_MAX, Mathf.Max(PE_AJUSTE_MAX, Mathf.Min(PE_FOLGA - f, PE_SOBE_MAX)));
            quadril.position += board.transform.up * ajustePe; MoverSola(0, board.transform.up * ajustePe); MoverSola(1, board.transform.up * ajustePe);
            FolgaPe = f + ajustePe;
            // o outro pé (a pose de andar não deixa os dois na mesma altura): desce até a lixa pela perna, se estiver a < 2 cm
            if (ossoPerna == null) ossoPerna = new[] { OssoJogador("LeftUpLeg"), OssoJogador("LeftLeg"), OssoJogador("LeftFoot"), OssoJogador("RightUpLeg"), OssoJogador("RightLeg"), OssoJogador("RightFoot") };
            EncostarPe(0); EncostarPe(1);
            // a pele do calcanhar/tornozelo gira junto com a canela: relê a malha de verdade e acerta o que faltou (2ª passada)
            LerSola(); EncostarPe(0); EncostarPe(1);
            LerSola(); FolgaPes[0] = FolgaDoPe(0); FolgaPes[1] = FolgaDoPe(1);
            // 26/11/2026: AfastarPes() tirado — a remada aprovada (v2) já separa os pés no clipe (folga 18,7–22,1 mm)
            for (int i = 0; i < 6; i++) if (ossoPerna[i] != null) OssosDepoisDoAjuste[i] = ossoPerna[i].position;
        }

        // ================================================================ GRIND (17/10/2026)
        // Trilhos = gatilhos finos "Grind_*" da cena (13 por pista de skate + Grind_Cidade: corrimãos/grades das pontes da Laje Nova
        // e corrimãos de escada sem parede ao lado). Física do Skater XL: atrito 0,25 no ferro (boardGrindPhysicsMaterial) e a
        // gravidade ao longo do trilho (corrimão de escada acelera descendo). Espaço sai com um ollie; no fim do trilho cai.
        // 19/10: cada trilho leva o perfil de cima do ferro medido na MALHA visível (tools/ue/rs/perfis_grind.cs →
        // Resources/perfis_grind.json: alturas em relação à linha, de −8 a +8 cm para o lado, a cada 2,5 mm; −9 = nada sólido)
        struct Trilho { public Vector3 a, b; public float[] perfil; public bool conferido; }
        /// <summary>22/11/2026 (T33): alguns gatilhos Grind_Cidade (rodas_grind_cidade.cs, 17/10) ficaram na barra do MEIO do corrimão
        /// de escada (a de cima vinha soldada nos postes e não era achada): o skate deslizava 45 cm abaixo do corrimão, no meio da
        /// grade (Entrada_Escadaria_1_corrimao_a: topo 450 mm acima da linha). Na 1ª vez que o jogador chega perto de um trilho
        /// (o setor dele está carregado), um raio de cima acha o topo sólido da barra fina logo acima da linha; se estiver de 5 a 60 cm
        /// acima, a linha sobe até lá (o perfil do topo continua o mesmo). Não mexe na cena.</summary>
        void ConferirTrilhos(Vector3 perto, float raio)
        {
            var lista = Trilhos();
            for (int i = 0; i < lista.Count; i++)
            {
                var t = lista[i]; if (t.conferido) continue;
                var ab = t.b - t.a; float len = ab.magnitude; if (len < 0.3f) continue; var d = ab / len;
                var q = t.a + d * Mathf.Clamp(Vector3.Dot(perto - t.a, d), 0f, len); var hq = perto - q; hq.y = 0f; if (hq.magnitude > raio) continue;
                var lat = Vector3.Cross(Vector3.up, d); lat = lat.sqrMagnitude > 1e-6f ? lat.normalized : Vector3.right;
                float soma = 0f; int n = 0, achou = 0;
                for (int k = 1; k <= 3; k++)
                {
                    var p = t.a + d * (len * k / 4f); float melhor = float.NaN; achou++;
                    foreach (var w in new[] { 0f, -0.02f, 0.02f })
                        if (Physics.Raycast(p + lat * w + Vector3.up * 0.65f, Vector3.down, out var h, 0.65f + 0.1f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore))
                        {
                            var bs = h.collider.bounds.size; if (Mathf.Min(bs.x, bs.z) > 0.25f && bs.y < 0.3f) continue;   // laje/teto largo, não barra
                            float dy = h.point.y - p.y; if (float.IsNaN(melhor) || dy > melhor) melhor = dy;
                        }
                    if (!float.IsNaN(melhor)) { soma += melhor; n++; }
                }
                if (n == 0) continue;                                                                  // setor ainda sem colisor: confere depois
                t.conferido = true; float sobe = soma / n;
                if (n == 3 && sobe > 0.05f && sobe < 0.6f) { t.a += Vector3.up * sobe; t.b += Vector3.up * sobe; TrilhosCorrigidos++; }
                lista[i] = t;
            }
        }
        /// <summary>Quantos trilhos subiram para o topo de verdade do corrimão (ConferirTrilhos) desde a carga da cena.</summary>
        public static int TrilhosCorrigidos;
        [System.Serializable] class PerfilJ { public string nome; public int ok; public float[] alturas; }
        [System.Serializable] class PerfisJ { public PerfilJ[] trilhos; }
        [System.Serializable] class ExtraJ { public string nome; public int ok; public float[] a, b, alturas; }
        [System.Serializable] class ExtrasJ { public ExtraJ[] trilhos; }
        static System.Collections.Generic.List<Trilho> trilhos; static int cenaTrilhos; static float tTrilhos;
        static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
        static System.Collections.Generic.List<Trilho> Trilhos()
        {
            // 22/11 (T33): a lista era montada uma vez só e valia para sempre; se a 1ª busca acontecia antes da cidade carregar (ou
            // numa carga anterior da cena) ela ficava vazia/velha e nenhum corrimão encaixava → refaz quando a cena principal muda
            int cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if (trilhos != null && cena == cenaTrilhos && (trilhos.Count > 0 || Time.time - tTrilhos < 2f)) return trilhos;
            cenaTrilhos = cena; tTrilhos = Time.time; TrilhosCorrigidos = 0;
            trilhos = new System.Collections.Generic.List<Trilho>();
            var perfis = new System.Collections.Generic.Dictionary<string, float[]>();
            var ta = Resources.Load<TextAsset>("perfis_grind");
            if (ta != null)
                foreach (var p in JsonUtility.FromJson<PerfisJ>(ta.text).trilhos)
                {
                    if (p.ok == 0 || p.alturas == null) continue;
                    for (int i = 0; i < p.alturas.Length; i++) if (p.alturas[i] < -1f) p.alturas[i] = float.NaN;
                    perfis[p.nome] = p.alturas;
                }
            // 22/11/2026 (T33): trilhos sem gatilho na cena — a pista da Praça (Bairro_Praca/Pista_skate, a do vídeo do Eduardo) nunca
            // teve Grind_*; as bordas do topo de cada peça e o perfil foram medidos na malha (tools/ue/rs/t33_praca_trilhos.cs)
            var tx = Resources.Load<TextAsset>("trilhos_extra");
            if (tx != null)
                foreach (var e in JsonUtility.FromJson<ExtrasJ>(tx.text).trilhos)
                {
                    if (e.ok == 0 || e.a == null || e.b == null || e.a.Length != 3 || e.b.Length != 3) continue;
                    float[] pf = null;
                    if (e.alturas != null && e.alturas.Length == 65) { pf = e.alturas; for (int i = 0; i < pf.Length; i++) if (pf[i] < -1f) pf[i] = float.NaN; }
                    trilhos.Add(new Trilho { a = new Vector3(e.a[0], e.a[1], e.a[2]), b = new Vector3(e.b[0], e.b[1], e.b[2]), perfil = pf, conferido = true });
                }
            foreach (var bc in FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
            {
                if (!bc.isTrigger || !bc.name.StartsWith("Grind_")) continue;
                var t = bc.transform; var c = t.TransformPoint(bc.center); var meio = t.forward * (bc.size.z * t.lossyScale.z * 0.5f);
                perfis.TryGetValue(Caminho(t), out var pf);
                trilhos.Add(new Trilho { a = c - meio, b = c + meio, perfil = pf });
            }
            return trilhos;
        }

        /// <summary>Como o shape apoia no trilho em cada manobra: onde (meio, truck de trás/da frente, tail), giro do shape em
        /// relação ao trilho (graus) e se o shape vai de ponta-cabeça (darkslide).</summary>
        static void ApoioDoGrind(string id, out string onde, out float giro, out bool deCabeca)
        {
            deCabeca = false;
            switch (id)
            {
                case "boardslide": case "kickflip_boardslide": onde = "meio"; giro = 90f; break;
                case "lipslide": onde = "meio"; giro = -90f; break;
                case "darkslide": onde = "meio"; giro = 90f; deCabeca = true; break;
                case "tailslide": onde = "tail"; giro = 75f; break;
                case "grind_5_0": onde = "tras"; giro = 0f; break;
                case "smith": onde = "tras"; giro = -15f; break;
                case "feeble": onde = "tras"; giro = 20f; break;
                case "nosegrind": onde = "frente"; giro = 0f; break;
                case "crooked": onde = "frente"; giro = 18f; break;
                default: onde = "trucks"; giro = 0f; break;                                   // 50-50
            }
        }
        static string ClipeDoGrind(string id) => id == "kickflip_boardslide" || (id == "darkslide" && Resources.Load<TextAsset>("skate_mn_darkslide") == null) ? "boardslide" : id;

        bool TentarGrind(Vector3 pChao, float alcance = GRIND_ALCANCE, float sobe = GRIND_SOBE)
        {
            ConferirTrilhos(pChao, 3f);
            float melhor = alcance; int achou = -1; float sAchou = 0f; var lista = Trilhos();
            for (int i = 0; i < lista.Count; i++)
            {
                var t = lista[i]; var ab = t.b - t.a; float len = ab.magnitude; if (len < 0.3f) continue;
                if (armadoBasico && Mathf.Abs(ab.y) > len * GRIND_BASICO_INCL_SEN) continue;   // 22/11 (T33): básico só em corrimão quase plano
                var d = ab / len; float s = Mathf.Clamp(Vector3.Dot(pChao - t.a, d), 0.15f, len - 0.15f); var p = t.a + d * s;
                float dy = pChao.y - p.y; if (dy < -sobe || dy > GRIND_DESCE) continue;
                float dh = new Vector2(pChao.x - p.x, pChao.z - p.z).magnitude;
                if (dh < melhor) { melhor = dh; achou = i; sAchou = s; }
            }
            if (achou < 0) return false;
            var tr = lista[achou]; gA = tr.a; gB = tr.b; gS = sAchou; perfil = tr.perfil;
            var dir = (gB - gA).normalized; var vel = Tri.Frente(yaw) * v + Vector3.up * vy; var velAntes = vel;
            gV = Vector3.Dot(vel, dir);
            if (Mathf.Abs(gV) < GRIND_VEL_MIN) gV = (Mathf.Abs(gV) > 0.01f ? Mathf.Sign(gV) : (Vector3.Dot(Tri.Frente(yaw), dir) >= 0f ? 1f : -1f)) * GRIND_VEL_MIN;
            gId = grindArmado; grindArmado = null;
            if (armadoBasico)
            {
                // 22/11 (T33): grind básico — 50-50 chegando quase na linha do corrimão, boardslide chegando atravessado; a velocidade
                // da chegada segue ao longo do corrimão (grindBasicoVelRetem), no sentido em que o skate ia
                armadoBasico = false; var fh = Tri.Frente(yaw) * Mathf.Sign(v == 0f ? 1f : v); var dh = dir; dh.y = 0f; dh.Normalize();
                gId = Mathf.Abs(Vector3.Dot(fh, dh)) >= Mathf.Cos(grindBasico5050Graus * Mathf.Deg2Rad) ? "grind_50_50" : "boardslide";
                float vh = Mathf.Abs(v) * grindBasicoVelRetem; if (Mathf.Abs(gV) < vh) gV = (Vector3.Dot(fh, dh) >= 0f ? 1f : -1f) * vh;
                if (Mathf.Abs(gV) < GRIND_BASICO_VEL_MIN) gV = Mathf.Sign(gV) * GRIND_BASICO_VEL_MIN;
            }
            cGrind = Manobra(ClipeDoGrind(gId)) ?? cAndar;                       // sem clipe próprio: corpo do andar aprovado
            if (cGrind == null) return false;
            ApoioDoGrind(gId, out _, out float giro, out _);
            var anda = dir * Mathf.Sign(gV); anda.y = 0f;
            if (cGrind.assado) { var td = cGrind.trilhoDir; td.y = 0f; yaw = Tri.YawDe(anda.normalized) - Tri.YawDe(td.normalized); }   // corpo virado em relação ao corrimão igual ao Blender
            else yaw = Tri.YawDe(anda.normalized) + giro * Mathf.Deg2Rad;
            gEncaixe = transform.position - (gA + dir * gS + Vector3.up * board.AlturaShape); tEncaixe = 0f; gLat = 0f;   // sai daqui e encaixa em 0,1 s
            { var lt = LadoTrilho(); var fh0 = velAntes; fh0.y = 0f; float a = Vector3.Dot(fh0, lt);   // 22/11 (T33): para onde ia de lado ao encaixar
              gLadoSaida = Mathf.Abs(a) > 0.3f ? Mathf.Sign(a) : (Vector3.Dot(transform.position - (gA + dir * gS), lt) >= 0f ? 1f : -1f); }
            grindando = true; noAr = false; vy = 0f; fakie = false; decolou = false; giroVis = 0f;
            Trocar(Anim.Grind);
            return true;
        }

        /// <summary>Mira do grind (19/10): no ar com o grind armado, prevê onde o skate desce até 20 cm abaixo do topo do trilho
        /// (ou o pico, se não chega lá) e, se um trilho passa a até 70 cm desse ponto, devolve a velocidade de lado (≤ 2 m/s, só perpendicular
        /// ao trilho) que leva o skate para cima dele nesse tempo. Não muda a velocidade ao longo do trilho nem a altura.</summary>
        Vector3 AjudaGrind(float g)
        {
            var p0 = transform.position - Vector3.up * board.AlturaShape; var hv = Tri.Frente(yaw) * v; hv.y = 0f;
            ConferirTrilhos(p0, 4f);
            float melhor = AJUDA_ALCANCE; Vector3 vel = Vector3.zero; var lista = Trilhos();
            foreach (var t in lista)
            {
                var ab = t.b - t.a; float len = ab.magnitude; if (len < 0.3f) continue; var d = ab / len;
                if (armadoBasico && Mathf.Abs(d.y) > GRIND_BASICO_INCL_SEN) continue;
                var q0 = t.a + d * Mathf.Clamp(Vector3.Dot(p0 - t.a, d), 0f, len);
                float h = p0.y - (q0.y - AJUDA_ALVO), disc = vy * vy + 2f * g * h;                         // mira 20 cm abaixo do topo (ainda encaixa)
                float tt = disc >= 0f ? (vy + Mathf.Sqrt(disc)) / g : vy / g;                                  // desce até lá / pico
                if (tt < 0.04f || tt > 1.2f) continue;
                var pred = p0 + hv * tt; float su = Vector3.Dot(pred - t.a, d), sc = Mathf.Clamp(su, 0.15f, len - 0.15f);
                if (Mathf.Abs(su - sc) > 0.3f) continue;                                               // passa antes/depois do trilho
                var rp = t.a + d * sc; float yAt = p0.y + vy * tt - 0.5f * g * tt * tt;
                if (yAt - rp.y < -GRIND_SOBE || yAt - rp.y > GRIND_DESCE) continue;
                var off = rp - pred; off.y = 0f; var dh = d; dh.y = 0f;
                if (dh.sqrMagnitude > 1e-6f) { dh.Normalize(); off -= dh * Vector3.Dot(off, dh); }      // só de lado
                float m = off.magnitude; if (m >= melhor) continue;
                melhor = m; vel = Vector3.ClampMagnitude(off / tt, AJUDA_VEL);
            }
            return vel;
        }

        void AtualizarGrind(float dt, float g, bool ollie)
        {
            var ab = gB - gA; float len = ab.magnitude; var dir = ab / len;
            gV += -g * dir.y * dt;                                                                 // gravidade ao longo do trilho
            gV = Mathf.MoveTowards(gV, 0f, GRIND_ATRITO * dt);                                    // atrito do ferro
            gS += gV * dt;
            bool fim = gS < 0f || gS > len || Mathf.Abs(gV) < 0.3f;
            var p = gA + dir * Mathf.Clamp(gS, 0f, len);
            tEncaixe += dt; float falta = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tEncaixe / GRIND_ENCAIXE));
            MoverJogador(p + Vector3.up * board.AlturaShape + gEncaixe * falta);
            if (fim || ollie)
            {
                // 22/11 (T33): parou no MEIO do corrimão (sem velocidade, sem pulo) → desce para o lado (o lado para onde vinha ao
                // encaixar), com um pulinho que tira o skate de cima do ferro. Antes saía com velocidade zero em cima do corrimão e a
                // cápsula ficava apoiada nele: o jogador ficava "em pé" sobre o ferro (prova da T33, boardslide a 75°).
                bool noMeio = !ollie && gS > 0f && gS < len;
                var sai = dir * gV; float vySai = ollie ? Mathf.Sqrt(2f * g * 0.25f) : 0f;
                if (noMeio) { sai += LadoTrilho() * (gLadoSaida * GRIND_SAI_LADO); vySai = Mathf.Sqrt(2f * g * GRIND_SAI_PULO); }
                SairGrind(sai, vySai); dtAnim = dt; Colocar(); return;
            }
            dtAnim = dt; Colocar();
        }

        /// <summary>22/11 (T33): lado (±1, em LadoTrilho) para onde o skate desce se parar no meio do corrimão; velocidade de lado (m/s)
        /// e altura do pulinho (m) dessa descida.</summary>
        float gLadoSaida = 1f; const float GRIND_SAI_LADO = 1.4f, GRIND_SAI_PULO = 0.12f;
        void SairGrind(Vector3 vel, float vy0)
        {
            grindando = false; rotBoardSaida = board.transform.rotation; tSaidaGrind = 0f;
            var h = vel; h.y = 0f; if (h.sqrMagnitude < 1e-4f) h = Tri.Frente(yaw);
            yaw = Tri.YawDe(h.normalized); v = h.magnitude; vy = vy0 + Mathf.Min(0f, vel.y);
            noAr = true; tAr = 0f; normalSolo = Vector3.up; rotSolo = Tri.Rot(yaw);
            MoverJogador(transform.position + Vector3.up * 0.04f);
            Trocar(Anim.Andar);
        }

        /// <summary>Lado do trilho (horizontal, à direita de quem anda a→b).</summary>
        Vector3 LadoTrilho() { var d = (gB - gA).normalized; var l = Vector3.Cross(Vector3.up, d); return l.sqrMagnitude > 1e-6f ? l.normalized : Vector3.right; }

        // vértices do skate montado perto do trilho, já no espaço do trilho: lado (w) e altura acima da linha (y), e de que peça são
        readonly System.Collections.Generic.List<Vector3> malhaVs = new System.Collections.Generic.List<Vector3>();
        readonly System.Collections.Generic.List<Vector2> malhaWy = new System.Collections.Generic.List<Vector2>();
        readonly System.Collections.Generic.List<string> malhaDono = new System.Collections.Generic.List<string>();
        const float LAT_MAX = 0.05f, LAT_VEL = 0.4f;
        float gLat;
        /// <summary>Peça do skate (nome do objeto) que encostou no trilho no último quadro do grind.</summary>
        public string ContatoPeca { get; private set; } = "";

        /// <summary>Junta a malha do skate montado (shape com os ossos do quadro, trucks, rodas) a até 13 cm de lado do trilho.</summary>
        int JuntarMalha()
        {
            malhaWy.Clear(); malhaDono.Clear(); if (board == null) return 0;
            var dir = (gB - gA).normalized; var lat = LadoTrilho(); float lim = PERFIL_MEIO + LAT_MAX;
            if (malhaTmp == null) malhaTmp = new Mesh();
            foreach (var r in board.GetComponentsInChildren<Renderer>())
            {
                Matrix4x4 M;
                if (r is SkinnedMeshRenderer sr) { sr.BakeMesh(malhaTmp, false); M = Matrix4x4.TRS(sr.transform.position, sr.transform.rotation, Vector3.one); malhaTmp.GetVertices(malhaVs); }   // o BakeMesh já sai na escala do mundo (modelo 2,2×): só posição e giro
                else if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null && mf.sharedMesh.isReadable) { M = r.transform.localToWorldMatrix; mf.sharedMesh.GetVertices(malhaVs); }
                else continue;
                foreach (var v0 in malhaVs)
                {
                    var v = M.MultiplyPoint3x4(v0); var pt = gA + dir * Vector3.Dot(v - gA, dir);
                    float w = Vector3.Dot(v - pt, lat); if (w < -lim || w > lim) continue;
                    malhaWy.Add(new Vector2(w, v.y - pt.y)); malhaDono.Add(r.name);
                }
            }
            return malhaWy.Count;
        }

        /// <summary>Menor folga vertical (m) da malha juntada, com o skate deslocado u de lado, até o perfil do trilho; −1 = peça.</summary>
        float Folga(float u, out int peca)
        {
            float menor = float.PositiveInfinity; peca = -1;
            for (int k = 0; k < malhaWy.Count; k++)
            {
                float w = malhaWy[k].x + u; if (w < -PERFIL_MEIO || w > PERFIL_MEIO) continue;
                int i0 = Mathf.Clamp(Mathf.FloorToInt((w + PERFIL_MEIO) / PERFIL_PASSO), 0, perfil.Length - 1), i1 = Mathf.Min(i0 + 1, perfil.Length - 1);
                float h0 = perfil[i0], h1 = perfil[i1];                                            // o mais alto das duas faixas vizinhas (quina)
                float h = float.IsNaN(h0) ? h1 : float.IsNaN(h1) ? h0 : Mathf.Max(h0, h1);
                if (float.IsNaN(h)) continue;
                float f = malhaWy[k].y - h; if (f < menor) { menor = f; peca = k; }
            }
            return float.IsPositiveInfinity(menor) ? float.NaN : menor;
        }

        /// <summary>Menor folga vertical (m) entre a malha do skate montado (shape, trucks, rodas) e o perfil do trilho, na pose
        /// atual; NaN se não há perfil ou nenhum vértice sobre ele.</summary>
        public float MedirContatoGrind()
        {
            if (!grindando || perfil == null || JuntarMalha() == 0) return float.NaN;
            float f = Folga(0f, out int peca); if (peca >= 0) ContatoPeca = malhaDono[peca]; return f;
        }

        /// <summary>Corpo e shape no trilho: o ponto de apoio da manobra fica sobre a linha do trilho; o corpo segue o clipe.</summary>
        Vector3 PosicionarNoTrilho(Clipe c, float q)
        {
            ApoioDoGrind(gId, out string onde, out _, out bool deCabeca);
            var rotCorpo = Tri.Rot(YawCorpo);
            var rb = rotCorpo * c.Rot(q);
            var p = transform.position - Vector3.up * board.AlturaShape;                         // ponto do trilho
            if (c.assado)
            {
                // assada (18/10): o ponto do corrimão medido no Blender (onde o shape encosta, 0,5 mm) fica sobre o trilho; o shape
                // (inclusive o darkslide de ponta-cabeça) vem do clipe em relação ao corpo
                var org = p - rotCorpo * c.Apoio(q);
                board.transform.SetPositionAndRotation(org + rotCorpo * c.Pos(q) + rb * (Vector3.up * board.AlturaOrigem - board.CentroRodas), rb);   // Pos = centro das rodas
                // contato na malha: o trilho de verdade pode ser mais largo que o tubo do Blender (barra quadrada, ledge) → o skate
                // escorrega até 5 cm de lado para onde precisa subir menos (a peça da manobra apoia na quina, como na barra larga) e
                // fica a 0,5 mm do ferro; no encaixe (0,1 s) só sobe, nunca entra
                if (perfil != null && JuntarMalha() > 0)
                {
                    float Sobe(float u) { float f = Folga(u, out _); return float.IsNaN(f) ? 0f : Mathf.Max(0f, GRIND_FOLGA - f); }
                    float melhorU = gLat, melhorSobe = Sobe(gLat);
                    for (float u = -LAT_MAX; u <= LAT_MAX + 1e-5f; u += PERFIL_PASSO)
                    {
                        float s = Sobe(u);
                        if (s < melhorSobe - 0.0005f || (s <= melhorSobe + 0.0005f && Mathf.Abs(u) < Mathf.Abs(melhorU))) { melhorSobe = s; melhorU = u; }
                    }
                    gLat = Mathf.MoveTowards(gLat, melhorU, LAT_VEL * Time.deltaTime);   // sem tranco de lado (o dtAnim já foi zerado aqui)
                    float folga = Folga(gLat, out int peca); ContatoGrind = folga; ContatoPeca = peca >= 0 ? malhaDono[peca] : "";
                    float dz = float.IsNaN(folga) ? 0f : tEncaixe >= GRIND_ENCAIXE ? GRIND_FOLGA - folga : Mathf.Max(0f, GRIND_FOLGA - folga);
                    var mexe = LadoTrilho() * gLat + Vector3.up * dz; org += mexe; board.transform.position += mexe;
                }
                return org;
            }
            var frenteShape = rb * Vector3.forward; float meioEixos = board.EntreEixos * 0.5f;
            const float PE_TRUCK = 0.035f, PE_TABUA = 0.058f, TABUA = 0.012f;                       // do chão das rodas: eixo do truck e baixo da tábua
            Vector3 chao;                                                                          // "chão" do shape (embaixo das rodas) no trilho
            switch (onde)
            {
                case "meio": chao = p - Vector3.up * PE_TABUA; break;
                case "tail": chao = p + frenteShape * 0.36f - Vector3.up * PE_TABUA; break;
                case "tras": chao = p + frenteShape * meioEixos - Vector3.up * PE_TRUCK; break;
                case "frente": chao = p - frenteShape * meioEixos - Vector3.up * PE_TRUCK; break;
                default: chao = p - Vector3.up * PE_TRUCK; break;
            }
            var origem = chao - rotCorpo * c.Pos(q);
            if (deCabeca)
            {
                // darkslide: a lixa no trilho, rodas para cima; o pé fica na mesma altura (espessura da tábua acima do trilho)
                var meioTabua = p + Vector3.up * (TABUA * 0.5f); var rbc = rb * Quaternion.AngleAxis(180f, Vector3.forward);
                board.transform.SetPositionAndRotation(meioTabua - rbc * Vector3.up * (board.AlturaOrigem - (PE_TABUA + TABUA * 0.5f)), rbc);
            }
            else board.transform.SetPositionAndRotation(chao + rb * Vector3.up * board.AlturaOrigem, rb);
            return origem;
        }
    }
}
