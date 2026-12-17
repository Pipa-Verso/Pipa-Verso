using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PipaVerse
{
    /// <summary>
    /// Entrada unificada (Input.ts): teclado + mouse, controle e toque na
    /// tela. O jogo lê só <see cref="acoes"/>, sem saber de onde veio o comando.
    /// Os botões e o joystick de toque são desenhados pela HUD, que avisa aqui.
    /// </summary>
    public class Entrada
    {
        public class Acoes
        {
            public float moveX, moveY;
            public float lookDX, lookDY;
            public bool run, jump, kiteToggle, cameraToggle, mapToggle, pull, release;
            /// <summary>Recolher a linha (Z, segurando) — 13/10/2026, Eduardo: o clique esquerdo ficou só para baixar a pipa e cortar.</summary>
            public bool reel;
            /// <summary>interagir (E, X do controle, botão de toque) e inventário (<see cref="TECLA_INVENTARIO"/>; 20/10/2026: saiu do I)</summary>
            public bool interact, inventory;
            /// <summary>Z: pegar / largar o skate e pegar / soltar a bike para empurrar (16/10)</summary>
            public bool pegarSkate;
            /// <summary>30/10/2026: F (X do controle, botão da pipa no toque) SEGURADO — a linha só é recolhida enquanto ele está apertado.</summary>
            public bool kiteHeld;
            /// <summary>07/12/2026 (combate de pipa, item 3): Espaço com a pipa no ar — desceu neste quadro / está apertado
            /// (<see cref="ControleEspacoPipa"/>). Só a descida conta toque: a repetição do Windows não gera descida.</summary>
            public bool espacoDesceu, espacoSegurado;
            /// <summary>09/12/2026: tecla do pulo APERTADA agora (Espaço, A do controle, "pular" no toque) — o 2º toque segurado no ar
            /// abre o planador (<see cref="PuloDuplo"/>). Com a pipa no ar fica falso (o Espaço é da pipa).</summary>
            public bool pularSegurado;
            public float steer;
            /// <summary>10/12/2026: analógico direito para cima/baixo empinando (−1..1): sobe/desce a pipa na puxada do Espaço.</summary>
            public float subir;
        }

        // ---- teclas das manobras e da bag (20/10/2026: J, I, K, L; 22/11/2026, Eduardo: "vai ser Q, E, R, T", como LoL/Dota)
        /// <summary>
        /// Tecla que abre/fecha a bag (inventário). ÚNICO lugar para trocar. 20/10/2026 (decisão do Eduardo): o I virou a vaga 2
        /// das manobras e a bag foi para o ENTER (o Enter do teclado numérico também, <see cref="TECLA_INVENTARIO_2"/>). Com um campo
        /// de texto aberto o Enter é do texto (confirma o cartão) e não abre a bag (ver <see cref="Ler"/>). Para voltar a bag para o I
        /// (opção b do LEIAME): TECLA_INVENTARIO = Key.I, TECLA_INVENTARIO_2 = Key.None e a vaga 2 em TECLAS_MANOBRAS vai para outra tecla.
        /// </summary>
        public const Key TECLA_INVENTARIO = Key.Enter;
        /// <summary>Segunda tecla da bag: Enter do teclado numérico (Key.None = nenhuma).</summary>
        public const Key TECLA_INVENTARIO_2 = Key.NumpadEnter;
        /// <summary>Último quadro com um campo de texto aberto: o Enter que confirma o campo não abre a bag no mesmo quadro nem no seguinte.</summary>
        static int quadroDigitando = -10;
        /// <summary>
        /// Vagas 1–4 das manobras (botões em volta do minimapa): Q, E, R, T. Bike, skate e pipa leem daqui.
        /// 22/11/2026 (T28, vídeo "Teclas de manobras": "tá lá na puta que pariu no teclado… vai ser Q, E, R, T"): eram J, I, K, L.
        /// Conflitos resolvidos no mesmo modo: de bike/skate o E deixou de descer (descer = F, JogoDemo); empinando ou na porta do
        /// elevador de bike, um "E  ação" na tela ganha do E da vaga (JogoManobras.EDaInteracao); o "Q falar" dos moradores fica só a pé.
        /// </summary>
        public static readonly Key[] TECLAS_MANOBRAS = { Key.Q, Key.E, Key.R, Key.T };

        /// <summary>Nome curto da tecla para os textos da tela ("J", "R", "1"...).</summary>
        public static string NomeTecla(Key k)
        {
            string s = k.ToString();
            if (s.StartsWith("Digit")) return s.Substring(5);
            if (s.StartsWith("Numpad")) return s.Substring(6);
            return s;
        }

        /// <summary>Letra da tecla da vaga (0–3) das manobras.</summary>
        public static string LetraVaga(int vaga) => vaga >= 0 && vaga < TECLAS_MANOBRAS.Length ? NomeTecla(TECLAS_MANOBRAS[vaga]) : (vaga + 1).ToString();

        /// <summary>As quatro letras separadas por espaço ("Q E R T"), para as dicas.</summary>
        public static string LetrasVagas()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < TECLAS_MANOBRAS.Length; i++) sb.Append(i > 0 ? " " : "").Append(NomeTecla(TECLAS_MANOBRAS[i]));
            return sb.ToString();
        }

        /// <summary>Nome da tecla da bag, para os textos ("R").</summary>
        public static string NomeTeclaInventario => NomeTecla(TECLA_INVENTARIO);

        const float DeadzoneControle = 0.18f;
        const float VelocidadeOlharControle = 900f;
        /// <summary>Empinando, a câmera gira pelas setas (←/→) e sobe/desce (↑/↓): px de mouse equivalentes por segundo.
        /// 03/11/2026: WASD saiu da câmera — empinando, WASD anda (Jogador.andarEmpinando).</summary>
        const float VelocidadeCameraTeclas = 520f;
        const float GanhoOlharToque = 1.6f;

        public readonly Acoes acoes = new Acoes();
        public float wheel;
        public Vector2 padStick;
        /// <summary>Mouse travado (cursor escondido).</summary>
        public bool pointerLocked;
        public bool touchMode;
        public static bool ModoToque
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool("PipaVerse.SimularToque", false);
#else
                return Application.isMobilePlatform;
