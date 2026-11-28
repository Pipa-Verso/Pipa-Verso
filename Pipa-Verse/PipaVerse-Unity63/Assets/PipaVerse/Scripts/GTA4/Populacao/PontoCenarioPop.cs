using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// POP-07: ponto de cenário no mapa (Empty no Blender exportado junto, ou colocado na cena, ou gerado sozinho pelo
    /// GerenteCenarios a partir dos LugaresCidade e dos carros estacionados). Frente do ponto = para onde a pessoa olha.
    /// Horário próprio (como 6 % dos pontos do GTA): horaIni/horaFim ≥ 0 substituem o do tipo.
    /// </summary>
    public class PontoCenarioPop : MonoBehaviour
    {
        public static readonly List<PontoCenarioPop> todos = new List<PontoCenarioPop>();

        public string tipo = "RodaConversa";
        public float horaIni = -1f, horaFim = -1f;
        [Tooltip("Quantos cabem no ponto (Group: o tamanho do grupo vem do tipo).")]
        public int capacidade = 1;

        [NonSerialized] public readonly List<OcupanteCenario> ocupantes = new List<OcupanteCenario>();
        [NonSerialized] public float proximoSpawn;
        [NonSerialized] public LugaresCidade.Lugar lugar;     // ponto gerado de um lugar da agenda (reserva junto)
        [NonSerialized] public bool avaliadoPerto;
        [NonSerialized] public Vector3? assento;
        [NonSerialized] public Transform carro;               // POP-09: carro estacionado do cenário de veículo              // Sentado: onde senta (o ponto é a chegada, na frente do assento)            // POP-09: carro avaliado uma vez por aproximação

        TipoCenario cache; string cacheNome;
        public TipoCenario Tipo { get { if (cacheNome != tipo) { cache = CatalogoCenarios.Tipo(tipo); cacheNome = tipo; } return cache; } }

        public bool NaHora(float h)
        {
            if (horaIni >= 0f && horaFim >= 0f) return horaIni <= horaFim ? h >= horaIni && h < horaFim : h >= horaIni || h < horaFim;
            return Tipo != null && Tipo.NaHora(h);
        }

        public bool Livre => ocupantes.Count < Mathf.Max(1, capacidade) && (lugar == null || lugar.Livre);

        void OnEnable() { if (!todos.Contains(this)) todos.Add(this); }
        void OnDisable() { todos.Remove(this); }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.8f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.3f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.1f, transform.position + Vector3.up * 0.1f + transform.forward * 0.6f);
        }
    }
}
