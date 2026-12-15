param(
    [Parameter(Mandatory = $true)]
    [string]$BaseUrl,

    [string]$Password = $env:SSI03_DEMO_PASSWORD,

    [string]$PagesUrl = "https://purchase-request-and-approval-management-system.pages.dev",

    [string]$XmlSamplesDir = (Join-Path $PSScriptRoot "..\xml-samples")
)

$ErrorActionPreference = "Stop"
if ([string]::IsNullOrWhiteSpace($Password)) {
    throw "Can truyen -Password hoac dat bien moi truong SSI03_DEMO_PASSWORD."
}

$base = $BaseUrl.TrimEnd('/')
$passed = 0
$failed = 0

function Step {
    param([string]$Name, [scriptblock]$Action)
    try {
        $result = & $Action
        Write-Host "[PASS] $Name" -ForegroundColor Green
        $script:passed++
        return $result
    }
    catch {
        Write-Host "[FAIL] $Name -> $($_.Exception.Message)" -ForegroundColor Red
        $script:failed++
        throw
    }
}

function Invoke-JsonApi {
    param(
        [string]$Method,
        [string]$Url,
        [hashtable]$Headers = @{},
        [object]$BodyObject = $null
    )
    $params = @{
        Method          = $Method
        Uri             = $Url
        Headers         = $Headers
        UseBasicParsing = $true
    }
    if ($null -ne $BodyObject) {
        $json = if ($BodyObject -is [string]) { $BodyObject } else { $BodyObject | ConvertTo-Json -Depth 6 }
        $params["ContentType"] = "application/json; charset=utf-8"
        $params["Body"] = [System.Text.Encoding]::UTF8.GetBytes($json)
    }
    $resp = Invoke-WebRequest @params
    if ([string]::IsNullOrWhiteSpace($resp.Content)) { return $null }
    return ($resp.Content | ConvertFrom-Json)
}

function Get-HttpStatus {
    param(
        [string]$Method,
        [string]$Url,
        [hashtable]$Headers = @{},
        [string]$Body = $null,
        [string]$ContentType = "application/json; charset=utf-8"
    )
    try {
        $params = @{
            Method          = $Method
            Uri             = $Url
            Headers         = $Headers
            UseBasicParsing = $true
        }
        if (-not [string]::IsNullOrEmpty($Body)) {
            $params["ContentType"] = $ContentType
            $params["Body"] = [System.Text.Encoding]::UTF8.GetBytes($Body)
        }
        $resp = Invoke-WebRequest @params
        return [int]$resp.StatusCode
    }
    catch [System.Net.WebException] {
        if ($null -ne $_.Exception.Response) {
            return [int]$_.Exception.Response.StatusCode
        }
        throw
    }
}

function Login-Role {
    param([string]$Username)
    $body = @{ username = $Username; password = $Password } | ConvertTo-Json
    $resp = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" -ContentType "application/json" -Body $body
    return @{ Authorization = "Bearer $($resp.accessToken)" }
}

Write-Host "=== SSI-03 E2E Verification on Deployed Environment ==="
Write-Host "API:   $base"
Write-Host "Pages: $PagesUrl"

# 0. Login 5 roles + check Pages + Swagger
$reqHeaders  = Step "Login requester"  { Login-Role "requester" }
$appHeaders  = Step "Login approver"   { Login-Role "approver" }
$procHeaders = Step "Login procurement"{ Login-Role "procurement" }
$finHeaders  = Step "Login finance"    { Login-Role "finance" }
$admHeaders  = Step "Login admin"      { Login-Role "admin" }

Step "Cloudflare Pages deep-link (/finance/receipts) -> 200" {
    $code = Get-HttpStatus -Method "Get" -Url "$($PagesUrl.TrimEnd('/'))/finance/receipts"
    if ($code -ne 200) { throw "Expected 200, got $code" }
}

Step "Swagger UI & OpenAPI JSON -> 200" {
    $sw = Get-HttpStatus -Method "Get" -Url "$base/swagger/index.html"
    $oa = Get-HttpStatus -Method "Get" -Url "$base/openapi/v1.json"
    if ($sw -ne 200 -or $oa -ne 200) { throw "Swagger=$sw, OpenAPI=$oa" }
}

