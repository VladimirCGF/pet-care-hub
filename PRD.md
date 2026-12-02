# PRD — PetCare Hub (Product Requirements Document & Análise de Estado)

**Disciplina:** Tópicos em Programação III — 2026.2  
**Cenário:** 02 — PetCare Hub (Clínica Veterinária)  
**Base da análise:** `Avaliacao_Final_Topicos_III_2026_2.pdf`, `PetCareHub_Escopo.md`, `README.md` e código-fonte da solução `PetCareHub.sln`  
**Atualizado em:** 02/12/2026 (pós-implementação do front-end completo, `README.md`, `.gitignore` e `tests/PetCareHub.Tests`)

---

## 1. Resumo Executivo

O **PetCare Hub** é uma aplicação web com API REST própria em **ASP.NET Core 10**, **Entity Framework Core** e **SQL Server**, integrada à API pública **ViaCEP**, para gestão de clínicas veterinárias (tutores, animais, agenda, atendimentos, vacinação, histórico clínico e controle financeiro).

### Diagnóstico Geral do Projeto

| Área | Situação Atual | Maturidade Estimada | Observação Principal |
|---|---|---|---|
| **Domínio e Regras de Negócio** (`PetCareHub.Domain`) | Concluído | **100%** | 20 entidades (mínimo exigido: 17), encapsulamento, TPT, validações e regras RN01–RN15 no domínio. |
| **Persistência e Seed** (`PetCareHub.Data`) | Concluído | **100%** | `DbContext`, fluent configurations, tokens de concorrência (`rowversion`), migration inicial e seed idempotente. |
| **API REST e ViaCEP** (`PetCareHub.Api`) | Concluído | **98%** | Todos os endpoints públicos, autenticados e administrativos documentados no Swagger + integração ViaCEP + `ProblemDetails`. |
| **Front-end Web** (`PetCareHub.Web`) | Concluído (código) | **95%** | Todas as **11 telas** implementadas e validadas sintaticamente (`node --check`). Pendente apenas validação funcional ao vivo no navegador (375 px e 1280 px) com API + SQL Server. |
| **Testes e Validação E2E** (`tests/`, `scripts/`) | Bloqueado no ambiente atual | **80%** | `tests/PetCareHub.Tests` compilando + `scripts/teste-aceite.ps1` pronto + `User Secrets` e `MSSQLSERVER` ativos. Execução de `PetCareHub.Api.exe` e `PetCareHub.Tests.dll` nesta pasta (`OneDrive`) bloqueada por política de Controle de Aplicativo do Windows (`0x800711C7`). |
| **Documentação, Git e Entrega** | Parcial | **75%** | Repositório Git conectado a `origin/main`, `.gitignore` e `README.md` prontos. Pendente: acesso ao professor (`jhoseju@gmail.com`), seção de autoria no `README.md` e campos `[PREENCHER]` de `PetCareHub_Escopo.md`. |

> **Status frente à regra de nota máxima (3,5/10,0):** Os bloqueadores de código que impediam os passos 7 a 13 pela interface (`atendimento.html`, `historico.html`, `financeiro.html`) foram **resolvidos**. Agora, o foco crítico para garantir a nota plena é **configurar os User Secrets e SQL Server locais, executar e validar o fluxo completo de ponta a ponta** e finalizar a entrega no Git com a autoria da dupla.

---

## 2. O que Já Foi Feito

### 2.1 Arquitetura e Build da Solução
- Solução `PetCareHub.sln` estruturada em **5 projetos reais** (.NET `net10.0`, compilando no SDK `10.0.401` com **0 erros e 0 avisos**):
  - `src/PetCareHub.Domain` — Entidades, enums, exceções de domínio e validação customizada.
  - `src/PetCareHub.Data` — `PetCareHubDbContext`, configurações EF Core, migrations e seed.
  - `src/PetCareHub.Api` — Controllers, Services, DTOs/Mapeamentos, Infraestrutura (Identity, JWT, políticas, `TratadorExcecoes`), integração ViaCEP e Swagger.
  - `src/PetCareHub.Web` — Aplicação web estática (HTML5 + Bootstrap 5.3.3 + Bootstrap Icons + Vanilla JS) servida via ASP.NET Core com `/config.js` dinâmico.
  - `tests/PetCareHub.Tests` — Projeto de testes unitários `xUnit` cobrindo regras de negócio do domínio (`ValidacaoEAnimalTests`, `AgendamentoEAtendimentoTests`, `VacinaEFinanceiroTests`).

