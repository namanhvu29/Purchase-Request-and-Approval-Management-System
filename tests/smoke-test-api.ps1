param(
    [Parameter(Mandatory = $true)]
    [string]$BaseUrl,

    [string]$DemoPassword = $env:SSI03_DEMO_PASSWORD,

    [string[]]$Usernames = @("requester", "approver", "procurementofficer", "financeofficer", "administrator")
)

$ErrorActionPreference = "Stop"
if ([string]::IsNullOrWhiteSpace($DemoPassword)) {
    throw "Can truyen -DemoPassword hoac dat bien moi truong SSI03_DEMO_PASSWORD."
}

$base = $BaseUrl.TrimEnd('/')
$passed = 0
$failed = 0

function Invoke-ApiCheck {
    param(
        [string]$Name,
        [scriptblock]$Action
    )
    try {
        & $Action
        Write-Host "[PASS] $Name" -ForegroundColor Green
        $script:passed++
    }
    catch {
        Write-Host "[FAIL] $Name -> $($_.Exception.Message)" -ForegroundColor Red
        $script:failed++
    }
}

function Invoke-HttpStatus {
    param(
        [string]$Method,
        [string]$Url,
        [hashtable]$Headers = @{},
        [string]$Body = $null
    )
    try {
        $params = @{
            Method          = $Method
            Uri             = $Url
            Headers         = $Headers
            UseBasicParsing = $true
        }
        if (-not [string]::IsNullOrEmpty($Body)) {
            $params["ContentType"] = "application/json"
            $params["Body"] = $Body
        }
        $resp = Invoke-WebRequest @params
        return [int]$resp.StatusCode
    }
    catch [System.Net.WebException] {
        $webResp = $_.Exception.Response
        if ($null -ne $webResp) {
            return [int]$webResp.StatusCode
        }
        throw
    }
}

Write-Host "=== SSI-03 API Smoke Test: $base ==="

Invoke-ApiCheck "GET /health -> 200" {
    $resp = Invoke-RestMethod -Method Get -Uri "$base/health"
    if ($resp.status -ne "ok") { throw "Expected status='ok', got '$($resp.status)'" }
}

$tokensByRole = @{}
$requesterUsername = $null
foreach ($username in $Usernames) {
    Invoke-ApiCheck "POST /api/auth/login ($username) -> 200" {
        $body = @{ username = $username; password = $DemoPassword } | ConvertTo-Json
        $resp = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" -ContentType "application/json" -Body $body
        if ([string]::IsNullOrWhiteSpace($resp.accessToken)) { throw "Empty accessToken" }
        $tokensByRole[$resp.user.role] = $resp.accessToken
        if ($resp.user.role -eq "Requester") { $script:requesterUsername = $resp.user.username }
    }
}

Invoke-ApiCheck "POST /api/auth/login (invalid password) -> 401" {
    $body = @{ username = "requester"; password = "wrong-password-123" } | ConvertTo-Json
    $code = Invoke-HttpStatus -Method "Post" -Url "$base/api/auth/login" -Body $body
    if ($code -ne 401) { throw "Expected 401, got $code" }
}

Invoke-ApiCheck "GET /api/auth/me (no token) -> 401" {
    $code = Invoke-HttpStatus -Method "Get" -Url "$base/api/auth/me"
    if ($code -ne 401) { throw "Expected 401, got $code" }
}

if ($tokensByRole.ContainsKey("Requester") -and $tokensByRole.ContainsKey("Administrator")) {
    Invoke-ApiCheck "GET /api/auth/me (Requester) -> 200" {
        $headers = @{ Authorization = "Bearer $($tokensByRole['Requester'])" }
        $me = Invoke-RestMethod -Method Get -Uri "$base/api/auth/me" -Headers $headers
        if ($me.username -ne $requesterUsername) { throw "Unexpected username '$($me.username)'" }
    }

    Invoke-ApiCheck "GET /api/admin/access-check (Administrator -> 200, Requester -> 403)" {
        $adminCode = Invoke-HttpStatus -Method "Get" -Url "$base/api/admin/access-check" -Headers @{ Authorization = "Bearer $($tokensByRole['Administrator'])" }
        if ($adminCode -ne 200) { throw "Expected 200 for Administrator, got $adminCode" }

        $reqCode = Invoke-HttpStatus -Method "Get" -Url "$base/api/admin/access-check" -Headers @{ Authorization = "Bearer $($tokensByRole['Requester'])" }
        if ($reqCode -ne 403) { throw "Expected 403 for Requester, got $reqCode" }
    }

    Invoke-ApiCheck "DB Round-trip: Create Draft -> Add Line -> Read -> Soft Delete" {
        $headers = @{ Authorization = "Bearer $($tokensByRole['Requester'])" }
        $createBody = @{ reason = "Smoke test QA-02 Railway"; categoryCode = "STATIONERY" } | ConvertTo-Json
        $created = Invoke-RestMethod -Method Post -Uri "$base/api/requests" -Headers $headers -ContentType "application/json" -Body $createBody
        $reqId = $created.id

        $lineBody = @{ productName = "Giấy A4 Smoke"; quantity = 2; version = $created.version } | ConvertTo-Json
        $withLine = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$reqId/lines" -Headers $headers -ContentType "application/json" -Body $lineBody
        if ($withLine.lines.Count -ne 1) { throw "Expected 1 line, got $($withLine.lines.Count)" }

        $fetched = Invoke-RestMethod -Method Get -Uri "$base/api/requests/$reqId" -Headers $headers
        if ($fetched.id -ne $reqId) { throw "Fetched request ID mismatch" }

        $delCode = Invoke-HttpStatus -Method "Delete" -Url "$base/api/requests/$($reqId)?version=$($withLine.version)" -Headers $headers
        if ($delCode -ne 204) { throw "Expected 204 on draft delete, got $delCode" }
    }
}

Write-Host "=== Summary: $passed Passed, $failed Failed ==="
if ($failed -gt 0) { exit 1 }
