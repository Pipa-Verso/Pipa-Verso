using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Reelo Bikes, Reelo Skate e pistas de skate no mapa (17/10/2026, aprovado pelo Eduardo: 6 lojas — Bikes e Skate na Vila
    /// Reelo, na Laje Nova e no Centro — e uma pista de skate por bairro, todas marcadas no mapa). A cena guarda um marcador por
    /// lugar em Pontos ("loja_bikes_&lt;bairro&gt;", "loja_skate_&lt;bairro&gt;", "pista_skate_&lt;bairro&gt;"), na porta da loja (ou no
    /// centro da pista) com a frente virada para a rua; aqui cada um vira um selo no mapa/GPS e, nas lojas, o balcão do caixa
    /// ganha o "E comprar", que abre o menu da loja (Inventario: abas Manobras, Peças, Visual e Serviços).
    /// 03/11/2026 (Eduardo, vídeo "Lojas": "para entrar é só chegar na porta e apertar E"): cada loja ganha na porta o
    /// "E entrar na Reelo Bikes/Skate", que leva o jogador para dentro (logo depois da porta, de frente para o balcão); lá
    /// dentro o "E comprar" do balcão continua sendo o caminho da compra. O vendedor vai para o PISO atrás do balcão
    /// (<see cref="LojaVitrineRodas"/>; antes ficava em cima do balcão) e as bikes expostas (vitrine e bicicletário da calçada)
    /// ganham "E ver esta bike", que abre a loja na aba Visual ("essas bikes não dá para pegar").
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Frente do balcão do caixa (lado do cliente; o vendedor fica atrás, junto da parede do fundo): x +3,2, −1,95 da porta.</summary>
        static readonly Vector3 BALCAO_LOCAL = new Vector3(3.2f, 0f, -1.95f);
        /// <summary>03/11/2026: "E entrar" da porta — ponto na calçada (z +); chegada logo depois da porta (z −).</summary>
        static readonly Vector3 PORTA_FORA_LOCAL = new Vector3(0f, 0f, 0.9f), CHEGADA_LOCAL = new Vector3(0f, 0f, -1.3f);
        /// <summary>03/11/2026: alcance do "E entrar" da porta e do "E ver esta bike".</summary>
        const float ALCANCE_PORTA = 2.2f, ALCANCE_BIKE_EXPOSTA = 1.9f;
        /// <summary>03/11/2026: materiais de quadro das bikes expostas no modelo da loja (uma bike por cor; as rodas são "Tire").</summary>
        static readonly string[] CORES_QUADRO_EXPOSTAS = { "Red", "Blue", "Lilac", "Green", "Yellow", "Orange", "Pink" };
        /// <summary>03/11/2026: quadro maior que isto (m) é mais de uma bike da mesma cor: divide em pontos a cada PASSO_BIKE_EXPOSTA.</summary>
        const float BIKE_EXPOSTA_MAX = 2.6f, PASSO_BIKE_EXPOSTA = 1.3f;

        static string NomeBairro(string id)
        {
            if (id.EndsWith("_vila")) return "Vila Reelo";
            if (id.EndsWith("_laje")) return "Laje Nova";
            if (id.EndsWith("_centro")) return "Centro";
            return "";
        }

        /// <summary>Sufixo do nome do vendedor na cena (tools/ue/rs/rodas_vendedores.cs: "Vendedor da Reelo Bikes Vila").</summary>
        static string BairroCurto(string id) => id.EndsWith("_vila") ? "Vila" : id.EndsWith("_laje") ? "Laje" : "Centro";

        void ConfigurarLojasRodas()
        {
            var pontos = GameObject.Find("Pontos");
            if (pontos == null) return;
            var raizModelos = GameObject.Find("Lojas_Rodas");
            foreach (Transform t in pontos.transform)
            {
                string id = t.name;
                bool bikes = id.StartsWith("loja_bikes_"), sk = id.StartsWith("loja_skate_"), pista = id.StartsWith("pista_skate_");
                if (!bikes && !sk && !pista) continue;
                string bairro = NomeBairro(id);
                string nome = (bikes ? "Reelo Bikes" : sk ? "Reelo Skate" : "Pista de skate") + (bairro != "" ? " · " + bairro : "");
                gps?.Marcador(id, nome, pista ? "lazer" : "loja", t.position, bikes ? "loja_bikes" : sk ? "loja_skate" : "pista_skate");
                if (pista) continue;
                string loja = bikes ? "bicicletaria" : "skate";
                string nomeLoja = bikes ? "Reelo Bikes" : "Reelo Skate";
                var balcao = t.TransformPoint(BALCAO_LOCAL);
                var comprar = Interativos.Criar($"comprar_{id}", balcao, "comprar na " + nomeLoja, 1.8f, () =>
                {
                    if (tela != TelaDemo.Jogo || MotorHistoria.EmCena) return;
                    AbrirLoja(loja);
                });

                // 03/11/2026: porta = E entrar (direto, sem falar com ninguém); vendedor no piso; dentro/fora para o aviso da pipa
                var vitrine = t.gameObject.GetComponent<LojaVitrineRodas>();
                if (vitrine == null) vitrine = t.gameObject.AddComponent<LojaVitrineRodas>();
                vitrine.balcaoMundo = balcao;
                vitrine.comprar = comprar;
                vitrine.nomeVendedor = $"Vendedor da {nomeLoja} {BairroCurto(id)}";
                vitrine.modelo = raizModelos != null ? raizModelos.transform.Find("PF_" + id) : null;
                vitrine.entrar = Interativos.Criar($"entrar_{id}", t.TransformPoint(PORTA_FORA_LOCAL), "entrar na " + nomeLoja, ALCANCE_PORTA,
                    () => EntrarLojaVitrine(vitrine, nomeLoja));
                if (bikes && vitrine.modelo != null) CriarBikesExpostas(id, vitrine.modelo);
            }
        }

        /// <summary>03/11/2026: entra na loja de vitrine pela porta (escurece e aparece logo depois da porta, de frente para o balcão).</summary>
        void EntrarLojaVitrine(LojaVitrineRodas v, string nomeLoja)
        {
            if (v == null || emTransicao || DentroDeLoja || jogador.congelado || tela != TelaDemo.Jogo || MotorHistoria.EmCena) return;
            if (!estado.introConcluida) { hud.Toast("Primeiro fala com o Digo, ele tá te esperando!", "neutro", 2f); return; }
            var chegada = v.PontoEntrada(CHEGADA_LOCAL);
            var olhar = v.balcaoMundo - chegada; olhar.y = 0f;
            if (olhar.sqrMagnitude < 1e-4f) olhar = -v.transform.forward;
            olhar.Normalize();
            StartCoroutine(Transicao(() =>
            {
                if (pipa != null) pipa.Guardar();
                jogador.Teleportar(chegada);
                jogador.Virar(Tri.YawDe(olhar));
                rig.yaw = Mathf.Atan2(olhar.x, -olhar.z);   // mesma convenção do EntrarInterior
                hud.Toast(nomeLoja, "neutro", 1.6f);
            }));
        }

        /// <summary>
        /// 03/11/2026: bikes expostas no modelo da loja (vitrine e bicicletário da calçada) viram "E ver esta bike": abre a
        /// Reelo Bikes na aba Visual. As bikes são parte da malha (sem leitura), então o lugar vem dos limites de cada submalha
        /// com material de quadro (uma cor por bike).
        /// </summary>
        void CriarBikesExpostas(string id, Transform modelo)
        {
            var pontos = new List<Vector3>();
            foreach (var mr in modelo.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mats = mr.sharedMaterials;
                var malha = mf.sharedMesh;
                for (int s = 0; s < malha.subMeshCount && s < mats.Length; s++)
                {
                    if (mats[s] == null || !EhCorQuadro(mats[s].name)) continue;
                    var b = malha.GetSubMesh(s).bounds;
                    Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
                    for (int i = 0; i < 8; i++)
                    {
                        var w = mf.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                        mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w);
                    }
                    var tam = mx - mn;
                    float y = Mathf.Min((mn.y + mx.y) * 0.5f, modelo.position.y + 0.6f);   // perto da altura do jogador (bike na parede também)
                    bool emX = tam.x >= tam.z;
                    float comp = emX ? tam.x : tam.z;
                    int n = comp > BIKE_EXPOSTA_MAX ? Mathf.CeilToInt(comp / PASSO_BIKE_EXPOSTA) : 1;
                    for (int k = 0; k < n; k++)
                    {
                        float f = n == 1 ? 0.5f : (k + 0.5f) / n;
                        var p = new Vector3(emX ? Mathf.Lerp(mn.x, mx.x, f) : (mn.x + mx.x) * 0.5f, y, emX ? (mn.z + mx.z) * 0.5f : Mathf.Lerp(mn.z, mx.z, f));
                        bool perto = false;
                        foreach (var q in pontos) if ((q - p).sqrMagnitude < 0.36f) { perto = true; break; }
                        if (!perto) pontos.Add(p);
                    }
                }
            }
            for (int i = 0; i < pontos.Count; i++)
                Interativos.Criar($"bike_exposta_{id}_{i}", pontos[i], "ver esta bike na Reelo Bikes", ALCANCE_BIKE_EXPOSTA, () =>
                {
                    if (tela != TelaDemo.Jogo || MotorHistoria.EmCena) return;
                    AbrirLoja("bicicletaria");
                    if (inventario.Aberto) inventario.IrParaAba("visual");
                });
        }

        static bool EhCorQuadro(string material)
        {
            foreach (var c in CORES_QUADRO_EXPOSTAS) if (material == c || material.StartsWith(c + " ")) return true;
            return false;
        }
    }
}
