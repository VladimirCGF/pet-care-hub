<#
  Teste de aceite automatizado pela API (seções 6.2 e 6.4 do documento de escopo).
  Uso (com a API rodando):  powershell -ExecutionPolicy Bypass -File scripts\teste-aceite.ps1 [-Api http://localhost:5150]
  Cria um tutor novo a cada execução (e-mail e CPF aleatórios), então pode ser repetido.
  A apresentação oficial deve ser feita pela interface; este script serve para conferência rápida.
#>
param([string]$Api = "http://localhost:5150")

$ErrorActionPreference = "Stop"
$script:falhas = 0

function Invoke-Api {
    param([string]$Metodo, [string]$Rota, $Corpo = $null, [string]$Token = $null)
    $headers = @{ Accept = "application/json" }
    if ($Token) { $headers.Authorization = "Bearer $Token" }
    $params = @{ Uri = "$Api$Rota"; Method = $Metodo; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $Corpo) {
        $params.Body = [Text.Encoding]::UTF8.GetBytes(($Corpo | ConvertTo-Json -Depth 10))
        $params.ContentType = "application/json; charset=utf-8"
    }
    try {
        $r = Invoke-WebRequest @params
        $texto = [Text.Encoding]::UTF8.GetString($r.RawContentStream.ToArray())
        return @{ Status = [int]$r.StatusCode; Body = $(if ($texto) { $texto | ConvertFrom-Json } else { $null }) }
    } catch [System.Net.WebException] {
        $resp = $_.Exception.Response
        if ($null -eq $resp) { throw }
        $leitor = New-Object IO.StreamReader($resp.GetResponseStream(), [Text.Encoding]::UTF8)
        $texto = $leitor.ReadToEnd()
        return @{ Status = [int]$resp.StatusCode; Body = $(if ($texto) { try { $texto | ConvertFrom-Json } catch { $texto } } else { $null }) }
    }
}

function Confere([string]$Passo, $Resposta, [int]$Esperado, [string]$Extra = "") {
    $ok = $Resposta.Status -eq $Esperado
    if (-not $ok) { $script:falhas++ }
    $marca = if ($ok) { "OK  " } else { "FALHOU" }
    $detalhe = if (-not $ok -and $Resposta.Body.detail) { " -> " + $Resposta.Body.detail } else { "" }
    Write-Host ("[{0}] {1} (HTTP {2}, esperado {3}) {4}{5}" -f $marca, $Passo, $Resposta.Status, $Esperado, $Extra, $detalhe)
}

function Novo-Cpf {
    $d = 1..9 | ForEach-Object { Get-Random -Minimum 0 -Maximum 10 }
    foreach ($n in 9, 10) {
        $soma = 0; for ($i = 0; $i -lt $n; $i++) { $soma += $d[$i] * ($n + 1 - $i) }
        $resto = $soma % 11; $d += $(if ($resto -lt 2) { 0 } else { 11 - $resto })
    }
    -join $d
}

function Login($email) { (Invoke-Api POST "/api/auth/login" @{ email = $email; senha = "Demo@123" }).Body.token }

# Agenda no primeiro horário livre a partir de $Inicio (pula conflitos deixados por execuções anteriores).
function Agendar($AnimalId, $VetId, [DateTimeOffset]$Inicio, $Token, $Motivo = $null) {
    for ($i = 0; $i -lt 16; $i++) {
        $r = Invoke-Api POST "/api/agendamentos" @{ animalId = $AnimalId; veterinarioId = $VetId; dataHora = $Inicio.ToString("o"); motivo = $Motivo } $Token
        if ($r.Status -ne 409) { return $r }
        $Inicio = $Inicio.AddMinutes(30)
    }
    return $r
}

$sufixo = Get-Random -Minimum 10000 -Maximum 99999
$agora = [DateTimeOffset]::Now
$hoje = $agora.ToString("yyyy-MM-dd")
if ($agora.Hour -ge 21) { Write-Warning "Depois das 21h o agendamento 'para hoje' pode cair no dia seguinte (RN07)." }

Write-Host "`n=== 6.2 Roteiro de aceite ===" -ForegroundColor Cyan

# 1. Login da atendente
$r = Invoke-Api POST "/api/auth/login" @{ email = "atendente@petcare.demo"; senha = "Demo@123" }
Confere "1. Login da atendente" $r 200 ("perfil " + $r.Body.usuario.perfil)
$tAtd = $r.Body.token

# 2. Cadastro de tutor com CEP (ViaCEP)
$cep = Invoke-Api GET "/api/publico/cep/01001000"
Confere "2a. Consulta ViaCEP 01001000" $cep 200 ("{0}, {1} - origem {2} em {3}" -f $cep.Body.logradouro, $cep.Body.cidade, $cep.Body.origem, $cep.Body.consultadoEm)
$cpf = Novo-Cpf
$emailTutor = "tutor$sufixo@teste.demo"
$tutor = Invoke-Api POST "/api/tutores" @{
    nome = "João Teste $sufixo"; email = $emailTutor; senha = "Demo@123"; cpf = $cpf; telefone = "11988887777"
    endereco = @{ cep = "01001000"; logradouro = $cep.Body.logradouro; numero = "200"; bairro = $cep.Body.bairro
                  cidade = $cep.Body.cidade; uf = $cep.Body.uf; codigoIbge = $cep.Body.codigoIbge; cepConsultaId = $cep.Body.cepConsultaId }
} $tAtd
Confere "2b. Tutor salvo com endereço do ViaCEP" $tutor 201 ("origem {0}, corrigido={1}" -f $tutor.Body.endereco.origem, $tutor.Body.endereco.corrigidoManualmente)

# 3. Cadastro do animal
$especies = (Invoke-Api GET "/api/publico/especies").Body
$cao = $especies | Where-Object { $_.nome -eq "Cão" }
$gato = $especies | Where-Object { $_.nome -eq "Gato" }
$srdCao = $cao.racas | Where-Object { $_.nome -eq "SRD" }
$animal = Invoke-Api POST "/api/animais" @{ tutorId = $tutor.Body.id; especieId = $cao.id; racaId = $srdCao.id; nome = "Rex $sufixo"; pesoKg = 12.5 } $tAtd
Confere "3. Animal cadastrado" $animal 201 $animal.Body.nome

# 4. Agendar com a Dra. Ana Lima (hoje, horário futuro)
$ana = (Invoke-Api GET "/api/publico/veterinarios").Body | Where-Object { $_.nome -eq "Dra. Ana Lima" }
$horario = $agora.AddMinutes(30)
$horario = $horario.AddSeconds(-$horario.Second).AddMilliseconds(-$horario.Millisecond)
$ag = Agendar $animal.Body.id $ana.id $horario $tAtd "Consulta + vacina"
Confere "4. Agendamento criado" $ag 201 ("status {0}, {1}" -f $ag.Body.status, $ag.Body.dataHora)
$horario = [DateTimeOffset]::Parse($ag.Body.dataHora).ToLocalTime()

# 5. Conflito de horário
$thor = (Invoke-Api GET "/api/animais" $null $tAtd).Body | Where-Object { $_.nome -eq "Thor" } | Select-Object -First 1
$conf = Invoke-Api POST "/api/agendamentos" @{ animalId = $thor.id; veterinarioId = $ana.id; dataHora = $horario.AddMinutes(10).ToString("o") } $tAtd
Confere "5. Outro animal no mesmo horário rejeitado (RN04)" $conf 409 $conf.Body.regra

# 6. Veterinária vê a própria agenda do dia
$tVet = Login "vet@petcare.demo"
$agenda = Invoke-Api GET "/api/agendamentos?data=$hoje" $null $tVet
$soDela = -not ($agenda.Body | Where-Object { $_.veterinarioId -ne $ana.id })
Confere "6. Agenda do dia da veterinária" $agenda 200 ("{0} item(ns), só dela: {1}" -f @($agenda.Body).Count, $soDela)

# 7. Iniciar atendimento
$at = Invoke-Api POST "/api/agendamentos/$($ag.Body.id)/iniciar-atendimento" $null $tVet
Confere "7. Atendimento iniciado" $at 201 ("atendimento #" + $at.Body.id)
$atId = $at.Body.id

# 8. Procedimento
$procs = (Invoke-Api GET "/api/publico/procedimentos").Body
$consulta = $procs | Where-Object { $_.nome -eq "Consulta clínica geral" }
$p = Invoke-Api POST "/api/atendimentos/$atId/procedimentos" @{ procedimentoId = $consulta.id; quantidade = 1 } $tVet
Confere "8. Procedimento registrado" $p 200 ("valor R$ " + $p.Body.procedimentos[0].valorCobrado)

# 9. Vacina V10 dose 1
$v10 = (Invoke-Api GET "/api/publico/vacinas").Body | Where-Object { $_.nome -eq "V10" }
$vac = Invoke-Api POST "/api/atendimentos/$atId/vacinas" @{ vacinaId = $v10.id; lote = "L-$sufixo" } $tVet
$esperada = $agora.AddDays(21).ToString("yyyy-MM-dd")
Confere "9. V10 dose 1 aplicada" $vac 201 ("próxima dose {0} (esperado {1})" -f $vac.Body.proximaDoseEm, $esperada)
if ($vac.Body.proximaDoseEm -ne $esperada) { $script:falhas++; Write-Host "     ^ próxima dose divergente" -ForegroundColor Red }

# 10. Concluir
$fim = Invoke-Api POST "/api/atendimentos/$atId/concluir" $null $tVet
Confere "10. Atendimento concluído" $fim 200 ("lançamento R$ {0} {1}" -f $fim.Body.lancamento.valorTotal, $fim.Body.lancamento.status)
$lancId = $fim.Body.lancamento.id

# 11. Concluir de novo
$dup = Invoke-Api POST "/api/atendimentos/$atId/concluir" $null $tVet
Confere "11. Segunda conclusão rejeitada (RN11)" $dup 409

# 12. Tutor vê o histórico
$tTutor = Login $emailTutor
$hist = Invoke-Api GET "/api/animais/$($animal.Body.id)/historico" $null $tTutor
$item = $hist.Body.linha[0]
Confere "12. Histórico pelo tutor" $hist 200 ("{0} proc., {1} vacina, próxima dose {2}, cobrança R$ {3}" -f `
    @($item.procedimentos).Count, @($item.vacinas).Count, $hist.Body.proximasDoses[0].proximaDoseEm, $item.lancamento.valorTotal)

# 13. Pagamentos
$pg1 = Invoke-Api POST "/api/financeiro/lancamentos/$lancId/pagamentos" @{ valor = 100; forma = "Pix" } $tAtd
Confere "13a. Pagamento parcial" $pg1 200 ("status " + $pg1.Body.status)
$pg2 = Invoke-Api POST "/api/financeiro/lancamentos/$lancId/pagamentos" @{ valor = 110; forma = "Dinheiro" } $tAtd
Confere "13b. Pagamento do restante" $pg2 200 ("status " + $pg2.Body.status)

Write-Host "`n=== 6.4 Falhas tratadas ===" -ForegroundColor Cyan

# Outro animal (gato) para os testes de falha
$siames = $gato.racas | Where-Object { $_.nome -eq "Siamês" }
$mimi = Invoke-Api POST "/api/animais" @{ tutorId = $tutor.Body.id; especieId = $gato.id; racaId = $siames.id; nome = "Mimi $sufixo" } $tAtd
$ag2 = Agendar $mimi.Body.id $ana.id $horario.AddMinutes(30) $tAtd
$at2 = (Invoke-Api POST "/api/agendamentos/$($ag2.Body.id)/iniciar-atendimento" $null $tVet).Body.id

Confere "Concluir sem itens (RN11)" (Invoke-Api POST "/api/atendimentos/$at2/concluir" $null $tVet) 422
Confere "Vacina canina em gato (RN09)" (Invoke-Api POST "/api/atendimentos/$at2/vacinas" @{ vacinaId = $v10.id; lote = "X1" } $tVet) 422

# Dose 2 antes do intervalo: novo atendimento do Rex hoje
$ag3 = Agendar $animal.Body.id $ana.id $horario.AddMinutes(60) $tAtd
$at3 = (Invoke-Api POST "/api/agendamentos/$($ag3.Body.id)/iniciar-atendimento" $null $tVet).Body.id
Confere "Dose 2 antes do intervalo mínimo (RN09)" (Invoke-Api POST "/api/atendimentos/$at3/vacinas" @{ vacinaId = $v10.id; lote = "X2" } $tVet) 422

Confere "Raça de outra espécie (RN01)" (Invoke-Api POST "/api/animais" @{ tutorId = $tutor.Body.id; especieId = $gato.id; racaId = $srdCao.id; nome = "Errado" } $tAtd) 422
Confere "Rota protegida sem token" (Invoke-Api GET "/api/animais") 401
Confere "Tutor em rota de veterinário" (Invoke-Api POST "/api/atendimentos/$atId/concluir" $null $tTutor) 403
Confere "Tutor acessando animal de outro tutor (RN02)" (Invoke-Api GET "/api/animais/$($thor.id)" $null $tTutor) 404
Confere "Pagamento maior que o saldo (RN13)" (Invoke-Api POST "/api/financeiro/lancamentos/$lancId/pagamentos" @{ valor = 1; forma = "Pix" } $tAtd) 422
Confere "CEP malformado (123)" (Invoke-Api GET "/api/publico/cep/123") 400
Confere "CEP inexistente (00000000)" (Invoke-Api GET "/api/publico/cep/00000000") 404

Write-Host "`n=== Estado final pela API ===" -ForegroundColor Cyan
$lanc = (Invoke-Api GET "/api/financeiro/lancamentos/$lancId" $null $tAtd).Body
Write-Host ("Lançamento #{0}: total R$ {1}, pago R$ {2}, status {3}" -f $lanc.id, $lanc.valorTotal, $lanc.valorPago, $lanc.status)
$lanc.itens | ForEach-Object { Write-Host ("  - {0} x{1} R$ {2}" -f $_.descricao, $_.quantidade, $_.valorUnitario) }
Write-Host ("Ids para a seção 6.3: AtendimentoId={0} LancamentoId={1} AnimalId={2} Cep=01001000" -f $atId, $lancId, $animal.Body.id)

if ($script:falhas -eq 0) { Write-Host "`nTodos os passos passaram." -ForegroundColor Green; exit 0 }
Write-Host "`n$($script:falhas) verificação(ões) falharam." -ForegroundColor Red; exit 1
