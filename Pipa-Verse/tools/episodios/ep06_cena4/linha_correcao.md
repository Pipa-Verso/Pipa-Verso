# Linha da pipa — correção do cotovelo (A) e do trecho da mão (B) — 04/12/2026 (revisão 3: meio-termo, linha frouxa v2 medida no corte43)

> **Aplicar agora:** A1/A2a já aplicadas pelo coordenador (folgaMinLinha 0,0002 + folgaCatTetoLinha 0,003 + folgaMaxLinha 0,05), B (trecho), e a **frouxa v2 (V1–V4)**. A2b–A2e (flexão na física) foram retiradas.

Nada foi gravado em Assets, nada compilado, nada rodado no Unity. As contas são da porta em Python (fora do Unity):
- projeção da câmera de 1ª pessoa;
- simulação de bancada da corda de 33 pontos.

Medida no Play: `tools/ue/rs/ep6_linha_conta.cs` (só leitura).

> **Esta revisão substitui a A da versão anterior.** A barriga mínima NÃO é mais apagada: `folgaMinLinha` vai de 0,006 para **0,003**
> (meio-termo pela conta, A.1). `FOLGA_MIN_NUMERICA` e a linha 198 ficam como estão. Entram a folga máxima 0,18 → 0,05 e a flexão da
> linha frouxa (A.2). A parte B é a mesma.

---

## A.1 — Linha esticada: meio-termo "maleável × sem cotovelo"

### Causa (com números)
- `folgaMinLinha = 0,006` impõe uma flecha de 4,74% de s: **1,59 m em 33,5 m**. É a barriga de uma linha de 1,7 N, mas a pipa puxa 24–30 N
  (`folga.txt`).
- Vista da mão (câmera a ~0,3 m da ponta da linha), um ponto na fração t cai na tela a y ≈ (b·(1−t) + 4h·t(1−t))/(D·t). Perto da pipa o
  termo da barriga (4h = 6,4 m) é ~20× o da distância mão–olho (b ≈ 0,3 m).
- Por isso a linha sai da pipa **na vertical da tela**, desce ~1/4 da tela, vira 35–40° (50–70° com a mão mais para o lado) e segue reta
  até a mão. Os 85–90% do comprimento mais perto da pipa cabem nos primeiros ~15% da tela.

### Conta do meio-termo
- Situação da tomada: pipa a 33,5 m, 18° acima do centro da tela, vento 7 m/s, câmera 60°, 1920×1080.
- 36 casos: elevação 40/45/55° × pipa −15/0/8/15° de lado × 3 posições da pinça, (0,15; −0,30; 0,40), (0,30; −0,25; 0,45) e
  (0,22; −0,35; 0,35) m no referencial da câmera.
- "Giro na tela a cada 10% do comprimento" = maior mudança de direção, na tela, entre dois pontos separados por 10% do comprimento da linha.

| folga mínima | barriga em 33,5 m | pior giro na tela / 10% do comprimento | saída da pipa (graus da vertical, mín–máx) | passa ≤ 10°? |
|---|---|---|---|---|
| 0,0001 | 0,20 m | 3,4° | 0–24° | sim |
| 0,0005 | 0,46 m | 5,3° | 0–18° | sim |
| 0,001 | 0,64 m | 6,5° | 0–16° | sim |
| 0,002 | 0,91 m | 8,0° | 0–14° | sim |
| **0,003** | **1,12 m** | **9,1°** | 0–14° | **sim (o maior da lista)** |
| 0,0035 | 1,20 m | 9,6° | — | sim |
| 0,004 | 1,29 m | 10,1° | — | não (limite ≈ 0,0039) |
| 0,006 (hoje) | 1,58 m | 11,6° | 0–13° | não |

O pior caso em todos é a pipa a 40° de elevação, 15° de lado, pinça (0,30; −0,25; 0,45): 0,003 dá 9,13°.

**Valor escolhido: 0,003.** É o maior da lista que passa em todos os casos, com 0,9° de margem. Dá 1,12 m de barriga em 33,5 m (2/3 da
de hoje), então a linha continua curva, não vira vareta. Em 3D o giro é ≤ 1,4° a cada 10%. A tensão equivalente é 2,4 N, c = √(T/μ) = 58 m/s:
a onda corre pela linha como hoje.

**Ressalva:** se o critério for "10% do comprimento DESENHADO na tela" (a janela medida em pixels, não no comprimento da linha), nenhum
valor passa, nem a catenária física pura (0,00001 dá 13,4°; 0,003 dá 24,5°). Os 85–90% do comprimento junto da pipa cabem em ~10% da
tela, então a curva da barriga cai sempre numa janela curta de pixels. É a perspectiva, que uma câmera de verdade também vê. Por isso a
conta usa a janela no comprimento da linha.

### Edição A1
**`PipaVerse-Unity63/Assets/PipaVerse/Scripts/AjustesPipaJogador.cs`, linhas 85–89**

