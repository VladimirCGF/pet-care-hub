# Plano de Implementação — Migração para ASP.NET Core Identity

**Projeto:** PetCare Hub · **Base:** `PRD.md` (02/12/2026) e código atual de `src/`
**Status (02/12/2026):** aplicado na branch `feature/identity`.
- Fases 1–6 e 9 estão feitas e a solução compila sem erros nem avisos.
- A Fase 7 (opcional) não foi feita.
- A Fase 8 está pendente: executar a API e os testes numa máquina sem o bloqueio do Controle de Aplicativo.
- Duas diferenças em relação ao plano:
  - a política de senha ficou em **6 caracteres sem complexidade**, igual às telas e aos DTOs (o plano previa 8);
  - a migration foi **escrita à mão**, porque o `dotnet ef` foi bloqueado. O snapshot foi gerado pelo scaffolder oficial do EF a partir de um modelo equivalente e o SQL de dados foi testado num banco descartável.

**Objetivo:** substituir o controle manual de usuários/senhas (`Usuario.SenhaHash` + `PasswordHasher<Usuario>` avulso) pelo **ASP.NET Core Identity** (`UserManager`, `SignInManager`, `RoleManager`, tabelas `AspNet*`), **sem quebrar** o contrato da API, o front-end, o script de aceite e as regras RN01–RN15.

---

## 0. Antes de começar (decisão de risco)

O enunciado **não exige** Identity. A regra de nota máxima (teto de 3,5) depende de a aplicação rodar e do teste de aceite passar de ponta a ponta, e isso ainda está pendente (PRD §3.1). Por isso:

1. Validar a versão atual primeiro (PRD §3.1) e marcar o commit como fallback: `git tag v1-pre-identity`.
2. Fazer a migração numa branch (`feature/identity`), com um commit por fase (abaixo). Só fazer merge em `main` depois que `scripts\teste-aceite.ps1` passar 100%.
3. Aproveitar a divisão em fases para **distribuir commits entre os dois integrantes** (pendência de autoria do PRD §3.2).

---

## 1. Situação atual (o que será substituído)

| Ponto | Onde | Como funciona hoje |
|---|---|---|
| Usuário | `Domain/Entidades/Usuarios.cs` | `Usuario` (TPT: `Tutor`, `Atendente`, `Veterinario`) com `Email`, `SenhaHash`, `Perfil` (enum), `Ativo` |
| Hash de senha | `Program.cs:36` | `IPasswordHasher<Usuario>` registrado manualmente |
| Login | `AuthService.LoginAsync` | Busca por e-mail, chama `VerifyHashedPassword` e gera o JWT |
| Criação de usuários | `TutorService.CriarAsync`, `CatalogoService` (admin) | `new Tutor(..., "pendente", ...)` e depois `DefinirSenhaHash(hasher.HashPassword(...))` |
| Perfis | `Perfil` enum → claim `ClaimTypes.Role` | `Politicas` usa `RequireRole(nameof(Perfil.X))` |
| Usuário atual | `UsuarioAtual` | Lê `NameIdentifier` e `Role` das claims |
| Seed | `DbSeeder.SeedAsync(db, Func<string,string> hash)` | Insere os 4 usuários demo com `Demo@123` |
| Testes | `tests/*` | Constroem `Tutor`/`Veterinario` passando `"hash"` |

---

## 2. Decisões de arquitetura