### 2.2 Modelo de Dados e Domínio (`PetCareHub.Domain` e `PetCareHub.Data`)
- **20 entidades implementadas** (superando o mínimo de 17):
  - Usuários (herança *Table-Per-Type* via `UseTptMappingStrategy()`): `Usuario`, `Tutor`, `Atendente`, `Veterinario`.
  - Endereçamento e auditoria: `Endereco` (1:1 com `Tutor`, PK = `TutorId`), `CepConsulta` (log de consultas ViaCEP com origem, timestamp, JSON bruto e flag `Incompleto`).
  - Catálogos: `Especie`, `Raca`, `Especialidade`, `VeterinarioEspecialidade` (N:N), `Procedimento`, `Vacina`.
  - Núcleo clínico: `Animal`, `Agendamento`, `Atendimento` (1:1 com `Agendamento`), `AtendimentoProcedimento` (N:N com quantidade e valor congelado), `AplicacaoVacina` (N:N com lote, dose, reforço e próxima dose).
  - Financeiro: `LancamentoFinanceiro` (1:1 com `Atendimento` via índice único em `AtendimentoId`), `ItemLancamento`, `Pagamento`.
- **Qualidade de modelagem e banco:**
  - Encapsulamento com `private set`, construtores protegidos para EF Core, `IReadOnlyCollection<T>` e regras encapsuladas em métodos de domínio (`Agendamento.Criar`, `Cancelar`, `RegistrarFalta`, `IniciarAtendimento`, `Atendimento.AtualizarRegistroClinico`, `AdicionarProcedimento`, `AplicarVacina`, `Concluir`, `AplicacaoVacina.CalcularProximaDose`, `LancamentoFinanceiro.RegistrarPagamento`, `Animal.Inativar`).
  - Validação customizada de CPF em `CpfAttribute` (11 dígitos numéricos, bloqueio de dígitos repetidos e cálculo dos dois dígitos verificadores).
  - Data Annotations nos campos e DTOs (`Required`, `StringLength`, `Range`, `EmailAddress`, `RegularExpression`, `Column(TypeName = "decimal(18,2)")`).
  - `PetCareHubDbContext` configurado com conversão automática de `DateTime` para UTC, `DateOnly` para datas puras, `DeleteBehavior.Restrict` global (preserva histórico conforme RN15) e `Versao` (`IsRowVersion()`) em `Agendamento`, `Atendimento` e `LancamentoFinanceiro` para controle de concorrência.
  - Migration inicial versionada: `src/PetCareHub.Data/Migrations/20261130190558_Inicial.cs`.
  - `DesignTimeDbContextFactory` configurado para `dotnet ef` usando `PETCAREHUB_CONNECTION` ou fallback local.
  - `DbSeeder.SeedAsync` **idempotente** (busca por chave natural antes de inserir), populando catálogos (`Cão`/`Gato`, raças, especialidades, 3 procedimentos, vacinas `V10` e `V4`), 4 usuários de demonstração (`admin@petcare.demo`, `atendente@petcare.demo`, `vet@petcare.demo` Dra. Ana Lima, `tutor@petcare.demo` Maria Souza, senha `Demo@123`) e o animal `Thor`.

### 2.3 API Própria, Segurança e ViaCEP (`PetCareHub.Api`)
- **Autenticação e Autorização:**
  - **ASP.NET Core Identity** (`AddIdentityCore`): `Usuario : IdentityUser<int>` mantendo a herança TPT, `UserManager`/`SignInManager`, roles em `AspNetRoles` (uma por perfil), lockout após 5 tentativas (HTTP 423) e migration `MigraParaIdentity` que preserva as senhas existentes.
  - JWT Bearer (`TokenService`) com claims de `Id`, `Nome`, `Email` e as roles do Identity (contrato de `POST /api/auth/login` inalterado).
  - 6 políticas em `Politicas`: `Admin`, `Equipe` (Atendente/Admin), `Veterinario`, `Agendadores` (Tutor/Atendente/Admin), `LeituraFinanceira` e `LeituraClinica`.
  - Segredos (`ConnectionStrings:PetCareHub` e `Jwt:Key`) mantidos fora do Git, com `UserSecretsId` configurado e modelo em `appsettings.Example.json`.
- **Tratamento global de erros (`TratadorExcecoes`):**
  - Mapeia exceções de domínio e de SQL Server para `ProblemDetails` com status HTTP corretos: `400`, `401`, `403`, `404`, `409` (inclui deadlock `1205`, violação de unicidade `2601`/`2627` e `DbUpdateConcurrencyException`), `422` e `503`, incluindo o campo de extensão `regra` (ex.: `"RN04"`).
