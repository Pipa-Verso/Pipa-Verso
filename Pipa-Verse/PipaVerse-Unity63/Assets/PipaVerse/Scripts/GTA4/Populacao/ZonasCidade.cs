using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// POP-14: zonas no mapa como caixas (info.zon do GTA IV: nome, caixa, rótulo do HUD → zona do popcycle).
    /// Várias caixas podem formar o mesmo bairro; uma caixa com teto (zMax) baixo permite perfil "rua" × "laje/telhado".
    /// Padrão = as 6 caixas do PovoarCidade (mesmos centros e meias-medidas). A caixa mais específica (menor área) vence.
    /// </summary>
    public static class ZonasCidade
    {
        [Serializable]
        public class Zona
        {
            public string nome;          // rótulo do HUD (ex.: "Vila", "Vila — laje")
            public BairroPop bairro;     // perfil do PopCiclo
            public Vector3 min, max;     // caixa no mundo (y = altura: 30 m no GTA = só nível do chão)
            public Bounds Caixa => new Bounds((min + max) * 0.5f, max - min);
            public float Area => (max.x - min.x) * (max.z - min.z);
        }

        public static readonly List<Zona> zonas = new List<Zona>();

        static ZonasCidade() { PreencherPadrao(); }

        public static void PreencherPadrao()
        {
            zonas.Clear();
            // mesmas caixas do PovoarCidade.Bairros (centro, meia-medida x/z); altura −50…400 m
            Add("Vila", BairroPop.Vila, new Vector3(0f, 0f, -50f), new Vector2(150f, 180f));
            Add("Laje Nova", BairroPop.LajeNova, new Vector3(-10f, 0f, 323f), new Vector2(165f, 125f));
            Add("Arena Reelo", BairroPop.Arena, new Vector3(371f, 0f, 49f), new Vector2(168f, 150f));
            Add("Centro Reelo", BairroPop.Centro, new Vector3(371f, 0f, 371.5f), new Vector2(160f, 157f));
            Add("Parque Solto", BairroPop.Parque, new Vector3(778f, 0f, 354f), new Vector2(190f, 142f));
            Add("Praça do Vento", BairroPop.Praca, new Vector3(771f, 0f, 40f), new Vector2(184f, 124f));
        }

        static void Add(string nome, BairroPop b, Vector3 c, Vector2 meia)
        {
            zonas.Add(new Zona { nome = nome, bairro = b, min = new Vector3(c.x - meia.x, -50f, c.z - meia.y), max = new Vector3(c.x + meia.x, 400f, c.z + meia.y) });
        }

        /// <summary>Zona em p (a menor caixa que contém p). Fora de todas: a de centro mais perto.</summary>
        public static Zona Em(Vector3 p)
        {
            Zona melhor = null; float area = float.MaxValue;
            foreach (var z in zonas)
                if (p.x >= z.min.x && p.x <= z.max.x && p.z >= z.min.z && p.z <= z.max.z && p.y >= z.min.y && p.y <= z.max.y && z.Area < area) { melhor = z; area = z.Area; }
            if (melhor != null) return melhor;
            float d = float.MaxValue;
            foreach (var z in zonas) { float q = (z.Caixa.center - p).sqrMagnitude; if (q < d) { d = q; melhor = z; } }
            return melhor;
        }

        public static BairroPop BairroEm(Vector3 p) { var z = Em(p); return z != null ? z.bairro : BairroPop.Vila; }
    }

    /// <summary>
    /// POP-12: parâmetros de nascer/sumir decodificados do pedpopulation.dat (120 bytes) do GTA IV.
    /// Teto global 120; anéis 15/25/40/75 m; remoção além de 77 m; fora da tela 30–35 m; intervalos 2–4 s e 5–7 s;
    /// 0,33 e 0,1 = os 33 % (objeto na mão) e 10 % (parar) do Ambient.dat. navmesh até 150 m (nav.dat).
    /// TRA-14 (proposta, não é número do GTA): carros nascem/somem fora do frustum e a mais de 80–120 m.
    /// </summary>
    [Serializable]
    public class ParametrosSpawn
    {
        public int tetoPedestres = 120;
        public float anelMin = 40f, anelMax = 75f;          // pedestre nasce entre 40 e 75 m, fora da vista
        public float removerAlem = 77f;                     // some além de 77 m quando fora da vista (POP-12; o pedido diz ~80)
        public float foraDaTelaMin = 30f, foraDaTelaMax = 35f;
        public Vector2 intervaloNascer = new Vector2(2f, 4f);       // um nascimento a cada 2–4 s no máximo
        public Vector2 intervaloNascerLento = new Vector2(5f, 7f);  // quando já está perto do teto
        public float chanceObjetoNaMao = 0.33f, chanceParar = 0.1f;
        public float carroSomeAlem = 120f, carroNasceAlem = 80f;     // TRA-14
        public float raioNavMesh = 150f;
        public static readonly ParametrosSpawn Padrao = new ParametrosSpawn();
    }

    /// <summary>Teste "fora da vista" comum (frustum + distância), igual à ideia do NoiteCidade.Escondido.</summary>
    public static class VistaCamera
    {
        static readonly Plane[] planos = new Plane[6];
        static int quadro = -1; static Camera cam;
        public static Camera Cam { get { Atualizar(); return cam; } }

        static void Atualizar()
        {
            if (quadro == Time.frameCount && cam != null) return;
            quadro = Time.frameCount; cam = Camera.main;
            if (cam != null) GeometryUtility.CalculateFrustumPlanes(cam, planos);
        }

        /// <summary>Verdadeiro se p está fora do frustum (com folga de raio) ou a mais de <paramref name="longe"/> m.</summary>
        public static bool Escondido(Vector3 p, float perto = 25f, float longe = 9999f, float raio = 2f)
        {
            Atualizar(); if (cam == null) return true;
            float d2 = (p - cam.transform.position).sqrMagnitude;
            if (d2 < perto * perto) return false;
            if (d2 > longe * longe) return true;
            return !GeometryUtility.TestPlanesAABB(planos, new Bounds(p + Vector3.up, new Vector3(raio, 2.2f, raio)));
        }

        public static Vector3 Olho { get { Atualizar(); return cam != null ? cam.transform.position : Vector3.zero; } }
    }
}