| # | Decisão | Alternativa descartada | Motivo |
|---|---|---|---|
| D1 | **`Usuario : IdentityUser<int>`**, mantendo a herança TPT (`Tutor`, `Atendente`, `Veterinario`) | Criar um `ApplicationUser` separado com vínculo 1:1 a `Usuario` | Preserva IDs `int`, todas as FKs (`Agendamento.VeterinarioId`, `Animal.TutorId`, `LancamentoFinanceiro.TutorId`...) e a herança, que é critério de avaliação. O vínculo 1:1 extra duplicaria e-mail/nome e exigiria sincronização. |
| D2 | **`AddIdentityCore<Usuario>()`** + `AddRoles` + `AddEntityFrameworkStores` + `AddSignInManager` | `AddIdentity<,>()` | `AddIdentity` registra autenticação por **cookie** como esquema padrão: os 401/403 viram redirect 302 para `/Account/Login` e quebram o front-end e o Swagger. |
| D3 | **Manter o JWT próprio** (`TokenService`) e o contrato `POST /api/auth/login` → `{ token, expiraEm, usuario }` | `MapIdentityApi<Usuario>()` (tokens opacos, rotas `/login`, `/register`) | `app.js`, `login.html` e `teste-aceite.ps1` dependem do contrato atual. `MapIdentityApi` também não tem os campos de domínio (CPF, endereço, CRMV). |
| D4 | **Perfis viram roles do Identity** (`AspNetRoles`: Administrador, Atendente, Veterinario, Tutor). A coluna `Perfil` continua como dado descritivo, gravada só na criação. | Remover `Perfil` | `Perfil` é usado em DTOs, ordenação (`CatalogoService`), mapeamentos e no front (`s.usuario.perfil`). A role é a **fonte de autorização**; o invariante "role == Perfil" é garantido num único serviço de criação (Fase 4). |
| D5 | **`Ativo` (RN15) continua no domínio** e é checado no login, junto com o lockout do Identity | Usar só `LockoutEnd` | `Ativo` já está em `UsuarioDto`, nas telas de admin e na regra RN15. |
| D6 | **Nova migration incremental** (`MigraParaIdentity`), sem alterar `Inicial` | Recriar a migration inicial | `Inicial` já está publicada em `origin/main`. O enunciado pede migrations versionadas, e bancos existentes precisam ser migrados. |
| D7 | **Reaproveitar os hashes existentes:** `SenhaHash` é renomeada para `PasswordHash` | Forçar troca de senha | O `PasswordHasher<Usuario>` atual **já gera o formato Identity V3**, então o `UserManager` verifica os hashes antigos sem conversão. |

---

## 3. Fases de implementação

Cada fase termina com `dotnet build` sem erros e um commit próprio.

### Fase 1 — Pacotes
- `PetCareHub.Domain.csproj`: adicionar `Microsoft.Extensions.Identity.Stores` (contém `IdentityUser<TKey>`). É um pacote leve, sem dependência de ASP.NET.
- `PetCareHub.Data.csproj`: adicionar `Microsoft.AspNetCore.Identity.EntityFrameworkCore`.
- **Alinhar versões:** usar a mesma versão patch 10.0.x em `Identity.EntityFrameworkCore`, `EntityFrameworkCore.SqlServer`, `EntityFrameworkCore.Design` e `Authentication.JwtBearer`. Hoje EF está em 10.0.12 e JwtBearer em 10.0.15; misturar pode gerar `NU1605` (downgrade).
- **Commit:** `Adiciona pacotes do ASP.NET Core Identity`

### Fase 2 — Domínio (`Usuarios.cs`)
- `public class Usuario : IdentityUser<int>`.
- **Remover** as propriedades `Id`, `Email` e `SenhaHash` (passam a ser herdadas: `Id`, `Email`, `UserName`, `PasswordHash`...) e o método `DefinirSenhaHash`.
- Construtor: `Usuario(string nome, string email, Perfil perfil)`, sem hash.
- `DefinirEmail(email)` normaliza (`Trim().ToLowerInvariant()`) e atribui **`Email` e `UserName`** (login por e-mail).
- Ajustar os construtores de `Tutor`, `Atendente` e `Veterinario` (remover o parâmetro `senhaHash`).
- Manter `Nome`, `Perfil`, `Ativo`, `Inativar()`, `Reativar()` e todas as validações de domínio (CPF, CRMV, matrícula).
- ⚠️ **Encapsulamento:** `IdentityUser` expõe setters públicos (`Email`, `PasswordHash`). Para a defesa técnica, documentar que:
  - as alterações desses campos passam **apenas** pelo `UserManager`;
  - as regras de negócio do usuário continuam encapsuladas (`DefinirNome`, `Inativar`...).
- Atualizar os testes que usam `new Tutor(..., "hash", ...)` e `new Veterinario(..., "hash", ...)` (`AgendamentoEAtendimentoTests`, `VacinaEFinanceiroTests`).
- **Commit:** `Usuario passa a herdar de IdentityUser<int>`