# Ensure current month budget is sufficient (and restore afterwards if needed)
$budgetBefore = $null
$monthKey = [int](Get-Date).ToUniversalTime().ToString("yyyyMM")
try {
    $budgetBefore = Invoke-RestMethod -Method Get -Uri "$base/api/config/budgets/current" -Headers $admHeaders
    Write-Host "Current monthly budget ($($budgetBefore.monthKey)): $($budgetBefore.availableAmount) VND"
} catch {
    Write-Host "No monthly budget configured for $monthKey; configuring temporary budget."
}
if ($null -eq $budgetBefore -or $budgetBefore.availableAmount -lt 2000000) {
    $tempAmount = if ($null -eq $budgetBefore) { 50000000 } else { $budgetBefore.availableAmount + 5000000 }
    Invoke-RestMethod -Method Put -Uri "$base/api/config/budgets/$monthKey" -Headers $admHeaders -ContentType "application/json" -Body (@{ amount = $tempAmount } | ConvertTo-Json) | Out-Null
}

# 1. Create Draft -> Add 2 lines matching quotation-valid.xml -> Submit -> Negative edit -> Return -> Resubmit -> Approve
$req = Step "Requester creates Draft & adds 2 stationery lines" {
    $d = Invoke-JsonApi -Method "Post" -Url "$base/api/requests" -Headers $reqHeaders -BodyObject @{
        reason       = "QA-04 E2E Verification Run ($(Get-Date -Format 'yyyy-MM-dd HH:mm'))"
        categoryCode = "STATIONERY"
    }
    $d = Invoke-JsonApi -Method "Post" -Url "$base/api/requests/$($d.id)/lines" -Headers $reqHeaders -BodyObject @{
        productName = "Giấy A4 Double A 80gsm"; quantity = 10; version = $d.version
    }
    $d = Invoke-JsonApi -Method "Post" -Url "$base/api/requests/$($d.id)/lines" -Headers $reqHeaders -BodyObject @{
        productName = "Bút bi Thiên Long TL-027 xanh"; quantity = 50; version = $d.version
    }
    return $d
}
Write-Host "Created E2E Request ID: $($req.id)"

$req = Step "Requester submits -> Submitted; edit after submit blocked (409)" {
    $s = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/submit" -Headers $reqHeaders -ContentType "application/json" -Body (@{ version = $req.version } | ConvertTo-Json)
    if ($s.status -ne "Submitted") { throw "Expected Submitted, got $($s.status)" }
    $editCode = Get-HttpStatus -Method "Patch" -Url "$base/api/requests/$($req.id)" -Headers $reqHeaders -Body (@{ reason = "Illegal edit"; version = $s.version } | ConvertTo-Json)
    if ($editCode -ne 409) { throw "Expected 409 on edit after submit, got $editCode" }
    return $s
}

$req = Step "Approver returns -> Requester edits & resubmits -> Approver approves (NeedApproved)" {
    $ret = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/return" -Headers $appHeaders -ContentType "application/json" -Body (@{ reason = "Clarify E2E batch"; version = $req.version } | ConvertTo-Json)
    if ($ret.status -ne "Returned") { throw "Expected Returned, got $($ret.status)" }
    $upd = Invoke-RestMethod -Method Patch -Uri "$base/api/requests/$($req.id)" -Headers $reqHeaders -ContentType "application/json" -Body (@{ reason = "QA-04 E2E Verified Stationery"; version = $ret.version } | ConvertTo-Json)
    $resub = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/submit" -Headers $reqHeaders -ContentType "application/json" -Body (@{ version = $upd.version } | ConvertTo-Json)
    $app = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/approve-need" -Headers $appHeaders -ContentType "application/json" -Body (@{ version = $resub.version } | ConvertTo-Json)
    if ($app.status -ne "NeedApproved") { throw "Expected NeedApproved, got $($app.status)" }
    return $app
}

# 2. XML/XSD Negative + Valid Import/Export + 2nd Quote + Submit + Finance Check & Approve
$suppliers = Invoke-RestMethod -Method Get -Uri "$base/api/suppliers" -Headers $procHeaders
$staSuppliers = $suppliers | Where-Object { $_.categoryCode -eq "STATIONERY" }
if ($staSuppliers.Count -lt 2) { throw "Need at least 2 STATIONERY suppliers seeded on Railway." }
$sup1 = $staSuppliers[0]
$sup2 = $staSuppliers[1]

