# Reproduz NpcsGenies.Extras (System.Random(2026) do .NET, mesmo algoritmo legado para semente fixa) e lista a aparência dos
# moradores extras — para escrever à mão a ficha de cada um combinando com idade, gênero e roupa.
import sys


class NetRandom:
    MBIG = 2147483647; MSEED = 161803398

    def __init__(self, seed):
        self.SeedArray = [0] * 56
        subtraction = self.MBIG if seed == -2147483648 else abs(seed)
        mj = self.MSEED - subtraction
        self.SeedArray[55] = mj; mk = 1
        for i in range(1, 55):
            ii = (21 * i) % 55
            self.SeedArray[ii] = mk; mk = mj - mk
            if mk < 0: mk += self.MBIG
            mj = self.SeedArray[ii]
        for k in range(1, 5):
            for i in range(1, 56):
                self.SeedArray[i] -= self.SeedArray[1 + (i + 30) % 55]
                if self.SeedArray[i] < 0: self.SeedArray[i] += self.MBIG
        self.inext = 0; self.inextp = 21

    def _internal(self):
        inext = self.inext + 1
        if inext >= 56: inext = 1
        inextp = self.inextp + 1
        if inextp >= 56: inextp = 1
        r = self.SeedArray[inext] - self.SeedArray[inextp]
        if r == self.MBIG: r -= 1
        if r < 0: r += self.MBIG
        self.SeedArray[inext] = r; self.inext = inext; self.inextp = inextp
        return r

    def NextDouble(self): return self._internal() * (1.0 / self.MBIG)
    def Next(self, n): return int(self.NextDouble() * n)


r = NetRandom(2026)
def Um(l): return l[r.Next(len(l))]
peles = ["#F1C27D", "#E0AC69", "#C68642", "#8D5524", "#D9A07A", "#B9713F", "#A8653A", "#6B4226", "#F0B48A", "#C97E48"]
cabCor = ["#141010", "#2B1B14", "#3A2418", "#5A3522", "#7A5A3A"]
cabM = [16, 18, 27, 28, 41, 45, 56, 63, 73, 76]; cabF = [9, 13, 25, 29, 30, 32, 64, 72, 88]
topM = ["white crew tee", "white button down", "light gray polo", "white buttoned polo", "chill hoodie", "olive plaid shirt", "beige buttoned polo", "black pullover hoodie", "navy knit sweater"]
topF = ["white crew tee", "light gray polo", "chill hoodie", "white knit sweater", "green tie top", "lilac crop top"]
baixoM = ["dark blue jeans", "urban cargo pants", "chill joggers", "brown dress pants", "black dress pants", "white cargo shorts", "chill shorts", "blue denim shorts", "vibe shorts"]
baixoF = ["blue flare jeans", "dark blue jeans", "chic flare pants", "chill joggers", "blue denim shorts", "denim mini skirt", "chill skirt", "white cargo shorts"]
baixoKid = ["white cargo shorts", "chill shorts", "blue denim shorts", "chill joggers"]
pes = ["black canvas sneakers", "white red high-tops", "white blue high-tops", "white stripe sneakers", "fresh kicks", "chill slides", "vibe kicks", "black white high-tops"]
corTop = ["#D0222A", "#1E50D0", "#18B2A2", "#F0B030", "#2C4A33", "#6A2C70", "#F2F2EE", "#232B45", "#E86A2A", "#8A2A3A", "#7FA2CC", "#3A3A3C", "#E8C8D8"]
corBaixo = ["#25365A@jeans", "#3D5C94@jeans", "#55552F@sarja", "#2A2A2C@sarja", "#C9AC82@sarja", "#4A4846@sarja", "#7A3A80@sarja", "#1F5A6A"]
corPe = ["#222222!", "#C83A30!", "#2F9AA8!", "#E2B436!", "#F2F2F2!", "#2E5A40!"]
BODY = ["Skinny", "Medium", "Medium", "Heavy"]
NOVOS = [("Vila", 4), ("LajeNova", 5), ("Arena", 7), ("Centro", 12), ("Parque", 6), ("Praca", 6)]
bairro_de = {}
i0 = 36
for b, q in NOVOS:
    for k in range(q): bairro_de[i0] = b; i0 += 1
for i in range(76):
    faixa = r.NextDouble(); crianca = faixa < 0.3; idoso = faixa > 0.85
    mulher = r.NextDouble() < 0.5
    corpo = "Skinny" if crianca else Um(BODY)
    pele = Um(peles); cab = Um(cabF) if mulher else Um(cabM); corc = "#BDBDBD" if idoso else Um(cabCor)
    altura = 1.30 + r.NextDouble() * 0.18 if crianca else (1.56 + r.NextDouble() * 0.14 if mulher else 1.66 + r.NextDouble() * 0.18)
    barba = ""
    if not mulher and not crianca and r.NextDouble() < 0.35: barba = Um(["light scruff", "chin scruff"])
    if idoso and not mulher: barba = "frosty beard"
    top = Um(topF) if mulher else Um(topM)
    baixo = Um(baixoKid) if crianca else (Um(baixoF) if mulher else Um(baixoM))
    if idoso: baixo = "chic flare pants" if mulher else Um(["brown dress pants", "black dress pants"])
    pe = "black canvas sneakers" if idoso else Um(pes)
    t1 = Um(corTop)
    if top in ("white button down", "olive plaid shirt"): Um(corBaixo); Um(corPe)
    else: Um(corBaixo); Um(corPe)
    if i >= 36 or '--todos' in sys.argv:
        idade = "criança" if crianca else ("idoso" if idoso else "adulto")
        print(f"{i+1:02d} {bairro_de.get(i, '-'):8s} {'mulher' if mulher else 'homem':6s} {idade:7s} {altura:.2f} m {corpo:6s} | {top} {t1} / {baixo} / {pe}{' | ' + barba if barba else ''}")