### Fase 3 — Persistência (`PetCareHub.Data`)
1. `PetCareHubDbContext : IdentityDbContext<Usuario, IdentityRole<int>, int>`.
2. Em `OnModelCreating`, chamar **`base.OnModelCreating(modelBuilder)` primeiro**, depois `ApplyConfigurationsFromAssembly` e por fim o laço de `DeleteBehavior.Restrict`. O laço também passa a valer para as FKs `AspNet*`, o que é aceitável porque usuários nunca são excluídos fisicamente (RN15).
3. Remover `DbSet<Usuario> Usuarios`: o `IdentityDbContext` já expõe `Users`. Para não mexer em todos os services, pode-se manter `public DbSet<Usuario> Usuarios => Set<Usuario>();` (os dois apontam para o mesmo conjunto).
4. Em `UsuarioConfiguration`:
   - manter `ToTable("Usuarios")` e `UseTptMappingStrategy()`;
   - aplicar `HasMaxLength(150)` em `Email`, `NormalizedEmail`, `UserName` e `NormalizedUserName` (o Identity usa 256 por padrão);
   - manter o índice único em `Email`.
   - Tabelas `Tutores`, `Atendentes` e `Veterinarios`: sem mudança.
5. Roles com dados fixos (`HasData`) para que a migration consiga referenciá-las:

   | Id | Name | NormalizedName |
   |---|---|---|
   | 1 | Administrador | ADMINISTRADOR |
   | 2 | Atendente | ATENDENTE |
   | 3 | Veterinario | VETERINARIO |
   | 4 | Tutor | TUTOR |

   Usar `ConcurrencyStamp` **constante**; com `Guid.NewGuid()` cada `migrations add` gera uma alteração falsa.
6. Gerar a migration e **editá-la à mão antes de aplicar**:
   ```powershell
   dotnet ef migrations add MigraParaIdentity --project src\PetCareHub.Data --startup-project src\PetCareHub.Api
   ```
   - Trocar `DropColumn("SenhaHash")` + `AddColumn("PasswordHash")` por `RenameColumn("SenhaHash", "Usuarios", "PasswordHash")`. **Sem isso, os hashes existentes são perdidos.**
   - Depois da criação das colunas e de `AspNetRoles`/`AspNetUserRoles`, adicionar o SQL:
     ```sql
     UPDATE Usuarios SET
         UserName = Email,
         NormalizedUserName = UPPER(Email),
         NormalizedEmail = UPPER(Email),
         SecurityStamp = CONVERT(nvarchar(36), NEWID()),
         ConcurrencyStamp = CONVERT(nvarchar(36), NEWID()),
         EmailConfirmed = 1,
         LockoutEnabled = 1;

     INSERT INTO AspNetUserRoles (UserId, RoleId)
     SELECT u.Id, r.Id FROM Usuarios u
     JOIN AspNetRoles r ON r.Name = u.Perfil;
     ```
   - Escrever o `Down()` simétrico: renomear `PasswordHash` de volta para `SenhaHash` e remover as colunas e tabelas do Identity.
7. Conferir que `DesignTimeDbContextFactory` continua compilando.
- **Commit:** `Migra persistência de usuários para IdentityDbContext`

### Fase 4 — Registro de serviços e criação de usuários (`PetCareHub.Api`)
1. Em `Program.cs`:
   - remover `AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>()`;
   - adicionar:
   ```csharp
   builder.Services.AddIdentityCore<Usuario>(o =>
       {
           o.User.RequireUniqueEmail = true;
           o.Password.RequiredLength = 8;        // "Demo@123" atende a política padrão
           o.Lockout.MaxFailedAccessAttempts = 5;
           o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
       })
       .AddRoles<IdentityRole<int>>()
       .AddEntityFrameworkStores<PetCareHubDbContext>()
       .AddSignInManager();
   ```
   - manter `AddAuthentication(JwtBearerDefaults.AuthenticationScheme)` como está, para que o **JWT continue sendo o esquema padrão**.
