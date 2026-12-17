-- Link secreto de cada inscrição: abre o formulário preenchido (só leitura).
-- O token é aleatório (uuid v4) e o site não consegue escolhê-lo nem listar inscrições.
alter table public.inscricoes add column if not exists token uuid not null default gen_random_uuid();
create unique index if not exists inscricoes_token on public.inscricoes (token);

create or replace function public.ver_inscricao(p_token uuid)
returns jsonb
language sql
stable
security definer
set search_path = ''
as $$
  select jsonb_build_object('id', i.id, 'criado_em', i.criado_em, 'slug', i.slug, 'dados', i.dados)
  from public.inscricoes i
  where i.token = p_token;
$$;

revoke execute on function public.ver_inscricao(uuid) from public;
grant execute on function public.ver_inscricao(uuid) to anon, authenticated;