- **Swagger / OpenAPI:** Configurado com esquema Bearer e comentários XML (`GenerateDocumentationFile = true`).
- **Integração ViaCEP (`ViaCepClient` + `EnderecoService`):**
  - Registrada via `AddHttpClient<IViaCepClient, ViaCepClient>` com `BaseUrl` e timeout configuráveis (`ViaCepOptions`).
  - `BoolFlexivelConverter` trata tanto `"erro": "true"` (string) quanto `"erro": true` (boolean).
  - Trata entrada inválida (`400`), CEP inexistente (`404`), indisponibilidade/timeout (`503`) e resposta incompleta (`200` com `incompleto = true`).
  - Registra cada consulta em `CepConsultas` e calcula automaticamente `CorrigidoManualmente` ao salvar o `Endereco`.
- **Endpoints implementados:**
  - **Públicos (`PublicoController`, `AuthController`):** `GET /api/publico/especies`, `vacinas`, `procedimentos`, `veterinarios`, `especialidades`, `cep/{cep}`; `POST /api/auth/login`, `registrar-tutor`.
  - **Tutores (`TutoresController`):** `GET /api/tutores`, `GET /api/tutores/{id}`, `POST /api/tutores`, `PUT /api/tutores/{id}/endereco`.
  - **Animais (`AnimaisController`):** `GET/POST/PUT/DELETE /api/animais`, `GET /api/animais/{id}/historico`, `GET /api/animais/{id}/proximas-doses`.
  - **Agendamentos (`AgendamentosController`):** `GET /api/agendamentos`, `GET /api/agendamentos/{id}`, `POST /api/agendamentos`, `POST .../cancelar`, `POST .../registrar-falta`, `POST .../iniciar-atendimento`.
  - **Atendimentos (`AtendimentosController`):** `GET /api/atendimentos/{id}`, `PUT /api/atendimentos/{id}`, `POST .../procedimentos`, `POST .../vacinas`, `POST .../concluir`.
  - **Financeiro (`FinanceiroController`):** `GET /api/financeiro/lancamentos`, `GET /api/financeiro/lancamentos/{id}`, `POST .../pagamentos`.
  - **Administração (`AdminController`):** CRUD/inativação/reativação de `procedimentos` e `vacinas`, criação de `especies`, `racas` e `especialidades`, e listagem/criação/inativação/reativação de `usuarios`.

### 2.4 Cobertura das Regras de Negócio (RN01–RN15)

| Regra | Descrição resumida | Backend (API/Domínio) | Front-end (Web — código) |
|---|---|---|---|
| **RN01** | Raça pertence à espécie; nascimento não futuro | ✅ Implementado (`Animal`, `AnimalService`) | ✅ Implementado (`animais.html`) |
| **RN02** | Tutor só acessa próprios recursos; Vet só própria agenda | ✅ Implementado (services) | ✅ Implementado (`animais.html`, `agenda.html`, `agendar.html`, `historico.html`, `financeiro.html`, `tutores.html`) |
| **RN03** | Agendamento exige animal ativo, vet ativo e data futura | ✅ Implementado (`Agendamento.Criar`) | ✅ Implementado (`agendar.html`) |
| **RN04** | Sem sobreposição de horário por vet (transação serializable, 409) | ✅ Implementado (`AgendamentoService`) | ✅ Implementado (`agendar.html` exibe conflito 409) |
| **RN05** | Transições de status; `Faltou` apenas pós-horário por equipe | ✅ Implementado (`Agendamento`) | ✅ Implementado (`agenda.html`) |
| **RN06** | Cancelamento com antecedência mín. (2h), salvo equipe | ✅ Implementado (`Agendamento.Cancelar`) | ✅ Implementado (`agenda.html`) |
| **RN07** | Só o vet do agendamento inicia, e somente no dia | ✅ Implementado (`Agendamento.IniciarAtendimento`, `AtendimentoService`) | ✅ Implementado (`agenda.html` → `atendimento.html`) |
| **RN08** | Preço congelado; procedimento repetido soma qtd; bloqueio após concluir | ✅ Implementado (`Atendimento`) | ✅ Implementado (`atendimento.html`) |
| **RN09** | Vacina: espécie-alvo, sequência de doses, intervalo mín. e reforço | ✅ Implementado (`AplicacaoVacina`) | ✅ Implementado (`atendimento.html`) |
| **RN10** | Cálculo de `ProximaDoseEm` | ✅ Implementado (`AplicacaoVacina.CalcularProximaDose`) | ✅ Implementado (`atendimento.html` e `historico.html`) |
| **RN11** | Concluir exige >= 1 item (422) e impede duplicidade (409 + UK) | ✅ Implementado (`Atendimento.Concluir` + DB) | ✅ Implementado (`atendimento.html`) |
| **RN12** | Geração transacional de 1 `LancamentoFinanceiro` + itens | ✅ Implementado (`AtendimentoService`, `LancamentoFinanceiro`) | ✅ Implementado (`atendimento.html` e `financeiro.html`) |
| **RN13** | Pagamento `> 0` e `<= SaldoDevedor`; transição de status | ✅ Implementado (`LancamentoFinanceiro`) | ✅ Implementado (`financeiro.html`) |
| **RN14** | ViaCEP 8 dígitos, fallback manual, `CorrigidoManualmente`, log | ✅ Implementado (`ViaCepClient`, `EnderecoService`) | ✅ Implementado (`cadastro-tutor.html` e `tutores.html`) |
| **RN15** | Exclusão lógica (`Inativar`) preservando histórico | ✅ Implementado (`Animal`, `Procedimento`, `Vacina`, `Usuario`) | ✅ Implementado (`animais.html` e `admin.html`) |

