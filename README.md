# PetCare Hub

Sistema de gestão para clínica veterinária desenvolvido em **ASP.NET Core 10**, **Entity Framework Core** e **SQL Server**, com API REST documentada no Swagger/OpenAPI, integração externa com o **ViaCEP** e interface web responsiva em HTML5, Bootstrap 5 e JavaScript.

---

## Pré-requisitos e Versão do SDK

- **.NET SDK:** `10.0.401` (verificado com `dotnet --version`; compatível com `.NET 10.0` ou superior)
- **Banco de dados:** SQL Server (LocalDB, Express ou instância local na porta padrão)
- **Ferramenta EF Core (opcional para rodar migrations manualmente):**
  ```powershell
  dotnet tool install --global dotnet-ef
  ```

---

## Estrutura da Solução

```text
PetCareHub.sln
├── src/PetCareHub.Domain    → Entidades (20), enums, exceções tipadas e validação de CPF
├── src/PetCareHub.Data      → IdentityDbContext, configurações Fluent API (TPT, 1:1, 1:N, N:N), migrations e seed idempotente
├── src/PetCareHub.Api       → Controllers, Services, DTOs, ASP.NET Core Identity + JWT Bearer, ProblemDetails, Swagger e ViaCepClient
├── src/PetCareHub.Web       → Front-end (HTML + Bootstrap 5 + JS) que consome a API via fetch
├── tests/PetCareHub.Tests   → Testes unitários (xUnit) das regras de negócio do domínio
└── scripts/teste-aceite.ps1 → Script de validação automatizada do roteiro de aceite via API
```

---

## Documentação e Diagramas

Todos os diagramas estão em Mermaid no [`PetCareHub_Escopo.md`](PetCareHub_Escopo.md). O GitHub os renderiza automaticamente; no VS Code, use a extensão *Markdown Preview Mermaid Support*.

