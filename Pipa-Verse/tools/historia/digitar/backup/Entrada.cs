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
            /// <summary>interagir (E, X do controle, botão de toque) e inventário (I)</summary>
            public bool interact, inventory;
            /// <summary>Z: pegar / largar o skate e pegar / soltar a bike para empurrar (16/10)</summary>
            public bool pegarSkate;
            public float steer;
        }

        const float DeadzoneControle = 0.18f;
        const float VelocidadeOlharControle = 900f;
        /// <summary>Empinando, a câmera gira pelas teclas (A/D e ←/→) e sobe/desce (W/S e ↑/↓): px de mouse equivalentes por segundo.</summary>
        const float VelocidadeCameraTeclas = 520f;
        const float GanhoOlharToque = 1.6f;

        public readonly Acoes acoes = new Acoes();
        public float wheel;
        public Vector2 padStick;
        /// <summary>Mouse travado (cursor escondido).</summary>
        public bool pointerLocked;
        public bool touchMode;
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

        static float Deadzone(float v)
        {
            float a = Mathf.Abs(v);
            if (a < DeadzoneControle) return 0f;
            return Mathf.Sign(v) * ((a - DeadzoneControle) / (1f - DeadzoneControle));
        }

        public Entrada()
        {
            touchMode = Touchscreen.current != null && Application.isMobilePlatform;
        }

        public bool Tecla(Key k) => Keyboard.current != null && Keyboard.current[k].isPressed;
        public bool TeclaPressionada(Key k) => Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;
        public bool PadPressionado(int i) => padPressionado.Contains(i);

        public void TravarMouse()
        {
            if (touchMode) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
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
            a.run = a.jump = a.kiteToggle = a.cameraToggle = a.pull = a.release = a.reel = a.interact = a.inventory = a.pegarSkate = false;
            a.steer = 0f;
            wheel = 0f;
        }

        /// <summary>Lê todas as fontes e monta as ações. Chamar no início do quadro.</summary>
        public void Ler(float dt, bool flying)
        {
            var a = acoes;
            pointerLocked = Cursor.lockState == CursorLockMode.Locked;
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            // ------------------------------------------------ teclado/mouse
            float mx = 0, my = 0, lookDX = 0, lookDY = 0, steer = 0;
            bool run = false, jump = false, kiteToggle = false, cameraToggle = false, mapToggle = false, pull = false, release = false, reel = false, interact = false, inventory = false, pegarSkate = false;
            if (kb != null)
            {
                mx = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                my = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                run = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                jump = kb.spaceKey.wasPressedThisFrame;
                kiteToggle = kb.fKey.wasPressedThisFrame;
                cameraToggle = kb.vKey.wasPressedThisFrame;
                mapToggle = kb.mKey.wasPressedThisFrame;
                interact = kb.eKey.wasPressedThisFrame;
                inventory = kb.iKey.wasPressedThisFrame;
                pegarSkate = kb.zKey.wasPressedThisFrame;   // Z (com a pipa guardada; com a pipa no ar o Z recolhe a linha)
                // empinando (Eduardo, 05/10): a câmera vai pelas teclas e a pipa pelo mouse (direção pelo movimento,
                // linha pelos botões); o jogador não anda enquanto empina, então WASD e as setas ficam para a câmera
                if (flying)
                {
                    reel = kb.zKey.isPressed;
                    float cx = mx + (kb.rightArrowKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed ? 1 : 0);
                    float cy = my + (kb.upArrowKey.isPressed ? 1 : 0) - (kb.downArrowKey.isPressed ? 1 : 0);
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
                    if (flying) mouseLinhaDX += d.x;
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
                lookDX += rx * VelocidadeOlharControle * dt;
                lookDY += ry * VelocidadeOlharControle * dt;
                run |= pad.leftStickButton.isPressed || pad.leftShoulder.isPressed;
                jump |= padPressionado.Contains(0);
                kiteToggle |= padPressionado.Contains(2);
                cameraToggle |= padPressionado.Contains(3);
                mapToggle |= padPressionado.Contains(8);
                interact |= padPressionado.Contains(2) && !flying;
                inventory |= padPressionado.Contains(9);
                if (flying)
                {
                    pull |= pad.rightTrigger.ReadValue() > 0.3f || pad.buttonSouth.isPressed;
                    release |= pad.leftTrigger.ReadValue() > 0.3f || pad.buttonEast.isPressed;
                    steer += lx;
                }
            }

            // ------------------------------------------------ toque
            if (touchMode)
            {
                mx += toqueStick.x;
                my += toqueStick.y;
                lookDX += toqueOlhar.x * GanhoOlharToque;
                lookDY += toqueOlhar.y * GanhoOlharToque;
                run |= toqueStick.magnitude > 0.85f;
                jump |= toquePressionado.Contains("pular");
                kiteToggle |= toquePressionado.Contains("pipa");
                cameraToggle |= toquePressionado.Contains("camera");
                mapToggle |= toquePressionado.Contains("mapa");
                interact |= toquePressionado.Contains("interagir");
                inventory |= toquePressionado.Contains("inventario");
                if (flying)
                {
                    pull |= toqueSegurando.Contains("puxar");
                    release |= toqueSegurando.Contains("soltar");
                    steer += toqueStick.x;
                }
            }

            float len = Mathf.Sqrt(mx * mx + my * my);
            if (len > 1f) { mx /= len; my /= len; }
            a.moveX = flying ? 0 : mx;
            a.moveY = flying ? 0 : my;
            a.lookDX = lookDX;
            a.lookDY = lookDY;
            a.run = run;
            a.jump = jump && !flying;
            a.kiteToggle = kiteToggle;
            a.cameraToggle = cameraToggle;
            a.mapToggle = mapToggle;
            a.pull = pull;
            a.release = release;
            a.reel = reel;
            a.steer = Mathf.Clamp(steer, -1f, 1f);
            a.interact = interact;
            a.inventory = inventory;
            a.pegarSkate = pegarSkate;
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
            toquePressionado.Clear();
            toqueOlhar = Vector2.zero;
            wheel = 0f;
            mouseLinhaDX = 0f;
        }
    }
}
