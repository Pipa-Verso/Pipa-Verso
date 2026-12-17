// Link pré-assinado (S3 Signature Version 4) para baixar o instalador do Cloudflare R2, que fala a mesma API do S3.
//
// O nk.hmacSha256Hash só aceita a chave como TEXTO (UTF-8): bytes acima de 127 viram 2 bytes e o resultado sai errado
// (conferido no Nakama 3.41 com o caso 2 da RFC 4231), e o nk.binaryToString recusa bytes que não são UTF-8.
// Na SigV4 a chave do 1º HMAC é texto ("AWS4" + segredo) e as outras 3 são bytes soltos. Por isso:
//   - nk.hmacSha256Hash faz o 1º HMAC (chave de texto) e nk.sha256Hash o resumo do pedido (texto);
//   - os HMAC com chave em bytes usam o SHA-256 em JavaScript puro daqui (sha256Bytes), conferido contra o nk.
// O conjunto é conferido contra o exemplo de URL pré-assinada da documentação da AWS (vetorAwsSigV4, rota teste_beta).

const K_SHA256 = [
    0x428a2f98, 0x71374491, 0xb5c0fbcf, 0xe9b5dba5, 0x3956c25b, 0x59f111f1, 0x923f82a4, 0xab1c5ed5,
    0xd807aa98, 0x12835b01, 0x243185be, 0x550c7dc3, 0x72be5d74, 0x80deb1fe, 0x9bdc06a7, 0xc19bf174,
    0xe49b69c1, 0xefbe4786, 0x0fc19dc6, 0x240ca1cc, 0x2de92c6f, 0x4a7484aa, 0x5cb0a9dc, 0x76f988da,
    0x983e5152, 0xa831c66d, 0xb00327c8, 0xbf597fc7, 0xc6e00bf3, 0xd5a79147, 0x06ca6351, 0x14292967,
    0x27b70a85, 0x2e1b2138, 0x4d2c6dfc, 0x53380d13, 0x650a7354, 0x766a0abb, 0x81c2c92e, 0x92722c85,
    0xa2bfe8a1, 0xa81a664b, 0xc24b8b70, 0xc76c51a3, 0xd192e819, 0xd6990624, 0xf40e3585, 0x106aa070,
    0x19a4c116, 0x1e376c08, 0x2748774c, 0x34b0bcb5, 0x391c0cb3, 0x4ed8aa4a, 0x5b9cca4f, 0x682e6ff3,
    0x748f82ee, 0x78a5636f, 0x84c87814, 0x8cc70208, 0x90befffa, 0xa4506ceb, 0xbef9a3f7, 0xc67178f2,
];

function rotDir(x: number, n: number): number {
    return (x >>> n) | (x << (32 - n));
}

/** SHA-256 de uma lista de bytes (0..255). */
function sha256Bytes(m: number[]): number[] {
    const h = [0x6a09e667, 0xbb67ae85, 0x3c6ef372, 0xa54ff53a, 0x510e527f, 0x9b05688c, 0x1f83d9ab, 0x5be0cd19];
    const d = m.slice();
    const bits = m.length * 8;
    d.push(0x80);
    while (d.length % 64 !== 56) d.push(0);
    const alto = Math.floor(bits / 0x100000000), baixo = bits >>> 0;
    d.push((alto >>> 24) & 255, (alto >>> 16) & 255, (alto >>> 8) & 255, alto & 255,
        (baixo >>> 24) & 255, (baixo >>> 16) & 255, (baixo >>> 8) & 255, baixo & 255);
    const w: number[] = [];
    for (let i = 0; i < d.length; i += 64) {
        for (let t = 0; t < 16; t++) w[t] = (d[i + 4 * t] << 24) | (d[i + 4 * t + 1] << 16) | (d[i + 4 * t + 2] << 8) | d[i + 4 * t + 3];
        for (let t = 16; t < 64; t++) {
            const x = w[t - 15], y = w[t - 2];
            const s0 = rotDir(x, 7) ^ rotDir(x, 18) ^ (x >>> 3);
            const s1 = rotDir(y, 17) ^ rotDir(y, 19) ^ (y >>> 10);
            w[t] = (w[t - 16] + s0 + w[t - 7] + s1) | 0;
        }
        let a = h[0], b = h[1], c = h[2], e = h[4], f = h[5], g = h[6], hh = h[7], dd = h[3];
        for (let t = 0; t < 64; t++) {
            const S1 = rotDir(e, 6) ^ rotDir(e, 11) ^ rotDir(e, 25);
            const ch = (e & f) ^ (~e & g);
            const t1 = (hh + S1 + ch + K_SHA256[t] + w[t]) | 0;
            const S0 = rotDir(a, 2) ^ rotDir(a, 13) ^ rotDir(a, 22);
            const maj = (a & b) ^ (a & c) ^ (b & c);
            const t2 = (S0 + maj) | 0;
            hh = g; g = f; f = e; e = (dd + t1) | 0; dd = c; c = b; b = a; a = (t1 + t2) | 0;
        }
        h[0] = (h[0] + a) | 0; h[1] = (h[1] + b) | 0; h[2] = (h[2] + c) | 0; h[3] = (h[3] + dd) | 0;
        h[4] = (h[4] + e) | 0; h[5] = (h[5] + f) | 0; h[6] = (h[6] + g) | 0; h[7] = (h[7] + hh) | 0;
    }
    const saida: number[] = [];
    for (let i = 0; i < 8; i++) saida.push((h[i] >>> 24) & 255, (h[i] >>> 16) & 255, (h[i] >>> 8) & 255, h[i] & 255);
    return saida;
}