ANTIGO:
```csharp
        // 04/12/2026: 0,6% ⇒ barriga mínima h = √(3·s·0,006·s/8) = 4,74% da distância: 1,42 m em 30 m, 2,37 m em 50 m, 3,79 m em
        // 80 m — a linha esticada não vira vareta. É a catenária h = q·s²/(8T) (q ≈ 19 mN/m) de uma tensão T = q·s/0,379: 1,5 N em
        // 30 m, 4,1 N em 80 m; acima disso (a pipa do jogo puxa 10–20 N) a conta pela tensão daria menos e vale este mínimo.
        [Tooltip("Folga mínima (fração da distância): 0,6% = barriga de 4,7% da distância (1,4 m em 30 m, 3,8 m em 80 m) mesmo com a pipa puxando forte.")]
        [Range(0f, 0.05f)] public float folgaMinLinha = 0.006f;
```
NOVO:
```csharp
        // 04/12/2026 (ep. 6, cotovelo perto da pipa): 0,6% → 0,3%. Com 0,6% (barriga 1,58 m em 33,5 m) a linha, vista da mão na 1ª pessoa,
        // saía da pipa caindo na vertical da tela e dobrava (giro de até 11,6° a cada 10% do comprimento, na tela). Conta de 36 posições
        // da tomada (pipa a 40–55°, ±15° de lado, 3 posições da pinça): 0,3% = barriga 1,12 m em 33,5 m, pior giro 9,1°/10% (critério
        // ≤ 10°; o limite é 0,39%) — continua curva (não vareta) e sem cotovelo. h = √(3·s·0,003·s/8) = 3,35% de s.
        [Tooltip("Folga mínima (fração da distância): 0,3% = barriga de 3,35% da distância (1,1 m em 33 m) — maior valor sem cotovelo na 1ª pessoa (≤ 10° a cada 10% da linha, na tela).")]
        [Range(0f, 0.05f)] public float folgaMinLinha = 0.003f;
```
(O componente é criado por `AddComponent` em JogoPipaJogabilidade.cs:22. Não há `folgaMinLinha` serializada em cena nem prefab, então
o valor novo do código vale.)

---

## A.2 — Linha frouxa e pipa virando (os picos de 15–38° no ângulo entre trechos vizinhos)

### O que os u.txt mostram
| quadros | taut | sobra | ang | angPipa (k ≥ 22) |
|---|---|---|---|---|
| corte41 149–165 / corte42 264–279 (afrouxando) | 0,8 → 0,00 | 0,4 → 3,0 m | até 28° | até 28° |
| corte41 266–276 / corte42 377–385 (pipa virando; vx do viewport 0,34 → 0,60 em 8 quadros) | 0 | 14,5–15,1 m | 15–24° | 15–24° |
| corte41 312–335 / corte42 424–449 (re-esticando) | 0 | 9 → 4 m | até 38° | 1,4–2,4° |

Com taut = 1 nenhum quadro passa de 1,5°.

### Causa 1: a ponta da pipa anda de lado mais rápido do que a onda da linha frouxa
`linePts[32] = p0` acompanha a pipa a cada subpasso (lerp de `cordaPipaAnt` até `position`). A restrição de Newton
(`RestringirCorda`, w = 0 na pipa) só corrige o comprimento ao longo de cada trecho. A curvatura que a ponta cria só sai dali como onda
transversal, com velocidade c = √(T_corda/μ), e a corda não tem rigidez de flexão nenhuma: o filtro biarmônico age na velocidade, não na
forma. Uma ponta que anda de lado a v⊥ deixa uma quina de θ ≈ atan(v⊥/c) no ponto 31 (física de corda ideal sem flexão).

- **Esticada:** a tensão da corda é a da barriga, T = q·s²/(8h) = 2,4 N com folga 0,3% ⇒ c = 58 m/s. Com a pipa a ~1 m/s de lado,
  θ ≈ 1°, o que bate com o medido (≤ 1,5°).
- **Frouxa:** a folga vai a `folgaLivre = (lineLength − s)·(1 − taut)`, limitada por `folgaMaxLinha = 0,18`, ou seja, h = √(3·0,18/8)·s =
  0,26·s. Isso dá T = q·s²/(8h) = q·s/2,1 = 0,23–0,42 N (s = 16–30 m) ⇒ **c = 18–24 m/s**.
- Pipa caindo para a mão e girando (`slackSpin`, `giroSoltar`): z da câmera cai 0,15–0,3 m/quadro (3,6–7 m/s) e vx da tela pula
  0,03–0,04/quadro, ou seja, **v⊥ ≈ 6–12 m/s** ⇒ θ = atan(6/24 … 12/24) = **14–27°**. É o pico de 15–28° medido em k ≥ 22.
- Bancada (corda de 33 pontos, Verlet + restrição, ponta indo ±1,3 m de lado a 1 Hz, pico 8–12 m/s): sem flexão, **pior 13,5–24°** com
  barriga de 3–6 m. É a mesma ordem do jogo.

### Causa 2: a barriga máxima de 18% é geometricamente incompatível com ≤ 3° por trecho
Numa parábola de flecha h, o ângulo entre trechos vizinhos no vértice é 8h/s² × trecho = 0,25·h/s rad (32 trechos). ≤ 3° (0,0524 rad)
pede h/s ≤ 0,21, ou seja, folga ≤ (8/3)(h/s)² = 11,7%. Com 18% (h/s = 0,26) a linha parada já tem 3,7° no vértice, e com a dinâmica
mais. Na bancada, com h/s = 0,20 (barriga de 6 m em 29,7 m) a mediana é 6,3°.

### Causa 3: o canto de 38° no chão (q312–335 / q424–449)
U = 1,42–1,43 m constante por 20 quadros = a linha deitada no chão (`cordaChao`), subindo até a mão a 1,43 m de altura. O canto está
junto da mão (angPipa 1,4–2,4°): é a linha tocando o chão. Ela só desce abaixo da mão se 4h·cosβ > s·senβ, isto é, tanβ < 4h/s (β =
inclinação da corda). Com 18%, 4h/s = 1,04 ⇒ qualquer β < 46°, e a pipa da tomada está a ~45°: toca o chão. Com folga máxima 5%,
4h/s = 0,55 ⇒ só com a corda a menos de 29° do horizontal. Com a pipa a 40–55° **a linha não chega ao chão** e o canto some (a corda
fica toda acima da mão).