### 2.5 Front-end Implementado (`PetCareHub.Web`)
- **Infraestrutura compartilhada:**
  - `Program.cs` servindo arquivos estáticos e expondo `/config.js` com `ApiBaseUrl`.
  - `wwwroot/js/app.js`: cliente `fetch` autenticado com Bearer token (`localStorage`), tratamento padronizado de `ApiError` (exibindo `regra` e `status`), formatadores (`fmt`), badges de status (`badge`), estados visuais (`ui.carregando`, `ui.vazio`, `ui.erro`, `ui.toast`, `ui.ocupado`), navbar dinâmica por perfil e guardião de acesso `exigirLogin`.
  - `wwwroot/css/app.css`: identidade visual consistente (verde-petróleo `#0f766e`), estilos para `.timeline`, `.campo-incompleto`, badges de status e responsividade em tabela (`.table-responsive-stack` para `< 576px`).
- **Todas as 11 páginas HTML implementadas e validadas sintaticamente (`node --check`):**
  1. `index.html` — Catálogo público (visitante) ou dashboard com atalhos por perfil + agenda de hoje (autenticado).
  2. `login.html` — Autenticação com preenchimento rápido dos 4 perfis demo (`Demo@123`).
  3. `cadastro-tutor.html` — Autocadastro de visitante e cadastro no balcão (Atendente/Admin), com busca de CEP no ViaCEP, exibição da origem/data, destaque de campos incompletos e liberação manual em caso de `503`.
  4. `tutores.html` — Listagem/busca de tutores para equipe, visualização do próprio cadastro para `Tutor` e correção manual de endereço (`PUT /api/tutores/{id}/endereco` + consulta ViaCEP).
  5. `animais.html` — CRUD de animais por perfil (leitura para Veterinário), busca de tutor para equipe, filtro de inativos, inativação (RN15) e links para histórico e agendamento.
  6. `agendar.html` — Formulário de agendamento com visualização dos horários ocupados do veterinário no dia e exibição de conflito (RN04).
  7. `agenda.html` — Agenda filtrada por data e perfil com ações contextuais (cancelar, registrar falta, iniciar/abrir atendimento, ver histórico).
  8. `atendimento.html` — Edição de anamnese e diagnóstico, adição de procedimentos, aplicação de vacinas com próxima dose e conclusão transacional com geração do lançamento financeiro (passos 7–11 do roteiro de aceite).
  9. `historico.html` — Ficha do animal, próximas doses de vacina com alerta de atraso, carteira de vacinação e linha do tempo clínica com resumo de cobrança (passo 12 do roteiro de aceite).
  10. `financeiro.html` — Filtros por status e tutor, detalhamento de itens e pagamentos e registro de pagamento parcial ou quitação (passo 13 do roteiro de aceite).
  11. `admin.html` — Abas administrativas para procedimentos, vacinas, espécies/raças, especialidades e usuários (criar, editar, inativar/reativar).

### 2.6 Scripts, Testes e Documentação
- `tests/PetCareHub.Tests`: suíte `xUnit` criada para regras puras de domínio (RN01, RN03, RN05–RN15 e `CpfAttribute`), compilando sem erros.
- `scripts/teste-aceite.ps1`: automatiza todos os 13 passos da seção 6.2 e os cenários de falha da seção 6.4 diretamente contra os endpoints da API.
- `README.md`: criado na raiz com versão do SDK (`10.0.401`), estrutura da solução, configuração de SQL Server e User Secrets, comandos de build/testes/migrations/execução, URLs, credenciais de demonstração, roteiro de aceite, exemplos de requisição pública/autenticada e observações do ViaCEP.
- `.gitignore`: configurado na raiz para artefatos .NET, IDEs, segredos locais e logs.
- `PetCareHub_Escopo.md`: decisão de tecnologia do front-end registrada na Seção 15 (item 6).