/** HMAC-SHA256 com chave e mensagem em bytes (RFC 2104). */
function hmacBytes(chave: number[], msg: number[]): number[] {
    let k = chave.length > 64 ? sha256Bytes(chave) : chave.slice();
    while (k.length < 64) k.push(0);
    const dentro: number[] = [], fora: number[] = [];
    for (let i = 0; i < 64; i++) { dentro.push(k[i] ^ 0x36); fora.push(k[i] ^ 0x5c); }
    return sha256Bytes(fora.concat(sha256Bytes(dentro.concat(msg))));
}

/** Texto em bytes UTF-8. */
function utf8Bytes(s: string): number[] {
    const b: number[] = [];
    for (let i = 0; i < s.length; i++) {
        let c = s.charCodeAt(i);
        if (c >= 0xd800 && c <= 0xdbff && i + 1 < s.length) {
            const c2 = s.charCodeAt(i + 1);
            if (c2 >= 0xdc00 && c2 <= 0xdfff) { c = 0x10000 + ((c - 0xd800) << 10) + (c2 - 0xdc00); i++; }
        }
        if (c < 0x80) b.push(c);
        else if (c < 0x800) b.push(0xc0 | (c >> 6), 0x80 | (c & 63));
        else if (c < 0x10000) b.push(0xe0 | (c >> 12), 0x80 | ((c >> 6) & 63), 0x80 | (c & 63));
        else b.push(0xf0 | (c >> 18), 0x80 | ((c >> 12) & 63), 0x80 | ((c >> 6) & 63), 0x80 | (c & 63));
    }
    return b;
}

function hexDeBytes(b: number[]): string {
    let s = "";
    for (let i = 0; i < b.length; i++) s += (b[i] < 16 ? "0" : "") + b[i].toString(16);
    return s;
}

function bytesDeBuffer(ab: ArrayBuffer): number[] {
    const u = new Uint8Array(ab), b: number[] = [];
    for (let i = 0; i < u.length; i++) b.push(u[i]);
    return b;
}

/** Codificação de URI da AWS (RFC 3986): só A-Z a-z 0-9 - _ . ~ ficam como estão; "/" fica no caminho. */
function codificarAws(s: string, manterBarra: boolean): string {
    const b = utf8Bytes(s);
    let r = "";
    for (let i = 0; i < b.length; i++) {
        const c = b[i];
        const ch = String.fromCharCode(c);
        if ((c >= 0x41 && c <= 0x5a) || (c >= 0x61 && c <= 0x7a) || (c >= 0x30 && c <= 0x39) || ch === "-" || ch === "_" || ch === "." || ch === "~" || (manterBarra && ch === "/")) r += ch;
        else r += "%" + (c < 16 ? "0" : "") + c.toString(16).toUpperCase();
    }
    return r;
}

interface PedidoPreAssinado {
    chaveId: string;
    segredo: string;
    regiao: string;        // "auto" no R2
    host: string;          // <conta>.r2.cloudflarestorage.com
    caminho: string;       // "/<balde>/<objeto>" (sem codificar)
    agoraMs: number;
    expiraS: number;       // 1 a 604800
}