2. Criar **`UsuarioService`** (ponto único de criação, que garante o invariante D4):
   - `CriarAsync(Usuario usuario, string senha, CancellationToken ct)`:
     - abre transação (`db.Database.BeginTransactionAsync`);
     - `userManager.CreateAsync(usuario, senha)`;
     - `userManager.AddToRoleAsync(usuario, usuario.Perfil.ToString())`;
     - faz commit.
     - A transação é necessária porque o `UserStore` chama `SaveChanges` a cada operação; sem ela, uma falha no `AddToRole` deixaria um usuário sem role.
   - Converter `IdentityResult` com falha em exceções de domínio já tratadas pelo `TratadorExcecoes`:
     - `DuplicateEmail` / `DuplicateUserName` → `ConflitoException` (409);
     - erros de senha (`PasswordTooShort`, `PasswordRequiresUpper`...) → `EntradaInvalidaException` (400), com as mensagens traduzidas (um `IdentityErrorDescriber` em pt-BR é opcional).
   - `AlterarAtivoAsync(id, ativo)`: chama `Inativar()`/`Reativar()` e `userManager.UpdateSecurityStampAsync`.
3. `TutorService.CriarAsync`:
   - remover a checagem manual de e-mail duplicado (o Identity faz isso; manter a de CPF);
   - montar o `Tutor` com `DefinirEndereco(...)` **antes** de chamar `UsuarioService.CriarAsync`, para que o endereço seja gravado no mesmo `SaveChanges` e dentro da mesma transação.
4. `CatalogoService` (criação de usuários pelo admin): mesma troca de `hasher` por `UsuarioService`; a inativação/reativação passa por `UsuarioService.AlterarAtivoAsync`.
- **Commit:** `Criação de usuários via UserManager e roles do Identity`

### Fase 5 — Login, token e usuário atual
1. `AuthService.LoginAsync`:
   ```csharp
   var usuario = await userManager.FindByEmailAsync(email);
   if (usuario is null || !usuario.Ativo) throw new CredenciaisInvalidasException();
   var r = await signInManager.CheckPasswordSignInAsync(usuario, dto.Senha, lockoutOnFailure: true);
   if (r.IsLockedOut) throw new ContaBloqueadaException();   // nova: 423 ou 429 com ProblemDetails
   if (!r.Succeeded) throw new CredenciaisInvalidasException();
   ```
   - `CheckPasswordSignInAsync` **não cria cookie**; só valida a senha, conta as falhas e refaz o hash quando necessário (`SuccessRehashNeeded`).
   - Mapear `ContaBloqueadaException` no `TratadorExcecoes`.
2. `TokenService.Gerar` passa a ser `async`:
   - as roles vêm de `userManager.GetRolesAsync(usuario)`;
   - **manter exatamente as mesmas claims** (`sub`, `NameIdentifier`, `Name`, `Email`, `Role`), para que `UsuarioAtual`, `Politicas` e o front funcionem sem mudança;
   - opcional: incluir a claim `AspNet.Identity.SecurityStamp`.
3. `LoginRespostaDto` e `UsuarioResumoDto`: sem mudança de contrato (`perfil` continua no JSON).
4. `Politicas` e `UsuarioAtual`: sem mudança, porque os nomes das roles são iguais aos do enum `Perfil`.
- **Commit:** `Login com SignInManager, lockout e JWT a partir das roles`

### Fase 6 — Seed
- Trocar a assinatura para `DbSeeder.SeedAsync(PetCareHubDbContext db, UserManager<Usuario> users, CancellationToken ct)`. As roles já vêm do `HasData`.
- **Usuários:** idempotência via `users.FindByEmailAsync(...) is null`; criar com `users.CreateAsync(u, "Demo@123")` e depois `AddToRoleAsync`.
- **Catálogos:** continuam como estão.
- Em `Program.cs`, resolver `UserManager<Usuario>` no escopo do seed e remover o `Func<string,string>` de hash.
- **Commit:** `Seed de usuários demo via UserManager`

### Fase 7 (opcional) — Ganhos do Identity expostos na API
Cada item é uma operação autenticada a mais no Swagger:
- `POST /api/auth/alterar-senha` `[Authorize]` → `userManager.ChangePasswordAsync`.
- `POST /api/admin/usuarios/{id}/redefinir-senha` (Admin) → `GeneratePasswordResetTokenAsync` + `ResetPasswordAsync`.
- `POST /api/admin/usuarios/{id}/desbloquear` (Admin) → `SetLockoutEndDateAsync(null)`.
- **Commit:** `Endpoints de senha e desbloqueio`

