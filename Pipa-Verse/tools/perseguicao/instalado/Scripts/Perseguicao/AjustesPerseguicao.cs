using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (Eduardo: "quando a pipa do jogador cair quero alguns NPCs correndo atrás da pipa e pegando ela... o jogador vai ter
    /// que brigar com ele pra pegar a pipa de volta... cachorros correndo atrás das pipas caídas... e atrás do jogador de bike/skate
    /// por uns 50 m"): TODOS os números da perseguição num lugar só. Os padrões abaixo valem se faltar o arquivo
    /// Resources/perseguicao_pipa.json (mesmos nomes de campo; só os campos presentes mudam). Não é MonoBehaviour.
    /// </summary>
    [System.Serializable]
    public class AjustesPerseguicao
    {
        /// <summary>Liga tudo (false = o jogo fica como antes).</summary>
        public bool ligado = true;

        /// <summary>12/11/2026: galope APROVADO (perseguicao_APROVADA_2026-11-12.blend) de uma raça: estado do Animator do cão
        /// (Cao_&lt;raca&gt;.controller) e <see cref="v"/> = velocidade (m/s) da almofada no apoio com o clipe a 1x, no espaço do Animator
        /// em escala 1 (medida no Unity: tools/perseguicao/unity_anim/perseg_anim_caes.cs). O jogo toca a v_real / (v · escala).</summary>
        [System.Serializable]
        public class Galope { public string raca; public string estado = "Galope8"; public float v = 8f; }

        /// <summary>Pose local (no pai) de um osso.</summary>
        [System.Serializable]
        public class OssoPose { public string osso; public Vector3 pos; public Quaternion rot = Quaternion.identity; }

        /// <summary>12/11/2026: cão correndo com a pipa na boca latindo (APROVADO): estado, velocidade do clipe (como <see cref="Galope"/>),
        /// a pipa presa no osso da mandíbula (DEF-jaw): <see cref="pos"/> = ponta de baixo da pipa (frente da vela) no espaço do osso,
        /// <see cref="rot"/> = giro da pipa relativo ao osso; <see cref="boca"/> = mandíbula entreaberta segurando a vareta (fora deste
        /// clipe o cão segura a boca assim enquanto carrega a pipa).</summary>
        [System.Serializable]
        public class BocaPipa { public string raca; public string estado = "GalopePipa"; public float v = 8f; public Vector3 pos; public Quaternion rot = Quaternion.identity; public OssoPose[] boca = new OssoPose[0]; }

        [System.Serializable]
        public class Ladrao
        {
            /// <summary>Quantos moradores largam o que fazem e correm atrás da pipa cortada do jogador (sorteado entre min e max).</summary>
            public int corredoresMin = 1, corredoresMax = 3;
            /// <summary>Raio (m, no chão) em volta de onde a pipa vai cair em que se procuram os moradores.</summary>
            public float raioCandidatos = 40f;
            /// <summary>Chance (0..1) de um candidato aceitar correr (a ficha pesa: energia e curiosidade somam até +0,3).</summary>
            public float chanceCorrer = 0.7f;
            /// <summary>Velocidade (m/s) correndo atrás da pipa que cai.</summary>
            public float velAtePipa = 4.6f;
            /// <summary>11/11/2026: o jogador encostou no ladrão (m, no chão) por <see cref="encurralarS"/> s → ele para, larga a pipa e briga (RevideNpc).</summary>
            public float distEncurralar = 1.6f, encurralarS = 0.25f;
            /// <summary>Quanto tempo (s) à frente se prevê o ponto de queda da pipa avoada (posição + vento × tempo, limitado).</summary>
            public float previsaoMaxS = 6f;
            /// <summary>Distância (m, raiz do morador até a pipa no chão) para começar a abaixar e pegar.</summary>
            public float distPegar = 0.9f;
            /// <summary>Instante (s) em que a mão chega no chão na animação aprovada "pegar_chao" (o mesmo das crianças, Missao.T_PEGA).</summary>
            public float tPegaMao = 2.03f;
            /// <summary>Fuga: galope com fôlego / cansado (m/s). O jogador corre a 5,2 m/s.</summary>
            public float velFuga = 4.9f, velCansado = 3.6f;
            /// <summary>Segundos de corrida com o fôlego cheio · segundos parado para recuperar o fôlego inteiro.</summary>
            public float folegoSegundos = 9f, recuperaSegundos = 4f;
            /// <summary>Destinos da fuga: pontos do NavMesh entre estas distâncias (m).</summary>
            public float fugaMin = 25f, fugaMax = 60f;
            /// <summary>Parado cansado, volta a fugir quando o jogador chega a esta distância (m).</summary>
            public float distAssusta = 6f;
            /// <summary>O jogador ficou mais longe que isto (m) por <see cref="desisteSegundos"/>: o ladrão some com a pipa (regra da pipa perdida).</summary>
            public float desisteDist = 70f, desisteSegundos = 12f;
            /// <summary>Tempo máximo (s) com a pipa na mão antes de sumir com ela (o jogador nunca alcança).</summary>
            public float maxComPipaSegundos = 180f;
            /// <summary>Correndo atrás da pipa: desiste se ela for parar a mais que isto (m) de onde ele começou.</summary>
            public float desisteAtePipaDist = 120f;
            /// <summary>Correndo atrás da pipa caída sem ninguém conseguir pegar (caminho fechado): desistem depois disto (s).</summary>
            public float maxCorrendoSegundos = 40f;
            /// <summary>Chegou a esta distância (m) da pipa no chão: é dele (começa a se ajustar para abaixar e pegar).</summary>
            public float distReivindicar = 1.8f;
            /// <summary>Raio (m) do "E resgatar a pipa" (o mesmo do resgate do poste).</summary>
            public float alcanceResgate = 2.4f;
            /// <summary>Pipa largada no chão ao lado do ladrão quando ele cai/briga: distância lateral (m) do corpo.</summary>
            public float pipaAoLado = 1.0f;
            /// <summary>Pipa na mão: folga (m) para fora da mão (lado de fora do corpo, a vela nunca encosta no tronco).</summary>
            public float pipaForaDaMao = 0.10f;
            /// <summary>Altura (m) acima da cabeça do ladrão do ponto da pipa no mapa/rótulo (fica fora do alcance do F de pegar do chão).</summary>
            public float marcadorAltura = 3.3f;
            /// <summary>Depois de cair, fica "rendido" (não pega de novo) por estes segundos antes de voltar ao que fazia.</summary>
            public float rendidoSegundos = 6f;
            /// <summary>12/11/2026: fugindo com a pipa = corrida APROVADA segurando a pipa no alto (Resources, clipe Humanoid Genies).</summary>
            public string correrPipaClipe = "AnimacoesJogadorGenies/morador_correr_pipa";
            /// <summary>Frações do ciclo da corrida com a pipa em que o pé DIREITO está apoiado (o passo é medido nelas, no avatar de cada morador).</summary>
            public Vector2 correrPipaApoio = new Vector2(0f, 0.2f);
            /// <summary>A pipa na mão nesta corrida (do Blender), no referencial da mão: e1 = mão→nó do dedo médio, e2 = nó do mindinho→nó do
            /// indicador (sem a parte de e1), e3 = e1×e2. <see cref="maoPipaAncora"/> = ponta de baixo da pipa (frente da vela) (m),
            /// <see cref="maoPipaCima"/> = direção da vareta, <see cref="maoPipaCostas"/> = costas da pipa; <see cref="maoPipaComp"/> = mão→nó do
            /// dedo médio no Blender (m): a âncora escala com a mão de cada avatar.</summary>
            public Vector3 maoPipaAncora = new Vector3(0.1204f, 0.0353f, -0.0616f), maoPipaCima = new Vector3(-0.299f, 0.053f, 0.953f), maoPipaCostas = new Vector3(0.175f, 0.985f, 0f);
            public float maoPipaComp = 0.1f;
        }

        [System.Serializable]
        public class CaoPipa
        {
            /// <summary>Raio (m) em volta de onde a pipa cai/está em que um cão de rua vai atrás.</summary>
            public float raio = 35f;
            /// <summary>Chance (0..1) de um cão ir atrás da pipa do jogador · de uma pipa de criança.</summary>
            public float chanceJogador = 0.8f, chanceNpc = 0.5f;
            /// <summary>Velocidade (m/s) correndo até a pipa (no mandado do Cap. 1: 5,5).</summary>
            public float velAtePipa = 5.5f;
            /// <summary>Distância (m, raiz do cão até a pipa) para abocanhar (Cap. 1: 1,3) e onde a raiz para antes da pipa (Cap. 1: 0,45).</summary>
            public float distPegar = 1.3f, boca = 0.45f;
            /// <summary>Fuga com a pipa do jogador: galope com fôlego / cansado (m/s), fôlego (s), recuperação (s) — os do Cachorro do Cap. 1.</summary>
            public float velFuga = 5.8f, velCansado = 4.2f, folegoSegundos = 6f, recuperaSegundos = 3.5f;
            /// <summary>Destinos da fuga (m).</summary>
            public float fugaMin = 30f, fugaMax = 70f;
            /// <summary>Parado (cansado), volta a fugir com o jogador a esta distância (m).</summary>
            public float distAssusta = 7f;
            /// <summary>O jogador chegou a esta distância (m) do cão: ele solta a pipa na frente e abana o rabo (sem briga com o animal).</summary>
            public float distSolta = 2.2f;
            /// <summary>Tempo máximo (s) fugindo com a pipa do jogador; depois solta onde está (a pipa fica caída lá, regra normal).</summary>
            public float maxFugaSegundos = 75f;
            /// <summary>Pipa de criança: brinca em volta de onde ela caiu (raio, m) por no máximo estes segundos; depois leva de volta ao
            /// ponto e solta lá (a criança, que corre para o ponto onde a pipa caiu — Missao.AtualizarPerseguicoes — chega e pega).</summary>
            public float brincarSegundos = 6f, brincarRaio = 4f;
            /// <summary>Pipa de criança: só vai se o dono (a criança) estiver a mais disto (m) da pipa (dá tempo de brincar).</summary>
            public float donoLonge = 25f;
            /// <summary>Pipa de criança: com o dono a esta distância (m) do ponto, o cão leva a pipa de volta ao ponto.</summary>
            public float donoVoltar = 16f;
            /// <summary>Pipa de criança: com o dono a esta distância (m) do cão, solta onde está (nunca disputa com a criança).</summary>
            public float donoSolta = 4.5f;
            /// <summary>Pipas de criança: só perto do jogador (m) — longe ninguém vê e as pipas longe nem são desenhadas.</summary>
            public float raioDoJogadorNpc = 90f;
            /// <summary>Galope: o clipe "Correr" do kit acompanha a velocidade (velocidade do pé medida em AnimaisCidade) até este múltiplo
            /// (só para quem NÃO tem o galope novo — o corgi — e abaixo de <see cref="galopeVelMin"/>).</summary>
            public float animVelMax = 3.8f;
            /// <summary>12/11/2026: galope de 8 m/s APROVADO por raça (cur, pastor, pug, chihuahua; o corgi não tem) e o cão com a pipa na boca.</summary>
            public Galope[] galopes = new Galope[0];
            public BocaPipa[] bocaPipa = new BocaPipa[0];
            /// <summary>Acima desta velocidade (m/s) o cão usa o galope novo na velocidade real (passada do clipe = velocidade do NavMeshAgent).</summary>
            public float galopeVelMin = 3f;
            /// <summary>Folga (m) da pipa para fora da boca (osso jaw do kit).</summary>
            public float pipaForaDaBoca = 0.10f;
            /// <summary>12/11/2026: altura (m) da pipa presa nos dentes — a do Blender APROVADO (Pipa_modelo 0,62 m); a pipa do jogo (1,1 m)
            /// entrava 86 mm no cão e no chão. Volta ao tamanho normal ao sair da boca.</summary>
            public float alturaPipaBoca = 0.62f;
            /// <summary>Altura (m) acima do cão do ponto da pipa no mapa/rótulo enquanto ele carrega (fora do alcance do F).</summary>
            public float marcadorAltura = 3.3f;
        }

        [System.Serializable]
        public class CaoJogador
        {
            /// <summary>Passando a esta distância (m) de um cão (a pé correndo, de bike ou de skate).</summary>
            public float raioPassar = 7f;
            /// <summary>A pé: só conta como "correndo" acima desta velocidade (m/s).</summary>
            public float velCorrendoAPe = 3.6f;
            /// <summary>A pé correndo: chance (0..1) por passagem de o cão correr atrás. De bike/skate é sempre.</summary>
            public float chanceAPe = 0.25f;
            /// <summary>Distância (m, medida do ponto onde o cão começou) até ele desistir e voltar.</summary>
            public float distanciaMax = 50f;
            /// <summary>Tempo máximo (s) de perseguição (o jogador parou ao lado, por exemplo).</summary>
            public float maxSegundos = 25f;
            /// <summary>11/11/2026: o cão desiste se ficar mais longe que isto (m) do jogador (a bike o deixou para trás).</summary>
            public float distLargar = 45f;
            /// <summary>Velocidade máxima do cão (m/s) e quanto ele corre acima da velocidade do jogador.</summary>
            public float velMax = 8f, velAcimaDoJogador = 0.4f;
            /// <summary>Lugar do cão em relação ao jogador: atrás (m) e ao lado (m) — nunca encosta.</summary>
            public float atras = 2.0f, lado = 1.1f;
            /// <summary>Menor distância (m, centro a centro) do cão ao jogador/bike.</summary>
            public float distMin = 1.3f;
            /// <summary>Latido a cada [min, max] s enquanto persegue.</summary>
            public float latidoMin = 0.5f, latidoMax = 1.3f;
            /// <summary>Volume do latido e distância (m) de volume cheio / máxima.</summary>
            public float latidoVol = 0.8f, latidoDistMin = 4f, latidoDistMax = 60f;
            /// <summary>Depois de perseguir, o mesmo cão espera isto (s) para perseguir de novo.</summary>
            public float esperaCao = 40f;
            /// <summary>No máximo quantos cães perseguem o jogador ao mesmo tempo.</summary>
            public int maxJuntos = 2;
            /// <summary>Velocidade (m/s) voltando ao lugar.</summary>
            public float velVolta = 1.4f;
        }

        public Ladrao ladrao = new Ladrao();
        public CaoPipa caoPipa = new CaoPipa();
        public CaoJogador caoJogador = new CaoJogador();

        static AjustesPerseguicao atual;
        /// <summary>Os ajustes do jogo (carregados uma vez, do Resources, na primeira leitura).</summary>
        public static AjustesPerseguicao Atual => atual ?? (atual = Carregar());

        public static AjustesPerseguicao Carregar()
        {
            var padrao = new AjustesPerseguicao();
            var ta = Resources.Load<TextAsset>("perseguicao_pipa");
            if (ta != null) { try { JsonUtility.FromJsonOverwrite(ta.text, padrao); } catch (System.Exception e) { Debug.LogWarning("perseguicao_pipa.json: " + e.Message); } }
            else Debug.LogWarning("[Perseguicao] falta Resources/perseguicao_pipa.json; usando os padrões do código");
            return padrao;
        }
    }
}
