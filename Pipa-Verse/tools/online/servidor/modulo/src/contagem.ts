// Contador público de contas do site (seção "A TURMA NÃO PARA DE CRESCER", pipa-verso.com).
// POST /publico/contas (Caddy põe a http_key) -> { total, hoje, h24, serie: [{ dia: "AAAA-MM-DD", total }] }.
// Conta = usuário com e-mail (contas criadas pelo site, launcher ou Google); o usuário de sistema, contas sem e-mail
// (servidores da cidade) e contas de teste (@teste.pv, @exemplo.com) ficam de fora. "hoje" é o dia de Brasília. A série é o total acumulado no fim de cada um
// dos últimos CONTAGEM_DIAS dias, para o gráfico. Resultado guardado por CONTAGEM_CACHE_S segundos.

const CONTAGEM_DIAS = 30;
const CONTAGEM_CACHE_S = 60;
// contas dos testes automáticos (@teste.pv) e de exemplo não contam: o número do site é de gente de verdade
const CONTAGEM_FILTRO = "email IS NOT NULL AND email <> '' AND id <> '00000000-0000-0000-0000-000000000000' " +
    "AND lower(email) NOT LIKE '%@teste.pv' AND lower(email) NOT LIKE '%@exemplo.com' AND lower(email) NOT LIKE '%@example.com'";

interface ContagemContas { total: number; hoje: number; h24: number; serie: { dia: string; total: number }[]; }

/** Monta a contagem a partir das linhas do banco (separado para teste). */
function montarContagem(total: number, hoje: number, h24: number, antes: number, porDia: { dia: string; n: number }[], hojeIso: string): ContagemContas {
    const mapa: { [dia: string]: number } = {};
    porDia.forEach(function (l) { mapa[l.dia] = l.n; });
    const serie: { dia: string; total: number }[] = [];
    const base = Date.parse(hojeIso + "T12:00:00Z");
    let acumulado = antes;
    for (let i = CONTAGEM_DIAS - 1; i >= 0; i--) {
        const dia = new Date(base - i * 86400000).toISOString().slice(0, 10);
        acumulado += mapa[dia] || 0;
        serie.push({ dia: dia, total: acumulado });
    }
    return { total: total, hoje: hoje, h24: h24, serie: serie };
}

function rpcPublicoContas(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const agora = Math.floor(Date.now() / 1000);
    try {
        const c = nk.storageRead([{ collection: "site", key: "contagem_contas", userId: "00000000-0000-0000-0000-000000000000" }]);
        if (c.length && (c[0].value as any).em > agora - CONTAGEM_CACHE_S) return JSON.stringify((c[0].value as any).dados);
    } catch (e) { /* sem cache: conta de novo */ }
    const tz = "America/Sao_Paulo";
    const r = nk.sqlQuery(
        "SELECT count(*) AS total, " +
        "count(*) FILTER (WHERE (create_time AT TIME ZONE '" + tz + "')::date = (now() AT TIME ZONE '" + tz + "')::date) AS hoje, " +
        "count(*) FILTER (WHERE create_time > now() - interval '24 hours') AS h24, " +
        "count(*) FILTER (WHERE (create_time AT TIME ZONE '" + tz + "')::date <= (now() AT TIME ZONE '" + tz + "')::date - " + CONTAGEM_DIAS + ") AS antes, " +
        "to_char((now() AT TIME ZONE '" + tz + "')::date, 'YYYY-MM-DD') AS hoje_iso " +
        "FROM users WHERE " + CONTAGEM_FILTRO, []);
    const dias = nk.sqlQuery(
        "SELECT to_char((create_time AT TIME ZONE '" + tz + "')::date, 'YYYY-MM-DD') AS dia, count(*) AS n FROM users " +
        "WHERE " + CONTAGEM_FILTRO + " AND (create_time AT TIME ZONE '" + tz + "')::date > (now() AT TIME ZONE '" + tz + "')::date - " + CONTAGEM_DIAS + " GROUP BY 1", []);
    const l = r[0] || {};
    const dados = montarContagem(Number(l.total) || 0, Number(l.hoje) || 0, Number(l.h24) || 0, Number(l.antes) || 0,
        dias.map(function (d: any) { return { dia: String(d.dia), n: Number(d.n) || 0 }; }),
        String(l.hoje_iso || new Date().toISOString().slice(0, 10)));
    try {
        nk.storageWrite([{ collection: "site", key: "contagem_contas", userId: "00000000-0000-0000-0000-000000000000",
            value: { em: agora, dados: dados }, permissionRead: 0, permissionWrite: 0 }]);
    } catch (e) { logger.warn("contagem: cache não gravou: %s", String(e)); }
    return JSON.stringify(dados);
}
