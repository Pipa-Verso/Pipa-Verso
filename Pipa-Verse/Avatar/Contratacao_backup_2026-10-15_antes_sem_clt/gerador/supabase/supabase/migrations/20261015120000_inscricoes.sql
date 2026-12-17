-- Inscrições dos formulários de vagas do Pipa Verse.
-- O site (chave pública) só pode INSERIR. Ler, só pelo painel do Supabase.
create table if not exists public.inscricoes (
  id         bigint generated always as identity primary key,
  criado_em  timestamptz not null default now(),
  vaga       text not null,
  slug       text not null check (slug in ('artista3d', 'animador3d', 'socialmedia', 'desenvolvedor')),
  nome       text not null check (char_length(nome) between 1 and 200),
  email      text not null check (char_length(email) between 3 and 200),
  whatsapp   text check (char_length(whatsapp) <= 60),
  cidade     text check (char_length(cidade) <= 200),
  triagem    jsonb,
  dados      jsonb not null,
  constraint dados_tamanho check (pg_column_size(dados) < 200000)
);

create index if not exists inscricoes_slug_data on public.inscricoes (slug, criado_em desc);

alter table public.inscricoes enable row level security;

revoke all on table public.inscricoes from anon, authenticated;
grant insert (vaga, slug, nome, email, whatsapp, cidade, triagem, dados) on table public.inscricoes to anon;

drop policy if exists "site pode inserir" on public.inscricoes;
create policy "site pode inserir" on public.inscricoes
  for insert to anon with check (true);
