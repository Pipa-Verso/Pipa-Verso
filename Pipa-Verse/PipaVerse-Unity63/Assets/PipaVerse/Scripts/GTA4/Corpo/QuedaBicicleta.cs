using UnityEngine;

namespace PipaVerse.GTA4
{
    // Queda de bicicleta/skate (NMJumpRollFromRoadVehicle, taskParams.txt do GTA IV): andando a mais de 5 m/s, a velocidade cai
    // para menos de 35 % em até 0,12 s (o freio da BMX tira no máximo 6 m/s² — isso só acontece batendo em muro, poste, carro)
    // → desce da bike na hora e o corpo voa com a velocidade que vinha, +3 m/s para cima, sem "pião" (90 % do giro vertical
    // cortado), apara com rigidez 12 e rola depois de 1 s. Também serve para quem chamar CairAgora (ex.: carro bateu no ciclista).
    public class QuedaBicicleta : MonoBehaviour
    {
        PipaVerse.Jogador j; Pedalar pd; Skate sk;
        Vector3 ant; bool temAnt; float vAnt, tQueda; Vector3 velAnt;
        Vector3 vMaisAlta; float tMaisAlta = -9f;

        void Awake()
        {
            j = GetComponent<PipaVerse.Jogador>(); pd = GetComponent<Pedalar>(); sk = GetComponent<Skate>();
            // 03/11/2026 (vídeo Bike_caiu): o jogador nunca fica dentro de objeto depois de cair (DesencaixeCorpo)
            if (j != null && GetComponent<DesencaixeCorpo>() == null) gameObject.AddComponent<DesencaixeCorpo>();
        }

        // montando/descendo (o Pedalar teleporta o jogador para o lado da bike) não conta
        bool Montado => (pd != null && pd.Ativo && !pd.Animando) || (sk != null && sk.Ativo && !sk.Animando);

        void Update()
        {
            // 19/10: no grind a posição vem do trilho (encaixe e saída não são batida) → recomeça a medir depois dele
            // T32 22/11: na rampa de transição a velocidade HORIZONTAL cai subindo a curva (e zera no ar reto do lábio) sem batida nenhuma
            if (!Montado || (sk != null && (sk.Grindando || sk.NaRampa)) || (pd != null && pd.NaRampa)) { temAnt = false; tMaisAlta = -9f; return; }
            float dt = Time.deltaTime; if (dt <= 1e-4f) return;
            var p = transform.position;
            if (!temAnt) { ant = p; temAnt = true; vAnt = 0f; return; }
            var vel = (p - ant) / dt; ant = p;
            var h = vel; h.y = 0f; float v = h.magnitude;
            if (v > 25f) { tMaisAlta = -9f; vAnt = 0f; return; }   // teleporte (missão, troca de cena): não é batida
            var g = ParametrosQueda.Padrao.gatilhos;
            // guarda a maior velocidade dos últimos 0,12 s
            if (v >= vAnt || Time.time - tMaisAlta > 0.12f) { if (v > g.bikeVelocidadeMin) { vMaisAlta = vel; tMaisAlta = Time.time; } }
            vAnt = v;
            // 03/11/2026 (Eduardo: "cai em qualquer mureta"): na bike só cai em batida real (Pedalar absorve raspão e degrau baixo)
            var pdq = GetComponent<PipaVerse.Pedalar>();
            bool soRaspao = pdq != null && pdq.Ativo && (pdq.AbsorveuBatida || Time.time - pdq.UltimoImpactoReal > 0.2f);
            // 26/11/2026 (T08, Eduardo: "só de encostar nas placas e nos carros tá caindo muito fácil"): no skate também só cai logo
            // depois de uma batida de frente forte (Skate.UltimoImpactoReal). Antes qualquer parada do CharacterController a > 5 m/s
            // (encostar de lado num poste/placa/carro, ou o rebote de 30% de uma batida devagar) derrubava.
            if (!soRaspao && sk != null && sk.Ativo && Time.time - sk.UltimoImpactoReal > 0.2f) soRaspao = true;
            if (!soRaspao && Time.time - tMaisAlta <= 0.12f && vMaisAlta.magnitude > g.bikeVelocidadeMin && v < vMaisAlta.magnitude * g.bikeDesaceleracao && Time.time - tQueda > 2f)
            {
                tQueda = Time.time;
                CairAgora(vMaisAlta);
                tMaisAlta = -9f;
            }
        }

        /// <summary>Tira da bike/skate e derruba com a velocidade dada (m/s, mundo).</summary>
        public bool CairAgora(Vector3 velocidade)
        {
            var c = CorpoAtivo.De(gameObject, true);
            if (c == null || !c.Montar()) return false;    // captura a pose montada antes de descer
            var bike = pd != null && pd.Ativo ? pd.Bike : null;
            GatilhosCorpo.TirarDaBike(gameObject);
            bool caiu = c.CairDaBicicleta(velocidade);
            // 03/11/2026 (vídeo Bike_caiu, "a bike fica em pé, tinha que estar caída"): a bike largada tomba de lado e repousa
            // no chão (BikeTombada); os colisores do ciclista não batem nela até ela parar (começam no mesmo lugar)
            if (bike != null) BikeTombada.Derrubar(bike, velocidade, c.Colisores());
            return caiu;
        }
    }
}
