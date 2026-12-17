using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // JOG-09 — Pegadas e sons de passo por material. Origem: GTA IV common\data\effects\pedFx.dat:
    // lama, terra seca, areia, neve e grama → decalque de pegada SECA (footprints_01, ~0.24 m); superfícies duras (concreto,
    // pedra, madeira, metal, lajota) só deixam pegada MOLHADA (footprints_02, ~0.17 m) com o pé molhado; cascalho, folhas e
    // lama mole têm partícula própria; vida do decalque ~100 s; pegada molhada some com fator 0.3 (na água 0.99).
    public enum Superficie { Desconhecida, Concreto, Asfalto, Pedra, Lajota, Madeira, Metal, Terra, Barro, Areia, Grama, Cascalho, Folhas, Agua }

    public class PegadasMaterial : MonoBehaviour
    {
        [Header("Decalques (quads no chão; vazio = sem decalque)")]
        public Material pegadaSeca;          // footprints_01
        public Material pegadaMolhada;       // footprints_02
        public float tamanhoSeca = 0.24f, tamanhoMolhada = 0.17f;
        [Tooltip("Vida do decalque (pedFx ~100 s).")] public float vida = 100f;
        [Tooltip("Fator de sumiço da pegada molhada (0.3 → dura 30 % da vida).")] public float fatorMolhada = 0.3f;
        [Tooltip("Máximo de pegadas na cena (pool).")] public int maximo = 120;
        [Header("Partículas por superfície (opcional)")]
        public ParticleSystem poeiraCascalho, folhas, barroMole;
        [Header("Passada")]
        [Tooltip("Comprimento da passada andando (m); correndo multiplica por correrPassada.")] public float passada = 0.72f;
        public float correrPassada = 1.6f;
        [Tooltip("Separação lateral entre pés (m).")] public float bitola = 0.11f;
        [Tooltip("Pé molhado por N s depois de sair da água (pegada molhada ~100 s).")] public float molhadoPor = 100f;
        [Tooltip("Chuva acima disto molha os pés.")] public float chuvaMolha = 0.3f;
        public LayerMask chao = ~0;

        /// <summary>Todo passo: (superfície, posição, molhado). SonsCidade escuta isto para o som do passo.</summary>
        public static event Action<Superficie, Vector3, bool> AoPasso;
        public Superficie SuperficieAtual { get; private set; }

        float distancia; int pe; float molhadoAte; Vector3 ant; bool temAnt;
        PipaVerse.Jogador j;
        readonly Queue<(GameObject go, float nasceu, float vida)> pool = new Queue<(GameObject, float, float)>();
        static Mesh quad;
        MaterialPropertyBlock mpb;

        void Awake() { j = GetComponent<PipaVerse.Jogador>(); mpb = new MaterialPropertyBlock(); }

        /// <summary>Molha os pés agora (saiu do lago, pisou em poça).</summary>
        public void Molhar(float segundos = -1f) => molhadoAte = Time.time + (segundos > 0f ? segundos : molhadoPor);
        bool Molhado => Time.time < molhadoAte || ClimaHorario.Chuva > chuvaMolha;

        void Update()
        {
            var p = transform.position;
            if (!temAnt) { ant = p; temAnt = true; return; }
            var d = p - ant; d.y = 0f; ant = p;
            bool chaoOk = j == null || j.grounded;
            if (j != null && j.Nadando) { Molhar(); distancia = 0f; return; }
            if (!chaoOk) { distancia = 0f; return; }
            distancia += d.magnitude;
            float vel = d.magnitude / Mathf.Max(1e-4f, Time.deltaTime);
            float passo = passada * (vel > 3.5f ? correrPassada : 1f);
            if (distancia >= passo) { distancia -= passo; Pisar(p, d.sqrMagnitude > 1e-6f ? d.normalized : transform.forward); }
            Envelhecer();
        }

        void Pisar(Vector3 p, Vector3 frente)
        {
            pe = 1 - pe;
            var lado = Vector3.Cross(Vector3.up, frente) * (pe == 0 ? -bitola : bitola);
            var o = p + lado + Vector3.up * 0.5f;
            if (!Physics.Raycast(o, Vector3.down, out var hit, 1.2f, chao, QueryTriggerInteraction.Ignore)) return;
            var s = Classificar(hit.collider);
            SuperficieAtual = s;
            bool molhado = Molhado;
            AoPasso?.Invoke(s, hit.point, molhado);
            bool macia = s == Superficie.Terra || s == Superficie.Barro || s == Superficie.Areia || s == Superficie.Grama;
            bool dura = s == Superficie.Concreto || s == Superficie.Asfalto || s == Superficie.Pedra || s == Superficie.Lajota || s == Superficie.Madeira || s == Superficie.Metal;
            if (macia && pegadaSeca != null) Decalque(hit, frente, pegadaSeca, tamanhoSeca, vida);
            else if (dura && molhado && pegadaMolhada != null) Decalque(hit, frente, pegadaMolhada, tamanhoMolhada, vida * fatorMolhada);
            if (s == Superficie.Cascalho && poeiraCascalho != null) Emitir(poeiraCascalho, hit.point);
            if (s == Superficie.Folhas && folhas != null) Emitir(folhas, hit.point);
            if (s == Superficie.Barro && barroMole != null) Emitir(barroMole, hit.point);
        }

        static void Emitir(ParticleSystem ps, Vector3 p) { ps.transform.position = p; ps.Emit(6); }

        void Decalque(RaycastHit hit, Vector3 frente, Material m, float tam, float v)
        {
            if (quad == null) { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); quad = g.GetComponent<MeshFilter>().sharedMesh; Destroy(g); }
            GameObject go;
            if (pool.Count >= maximo) { go = pool.Dequeue().go; }
            else
            {
                go = new GameObject("pegada", typeof(MeshFilter), typeof(MeshRenderer));
                go.GetComponent<MeshFilter>().sharedMesh = quad;
                var mr0 = go.GetComponent<MeshRenderer>(); mr0.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr0.receiveShadows = true;
            }
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = m;
            go.transform.position = hit.point + hit.normal * 0.012f;            // +1 cm: não pisca no chão
            go.transform.rotation = Quaternion.LookRotation(-hit.normal, Vector3.ProjectOnPlane(frente, hit.normal));
            go.transform.localScale = new Vector3(tam * 0.45f, tam, 1f) * (pe == 0 ? 1f : 1f);
            if (pe == 1) go.transform.localScale = new Vector3(-go.transform.localScale.x, go.transform.localScale.y, 1f); // pé direito espelhado
            go.SetActive(true);
            pool.Enqueue((go, Time.time, v));
        }

        void Envelhecer()
        {
            // só a mais velha pode ter vencido (fila em ordem de nascimento)
            while (pool.Count > 0)
            {
                var (go, nasceu, v) = pool.Peek();
                if (Time.time - nasceu < v) break;
                pool.Dequeue(); if (go != null) Destroy(go);
            }
        }

        static readonly (string chave, Superficie s)[] chaves =
        {
            ("agua", Superficie.Agua), ("water", Superficie.Agua), ("lama", Superficie.Barro), ("barro", Superficie.Barro), ("mud", Superficie.Barro),
            ("areia", Superficie.Areia), ("sand", Superficie.Areia), ("grama", Superficie.Grama), ("grass", Superficie.Grama), ("gramado", Superficie.Grama),
            ("cascalho", Superficie.Cascalho), ("brita", Superficie.Cascalho), ("gravel", Superficie.Cascalho), ("folha", Superficie.Folhas), ("leaf", Superficie.Folhas),
            ("terra", Superficie.Terra), ("dirt", Superficie.Terra), ("chao_morro", Superficie.Terra), ("madeira", Superficie.Madeira), ("wood", Superficie.Madeira),
            ("metal", Superficie.Metal), ("ferro", Superficie.Metal), ("chapa", Superficie.Metal), ("lajota", Superficie.Lajota), ("piso", Superficie.Lajota), ("tile", Superficie.Lajota),
            ("paralelepipedo", Superficie.Pedra), ("pedra", Superficie.Pedra), ("stone", Superficie.Pedra), ("asfalto", Superficie.Asfalto), ("asphalt", Superficie.Asfalto),
            ("rua", Superficie.Asfalto), ("laje", Superficie.Concreto), ("concreto", Superficie.Concreto), ("calcada", Superficie.Concreto), ("calçada", Superficie.Concreto), ("cimento", Superficie.Concreto),
        };

        /// <summary>Superfície pelo material físico, material visual ou nome do objeto (nessa ordem).</summary>
        public static Superficie Classificar(Collider c)
        {
            if (c == null) return Superficie.Desconhecida;
            if (c.sharedMaterial != null) { var s = Procurar(c.sharedMaterial.name); if (s != Superficie.Desconhecida) return s; }
            var mat = PipaVerse.Mundo.ColisorSetor.NomeMaterial(c);   // 06/11 (SS): também do colisor separado do visual (cena de setor)
            if (mat != null) { var s = Procurar(mat); if (s != Superficie.Desconhecida) return s; }
            var n = Procurar(c.name); if (n != Superficie.Desconhecida) return n;
            if (c is TerrainCollider) return Superficie.Terra;
            return Superficie.Concreto;   // padrão da cidade
        }

        static Superficie Procurar(string nome)
        {
            nome = nome.ToLowerInvariant();
            foreach (var (k, s) in chaves) if (nome.Contains(k)) return s;
            return Superficie.Desconhecida;
        }
    }
}
