using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// MUN-08/09 + VEI-19 — Ficha de um TIPO de objeto de rua com os números do GTA IV:
    /// object.dat (massa, limite para arrancar, resposta especial, % submerso) e fragments\*.tune (strength, minDamageForce,
    /// damageHealth, nº de pedaços). Unidade de força = a do object.dat/.tune; impulso em N·s = força × <see cref="TabelaObjetosRua.escalaForca"/>.
    /// </summary>
    [Serializable]
    public class FichaObjetoRua
    {
        [Tooltip("Nome do tipo (aparece no relatório e no gerador).")] public string tipo = "Novo";
        [Tooltip("De onde vieram os números (arquivo/objeto do GTA IV).")] [TextArea(1, 3)] public string origemGTA = "";
        [Tooltip("Expressões regulares testadas no NOME do GameObject (sem diferenciar maiúsculas).")] public string[] nomes = new string[0];
        [Tooltip("Se o caminho na hierarquia contém um destes textos, NÃO instala (ex.: postes com fiação).")] public string[] excluirCaminho = new string[0];

        [Header("object.dat — arrancar do chão")]
        [Tooltip("false = fixo para sempre (minMoveForce −1 e strength −1 no GTA).")] public bool tomba = true;
        [Tooltip("Massa depois de solto (kg).")] public float massa = 25f;
        [Tooltip("Limite para arrancar (unidade do object.dat). 0 = qualquer toque.")] public float limiteArrancar = 10f;
        public RespostaObjeto resposta = RespostaObjeto.CaixaPequena;
        [Tooltip("Elasticidade 0–1.")] public float elasticidade = 0.2f;
        [Tooltip("% submerso: > 100 flutua.")] public float percentSubmerso = 80f;
        [Tooltip("Resistência do ar (arrasto linear).")] public float resistenciaAr = 0.05f;

        [Header("fragments .tune — quebrar")]
        public bool quebra = false;
        [Tooltip("strength: força (unid. .tune) que quebra de uma vez. −1 = não quebra.")] public float resistencia = -1f;
        [Tooltip("minDamageForce: abaixo disto não tira vida.")] public float danoMinimo = 10f;
        [Tooltip("damageHealth: vida acumulada; zerou, quebra.")] public float vida = 100f;
        [Tooltip("Nº de pedaços da fratura procedural (sem pedaços prontos).")] [Range(2, 16)] public int pedacos = 6;
        [Tooltip("Pedaços somem (encolhendo) depois de N s. 0 = ficam até o teto de pedaços.")] public float sumirPedacosApos = 12f;

        [Header("Depois de solto")]
        [Tooltip("Parado no chão vira obstáculo do NavMesh (NavMeshObstacle com recorte): NPC contorna.")] public bool viraObstaculo = true;
        [Tooltip("Objeto inteiro derrubado some depois de N s (0 = fica, como no GTA).")] public float sumirInteiroApos = 0f;

        [Header("Som e partícula (opcionais; vazio = pancada genérica do BancoSons)")]
        public AudioClip[] somBatida = new AudioClip[0];
        public AudioClip[] somQuebra = new AudioClip[0];
        [Tooltip("Prefab de partícula tocado na quebra (opcional).")] public GameObject particulaQuebra;
        [Range(0.3f, 2f)] public float tomSom = 1f;

        [Header("Gerador de calçada (menu do Editor)")]
        [Tooltip("Caminhos de prefab (Assets/...) ou 'cena:<regex do nome>' para clonar um objeto que já está na cena.")]
        public string[] modelosGerador = new string[0];
        [Tooltip("Folga livre em volta (m) que o gerador exige.")] public float folgaGerador = 0.4f;
        [Tooltip("Gira de frente para a rua (bancos/placas) em vez de giro aleatório.")] public bool alinharComRua = false;

        [NonSerialized] Regex[] rx;
        public bool Casa(string nome, string caminho)
        {
            if (rx == null)
            {
                rx = new Regex[nomes.Length];
                for (int i = 0; i < nomes.Length; i++) rx[i] = new Regex(nomes[i], RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
            bool ok = false;
            foreach (var r in rx) if (r.IsMatch(nome)) { ok = true; break; }
            if (!ok) return false;
            if (caminho != null) foreach (var e in excluirCaminho) if (!string.IsNullOrEmpty(e) && caminho.IndexOf(e, StringComparison.OrdinalIgnoreCase) >= 0) return false;
            return true;
        }
        /// <summary>Casa só pelo nome (ignora a exclusão por caminho).</summary>
        public bool CasaNome(string nome) => Casa(nome, null);
    }

    /// <summary>
    /// Tabela por tipo de objeto de rua (ScriptableObject). Em Play é lida de Resources/GTA4/TabelaObjetosRua; se o asset não existir,
    /// usa os padrões abaixo (<see cref="Padrao"/>). Menu: PipaVerse ▸ GTA4 ▸ Objetos de rua ▸ Criar tabela (asset).
    /// </summary>
    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Tabela de objetos de rua", fileName = "TabelaObjetosRua")]
    public class TabelaObjetosRua : ScriptableObject
    {
        [Tooltip("Chave geral: desligado = o instalador não põe nada na cena.")] public bool ligado = true;
        [Tooltip("N·s por unidade de força do object.dat/.tune (10: cone cai com alguém andando rápido; poste 240 só com carro).")]
        public float escalaForca = 10f;
        [Tooltip("Coeficiente de restituição usado no impulso do carro: J = m_reduzida × v × (1 + e).")] public float restituicaoCarro = 0.3f;
        [Tooltip("Máximo de pedaços soltos ao mesmo tempo (os mais velhos somem antes).")] public int tetoPedacos = 160;
        [Tooltip("Tempo para um pedaço encolher e sumir (s).")] public float duracaoSumir = 0.8f;
        [Tooltip("Pedaço menor que isto (m, maior lado) nem nasce.")] public float pedacoMinimo = 0.03f;
        public List<FichaObjetoRua> fichas = new List<FichaObjetoRua>();

        static TabelaObjetosRua atual;
        public static TabelaObjetosRua Atual
        {
            get
            {
                if (atual != null) return atual;
                atual = Resources.Load<TabelaObjetosRua>("GTA4/TabelaObjetosRua");
                if (atual == null || atual.fichas == null || atual.fichas.Count == 0) { atual = CreateInstance<TabelaObjetosRua>(); atual.name = "TabelaObjetosRua (padrão)"; atual.Padrao(); }
                return atual;
            }
        }

        public FichaObjetoRua Achar(string nome, string caminho)
        {
            foreach (var f in fichas) if (f.Casa(nome, caminho)) return f;
            return null;
        }
        public FichaObjetoRua PorTipo(string tipo) { foreach (var f in fichas) if (f.tipo == tipo) return f; return null; }

        static FichaObjetoRua F(string tipo, string origem, params string[] nomes) => new FichaObjetoRua { tipo = tipo, origemGTA = origem, nomes = nomes };

        /// <summary>
        /// Padrões com os números do GTA IV (gta4_re/05_jogador_mundo.md MUN-08/09 e 01_veiculos.md VEI-19).
        /// Itens que não existem no GTA (cones de linha, engradado plástico) vão por analogia e estão marcados.
        /// </summary>
        public void Padrao()
        {
            ligado = true; escalaForca = 10f; restituicaoCarro = 0.3f; tetoPedacos = 160; duracaoSumir = 0.8f; pedacoMinimo = 0.03f;
            fichas = new List<FichaObjetoRua>();
            FichaObjetoRua f;

            f = F("Lixeira", "object.dat lixeira de rua (arranca 10, flutua 120 %) + cj_bin_1.tune: 9 pedaços de 3,5 kg, strength 100, minMoveForce 0", @"^Lixeira");
            f.massa = 31.5f; f.limiteArrancar = 10; f.resposta = RespostaObjeto.CaixaPequena; f.percentSubmerso = 120; f.elasticidade = 0.25f;
            f.quebra = true; f.resistencia = 100; f.danoMinimo = 10; f.vida = 100; f.pedacos = 9; f.sumirPedacosApos = 15;
            f.modelosGerador = new[] { "cena:^Lixeira" }; f.folgaGerador = 0.35f; fichas.Add(f);

            f = F("BancoPraca", "cj_bench.tune: 65–605 kg, minMoveForce 10–20, strength 60, minDamage 100 / vida 1000; VEI-19: 20 kg + pedaços de 4,4 kg",
                  @"^Banco(_passeio)?([._ ]\d+)*$");
            f.massa = 120; f.limiteArrancar = 60; f.resposta = RespostaObjeto.CaixaGrande; f.elasticidade = 0.1f; f.percentSubmerso = 50;
            f.quebra = true; f.resistencia = 60; f.danoMinimo = 100; f.vida = 1000; f.pedacos = 5; f.sumirPedacosApos = 20;
            f.modelosGerador = new[] { "cena:^Banco_passeio" }; f.alinharComRua = true; f.folgaGerador = 0.5f; fichas.Add(f);

            f = F("BancoParque", "cj_bench.tune (mesmos números do banco de praça)", @"^Banco_(alameda|bosque|palco)");
            f.massa = 120; f.limiteArrancar = 60; f.resposta = RespostaObjeto.CaixaGrande; f.elasticidade = 0.1f; f.percentSubmerso = 50;
            f.quebra = true; f.resistencia = 60; f.danoMinimo = 100; f.vida = 1000; f.pedacos = 5; f.sumirPedacosApos = 20; fichas.Add(f);

            f = F("BancoMadeira", "cj_fence_5 / banco de madeira (.tune madeira: strength 25, minMoveForce 15–20)", @"^Banco_madeira");
            f.massa = 40; f.limiteArrancar = 15; f.resposta = RespostaObjeto.CaixaGrande; f.elasticidade = 0.15f; f.percentSubmerso = 90;
            f.quebra = true; f.resistencia = 25; f.danoMinimo = 10; f.vida = 100; f.pedacos = 5; f.sumirPedacosApos = 15; fichas.Add(f);

            f = F("PosteLuz", "object.dat vegaslampost: 700 kg, arranca 240, resposta 1 (dobra na base e cai); bm_nylamp.tune: strength −1 (não estilhaça)",
                  @"^Poste(_rua|_praca|_alameda|_bosque|_contorno|_palco)?([._ ]\d+)*$");
            f.excluirCaminho = new[] { "Bairro_Vila", "Bairro_LajeNova" };   // postes da rede elétrica (fios/ramais): fixos, como os postes de luz com fio no GTA
            f.massa = 700; f.limiteArrancar = 240; f.resposta = RespostaObjeto.Poste; f.elasticidade = 0.05f; f.percentSubmerso = 50;
            f.quebra = false; f.resistencia = -1; f.pedacos = 0; f.viraObstaculo = true; fichas.Add(f);

            f = F("PlacaRua", "object.dat placa 30 kg, resposta 1 (poste); bm_ny_sign_01.tune: 20+15 kg, strength 25/15, some ao morrer; minMoveForce 15",
                  @"^(PlacaRua|SM_SignPost|SM_Sign_)");
            f.massa = 35; f.limiteArrancar = 15; f.resposta = RespostaObjeto.Poste; f.elasticidade = 0.1f;
            f.quebra = true; f.resistencia = 25; f.danoMinimo = 10; f.vida = 100; f.pedacos = 3; f.sumirPedacosApos = 10; f.sumirInteiroApos = 0;
            f.modelosGerador = new[] { "Assets/BluBlu Games/Low Poly Forest Mini Pack/Prefabs/SM_SignPost_01.prefab" }; f.alinharComRua = true; fichas.Add(f);

            f = F("EngradadoPlastico", "analogia: caixa pequena do object.dat (resposta 2), arranca com qualquer toque; plástico estilhaça fácil (strength 5)",
                  @"^[Ee]ngradado_plastico");
            f.massa = 2.5f; f.limiteArrancar = 0; f.resposta = RespostaObjeto.CaixaPequena; f.elasticidade = 0.35f; f.percentSubmerso = 150;
            f.quebra = true; f.resistencia = 5; f.danoMinimo = 2; f.vida = 20; f.pedacos = 4; f.sumirPedacosApos = 10;
            f.modelosGerador = new[] { "cena:^[Ee]ngradado_plastico" }; f.folgaGerador = 0.25f; fichas.Add(f);

            f = F("EngradadoMadeira", "cj_crate / caixa pequena: arranca com qualquer toque; madeira (strength 3, como garrafas e caixas frágeis)",
                  @"^[Ee]ngradado_madeira");
            f.massa = 8; f.limiteArrancar = 0; f.resposta = RespostaObjeto.CaixaPequena; f.elasticidade = 0.15f; f.percentSubmerso = 120;
            f.quebra = true; f.resistencia = 3; f.danoMinimo = 2; f.vida = 20; f.pedacos = 6; f.sumirPedacosApos = 10;
            f.modelosGerador = new[] { "cena:^[Ee]ngradado_madeira" }; f.folgaGerador = 0.25f; fichas.Add(f);

            f = F("ConesLinha", "analogia: caixa pequena leve (pilha de cones de linha de pipa); não quebra", @"^[Cc]ones_linha");
            f.massa = 3; f.limiteArrancar = 0; f.resposta = RespostaObjeto.CaixaPequena; f.elasticidade = 0.3f; f.percentSubmerso = 150;
            f.quebra = false; f.viraObstaculo = false; fichas.Add(f);

            f = F("Mesa", "caixa grande do object.dat (resposta 3); madeira .tune strength 25, minDamage 10, vida 100",
                  @"^(Mesa([._ ]\d+)*$|Barraca_\d+_mesa|Mesa_barracas_\d+_peca)");
            f.massa = 25; f.limiteArrancar = 5; f.resposta = RespostaObjeto.CaixaGrande; f.elasticidade = 0.1f; f.percentSubmerso = 90;
            f.quebra = true; f.resistencia = 25; f.danoMinimo = 10; f.vida = 100; f.pedacos = 4; f.sumirPedacosApos = 15; fichas.Add(f);

            f = F("Vaso", "object.dat efeito 20 (estilhaça): vaso de planta 30 kg, arranca 10; cerâmica strength 3",
                  @"^(Vaso([._ ]\d+)*$|vaso_)");
            f.massa = 30; f.limiteArrancar = 10; f.resposta = RespostaObjeto.CaixaPequena; f.elasticidade = 0.05f; f.percentSubmerso = 60;
            f.quebra = true; f.resistencia = 3; f.danoMinimo = 2; f.vida = 30; f.pedacos = 6; f.sumirPedacosApos = 12;
            f.modelosGerador = new[] { "Assets/PipaVerse/Cenario/vasos/vaso_folhagem.prefab", "Assets/PipaVerse/Cenario/vasos/vaso_arbusto.prefab", "Assets/PipaVerse/Cenario/vasos/vaso_palmeirinha.prefab" };
            f.folgaGerador = 0.3f; fichas.Add(f);

            f = F("GradeMetal", "cj_fence_4/6/7/8.tune: 200–1 700 kg, minMoveForce 800, strength 800 (só batida forte de carro); resposta 4 (cerca solta por painel)",
                  @"^Cerca_grade");
            f.massa = 200; f.limiteArrancar = 800; f.resposta = RespostaObjeto.Cerca; f.elasticidade = 0.05f; f.percentSubmerso = 30;
            f.quebra = false; f.viraObstaculo = true; fichas.Add(f);

            f = F("CercaMadeira", "cj_fence_5_*.tune: 40–125 kg, minMoveForce 17–25, strength 25, minDamage 100 / vida 1000", @"^(CercaMadeira|SM_Fence_)");
            f.massa = 80; f.limiteArrancar = 20; f.resposta = RespostaObjeto.Cerca; f.elasticidade = 0.1f; f.percentSubmerso = 90;
            f.quebra = true; f.resistencia = 25; f.danoMinimo = 100; f.vida = 1000; f.pedacos = 4; f.sumirPedacosApos = 15; fichas.Add(f);
        }
    }
}