#endif
            }
        }

        public string alvoToque;
        public void LimparToque()
        {
            toqueStick = toqueOlhar = Vector2.zero;
            toqueSegurando.Clear();
            toquePressionado.Clear();
            alvoToque = null;
            Neutralizar();
            acoes.mapToggle = false;
            acoes.subir = 0;
        }
        public bool gamepadConnected;

        // toque (a HUD alimenta)
        public Vector2 toqueStick;
        public Vector2 toqueOlhar;
        public readonly HashSet<string> toqueSegurando = new HashSet<string>();
        public readonly HashSet<string> toquePressionado = new HashSet<string>();

        readonly HashSet<int> padPressionado = new HashSet<int>();
        readonly bool[] padAnterior = new bool[20];
        bool arrastando;
        Vector2 mouseDelta;
        /// <summary>Movimento lateral do mouse (px) neste quadro, empinando: guia a mão da linha (Jogo).</summary>
        public float mouseLinhaDX;
        /// <summary>10/12/2026 (áudio 12.48.31): movimento vertical do mouse (px, + = para cima) neste quadro, empinando: sobe/desce a
        /// pipa na puxada do Espaço (Jogo).</summary>
        public float mouseLinhaDY;

        static float Deadzone(float v)
        {
            float a = Mathf.Abs(v);
            if (a < DeadzoneControle) return 0f;
            return Mathf.Sign(v) * ((a - DeadzoneControle) / (1f - DeadzoneControle));
        }

        public Entrada() : this(true) { }

        public Entrada(bool registrarFoco)
        {
            touchMode = ModoToque;
            if (!registrarFoco) return;
            atual = this;
            Application.focusChanged -= AoMudarFoco;   // estático: uma inscrição só, mesmo com o Jogo recriado
            Application.focusChanged += AoMudarFoco;
        }

        // ---- foco da janela (11/11/2026, item 7 — Eduardo: "saio da janela, volto e os controles ficam desativados")
        /// <summary>A Entrada do Jogo ativo (a que recebe o aviso de foco da janela).</summary>
        static Entrada atual;
        /// <summary>
        /// A janela perdeu o foco com o mouse travado no jogo: o Windows solta o cursor sozinho, mas o Cursor.lockState continua
        /// dizendo "Locked" na volta — o jogo achava que o mouse estava preso, não travava de novo no clique e o cartão
        /// "Clique para jogar" não voltava. Agora, ao perder o foco, o mouse é solto de verdade e, na volta, a HUD mostra o cartão
        /// até o primeiro clique (Jogo.Update trava o mouse nesse clique, sem virar soco).
        /// </summary>
        public bool recapturarMouse;

        static void AoMudarFoco(bool foco) => atual?.MudouFoco(foco);

        void MudouFoco(bool foco)
        {
            if (touchMode) LimparToque();
            if (!foco)
            {
                if (!touchMode && Cursor.lockState == CursorLockMode.Locked) recapturarMouse = true;
                SoltarMouse();
                arrastando = false;
                Neutralizar();
                return;
            }
            // na volta: teclado e mouse ligados e sem tecla "presa" do Alt+Tab (o Alt fica apertado no Input System)
            ReligarDispositivo(Keyboard.current);
            ReligarDispositivo(Mouse.current);
            arrastando = false;
            Neutralizar();
        }

        static void ReligarDispositivo(InputDevice d)
        {
            if (d == null) return;
            if (!d.enabled) InputSystem.EnableDevice(d);
            InputSystem.ResetDevice(d);
        }

        public bool Tecla(Key k) => !Digitando && Keyboard.current != null && Keyboard.current[k].isPressed;
        public bool TeclaPressionada(Key k) => !Digitando && Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;

        /// <summary>
        /// Um campo de texto está com o cursor (nome no caderno, apelido, nome da pipa…): as letras são do texto, não do jogo
        /// (16/10/2026: o "r" de "Eduardo" era o atalho de teste "R voltar à entrada" e jogava o jogador na rua no Prólogo).
        /// </summary>
        public static bool Digitando
        {
            get
            {
                var es = UnityEngine.EventSystems.EventSystem.current;
                var g = es != null ? es.currentSelectedGameObject : null;
                if (g == null) return false;
                var campo = g.GetComponent<UnityEngine.UI.InputField>();
                return campo != null && campo.isFocused && campo.gameObject.activeInHierarchy;
            }
        }
        public bool PadPressionado(int i) => padPressionado.Contains(i);

        public void TravarMouse()
        {
            if (touchMode) return;
            // 11/11/2026 (item 7): com a janela fora de foco (diálogo terminou enquanto o Eduardo estava em outra janela) não trava;
            // na volta o cartão "Clique para jogar" pede o clique
            if (!Application.isFocused && !Application.isEditor) { recapturarMouse = true; return; }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            recapturarMouse = false;
        }

        public void SoltarMouse()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>Zera as ações de jogo (usado com o mapa aberto).</summary>
        public void Neutralizar()
        {
            var a = acoes;
            a.moveX = a.moveY = a.lookDX = a.lookDY = 0f;
            a.run = a.jump = a.kiteToggle = a.cameraToggle = a.pull = a.release = a.reel = a.interact = a.inventory = a.pegarSkate = a.kiteHeld = a.espacoDesceu = a.espacoSegurado = a.pularSegurado = false;
            a.steer = 0f;
            wheel = 0f;
        }

        /// <summary>
        /// 20/10/2026: com a bag no Enter, o botão de UI que ficou selecionado pelo último clique (Comprar, Equipar…) receberia o
        /// "Submit" do Enter (InputSystemUIInputModule) e seria clicado de novo ao abrir/fechar a bag. Fora de campo de texto,
        /// nenhum botão fica selecionado (o projeto não usa navegação de UI por teclado/controle).
        /// </summary>
        static void SoltarBotaoSelecionado()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            var g = es != null ? es.currentSelectedGameObject : null;
            if (g == null || g.GetComponent<UnityEngine.UI.InputField>() != null) return;
            es.SetSelectedGameObject(null);
        }

        /// <summary>Lê todas as fontes e monta as ações. Chamar no início do quadro.</summary>
        /// <summary>12/12/2026 (T1): o jogador está com a parte da linha da mão depois do corte (Pipa.TemTrechoMao).</summary>
        public bool SegurandoLinha;

        public void Ler(float dt, bool flying)
        {
            var a = acoes;
            pointerLocked = Cursor.lockState == CursorLockMode.Locked;
            if (Digitando) quadroDigitando = Time.frameCount;   // 20/10/2026: o Enter do campo de texto não vira bag
            else SoltarBotaoSelecionado();
            var kb = Digitando ? null : Keyboard.current;   // digitando num campo: nenhuma tecla vira ação
            var mouse = Mouse.current;
            bool espacoDesceu = false, espacoSegurado = false, pularSegurado = false;

            // ------------------------------------------------ teclado/mouse
            float mx = 0, my = 0, lookDX = 0, lookDY = 0, steer = 0, subirPad = 0;
            bool run = false, jump = false, kiteToggle = false, cameraToggle = false, mapToggle = false, pull = false, release = false, reel = false, interact = false, inventory = false, pegarSkate = false, kiteHeld = false;
            if (kb != null)
            {
                mx = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                my = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                run = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                jump = kb.spaceKey.wasPressedThisFrame;
                pularSegurado = kb.spaceKey.isPressed;
                espacoDesceu = kb.spaceKey.wasPressedThisFrame;   // 07/12/2026 (combate de pipa): só vale empinando (abaixo)
                espacoSegurado = kb.spaceKey.isPressed;
                kiteToggle = kb.fKey.wasPressedThisFrame;
                kiteHeld = kb.fKey.isPressed;
                cameraToggle = kb.vKey.wasPressedThisFrame;
                mapToggle = kb.mKey.wasPressedThisFrame;
                interact = kb.eKey.wasPressedThisFrame;
                // 20/10/2026: era kb.iKey (o I virou a vaga 2 das manobras); agora Enter / Enter do numérico. Um campo de texto que
                // acabou de fechar com o Enter não abre a bag de carona.
                inventory = (kb[TECLA_INVENTARIO].wasPressedThisFrame || (TECLA_INVENTARIO_2 != Key.None && kb[TECLA_INVENTARIO_2].wasPressedThisFrame))
                    && Time.frameCount - quadroDigitando > 1;
                pegarSkate = kb.zKey.wasPressedThisFrame;   // Z (com a pipa guardada; com a pipa no ar o Z recolhe a linha)
                // empinando (Eduardo, 05/10): a pipa vai pelo mouse (direção pelo movimento, linha pelos botões).
                // 03/11/2026 (Eduardo: "o jogador e os NPCs precisam ANDAR enquanto empinam"): WASD anda com a pipa no ar
                // (a câmera segue a pipa sozinha, CameraRig); as setas continuam ajustando a câmera
                if (flying)
                {
                    reel = kb.zKey.isPressed;
                    float cx = (kb.rightArrowKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed ? 1 : 0);
                    float cy = (kb.upArrowKey.isPressed ? 1 : 0) - (kb.downArrowKey.isPressed ? 1 : 0);
                    lookDX += Mathf.Clamp(cx, -1f, 1f) * VelocidadeCameraTeclas * dt;
                    lookDY += -Mathf.Clamp(cy, -1f, 1f) * VelocidadeCameraTeclas * dt;
                }
            }
            if (mouse != null && !touchMode)
            {
                if (mouse.leftButton.wasPressedThisFrame && !pointerLocked) arrastando = true;
                if (mouse.leftButton.wasReleasedThisFrame) arrastando = false;
                if (pointerLocked || arrastando)
                {
                    var d = mouse.delta.ReadValue();
                    // o Three usa movementX em px; o delta do Input System é em px também
                    // empinando, o mouse só guia a pipa (o movimento lateral leva a mão da linha); a câmera não mexe
                    if (flying) { mouseLinhaDX += d.x; mouseLinhaDY += d.y; }
                    else { lookDX += d.x; lookDY += -d.y; }
                }
                wheel += -Mathf.Sign(mouse.scroll.ReadValue().y) * (Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f ? 1 : 0);
                if (flying && pointerLocked)
                {
                    pull |= mouse.leftButton.isPressed;
                    release |= mouse.rightButton.isPressed;
                }
            }

            // ------------------------------------------------ controle
            var pad = Gamepad.current;
            if (pad != null)
            {
                gamepadConnected = true;
                LerBotoesControle(pad);
                float lx = Deadzone(pad.leftStick.x.ReadValue());
                float ly = Deadzone(pad.leftStick.y.ReadValue());
                padStick = new Vector2(lx, ly);
                float rx = Deadzone(pad.rightStick.x.ReadValue());
                float ry = -Deadzone(pad.rightStick.y.ReadValue());
                mx += lx;
                my += ly;
                // 03/11/2026: empinando, o analógico esquerdo anda e o direito (de lado) vira a pipa; a câmera segue a pipa
                lookDX += (flying ? 0f : rx) * VelocidadeOlharControle * dt;
                lookDY += ry * VelocidadeOlharControle * dt;
                run |= pad.leftStickButton.isPressed || pad.leftShoulder.isPressed;
                jump |= padPressionado.Contains(0);
                pularSegurado |= pad.buttonSouth.isPressed;
                kiteToggle |= padPressionado.Contains(2);
                kiteHeld |= pad.buttonWest.isPressed;
                espacoDesceu |= pad.buttonWest.wasPressedThisFrame;   // 07/12/2026: no controle o X faz o papel do Espaço da pipa
                espacoSegurado |= pad.buttonWest.isPressed;
                cameraToggle |= padPressionado.Contains(3);
                mapToggle |= padPressionado.Contains(8);
                interact |= padPressionado.Contains(2) && !flying;
                inventory |= padPressionado.Contains(9);
                if (flying)
                {
                    pull |= pad.rightTrigger.ReadValue() > 0.3f || pad.buttonSouth.isPressed;
                    release |= pad.leftTrigger.ReadValue() > 0.3f || pad.buttonEast.isPressed;
                    steer += rx;
                    subirPad += Deadzone(pad.rightStick.y.ReadValue());
                }
            }

            // ------------------------------------------------ toque
            if (touchMode)
            {
                // no toque o analógico continua virando a pipa enquanto empina (não há mouse): o jogador não anda pelo toque
                if (!flying) { mx += toqueStick.x; my += toqueStick.y; }
                lookDX += toqueOlhar.x * GanhoOlharToque;
                lookDY += toqueOlhar.y * GanhoOlharToque;
                run |= !flying && toqueStick.magnitude > 0.85f;
                jump |= toquePressionado.Contains("pular");
                pularSegurado |= toqueSegurando.Contains("pular");
                kiteToggle |= toquePressionado.Contains("pipa");
                espacoSegurado |= toqueSegurando.Contains("trecho");
                pegarSkate |= toquePressionado.Contains("pegar");
                cameraToggle |= toquePressionado.Contains("camera");
                mapToggle |= toquePressionado.Contains("mapa");
                interact |= toquePressionado.Contains("interagir");
                inventory |= toquePressionado.Contains("inventario");
                if (flying)
                {
                    // O simulador usa reel para encurtar a linha. pull sozinho apenas baixa o bico.
                    reel |= toqueSegurando.Contains("puxar");
                    pull |= toqueSegurando.Contains("puxar");
                    release |= toqueSegurando.Contains("soltar");
                    steer += toqueStick.x;
                }
            }

            float len = Mathf.Sqrt(mx * mx + my * my);
            if (len > 1f) { mx /= len; my /= len; }
            a.moveX = mx;                                        // 03/11/2026: empinando também (anda com a pipa no ar)
            a.moveY = my;
            a.lookDX = lookDX;
            a.lookDY = lookDY;
            a.run = run;
            // 12/12/2026 (T1): com linha na mão depois do corte, o Espaço é da linha (segurado = recolher), não pula
            a.jump = jump && !flying && !SegurandoLinha;
            a.pularSegurado = pularSegurado && !flying && !SegurandoLinha;
            a.kiteToggle = kiteToggle;
            a.cameraToggle = cameraToggle;
            a.mapToggle = mapToggle;
            a.pull = pull;
            a.release = release;
            a.reel = reel;
            a.steer = Mathf.Clamp(steer, -1f, 1f);
            a.subir = Mathf.Clamp(subirPad, -1f, 1f);
            a.interact = interact;
            a.inventory = inventory;
            a.pegarSkate = pegarSkate;
            a.kiteHeld = kiteHeld;
            a.espacoDesceu = espacoDesceu && flying;
            a.espacoSegurado = espacoSegurado && (flying || SegurandoLinha);
        }

        void LerBotoesControle(Gamepad pad)
        {
            // índices do padrão da Gamepad API: 0 A, 1 B, 2 X, 3 Y, 8 Back
            var botoes = new[] { pad.buttonSouth.isPressed, pad.buttonEast.isPressed, pad.buttonWest.isPressed, pad.buttonNorth.isPressed,
                pad.leftShoulder.isPressed, pad.rightShoulder.isPressed, pad.leftTrigger.isPressed, pad.rightTrigger.isPressed, pad.selectButton.isPressed, pad.startButton.isPressed };
            for (int i = 0; i < botoes.Length; i++)
            {
                if (botoes[i] && !padAnterior[i]) padPressionado.Add(i);
                padAnterior[i] = botoes[i];
            }
        }

        /// <summary>Chamar uma vez no fim de cada quadro.</summary>
        public void FimDoQuadro()
        {
            padPressionado.Clear();
            alvoToque = null;
            toquePressionado.Clear();
            toqueOlhar = Vector2.zero;
            wheel = 0f;
            mouseLinhaDX = 0f;
            mouseLinhaDY = 0f;
        }
    }
}