Step "Invalid XML samples (missing fields + constraint error) blocked with 400 & zero DB writes" {
    $missingXml = [System.IO.File]::ReadAllText((Join-Path $XmlSamplesDir "quotation-invalid-missing-fields.xml"), [System.Text.Encoding]::UTF8)
    $constraintXml = [System.IO.File]::ReadAllText((Join-Path $XmlSamplesDir "quotation-invalid-constraints.xml"), [System.Text.Encoding]::UTF8)
    foreach ($badXml in @($missingXml, $constraintXml)) {
        $code = Get-HttpStatus -Method "Post" -Url "$base/api/requests/$($req.id)/quotations/import-xml?version=$($req.version)" -Headers $procHeaders -Body $badXml -ContentType "application/xml"
        if ($code -ne 400) { throw "Expected 400 for invalid XML, got $code" }
    }
    $quotesNow = Invoke-RestMethod -Method Get -Uri "$base/api/requests/$($req.id)/quotations" -Headers $procHeaders
    if ($quotesNow.Count -ne 0) { throw "Expected 0 quotes after rejected XMLs, got $($quotesNow.Count)" }
}

$quote1 = Step "Import valid XML ($($sup1.code)) -> 201 & Export XML -> 200" {
    $validXml = [System.IO.File]::ReadAllText((Join-Path $XmlSamplesDir "quotation-valid.xml"), [System.Text.Encoding]::UTF8)
    $futureDate = (Get-Date).ToUniversalTime().AddDays(15).ToString("yyyy-MM-dd")
    $validXml = $validXml.Replace("b75e6bf5-e8f4-4cbe-ac44-8debc631aef9", $req.id).Replace("NCC-VP01", $sup1.code).Replace("2026-12-25", $futureDate)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($validXml)
    $imported = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/quotations/import-xml?version=$($req.version)" -Headers $procHeaders -ContentType "application/xml; charset=utf-8" -Body $bytes
    $req.version = $imported.version

    $exp = Invoke-WebRequest -Method Get -Uri "$base/api/requests/$($req.id)/quotations/$($imported.id)/export-xml" -Headers $procHeaders -UseBasicParsing
    if ([int]$exp.StatusCode -ne 200) { throw "Expected 200 on export-xml" }
    return $imported
}

Step "Add 2nd quotation ($($sup2.code)), submit to Finance, check budget & approve" {
    $line1 = $req.lines | Where-Object { $_.productName -eq "Giấy A4 Double A 80gsm" }
    $line2 = $req.lines | Where-Object { $_.productName -eq "Bút bi Thiên Long TL-027 xanh" }
    $q2Body = @{
        supplierId   = $sup2.id
        currency     = "VND"
        validUntil   = (Get-Date).ToUniversalTime().AddDays(15).ToString("yyyy-MM-dd")
        leadTimeDays = 3
        shippingFee  = 40000
        taxRate      = 8
        version      = $req.version
        lines        = @(
            @{ requestLineId = $line1.id; unitPrice = 78000 }
            @{ requestLineId = $line2.id; unitPrice = 4800 }
        )
    } | ConvertTo-Json -Depth 4
    $q2 = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/quotations" -Headers $procHeaders -ContentType "application/json" -Body $q2Body
    $sub = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/quotations/submit" -Headers $procHeaders -ContentType "application/json" -Body (@{ version = $q2.version } | ConvertTo-Json)
    if ($sub.status -ne "QuotationSubmitted") { throw "Expected QuotationSubmitted, got $($sub.status)" }

    $fc = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/quotations/$($quote1.id)/financial-check" -Headers $finHeaders -ContentType "application/json" -Body (@{ version = $sub.version } | ConvertTo-Json)
    $appQ = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/quotations/$($quote1.id)/approve" -Headers $finHeaders -ContentType "application/json" -Body (@{ version = $fc.version } | ConvertTo-Json)
    if ($appQ.status -ne "QuoteApproved") { throw "Expected QuoteApproved, got $($appQ.status)" }
    $req.version = $appQ.version
}

# 3. Create 1 PO -> Block 2nd PO -> Partial Receive -> Block Early Close -> Full Receive -> Handover -> Transfer -> Close
$order = Step "Procurement creates 1 PO (Ordered); 2nd PO blocked (409)" {
    $po = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/order" -Headers $procHeaders -ContentType "application/json" -Body (@{ version = $req.version } | ConvertTo-Json)
    if ($po.status -ne "Ordered") { throw "Expected Ordered, got $($po.status)" }
    $dupPo = Get-HttpStatus -Method "Post" -Url "$base/api/requests/$($req.id)/order" -Headers $procHeaders -Body (@{ version = $po.version } | ConvertTo-Json)
    if ($dupPo -ne 409) { throw "Expected 409 on duplicate PO, got $dupPo" }
    return $po
}