### Fase 8 — Testes e validação
1. `dotnet build` e `dotnet test` (testes de domínio ajustados na Fase 2), rodados fora da pasta bloqueada pelo Controle de Aplicativo (PRD §3.1).
2. **Banco existente:** `dotnet ef database update` sobre um banco que já tem dados da migration `Inicial`. Conferir:
   - `SELECT Id, Email, NormalizedEmail, LEFT(PasswordHash,10) FROM Usuarios;`
   - `SELECT u.Email, r.Name FROM AspNetUserRoles ur JOIN Usuarios u ON u.Id = ur.UserId JOIN AspNetRoles r ON r.Id = ur.RoleId;` (4 usuários demo, cada um com a sua role).
   - O login com `Demo@123` funciona **sem re-seed**, o que prova que os hashes antigos foram reaproveitados.
3. **Banco vazio:** apagar o banco de teste, subir a API (`AplicarMigrationsAoIniciar = true`) e reiniciar 2 vezes, para confirmar que o seed não duplica usuários nem roles.
4. Rodar `scripts\teste-aceite.ps1`: **os 13 passos e as falhas da §6.4 precisam continuar passando sem alterar o script**.
5. Casos novos, testados pelo Swagger ou curl:

   | Cenário | Esperado |
   |---|---|
   | Senha errada 5× seguidas | 6ª tentativa retorna 423/429, mesmo com a senha certa |
   | Usuário inativado (`DELETE /api/admin/usuarios/{id}`) tenta login | 401 |
   | Admin cria usuário com e-mail repetido | 409 |
   | Admin cria usuário com senha fraca (`123`) | 400 com as mensagens de política |
   | Autocadastro de tutor (`/api/auth/registrar-tutor`) | Cria o tutor com role `Tutor` e o endereço; login funciona |
   | Token de cada perfil | `agenda.html`, `atendimento.html`, `financeiro.html` e `admin.html` respeitam as mesmas permissões de antes |

6. Front-end (`login.html` → telas de cada perfil), em 375 px e 1280 px: nenhuma mudança visual esperada.
- **Commit:** `Ajusta testes e valida migração para Identity`

### Fase 9 — Documentação
- **`README.md`:**
  - na estrutura da solução, citar o Identity (`IdentityDbContext`, tabelas `AspNet*`);
  - em "Configuração", informar que a migration `MigraParaIdentity` também é aplicada;
  - descrever a política de senha e o lockout.
- **`PetCareHub_Escopo.md`:**
  - §8.2: atualizar o diagrama ER com `AspNetRoles` e `AspNetUserRoles` (N:N `Usuario` ↔ `Role`) e as colunas novas de `Usuarios`;
  - §8.4: explicar a herança `IdentityUser<int>` → `Usuario` → `Tutor`/`Atendente`/`Veterinario`.
  - A contagem de **entidades de domínio continua 20**: as tabelas do Identity são de infraestrutura e não entram na conta.
- **`PRD.md` §2.3:** trocar "JWT Bearer (`TokenService`)..." por "ASP.NET Core Identity (`UserManager`/`SignInManager`, roles, lockout) + JWT Bearer".
- **Commit:** `Documenta migração para ASP.NET Core Identity`

---

## 4. Arquivos afetados

