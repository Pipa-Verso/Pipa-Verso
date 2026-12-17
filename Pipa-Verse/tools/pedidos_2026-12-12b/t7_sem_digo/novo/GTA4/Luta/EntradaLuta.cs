using UnityEngine;
using UnityEngine.InputSystem;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// LUT-02: entrada da luta com buffer de 0,2 s por botão (ImpulseInterval do action_table) e estados
    /// pressed / heldDown / heldUp. Lê o teclado/mouse/controle sozinho e também aceita <see cref="Registrar"/>
    /// (para o Jogo.cs repassar o que ele já lê). Teclas novas só em teclas livres do projeto (conferido no Jogo.cs); nomes do Input System ("g", "x", "tab").
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class EntradaLuta : MonoBehaviour
    {
        [Header("LUT-02 — buffer (s)")]
        [SerializeField] float buffer = 0.2f;              // ImpulseInterval = 0,2 s (facada no chão 0,5)
        [Header("Teclas (livres no Jogo.cs)")]
        [SerializeField] bool lerDispositivos = true;
        [SerializeField] string teclaAtaque = "g";          // já é o soco no Jogo.cs
        [SerializeField] string teclaAtaque2 = "n";         // attack2 (direto/cadeia do direto)
        [SerializeField] string teclaChute = "b";           // já é o chute no Jogo.cs
        [SerializeField] string teclaBloquear = "x";        // block: segurar = guarda, toque na janela = esquiva
        [SerializeField] string teclaAtaque3 = "k";         // attack3: coronhada (ARM-02)
        [SerializeField] string teclaTravar = "tab";        // LUT-03 (também botão do meio do mouse / gatilho esquerdo)

        readonly float[] ultimoAperto = new float[6];
        readonly bool[] segurado = new bool[6];
        bool travarApertado;

        void Awake() { for (int i = 0; i < ultimoAperto.Length; i++) ultimoAperto[i] = -99f; }

        /// <summary>Repasse externo de um aperto (ex.: o clique do mouse que o Jogo.cs já lê).</summary>
        public void Registrar(BotaoLuta b) { if (b != BotaoLuta.Nenhum) ultimoAperto[(int)b] = Time.time; }

        /// <summary>O botão foi apertado nos últimos 'intervalo' s (buffer). Consumir zera para não disparar duas vezes.</summary>
        public bool NoBuffer(BotaoLuta b, float intervalo = -1f, bool consumir = true)
        {
            if (b == BotaoLuta.Nenhum) return false;
            float jan = intervalo > 0f ? intervalo : buffer;
            bool ok = Time.time - ultimoAperto[(int)b] <= jan;
            if (ok && consumir) ultimoAperto[(int)b] = -99f;
            return ok;
        }

        /// <summary>Botão segurado agora (heldDown).</summary>
        public bool Segurado(BotaoLuta b) => b != BotaoLuta.Nenhum && segurado[(int)b];

        /// <summary>Trava de alvo apertada neste quadro (alternar).</summary>
        public bool TravarApertado => travarApertado;
        /// <summary>Trava segurada (gatilho esquerdo do controle: mira enquanto segura, como no IV).</summary>
        public bool TravarSegurado { get; private set; }

        void Update()
        {
            travarApertado = false;
            if (!lerDispositivos) return;
            // 21/10/2026 (T10): com o mapa grande aberto, LT/RT são zoom e o clique marca ponto: nada vira golpe nem trava de alvo
            if (PipaVerse.UI.GpsMapa.MapaAberto) { TravarSegurado = false; for (int i = 0; i < segurado.Length; i++) segurado[i] = false; return; }
            var kb = PipaVerse.Entrada.Digitando ? null : Keyboard.current; var m = Mouse.current; var pad = Gamepad.current;
            Ler(BotaoLuta.Ataque, kb != null && Ap(T(kb, teclaAtaque)) || m != null && m.leftButton.wasPressedThisFrame || pad != null && pad.buttonWest.wasPressedThisFrame,
                kb != null && Se(T(kb, teclaAtaque)) || m != null && m.leftButton.isPressed || pad != null && pad.buttonWest.isPressed);
            Ler(BotaoLuta.Ataque2, kb != null && Ap(T(kb, teclaAtaque2)) || pad != null && pad.buttonNorth.wasPressedThisFrame,
                kb != null && Se(T(kb, teclaAtaque2)) || pad != null && pad.buttonNorth.isPressed);
            Ler(BotaoLuta.Chute, kb != null && Ap(T(kb, teclaChute)) || m != null && m.rightButton.wasPressedThisFrame || pad != null && pad.buttonEast.wasPressedThisFrame,
                kb != null && Se(T(kb, teclaChute)) || m != null && m.rightButton.isPressed || pad != null && pad.buttonEast.isPressed);
            Ler(BotaoLuta.Bloquear, kb != null && Ap(T(kb, teclaBloquear)) || pad != null && pad.rightShoulder.wasPressedThisFrame,
                kb != null && Se(T(kb, teclaBloquear)) || pad != null && pad.rightShoulder.isPressed);
            // 20/10/2026: de bike, de skate ou empinando o K não vira coronhada (era a vaga 3; desde 22/11 as vagas são Q E R T, a guarda ficou)
            bool kLivre = kb != null && !PipaVerse.EsporteTeclas.Manobras;
            Ler(BotaoLuta.Ataque3, kLivre && Ap(T(kb, teclaAtaque3)) || pad != null && pad.rightStickButton.wasPressedThisFrame,
                kLivre && Se(T(kb, teclaAtaque3)) || pad != null && pad.rightStickButton.isPressed);
            travarApertado = kb != null && Ap(T(kb, teclaTravar)) || m != null && m.middleButton.wasPressedThisFrame;
            TravarSegurado = pad != null && pad.leftTrigger.ReadValue() > 0.5f;
        }

        // tecla pelo nome do controle do Input System ("g", "x", "tab"...); nome inválido = tecla que nunca aperta
        static UnityEngine.InputSystem.Controls.KeyControl T(Keyboard kb, string nome) => kb.TryGetChildControl<UnityEngine.InputSystem.Controls.KeyControl>(nome);
        static bool Ap(UnityEngine.InputSystem.Controls.KeyControl k) => k != null && k.wasPressedThisFrame;
        static bool Se(UnityEngine.InputSystem.Controls.KeyControl k) => k != null && k.isPressed;

        void Ler(BotaoLuta b, bool apertou, bool segura)
        {
            if (apertou) ultimoAperto[(int)b] = Time.time;
            segurado[(int)b] = segura;
        }
    }
}