### Correção pela conta (duas edições, a esticada não muda)
1. **folgaMaxLinha 0,18 → 0,05.** h/s ≤ √(3·0,05/8) = 0,137 ⇒ vértice parado 0,25·0,137 = 1,96°. A linha frouxa continua visivelmente
   curva: barriga de 2,2 m em 16 m, 4,1 m em 30 m.
2. **Rigidez de flexão na linha sem tensão.** Passo implícito de flexão por subpasso, (I + α·Δ⁴)·x = x̃, com α = D₄·h e
   D₄ = ω·ℓ⁴ (ℓ = 12 trechos, ω = 6,3 rad/s, a virada da pipa a ~1 Hz). Uma quina vira uma curva de ~ℓ trechos: (D₄/ω)^¼ = 12.
   O peso é (1 − taut): **com taut = 1 é exatamente zero**, a esticada fica igual (barriga, onda, maleável).
   - Pontas com ponto fantasma por extrapolação quadrática (x₋₁ = 3x₀ − 3x₁ + x₂). Assim a parábola/catenária rasa está no núcleo do
     operador e não é tocada. Conferido: K·parábola = 0 (erro 0,0), autovalores de K reais em [0; 15,9], o passo implícito é
     incondicionalmente estável.
   - Sistema pentadiagonal 31×31 (3 lados direitos) resolvido por eliminação em banda, conferida contra a solução densa com as pontas fora do zero (erro ≤ 4e-10 m, ver A.3). O(31)
     por subpasso, só a pipa do jogador.
   - O deslocamento da flexão também vai para `cordaAnt` (sem velocidade nova: flexão amortecida, não chicoteia).

Bancada (ponta ±1,3 m de lado a 1 Hz, pico 8 e 12 m/s, 1,2–1,5 s, pior ângulo entre trechos vizinhos depois de 0,3 s):

| barriga (h/s) | sem flexão | ℓ = 10 | **ℓ = 12** | ℓ = 15 |
|---|---|---|---|---|
| 3,0 m (0,10) | 19,4° / 24,0° | 1,6° / 1,4° | — | 1,3° / 1,2° |
| 3,6 m (0,12) | — | 2,4° / 2,0° | **1,7° / 1,5°** | — |
| 4,2 m (0,14, o teto com folgaMax 0,05) | — | 3,2° / 2,9° | **1,8° / 1,7°** | — |
| 5,0 m (0,17) | 17,1° / 20,9° | 4,1° / 3,6° | — | 2,9° / 2,5° |
| 6,0 m (0,20) | 15,9° / 13,5° | 5,4° / 4,7° | — | **dobra (179°)** |

- ℓ = 15 com barriga funda dobra: a rigidez briga com a barriga e a corda flamba. Por isso ℓ = 12 **junto com** o teto de 5%.
- Estimativa para os quadros que hoje dão 15–28°: **≤ ~2°** (pior de bancada 1,8° no teto).
- O canto do chão some pela causa 3.
- **Não está medido no Play.** A bancada não reproduz a pipa vindo para a mão nem o chão. Conferir com `ep6_linha_conta.cs`: ele mede ang
  e angPipa em todos os quadros, inclusive frouxos, e conta quantos passam de 3°.

### Edições A2

**A2a. `AjustesPipaJogador.cs`, linhas 83–84**

ANTIGO:
```csharp
        [Tooltip("Folga máxima desenhada (fração da distância mão→pipa): com muita linha solta a corda não despenca até o chão.")]
        [Range(0f, 0.5f)] public float folgaMaxLinha = 0.18f;
```
NOVO:
```csharp
        // 04/12/2026 (ep. 6, linha frouxa com quina): 18% → 5%. Ângulo entre trechos vizinhos no vértice da barriga = 0,25·h/s rad (32
        // trechos); com 18% (h/s = 0,26) já dava 3,7° parada e a linha frouxa encostava no chão abaixo da mão (canto de 38°). 5% ⇒ h/s ≤
        // 0,137 (vértice 1,96°), a linha só desce abaixo da mão com a corda a menos de 29° do horizontal; barriga de 2,2 m em 16 m.
        [Tooltip("Folga máxima desenhada (fração da distância mão→pipa): 5% = barriga até 13,7% da distância, sem quina e sem encostar no chão abaixo da mão.")]
        [Range(0f, 0.5f)] public float folgaMaxLinha = 0.05f;
```