| Documento | Onde |
|---|---|
| **Diagrama de casos de uso** (Marco 1): atores, casos de uso UC00–UC17 e o ViaCEP | [Escopo §4](PetCareHub_Escopo.md#4-diagrama-de-casos-de-uso) |
| **Diagrama do banco** (Marco 2): entidades, cardinalidades (1:1, 1:N, N:N, herança) e chaves PK/FK/UK | [Escopo §8.2](PetCareHub_Escopo.md#82-diagrama-do-banco) |
| Perfis, regras de negócio (RN01–RN15) e teste de aceite | [Escopo §3, §5 e §6](PetCareHub_Escopo.md) |
| Estado do projeto e pendências | [`PRD.md`](PRD.md) |
| Plano da migração para o ASP.NET Core Identity | [`PLANO_MIGRACAO_IDENTITY.md`](PLANO_MIGRACAO_IDENTITY.md) |

---

## Configuração Local (SQL Server e Segredos)

As credenciais e a chave do JWT **não** ficam versionadas em `appsettings.json` (veja o modelo em `src/PetCareHub.Api/appsettings.Example.json`). Configure via **User Secrets** no projeto da API:

```powershell
cd src\PetCareHub.Api
dotnet user-secrets set "ConnectionStrings:PetCareHub" "Server=localhost;Database=PetCareHub;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:Key" "troque-por-uma-chave-segura-com-pelo-menos-32-caracteres"
```

> **Alternativa via variáveis de ambiente:** defina `ConnectionStrings__PetCareHub` e `Jwt__Key`.

> **LocalDB:** caso utilize `(localdb)\mssqllocaldb`, substitua `Server=localhost` por `Server=(localdb)\mssqllocaldb`.

---

## Restaurar, Compilar, Testar e Iniciar os Projetos

Na raiz do repositório:

```powershell
# 1. Restaurar dependências, compilar e rodar testes unitários
dotnet restore PetCareHub.sln
dotnet build PetCareHub.sln --no-restore
dotnet test PetCareHub.sln --no-build

# 2. (Opcional) Aplicar migrations manualmente pelo EF Core CLI
# Em Development, appsettings.Development.json já define Database:AplicarMigrationsAoIniciar = true.
dotnet ef database update --project src\PetCareHub.Data --startup-project src\PetCareHub.Api
```

Em dois terminais separados, inicie a API e o Front-end:

```powershell
# Terminal 1 — API
dotnet run --project src\PetCareHub.Api

# Terminal 2 — Front-end Web
dotnet run --project src\PetCareHub.Web
```

> **Bancos criados antes da migração para o Identity:** a migration `20261202183000_MigraParaIdentity` é aplicada automaticamente (ou pelo `dotnet ef database update` acima). Ela renomeia `SenhaHash` para `PasswordHash` (as senhas existentes continuam válidas), cria as tabelas `AspNet*` e vincula cada usuário à role do seu perfil.

---

## Autenticação e Autorização (ASP.NET Core Identity + JWT)

- **Usuários:** `Usuario` herda de `IdentityUser<int>` (tabela `Usuarios`, herança TPT para `Tutores`, `Atendentes` e `Veterinarios`). Senhas, e-mail único e bloqueio são gerenciados pelo `UserManager<Usuario>`.
- **Perfis:** cada perfil é uma role do Identity (`AspNetRoles`: `Administrador`, `Atendente`, `Veterinario`, `Tutor`), atribuída na criação do usuário (`UsuarioService`, na mesma transação). As políticas (`Admin`, `Equipe`, `Agendadores`...) usam essas roles.
- **Login:** `POST /api/auth/login` valida a senha com `SignInManager.CheckPasswordSignInAsync` e devolve um **JWT** (não há cookie). O token traz as roles do usuário.
- **Política de senha:** mínimo de 6 caracteres (mesma regra das telas).
- **Bloqueio:** após 5 senhas erradas seguidas, a conta fica bloqueada por 5 minutos (HTTP `423`). Usuário inativado (RN15) recebe `401`.
- **Erros do Identity:** e-mail repetido → `409`; senha fora da política → `400` (mensagens em português).

---

## URLs da Aplicação

| Serviço | URL |
|---|---|
| **Interface Web** | `http://localhost:5294` (ou `https://localhost:7216`) |
| **API REST** | `http://localhost:5150` (ou `https://localhost:7022`) |
| **Swagger / OpenAPI** | `http://localhost:5150/swagger` |

---

## Perfis de Demonstração e Dados Iniciais (Seed)

O `DbSeeder` é idempotente (verifica existência por chave natural) e popula automaticamente na inicialização:

- **Senha padrão de todos os usuários de demonstração:** `Demo@123`

| Perfil | E-mail | Detalhe |
|---|---|---|
| **Administrador** | `admin@petcare.demo` | Administrador Demo |
| **Atendente** | `atendente@petcare.demo` | Carlos Recepção (`ATD-0001`) |
| **Veterinário** | `vet@petcare.demo` | Dra. Ana Lima (`CRMV 00001-SP`, Clínica geral) |
| **Tutor** | `tutor@petcare.demo` | Maria Souza (animal cadastrado: **Thor**, Cão Labrador) |

**Catálogos iniciais:**
- **Espécies / raças:** Cão (Labrador, SRD), Gato (Siamês, SRD)
- **Procedimentos:** Consulta clínica geral (R$ 120,00), Vermifugação (R$ 45,00), Curativo (R$ 60,00)
- **Vacinas:** V10 (Cão — 3 doses, intervalo 21 dias, reforço 365 dias, R$ 90,00) e V4 (Gato — 3 doses, intervalo 21 dias, reforço 365 dias, R$ 95,00)

---

## Roteiro de Aceite

### Pela Interface Web (`http://localhost:5294`)
1. **Login (`login.html`):** entrar como Atendente (`atendente@petcare.demo` / `Demo@123`).
2. **Cadastrar tutor com CEP (`cadastro-tutor.html`):** digitar um CEP válido (ex.: `01001000`), buscar via ViaCEP, preencher os dados do tutor e salvar.
3. **Cadastrar animal (`animais.html`):** cadastrar um cão para o novo tutor (ex.: espécie `Cão`, raça `SRD`).
4. **Agendar consulta (`agendar.html`):** agendar para hoje em horário futuro com a `Dra. Ana Lima`.
5. **Validar conflito de horário (`agendar.html`):** tentar agendar o animal `Thor` no mesmo horário com a mesma veterinária → rejeitado com HTTP `409` (`RN04`).
6. **Agenda da veterinária (`agenda.html`):** entrar como `vet@petcare.demo` e conferir somente a própria agenda do dia.
7. **Iniciar atendimento (`agenda.html` → `atendimento.html`):** clicar em *Iniciar atendimento*.
8. **Registrar procedimento (`atendimento.html`):** adicionar *Consulta clínica geral* (R$ 120,00).
9. **Aplicar vacina (`atendimento.html`):** aplicar `V10` informando o lote → próxima dose calculada para hoje + 21 dias (`RN09`, `RN10`).
10. **Concluir atendimento (`atendimento.html`):** concluir → gera lançamento financeiro único de R$ 210,00 com status `Pendente` (`RN11`, `RN12`).
11. **Bloqueio de conclusão duplicada:** uma segunda tentativa de concluir é rejeitada com `409` sem duplicar lançamento (`RN11`).
12. **Histórico do tutor (`historico.html`):** entrar com o tutor cadastrado e verificar consulta, procedimento, vacina, próxima dose e cobrança (`RN02`).
13. **Pagamento (`financeiro.html`):** entrar como Atendente, registrar pagamento parcial (`ParcialmentePago`) e quitar o restante (`Pago`) (`RN13`).

### Via Script Automatizado (API)
Com a API rodando em `http://localhost:5150`:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\teste-aceite.ps1
```

---

## Exemplos de Requisições à API

### Requisição Pública (Consulta ViaCEP)
```http
GET http://localhost:5150/api/publico/cep/01001000
Accept: application/json
```

### Requisição Autenticada (Concluir Atendimento)
```http
POST http://localhost:5150/api/atendimentos/1/concluir
Authorization: Bearer {token-jwt-do-veterinario}
Accept: application/json
```

---

## Integração Externa — ViaCEP

- **Documentação oficial:** [https://viacep.com.br](https://viacep.com.br)
- **Endpoint consumido:** `GET https://viacep.com.br/ws/{cep}/json/` (sem necessidade de chave de API).
- **Observações técnicas registradas:**
  - Quando um CEP não existe, o serviço retorna HTTP `200` com campo `erro` que pode vir como booleano (`true`) ou string (`"true"`). O `ViaCepResponse` trata ambos com `BoolFlexivelConverter`.
  - CEPs genéricos (sem logradouro ou bairro) retornam HTTP `200` com `incompleto = true`; a interface destaca os campos faltantes e o backend grava `CorrigidoManualmente = true` ao salvar alterações manuais.
  - Falhas de rede ou timeout retornam HTTP `503` e a interface libera o preenchimento manual completo.
  - Todas as consultas bem-sucedidas são registradas como histórico em `CepConsultas` (`Origem = "ViaCEP"`, `ConsultadoEm` em UTC, `RespostaJson`).

---

## Autoria e Histórico de Commits

**Trabalho individual.** O enunciado prevê dupla, mas este projeto foi desenvolvido por um único integrante.

| Integrante | Perfil Git | E-mail dos commits |
|---|---|---|
| **Vladimir Coutinho Gimenes Filho** | [@VladimirCGF](https://github.com/VladimirCGF) | `vladimircoutinho@unitins.br` |

### Funcionalidades e commits

| Funcionalidade | Commits |
|---|---|
| Solução completa: domínio (20 entidades, herança TPT, RN01–RN15), EF Core + SQL Server (migration `Inicial`, seed idempotente), API REST com JWT e Swagger, integração ViaCEP, front-end com 11 telas, script de aceite e documentação de escopo | `bb1737f` |
| Ajustes no README | `ab92ec6`, `6285b93`, `af6be4f` |
| Testes unitários xUnit das regras de domínio (17 testes) e atualização do README e do PRD | `4396154` |
| Migração da autenticação para o ASP.NET Core Identity (`UserManager`/`SignInManager`, roles, lockout, migration `MigraParaIdentity`) | `4753a9f` |
| Diagramas do Identity no Escopo e seção de documentação no README | `9b7a1cb` |

**Observações:**
- O commit `bb1737f` aparece com o autor `Seu Nome <seu-email@exemplo.com>`: o Git ainda não estava configurado com o nome e o e-mail do autor quando ele foi feito. Os commits seguintes já saem com a identidade correta.
- O commit `4753a9f` foi feito com apoio do assistente Claude Code, registrado como coautor (`Co-Authored-By`) na mensagem do commit.
