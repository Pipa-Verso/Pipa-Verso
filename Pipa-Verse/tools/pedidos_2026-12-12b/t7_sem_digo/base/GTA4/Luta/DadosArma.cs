using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// ARM-01..ARM-04 / LUT-25: dados de arma no formato do WeaponInfo.xml do GTA IV
    /// (damage, targetrange, weaponrange, fire interval, physics force, clip/max, reload, accuracy, rumble, flags).
    /// Em armas brancas o dano real vem da tabela de ações (ResultadoLuta.dano); aqui fica o multiplicador e o resto.
    /// </summary>
    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Dados de Arma", fileName = "Arma")]
    public class DadosArma : ScriptableObject
    {
        public string nome = "Punhos";
        public ClasseArma classe = ClasseArma.Punhos;
        public float dano = 1f;                // damage base (corpo a corpo: multiplica o dano da ação; fogo: dano por tiro)
        public float alcanceMira = 10f;        // targetrange (m)
        public float alcanceArma = 1.6f;       // weaponrange (m)
        public float intervaloMs = 0f;         // fire interval (ms)
        public float forcaFisica = 0f;         // physics force (empurrão no ragdoll)
        public int pente = 0, municaoMax = 0;
        public float recargaMs = 0f, recargaRapidaMs = 0f;
        public float precisao = 1f;            // accuracy (escopeta 0,08 … sniper 10)
        public int chumbos = 1;                // escopeta: vários projéteis
        public float vibracaoMs = 60f;         // rumble duração
        public float vibracaoForca = 0.23f;    // rumble intensidade
        public bool atravessaColete;           // ARMOUR_PENETRATING
        public bool quebraMais;                // HIGHER_BREAK_FORCE
        public bool permitida = true;          // faixa etária: decidir com o Eduardo (faca, armas de fogo)
        [Header("ARM-04 arremessáveis (ThrownWeaponInfo.xml)")]
        public Vector3 pegaOffset;             // posição na mão direita
        public Vector3 pegaRotacao;            // graus
        public float espoletaMs = 0f;          // granada 5000
        public float herdaVelocidade = 0f;     // m/s herdados do veículo (granada 5, molotov 8)
        public bool explodeNoImpacto;          // molotov

        public float CadenciaPorS => intervaloMs > 0f ? 1000f / intervaloMs : 0f;
    }
}