$order = Step "Finance records partial receipt (PartiallyReceived); excess & early close blocked" {
    $poLine1 = $order.lines | Where-Object { $_.productName -eq "Giấy A4 Double A 80gsm" }
    $poLine2 = $order.lines | Where-Object { $_.productName -eq "Bút bi Thiên Long TL-027 xanh" }

    $excessCode = Get-HttpStatus -Method "Post" -Url "$base/api/requests/$($req.id)/order/receipts" -Headers $finHeaders -Body (@{
        version = $order.version
        lines   = @(@{ purchaseOrderLineId = $poLine1.id; quantity = 999 })
    } | ConvertTo-Json -Depth 4)
    if ($excessCode -notin @(400, 409)) { throw "Expected 400/409 on excess receipt, got $excessCode" }

    $part = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/order/receipts" -Headers $finHeaders -ContentType "application/json" -Body (@{
        version = $order.version
        lines   = @(
            @{ purchaseOrderLineId = $poLine1.id; quantity = 6 }
            @{ purchaseOrderLineId = $poLine2.id; quantity = 30 }
        )
    } | ConvertTo-Json -Depth 4)
    if ($part.status -ne "PartiallyReceived") { throw "Expected PartiallyReceived, got $($part.status)" }

    $earlyClose = Get-HttpStatus -Method "Post" -Url "$base/api/requests/$($req.id)/order/close" -Headers $finHeaders -Body (@{ version = $part.version } | ConvertTo-Json)
    if ($earlyClose -ne 409) { throw "Expected 409 on early close, got $earlyClose" }
    return $part
}

$order = Step "Finance records remaining receipt -> Handover -> Document transfer -> Closed" {
    $poLine1 = $order.lines | Where-Object { $_.productName -eq "Giấy A4 Double A 80gsm" }
    $poLine2 = $order.lines | Where-Object { $_.productName -eq "Bút bi Thiên Long TL-027 xanh" }

    $full = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/order/receipts" -Headers $finHeaders -ContentType "application/json" -Body (@{
        version = $order.version
        lines   = @(
            @{ purchaseOrderLineId = $poLine1.id; quantity = 4 }
            @{ purchaseOrderLineId = $poLine2.id; quantity = 20 }
        )
    } | ConvertTo-Json -Depth 4)
    if ($full.status -ne "Received") { throw "Expected Received, got $($full.status)" }

    $ho = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/order/handover" -Headers $finHeaders -ContentType "application/json" -Body (@{ version = $full.version; note = "E2E Handover OK" } | ConvertTo-Json)
    $tr = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/order/document-transfer" -Headers $finHeaders -ContentType "application/json" -Body (@{ version = $ho.version; note = "E2E Docs OK" } | ConvertTo-Json)
    $cl = Invoke-RestMethod -Method Post -Uri "$base/api/requests/$($req.id)/order/close" -Headers $finHeaders -ContentType "application/json" -Body (@{ version = $tr.version } | ConvertTo-Json)
    if ($cl.status -ne "Closed") { throw "Expected Closed, got $($cl.status)" }
    return $cl
}

Step "Verify Audit History & FO Dashboard Summary/Details/CSV Export" {
    $hist = Invoke-RestMethod -Method Get -Uri "$base/api/requests/$($req.id)/history" -Headers $finHeaders
    if ($hist.Count -lt 10) { throw "Expected >= 10 audit events, got $($hist.Count)" }
    $sum = Invoke-RestMethod -Method Get -Uri "$base/api/dashboard/fo/summary" -Headers $finHeaders
    $det = Invoke-RestMethod -Method Get -Uri "$base/api/dashboard/fo/details" -Headers $finHeaders
    $csv = Invoke-WebRequest -Method Get -Uri "$base/api/dashboard/fo/export" -Headers $finHeaders -UseBasicParsing
    if ([int]$csv.StatusCode -ne 200 -or $sum.kpis.requestCount -lt 1 -or $det.totalRows -lt 1) {
        throw "Dashboard verification failed"
    }
    Write-Host "Audit events: $($hist.Count) | Dashboard requests: $($sum.kpis.requestCount) | Total order amount: $($sum.kpis.totalOrderAmount)"
}

# Restore original budget if we modified it
if ($null -ne $budgetBefore) {
    Invoke-RestMethod -Method Put -Uri "$base/api/config/budgets/$($budgetBefore.monthKey)" -Headers $admHeaders -ContentType "application/json" -Body (@{ amount = $budgetBefore.availableAmount } | ConvertTo-Json) | Out-Null
}

Write-Host "=== E2E Summary: $passed Passed, $failed Failed ==="
if ($failed -gt 0) { exit 1 }