| Arquivo | Mudança |
|---|---|
| `src/PetCareHub.Domain/PetCareHub.Domain.csproj` | + `Microsoft.Extensions.Identity.Stores` |
| `src/PetCareHub.Domain/Entidades/Usuarios.cs` | Herda de `IdentityUser<int>`; remove `Id`, `Email`, `SenhaHash`, `DefinirSenhaHash` |
| `src/PetCareHub.Data/PetCareHub.Data.csproj` | + `Microsoft.AspNetCore.Identity.EntityFrameworkCore`; alinhar versões do EF |
| `src/PetCareHub.Data/PetCareHubDbContext.cs` | `IdentityDbContext<Usuario, IdentityRole<int>, int>`; `base.OnModelCreating` |
| `src/PetCareHub.Data/Configurations/UsuarioConfigurations.cs` | Tamanhos das colunas do Identity; `HasData` das roles |
| `src/PetCareHub.Data/Migrations/*_MigraParaIdentity.cs` | **Nova**, editada à mão (rename + SQL de dados) |
| `src/PetCareHub.Data/Seed/DbSeeder.cs` | Usa `UserManager<Usuario>` |
| `src/PetCareHub.Api/Program.cs` | `AddIdentityCore`; remove o `PasswordHasher` avulso; seed com `UserManager` |
| `src/PetCareHub.Api/Services/UsuarioService.cs` | **Novo**: criação transacional + role, ativação, tradução de `IdentityResult` |
| `src/PetCareHub.Api/Services/AuthETutorService.cs` | `AuthService` com `SignInManager`; `TutorService` usa `UsuarioService` |
| `src/PetCareHub.Api/Services/CatalogoService.cs` | Criação/inativação de usuários via `UsuarioService` |
| `src/PetCareHub.Api/Infra/Seguranca.cs` | `TokenService.Gerar` async, roles via `UserManager` |
| `src/PetCareHub.Api/Infra/TratadorExcecoes.cs` | + `ContaBloqueadaException` |
| `src/PetCareHub.Api/Controllers/*` | Só a Fase 7 (opcional); os demais só passam a usar `await` no login |
| `tests/PetCareHub.Tests/*.cs` | Construtores sem `"hash"` |
| `src/PetCareHub.Web/**`, `scripts/teste-aceite.ps1` | **Nenhuma mudança** (contrato mantido) |

---

## 5. Riscos e mitigação

| Risco | Impacto | Mitigação |
|---|---|---|
| Usar `AddIdentity` em vez de `AddIdentityCore` | 401 vira 302 para `/Account/Login`; o front e o Swagger quebram | D2; testar uma rota protegida sem token: deve retornar **401 ProblemDetails** |
| Migration gerada com Drop/Add em vez de Rename | Senhas perdidas; ninguém consegue logar | Revisar o `.cs` da migration antes do `database update` (Fase 3.6) |
| Esquecer `base.OnModelCreating` | Tabelas `AspNet*` sem chaves; erro de modelo na inicialização | Chamar `base.OnModelCreating` como primeira linha |
| `ConcurrencyStamp` aleatório no `HasData` | Migration "fantasma" a cada `migrations add` | Usar strings constantes |
| Usuário criado sem role (falha entre `CreateAsync` e `AddToRoleAsync`) | Login gera token sem role; 403 em tudo | Transação no `UsuarioService` |
| Conflito de versões dos pacotes 10.0.x | `NU1605` / falha de build | Alinhar todos na mesma versão patch (Fase 1) |
| Encapsulamento questionado na banca (setters públicos do `IdentityUser`) | Perda em "encapsulamento" | Alterações só via `UserManager`; regras de domínio mantidas nos métodos; explicar na defesa |
| Migração feita perto da entrega | Teto de 3,5 se o aceite quebrar | Branch + tag de fallback; merge só com o aceite 100% (seção 0) |

---

## 6. Critérios de pronto

- [ ] `dotnet build` com 0 erros e `dotnet test` verde.
- [ ] `MigraParaIdentity` aplicada sobre um banco com dados antigos, e os usuários demo logam com `Demo@123` sem re-seed.
- [ ] Seed idempotente em banco vazio (2 reinícios, sem duplicidade em `Usuarios`, `AspNetRoles` e `AspNetUserRoles`).
- [ ] `scripts\teste-aceite.ps1` 100% OK, **sem alterações no script**.
- [ ] Rota protegida sem token → 401; com perfil errado → 403 (ambos em ProblemDetails, sem redirect).
- [ ] Lockout, e-mail duplicado e senha fraca retornam 423/429, 409 e 400.
- [ ] Front-end sem alterações e funcional em 375 px e 1280 px.
- [ ] README, Escopo (§8.2 e §8.4) e PRD (§2.3) atualizados.
- [ ] Commits por fase, com autoria dos dois integrantes.
