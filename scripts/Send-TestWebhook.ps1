param(
    [string]$SaleId = "2540",
    [decimal]$Total = 450.00,
    [string]$HostAddress = "http://localhost:5114"
)

$project = Join-Path $PSScriptRoot "..\src\Receiver.Api\Receiver.Api.csproj"
$secretLine = & dotnet user-secrets list --project $project |
    Where-Object { $_ -like "Webhook:Secret = *" } |
    Select-Object -First 1
$secret = if ($secretLine) {
    ($secretLine -split " = ", 2)[1].Trim()
}

if ([string]::IsNullOrWhiteSpace($secret)) {
    throw "Webhook:Secret is not configured in User Secrets."
}

$body = @{ saleId = $SaleId; total = $Total } | ConvertTo-Json -Compress
$bodyBytes = [Text.Encoding]::UTF8.GetBytes($body)
$secretBytes = [Text.Encoding]::UTF8.GetBytes($secret)
$hmac = [Security.Cryptography.HMACSHA256]::new($secretBytes)
$signature = [Convert]::ToBase64String($hmac.ComputeHash($bodyBytes))

try {
    $response = Invoke-RestMethod `
        -Method Post `
        -Uri "$HostAddress/webhooks/sales" `
        -ContentType "application/json" `
        -Headers @{ "X-Signature" = $signature } `
        -Body $bodyBytes `
        -ErrorAction Stop

    $response
    Write-Host "Webhook sent for sale $SaleId."
}
catch {
    Write-Error "Webhook failed: $($_.Exception.Message)"

    if ($_.Exception.Response) {
        $reader = [IO.StreamReader]::new($_.Exception.Response.GetResponseStream())
        $errorBody = $reader.ReadToEnd()
        if ($errorBody) {
            Write-Error $errorBody
        }
    }

    exit 1
}