---

## 3. O que Falta Fazer (Pendências Atuais)

### 3.1 Prioridade P0 — Validação Local, Banco de Dados e Teste Ponta a Ponta

Como o ambiente local do usuário (User Secrets em `AppData`, SQL Server e rede externa ao ViaCEP) fica fora do sandbox de execução automática, as etapas abaixo ainda precisam ser executadas e confirmadas:

1. **Segredos e SQL Server local (já verificados):**
   - `ConnectionStrings:PetCareHub` e `Jwt:Key` já estão configurados via `dotnet user-secrets` em `src/PetCareHub.Api`.
   - O serviço `MSSQLSERVER` está em execução (`Running`).
2. **Desbloquear execução e rodar testes/aplicação:**
   - A execução de `PetCareHub.Api.exe` e `PetCareHub.Tests.dll` na pasta atual (`OneDrive`) foi bloqueada pela política de Controle de Aplicativo do Windows (*"Uma política de Controle de Aplicativo bloqueou este arquivo"* / `0x800711C7`).
   - Clonar/executar em uma pasta local liberada (ex.: `C:\dev\petcarehub`) ou liberar a política no Windows para rodar:
     - `dotnet test PetCareHub.sln --no-build`
     - `dotnet run --project src\PetCareHub.Api` + `dotnet run --project src\PetCareHub.Web`
     - `powershell -ExecutionPolicy Bypass -File scripts\teste-aceite.ps1`
3. **Executar o roteiro de aceite manualmente pela interface Web (`http://localhost:5294`):**
   - Percorrer os 13 passos da seção 6.2 no navegador (especialmente as novas telas `atendimento.html`, `historico.html`, `financeiro.html`, `admin.html` e `tutores.html`).
   - Testar os casos de erro tratados pela UI (RN01, RN04, RN07, RN09, RN11, RN13, ViaCEP 400/404/incompleto/503).
   - Validar layout e legibilidade em duas larguras: **375 px** (celular) e **1280 px** (desktop).
4. **Conferência no SQL Server e evidências de apresentação:**
   - Rodar as 4 queries SQL da seção 6.3 de `PetCareHub_Escopo.md` e validar os registros em `Atendimentos`, `LancamentosFinanceiros`, `ItensLancamento`, `AplicacoesVacina` e `CepConsultas`.
   - Salvar evidência de consulta real ao ViaCEP (`01001000`), caso o provedor externo oscile durante a apresentação.

### 3.2 Prioridade P0/P1 — Git, Autoria e Fechamento Acadêmico

1. **Repositório Git e controle de versão:**
   - Conceder acesso ao professor (`jhoseju@gmail.com`) no GitHub (`https://github.com/VladimirCGF/pet-care-hub`).
   - Registrar commits identificáveis por integrante (incluindo `Co-authored-by:` em programação em par) e enviar as atualizações finais para `origin/main`.
2. **Preencher metadados pendentes:**
   - Preencher os campos `[PREENCHER]` em `PetCareHub_Escopo.md` (Seção 1: URL do repositório, confirmação de acesso, nomes/perfis Git e hash do commit final; Seção 13: tabela de autoria e commits/PRs; Seção 14: checklist dos marcos).
   - Adicionar a seção de autoria por integrante com commits/PRs ao `README.md`.

### 3.3 Prioridade P2 — Melhorias Opcionais (Não Bloqueantes)

- **Operações administrativas extras na API:** editar usuários (`PUT /api/admin/usuarios/{id}`), editar/inativar espécies, raças e especialidades, ou endpoint `DELETE /api/tutores/{id}` dedicado (atualmente tutores são inativados via `DELETE /api/admin/usuarios/{id}`).

---

## 4. Próximos Passos Imediatos

1. Configurar `user-secrets` em `src/PetCareHub.Api`, subir API + Web e executar `scripts\teste-aceite.ps1` (além de `dotnet test` em pasta liberada pelo Controle de Aplicativo).
2. Validar manualmente os 13 passos na interface Web (375 px e 1280 px) e rodar as 4 consultas SQL da seção 6.3.
3. Conceder acesso a `jhoseju@gmail.com`, preencher os campos `[PREENCHER]` em `PetCareHub_Escopo.md`, adicionar a autoria no `README.md` e enviar o commit final (com esta atualização do `PRD.md`).