/** "20130524T000000Z" */
function dataAmz(ms: number): string {
    const d = new Date(ms);
    const p = function (n: number) { return (n < 10 ? "0" : "") + n; };
    return d.getUTCFullYear() + p(d.getUTCMonth() + 1) + p(d.getUTCDate()) + "T" + p(d.getUTCHours()) + p(d.getUTCMinutes()) + p(d.getUTCSeconds()) + "Z";
}

/** URL GET pré-assinada (query string), só com o cabeçalho host assinado e corpo UNSIGNED-PAYLOAD. */
function urlPreAssinada(nk: nkruntime.Nakama, p: PedidoPreAssinado): string {
    const amz = dataAmz(p.agoraMs), dia = amz.substring(0, 8);
    const escopo = dia + "/" + p.regiao + "/s3/aws4_request";
    const params: string[][] = [
        ["X-Amz-Algorithm", "AWS4-HMAC-SHA256"],
        ["X-Amz-Credential", p.chaveId + "/" + escopo],
        ["X-Amz-Date", amz],
        ["X-Amz-Expires", String(p.expiraS)],
        ["X-Amz-SignedHeaders", "host"],
    ];
    params.sort(function (x, y) { return x[0] < y[0] ? -1 : x[0] > y[0] ? 1 : 0; });
    const query = params.map(function (kv) { return codificarAws(kv[0], false) + "=" + codificarAws(kv[1], false); }).join("&");
    const caminho = codificarAws(p.caminho, true);
    const canonico = "GET\n" + caminho + "\n" + query + "\nhost:" + p.host + "\n\nhost\nUNSIGNED-PAYLOAD";
    const paraAssinar = "AWS4-HMAC-SHA256\n" + amz + "\n" + escopo + "\n" + nk.sha256Hash(canonico);
    const kData = bytesDeBuffer(nk.hmacSha256Hash(dia, "AWS4" + p.segredo));
    const kRegiao = hmacBytes(kData, utf8Bytes(p.regiao));
    const kServico = hmacBytes(kRegiao, utf8Bytes("s3"));
    const kAssinar = hmacBytes(kServico, utf8Bytes("aws4_request"));
    const assinatura = hexDeBytes(hmacBytes(kAssinar, utf8Bytes(paraAssinar)));
    return "https://" + p.host + caminho + "?" + query + "&X-Amz-Signature=" + assinatura;
}

/**
 * Exemplo de URL pré-assinada da documentação da AWS ("Authenticating Requests: Using Query Parameters", S3):
 * GET /test.txt no examplebucket, 24/05/2013 00:00:00 UTC, 86400 s. Assinatura publicada:
 * aeeed9bbccd4d02ee5c0109b86d86835f995330da4c265957d157751f604d404
 * Confere também o SHA-256/HMAC em JavaScript contra o nk (mesmo texto, chave de texto) e a RFC 4231 caso 2 (chave em bytes).
 */
function vetorAwsSigV4(nk: nkruntime.Nakama): { [k: string]: any } {
    const url = urlPreAssinada(nk, {
        chaveId: "AKIAIOSFODNN7EXAMPLE", segredo: "wJalrXUtnFEMI/K7MDENG/bPxRfiCYEXAMPLEKEY", regiao: "us-east-1",
        host: "examplebucket.s3.amazonaws.com", caminho: "/test.txt", agoraMs: Date.UTC(2013, 4, 24, 0, 0, 0), expiraS: 86400,
    });
    const assinatura = (/X-Amz-Signature=([0-9a-f]{64})$/.exec(url) || ["", ""])[1];
    const esperado = "aeeed9bbccd4d02ee5c0109b86d86835f995330da4c265957d157751f604d404";
    const jsIgualNk = hexDeBytes(sha256Bytes(utf8Bytes("Pipa Verso ação"))) === nk.sha256Hash("Pipa Verso ação")
        && hexDeBytes(hmacBytes(utf8Bytes("chave-texto"), utf8Bytes("mensagem"))) === nk.base16Encode(nk.hmacSha256Hash("mensagem", "chave-texto")).toLowerCase();
    const k2: number[] = [], d2: number[] = [];
    for (let i = 0; i < 20; i++) k2.push(0xaa);
    for (let i = 0; i < 50; i++) d2.push(0xdd);
    const rfc4231 = hexDeBytes(hmacBytes(k2, d2)) === "773ea91e36800e46854db8ebd09181a72959098b3ef8c122d9635514ced565fe";
    return { url: url, assinatura: assinatura, esperado: esperado, confere: assinatura === esperado && jsIgualNk && rfc4231, jsIgualNk: jsIgualNk, rfc4231: rfc4231 };
}