> **A2b–A2e (flexão na física) RETIRADAS — substituídas pela "frouxa v2" abaixo.** Sobre a divergência citada na versão anterior: o
> solver estava certo. Ela vinha do teste em Python, que passava α inteiro (`130`, `2755`), e `np.full` criava as bandas como inteiros
> (truncava). Com α em double (como no C#) o solver confere com a solução densa, com as pontas fora do zero: 3e-13 / 4e-11 / 4e-10 m para
> α = 0,5 / 130 / 2755. A parábola de 4 m fica intacta (deslocamento 0,0000 mm com α = 2755 e com α = 1e6). O mesmo solver é usado na v2.

---

## A.3 — Frouxa v2 (medido no Play pelo coordenador: corte43)

### Estado aplicado e medido (corte43, 960 quadros)
- Aplicado: folgaMinLinha = 0,0002 (h 0,29 m), folgaCatTetoLinha 0,003, folgaMaxLinha 0,05, trecho em catenária.
- **Esticada:** ang ≤ 0,3°. Não se mexe.
- **Sobram 140/960 quadros > 3°, todos com a linha frouxa:**
  - q701–803: até 26,7° (q707). taut cai 0,81 → 0,05 em 7 quadros; sobra 1,0 → 13,5 m; angPipa = ang, a quina é perto da pipa. Depois
    fica em 3,0–3,2° por ~90 quadros com sobra 13 m: é a barriga funda no teto de 5%.
  - q904–930: 2,9–3,2° com sobra 3,5–5 m. A barriga frouxa no teto, angPipa só 1,4–1,6°: está no meio, não na pipa.
  - q949–959: 7,5° em q949, **51,7° em q953, 78,0° em q954, 1,9° em q955**, depois 3,6 → 7,2°. taut 0,94 → 0,04, sobra 0,16 → 1,3 m.

### O pico de 78° (q953–954)
Não é corte, aparar nem linha presa: estado = Voando nos três quadros, U = 0, a pipa não pula (vx 0,448 → 0,451, z 28,8). O pico vai de
2,7° a 51,7°, depois 78,0° em angPipa (perto da pipa) e **cai para 1,9° no quadro seguinte**. Uma onda física não some em 1/24 s. Cair
de 78° para 1,9° de um quadro para o outro é a assinatura do **recomeço da corda** (`IniciarCorda`, que põe a forma de equilíbrio). Ele
dispara quando um ponto anda mais que `SALTO_PONTO` (0,5 m) num passo. Ou seja: a corda teve uma quina numérica (na saída da
restrição, com a folga quase zero: 0,0002, a corda quase reta e o pivô mole do sistema, o comentário da linha 339) e só foi recomeçada
**um quadro depois**, então q953–954 mostraram a quina. É dedução pelos números (o recomeço não é logado); a guarda abaixo resolve dos
dois jeitos: recomeça no mesmo passo.

### Correção (duas edições, a esticada não muda)
1. **Guarda na física:** se depois do passo algum ângulo entre trechos vizinhos de `linePts` passar de 45° (o maior pico físico medido é
   28°), a corda recomeça já, no mesmo passo, na forma de equilíbrio. É o que hoje acontece um quadro depois.
2. **Suavização do DESENHO** (vistaPts → LineRenderer, por quadro, em `Apresentar`). Se o maior ângulo entre trechos vizinhos passar de
   **2,5°** (0,5° de margem para o `ColarNaMao`, ≤ 0,17°, e para o critério de 3°), resolve (I + α·Δ⁴)·x = x̃:
   - pontas fixas e exatas; ponto fantasma quadrático (parábola/catenária rasa no núcleo, não é tocada);
   - α começa em 1 e é multiplicado por 4 até o ângulo ficar ≤ 2,5° (até 12 voltas);
   - **é exato:** com α → ∞ o desenho tende à parábola pelas pontas, e com folgaMaxLinha 5% (h/s ≤ 0,137) o ângulo dela é ≤ 0,25·0,137 rad =
     1,96°, menor que o limite. O laço sempre para abaixo de 2,5°;
   - **a esticada não é tocada:** o gatilho é o próprio ângulo, e a esticada mede ≤ 0,3° (corte43), longe de 2,5°.
   - Custo: um sistema pentadiagonal 31×31 (3 lados direitos) por volta, só nos quadros com quina, só a pipa do jogador.
   - A colisão/corte continua em `linePts` (física). No desenho, só nos quadros frouxos, a linha desenhada se afasta da física em até
     ~1 m (bancada abaixo).

### Prova numérica (porta EXATA do C# abaixo, `scratchpad/v2.py` e `v2b.py`, fora do Unity)
- Solver contra `np.linalg.solve(I + αK)` com as pontas fora do zero (perto de (860; 5; 60), como no jogo): **3,4e-13 / 3,7e-11 /
  3,7e-10 m** com α = 0,5 / 130 / 2755.
- Parábola de 4 m: deslocamento **0,0000 mm** (α = 2755 e α = 1e6).
- Bancada: corda de 33 pontos, Verlet + restrição, gravidade, pontas a ~860 m da origem, 83 quadros por caso.

| caso | ang máx antes | ang máx depois | voltas / α máx | deslocamento máx do desenho | pontas |
|---|---|---|---|---|---|
| frouxa, pipa virando 8 m/s, barriga 4,1 m (teto 5%) | 8,7° | **2,50°** | 7 / 4096 | 1,11 m | exatas (0) |
| frouxa, pipa virando 12 m/s | 7,8° | **2,49°** | 7 / 4096 | 1,06 m | exatas |
| afrouxando: pipa vindo 3,5 m/s + virando 8 m/s, corda crescendo | 148,6° | **2,49°** | 8 / 16384 | 2,16 m | exatas |
| quina numérica de 78° perto da pipa (tipo q954) | 81,0° | **0,97°** | 3 / 16 | 0,58 m | exatas |
| esticada, barriga 0,29 m | 0,1° | 0,1° (não entra) | 0 | **0,000 m** | exatas |

Depois do `ColarNaMao` (+0,17° no máximo): ≤ 2,67° < 3° em todos. A confirmação final é a medida no Play com `ep6_u`/`ep6_recu`
(ang/angPipa da LineRenderer) e `ep6_linha_conta.cs`.

### Edições frouxa v2

**V1. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/PipaJogabilidade.cs`, depois da linha 163 (`const float FOLGA_MIN_NUMERICA = ...;`), inserir:**
```csharp
        /// <summary>04/12/2026 (ep. 6, frouxa v2): maior ângulo (graus) entre trechos vizinhos aceito no DESENHO da linha (critério 3°,
        /// 0,5° de margem para o ColarNaMao, ≤ 0,17°). A esticada mede ≤ 0,3° e nunca chega aqui.</summary>
        const float ANG_DESENHO_MAX = 2.5f;
        /// <summary>04/12/2026 (ep. 6, frouxa v2): voltas da suavização do desenho (α = 1, 4, 16, … 4¹¹).</summary>
        const int VOLTAS_DESENHO = 12;
        /// <summary>04/12/2026 (ep. 6, q953–954 do corte43): quina na física acima disto (graus) = erro numérico (o maior pico físico
        /// medido é 28°) — a corda recomeça no mesmo passo.</summary>
        const float ANG_RECOMECO = 45f;
        readonly double[] flxD = new double[31], flxA = new double[31], flxB = new double[31], flxC = new double[31], flxE = new double[31],
            flxX = new double[31], flxY = new double[31], flxZ = new double[31];
        readonly Vector3[] desenhoTmp = new Vector3[33];
```

**V2. `PipaJogabilidade.cs`, linha 318 (fim de `LinhaSimulada`)**

ANTIGO:
```csharp
            for (int i = 0; i <= 32; i++) cordaUlt[i] = linePts[i];
            passoCordaAnt = h; cordaAncAnt = maoCorda; cordaPipaAnt = position;
```
NOVO:
```csharp
            // 04/12/2026 (ep. 6, q953–954 do corte43: 51,7° e 78° num quadro, 1,9° no seguinte = a corda só recomeçava um quadro depois):
            // quina numérica na física recomeça a corda já, na forma de equilíbrio
            if (AnguloMaxVizinhos(linePts) > ANG_RECOMECO) { IniciarCorda(c, s, folgaAlvo, aN); return; }
            for (int i = 0; i <= 32; i++) cordaUlt[i] = linePts[i];
            passoCordaAnt = h; cordaAncAnt = maoCorda; cordaPipaAnt = position;
```

**V3. `PipaJogabilidade.cs`, inserir logo depois do fim de `RestringirCorda` (antes de `/// <summary>04/12/2026: a corda parada na forma de equilíbrio`):**
```csharp
        /// <summary>04/12/2026 (ep. 6, frouxa v2): maior ângulo (graus) entre trechos vizinhos de uma linha de 33 pontos.</summary>
        static float AnguloMaxVizinhos(Vector3[] p)
        {
            float m = 0f;
            for (int k = 1; k < 32; k++) m = Mathf.Max(m, Vector3.Angle(p[k] - p[k - 1], p[k + 1] - p[k]));
            return m;
        }

        /// <summary>
        /// 04/12/2026 (ep. 6, frouxa v2): o DESENHO da linha sem quina. Se algum ângulo entre trechos vizinhos passa de ANG_DESENHO_MAX,
        /// resolve (I + α·Δ⁴)x = x̃ com α = 1, 4, 16, … até ficar abaixo. Pontas exatas; parábola no núcleo (barriga rasa intacta); com
        /// α → ∞ tende à parábola pelas pontas (≤ 1,96° com folgaMaxLinha 5%), então sempre fecha. A esticada (≤ 0,3°) não entra. Só
        /// desenho: o corte continua em linePts. Bancada (porta exata): 8,7/7,8/148,6/81° → 2,50/2,49/2,49/0,97°.
        /// </summary>
        void SuavizarDesenho(Vector3[] pts)
        {
            if (AnguloMaxVizinhos(pts) <= ANG_DESENHO_MAX) return;
            double alfa = 1.0;
            for (int v = 0; v < VOLTAS_DESENHO; v++, alfa *= 4.0)
            {
                PassoFlexao(pts, desenhoTmp, alfa);
                if (v == VOLTAS_DESENHO - 1 || AnguloMaxVizinhos(desenhoTmp) <= ANG_DESENHO_MAX) { System.Array.Copy(desenhoTmp, pts, 33); return; }
            }
        }

        /// <summary>
        /// 04/12/2026 (ep. 6): (I + α·K)·x = x̃ nos pontos 1..31 com as pontas 0 e 32 fixas, K = Δ⁴ ([1 −4 6 −4 1]); ponto fantasma
        /// quadrático nas pontas (x₋₁ = 3x₀ − 3x₁ + x₂) ⇒ parábola no núcleo, autovalores de K reais em [0; 16] ⇒ estável para qualquer α.
        /// Eliminação em banda (pentadiagonal) em double, referencial na ponta 0. Conferido contra a solução densa: ≤ 4e-10 m (α ≤ 2755).
        /// </summary>
        void PassoFlexao(Vector3[] src, Vector3[] dst, double alfa)
        {
            const int n = 31;
            var o = src[0];
            for (int m = 0; m < n; m++)
            {
                flxD[m] = 1.0 + 6.0 * alfa; flxA[m] = -4.0 * alfa; flxB[m] = alfa; flxC[m] = -4.0 * alfa; flxE[m] = alfa;
                var p = src[m + 1] - o; flxX[m] = p.x; flxY[m] = p.y; flxZ[m] = p.z;
            }
            flxD[0] = flxD[n - 1] = 1.0 + 3.0 * alfa; flxA[0] = -3.0 * alfa; flxC[n - 1] = -3.0 * alfa;
            var pf = src[32] - o;   // a ponta 0 é a origem (termos dela = 0); a ponta 32 entra no lado direito
            flxX[n - 1] += alfa * pf.x; flxY[n - 1] += alfa * pf.y; flxZ[n - 1] += alfa * pf.z;
            flxX[n - 2] -= alfa * pf.x; flxY[n - 2] -= alfa * pf.y; flxZ[n - 2] -= alfa * pf.z;
            for (int m = 0; m < n; m++)
            {
                if (m + 1 < n)
                {
                    double f = flxC[m + 1] / flxD[m];
                    flxD[m + 1] -= f * flxA[m]; flxA[m + 1] -= f * flxB[m];
                    flxX[m + 1] -= f * flxX[m]; flxY[m + 1] -= f * flxY[m]; flxZ[m + 1] -= f * flxZ[m];
                }
                if (m + 2 < n)
                {
                    double g = flxE[m + 2] / flxD[m];
                    flxC[m + 2] -= g * flxA[m]; flxD[m + 2] -= g * flxB[m];
                    flxX[m + 2] -= g * flxX[m]; flxY[m + 2] -= g * flxY[m]; flxZ[m + 2] -= g * flxZ[m];
                }
            }
            flxX[n - 1] /= flxD[n - 1]; flxY[n - 1] /= flxD[n - 1]; flxZ[n - 1] /= flxD[n - 1];
            flxX[n - 2] = (flxX[n - 2] - flxA[n - 2] * flxX[n - 1]) / flxD[n - 2];
            flxY[n - 2] = (flxY[n - 2] - flxA[n - 2] * flxY[n - 1]) / flxD[n - 2];
            flxZ[n - 2] = (flxZ[n - 2] - flxA[n - 2] * flxZ[n - 1]) / flxD[n - 2];
            for (int m = n - 3; m >= 0; m--)
            {
                flxX[m] = (flxX[m] - flxA[m] * flxX[m + 1] - flxB[m] * flxX[m + 2]) / flxD[m];
                flxY[m] = (flxY[m] - flxA[m] * flxY[m + 1] - flxB[m] * flxY[m + 2]) / flxD[m];
                flxZ[m] = (flxZ[m] - flxA[m] * flxZ[m + 1] - flxB[m] * flxZ[m + 2]) / flxD[m];
            }
            dst[0] = src[0]; dst[32] = src[32];
            for (int m = 0; m < n; m++) dst[m + 1] = o + new Vector3((float)flxX[m], (float)flxY[m], (float)flxZ[m]);
        }
```

**V4. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pipa.cs`, linhas 911–912 (em `Apresentar`)**

ANTIGO:
```csharp
            for (int i = 0; i < 33; i++) vistaPts[i] = Vector3.LerpUnclamped(vistaPtsAnt[i], vistaPtsAtu[i], alfa);
            lineObj.SetPositions(vistaPts);
```
NOVO:
```csharp
            for (int i = 0; i < 33; i++) vistaPts[i] = Vector3.LerpUnclamped(vistaPtsAnt[i], vistaPtsAtu[i], alfa);
            if (voo != null) SuavizarDesenho(vistaPts);   // 04/12/2026 (ep. 6, frouxa v2): quina > 2,5° no desenho vira curva (a esticada, ≤ 0,3°, não entra)
            lineObj.SetPositions(vistaPts);
```
(O `ColarNaMao` lê `vistaPts` depois disto: cola na mão o desenho já suavizado, +0,17° no máximo.)

**Se as constantes/arrays `flx*` da A2b já tiverem sido aplicadas,** não declarar de novo: V1 substitui a A2b (os nomes são os mesmos).

---

## B — 2ª linha saindo da mão em 1ª pessoa (CarretelNaMao.TrechoDaLinha, linhas 523–539)

### Causa
1. `alvoF = folgaTrechoMao · (soltando 1 / puxando 0 / parado 0,35)`. `fpPuxando = controles.baixar || PuxadaLinha > 0,05`
   (JogoPipaJogabilidade.cs:50) é a **puxada de braço**, quando o dedo prende a linha: o tambor não sente a pipa e o trecho tambor → pinça
   fica frouxo. O código põe folga **0**: segmento **reto e rígido**, a vareta. Na tomada o piloto puxa o tempo todo.
2. Mesmo com folga, a barriga era uma parábola em "baixo projetado perpendicular à corda", com tamanho fixo pela distância. Com o tambor
   quase embaixo da pinça essa direção fica no plano vertical da corda, perto do olho: a curva cai em cima da própria linha na tela e some
   (a mesma perspectiva da parte A). E eram só 8 pontos.
3. Comprimento ligado à distância: a barriga não muda quando as mãos andam.

### Correção (pela conta)
O trecho vira a **catenária exata de comprimento L** entre a saída do tambor e a pinça, sob a **carga da linha de verdade** (peso + arrasto
do vento de lado com as rajadas, a mesma conta da corda: g = 9,81 e a = 0,5·ρ·Cd·d·|v⊥|·v⊥/μ). Com comprimento fixo a forma só depende da
DIREÇÃO da carga, e a tensão sai da geometria: sinh(ξ)/ξ = √(L² − v²)/d_h, A = d_h/(2ξ), x₀ = d_h/2 − A·atanh(v/L),
y = A·[cosh((x − x₀)/A) − cosh(x₀/A)]. 16 pontos igualmente espaçados no comprimento.
- **Dedo prendendo (parado ou puxada de braço):** L fixo. Mãos se aproximam = mais barriga; se afastam = estica até a corda (a linha corre
  do tambor). Teto: distância + 3·folgaTrechoMao.
- **Dando linha:** L → distância + folgaTrechoMao (τ = 1/8 s, como antes).
- Vento de 7 m/s no fio dá a⊥ ≈ 40 m/s² contra 9,81 do peso: a barriga vai para o lado do vento (fora do plano do olho, então aparece
  como curva) e balança com as rajadas.
- Uma linha só: o trecho termina exatamente em `pontaPunho`, onde `ColarNaMao(pontaPunho)` começa a linha da pipa, no mesmo quadro, com o
  mesmo material e largura de 1 px. A dobra na pinça é a do dedo (polia), e é física.
- Corda quase na direção da carga: a catenária degeneraria em dobra. A carga é inclinada só até o vão perpendicular ser 5% da distância
  (curva lisa, pontas exatas).

### Edições B

**B1. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/CarretelNaMao.cs`, linha 136**

ANTIGO:
```csharp
        float folgaTrecho;
```
NOVO:
```csharp
        // 04/12/2026 (ep. 6, "UMA linha só saindo da mão"): comprimento (m) do trecho tambor → pinça (catenária de comprimento fixo; < 0 = medir)
        float compTrecho = -1f;
        readonly Vector3[] pontosTrecho = new Vector3[16];
        /// <summary>04/12/2026: folga mínima do trecho (fração da distância): 1 mm por metro, ≥ 6 ulp do float a ~860 m da origem.</summary>
        const float FOLGA_MIN_TRECHO = 0.001f;
```

**B2. `CarretelNaMao.cs`, linhas 523–539 (o bloco `if (jogador != null && primeiraPessoaPipa) { ... }` inteiro)**

ANTIGO:
```csharp
            if (jogador != null && primeiraPessoaPipa)
            {
                // 26/11/2026 (T04): primeira pessoa — do tambor direto à pinça, com a folga da linha (dando linha: curva; puxando: esticada)
                var aj = AjustesPipaJogador.Atual;
                float alvoF = (aj != null ? aj.folgaTrechoMao : 0.035f) * (fpSoltando ? 1f : fpPuxando ? 0f : 0.35f);
                folgaTrecho += (alvoF - folgaTrecho) * (1f - Mathf.Exp(-8f * Time.deltaTime));
                const int NT = 8;
                if (trecho.positionCount != NT) trecho.positionCount = NT;
                var corda = pontaPunho - inicio;
                var baixo = Vector3.ProjectOnPlane(Vector3.down, corda.sqrMagnitude > 1e-8f ? corda.normalized : Vector3.up);
                if (baixo.sqrMagnitude > 1e-6f) baixo.Normalize();
                for (int i = 0; i < NT; i++)
                {
                    float t = i / (float)(NT - 1);
                    trecho.SetPosition(i, inicio + corda * t + baixo * (folgaTrecho * 4f * t * (1f - t)));
                }
            }
```
NOVO:
```csharp
            if (jogador != null && primeiraPessoaPipa)
            {
                // 04/12/2026 (ep. 6, Eduardo: "UMA linha só saindo da mão, nunca cara de vareta"): era uma parábola de folga fixa pela
                // distância, perpendicular à corda, com folga 0 na puxada de braço (fpPuxando) — reta e rígida; e com o tambor quase embaixo
                // da pinça a barriga ficava no plano do olho e sumia na tela. Agora é a CATENÁRIA EXATA de comprimento fixo sob a carga da
                // linha de verdade (peso + arrasto do vento com as rajadas, a mesma conta da corda: Pipa.DirecaoCargaLinha):
                //  - dedo prendendo (parado ou puxada de braço): o tambor não sente a pipa; o comprimento fica FIXO e a barriga muda com as
                //    mãos (se aproximam = mais barriga; se afastam = estica até a corda e a linha corre do tambor);
                //  - dando linha: a linha corre do tambor pela pinça, comprimento → distância + folgaTrechoMao.
                // Termina em pontaPunho, onde ColarNaMao começa a linha da pipa no mesmo quadro: uma linha só, contornando o dedo.
                var aj = AjustesPipaJogador.Atual;
                float folgaMax = aj != null ? aj.folgaTrechoMao : 0.035f;
                const int NT = 16;
                if (trecho.positionCount != NT) trecho.positionCount = NT;
                float dist = Vector3.Distance(inicio, pontaPunho);
                if (compTrecho < 0f) compTrecho = dist + 0.35f * folgaMax;
                if (fpSoltando) compTrecho += (dist + folgaMax - compTrecho) * (1f - Mathf.Exp(-8f * Time.deltaTime));
                compTrecho = Mathf.Clamp(compTrecho, dist * (1f + FOLGA_MIN_TRECHO), dist + 3f * folgaMax);
                var carga = pipaJogador != null ? pipaJogador.DirecaoCargaLinha(0.5f * (inicio + pontaPunho), pontaPunho - inicio) : Vector3.down;
                Catenaria(inicio, pontaPunho, compTrecho, carga, NT, pontosTrecho);
                for (int i = 0; i < NT; i++) trecho.SetPosition(i, pontosTrecho[i]);
            }
```

**B3. `CarretelNaMao.cs`: inserir logo depois do fim de `TrechoDaLinha()` (antes de `void OnDestroy()`, linha 550)**

```csharp
        /// <summary>
        /// 04/12/2026 (ep. 6): catenária EXATA de comprimento <paramref name="L"/> de <paramref name="a"/> a <paramref name="b"/> sob carga
        /// uniforme na direção <paramref name="carga"/>, em <paramref name="n"/> pontos igualmente espaçados no comprimento.
        /// sinh(ξ)/ξ = √(L² − v²)/d_h (Newton), A = d_h/(2ξ), x₀ = d_h/2 − A·atanh(v/L), y = A·[cosh((x − x₀)/A) − cosh(x₀/A)],
        /// x(s) = x₀ + A·asinh(s/A − sinh(x₀/A)). Corda quase na direção da carga: a carga inclina até o vão perpendicular ser 5% da
        /// distância (sem dobra; as pontas continuam exatas).
        /// </summary>
        static void Catenaria(Vector3 a, Vector3 b, float L, Vector3 carga, int n, Vector3[] saida)
        {
            var D = b - a; float dist = D.magnitude;
            if (dist < 1e-5f) { for (int i = 0; i < n; i++) saida[i] = a; return; }
            var dHat = D / dist;
            var up = -(carga.sqrMagnitude > 1e-8f ? carga.normalized : Vector3.down);
            const float SEN_MIN = 0.05f;
            var perp = up - dHat * Vector3.Dot(up, dHat);
            if (perp.magnitude < SEN_MIN)
            {
                if (perp.sqrMagnitude < 1e-10f) { perp = Vector3.Cross(dHat, Vector3.right); if (perp.sqrMagnitude < 1e-6f) perp = Vector3.Cross(dHat, Vector3.forward); }
                perp.Normalize();
                up = dHat * (Mathf.Sign(Vector3.Dot(up, dHat)) * Mathf.Sqrt(1f - SEN_MIN * SEN_MIN)) + perp * SEN_MIN;
            }
            float v = Vector3.Dot(D, up); var hv = D - up * v; float hd = hv.magnitude; var ex = hv / hd;
            double r = System.Math.Sqrt(System.Math.Max((double)L * L - (double)v * v, (double)hd * hd * (1.0 + 1e-9))) / hd;
            double xi = r < 3.0 ? System.Math.Sqrt(6.0 * (r - 1.0)) : System.Math.Log(2.0 * r) + System.Math.Log(System.Math.Log(2.0 * r));
            if (xi < 1e-4) xi = 1e-4;
            for (int k = 0; k < 30; k++)
            {
                double f = System.Math.Sinh(xi) - r * xi, df = System.Math.Cosh(xi) - r;
                if (df < 1e-12) { xi *= 1.5; continue; }
                double nx = xi - f / df; if (nx <= 0.0) nx = 0.5 * xi;
                bool fim = System.Math.Abs(nx - xi) < 1e-12; xi = nx; if (fim) break;
            }
            double A = hd / (2.0 * xi);
            double vl = System.Math.Max(-0.999999, System.Math.Min(0.999999, v / (double)L));
            double x0 = 0.5 * hd - A * 0.5 * System.Math.Log((1.0 + vl) / (1.0 - vl));
            double sh0 = System.Math.Sinh(x0 / A), ch0 = System.Math.Cosh(x0 / A);
            for (int i = 0; i < n; i++)
            {
                double s = L * (i / (double)(n - 1)), u = s / A - sh0;
                double x = x0 + A * System.Math.Log(u + System.Math.Sqrt(u * u + 1.0));
                double y = A * (System.Math.Cosh((x - x0) / A) - ch0);
                saida[i] = a + ex * (float)x + up * (float)y;
            }
            saida[0] = a; saida[n - 1] = b;
        }
```

**B4. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/PipaJogabilidade.cs`: inserir logo depois de `ColarNaMao` (antes da linha 499, `/// <summary>Rabiola desenhada...`)**

```csharp
        /// <summary>
        /// 04/12/2026 (ep. 6, trecho carretel → pinça): direção da carga por metro da linha em <paramref name="p"/> com a corda na direção
        /// <paramref name="dir"/>: peso (g) + arrasto do vento de lado com as rajadas, a = 0,5·ρ·Cd·d·|v⊥|·v⊥/μ — a mesma conta da corda.
        /// Sem <see cref="voo"/> = para baixo.
        /// </summary>
        public Vector3 DirecaoCargaLinha(Vector3 p, Vector3 dir)
        {
            if (voo == null) return Vector3.down;
            float mu = Mathf.Max(1e-5f, voo.pesoLinha) / GRAVIDADE;
            float kAr = 0.5f * DENSIDADE_AR * Mathf.Max(0f, voo.cdLinha) * Mathf.Max(0f, voo.diametroLinha) / mu;
            var c = dir.sqrMagnitude > 1e-10f ? dir.normalized : Vector3.up;
            var w = windField.Amostra(p); w += windField.Turbulencia(p, w);
            var wN = w - c * Vector3.Dot(w, c);
            var acc = wN * (kAr * wN.magnitude); acc.y -= GRAVIDADE;
            return acc.sqrMagnitude > 1e-8f ? acc.normalized : Vector3.down;
        }
```

Não mexe em AvatarJogador.cs nem em NPCs: o ramo de 3ª pessoa/NPC (linha 540 em diante) fica igual.

---

## Conferência depois de aplicar (fora do Play → Play)
1. Rodar `tools/ue/rs/ep6_linha_conta.cs` (só leitura, 8 s). Grava `tools/episodios/ep06_cena4/linha_conta.txt` com, por quadro:
   - T, taut, folgaVista e flecha h;
   - giro em 3D e na tela a cada 10%;
   - ang e angPipa (vizinhos) em todos os quadros, inclusive frouxos, e quantos passam de 3°.
2. Regravar a tomada (ep6_recu) e passar no revisor.
3. Trecho da mão: prints em 1ª pessoa (parado, puxada de braço, dando linha) com zoom na pinça e no punho esquerdo. Pela lei, a linha não
   pode entrar na mão.
