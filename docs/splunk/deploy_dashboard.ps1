# Deploy Make-It-Offline Dashboard Studio dashboard to Splunk
# Usage: .\deploy_dashboard.ps1

$splunkUrl = "https://192.168.50.24:8089"
$username = "splunkadmin"
$password = "changeme"
$dashboardJson = Get-Content "f:\Code\Repos\Make-It-Offline\docs\splunk\makeitoffline_dashboard.json" -Raw

# Create credential
$securePassword = ConvertTo-SecureString $password -AsPlainText -Force
$credential = New-Object System.Management.Automation.PSCredential($username, $securePassword)

# Prepare payload
$body = @{
    "name" = "makeitoffline_monitoring"
    "eai:type" = "dashboards"
    "eai:data" = $dashboardJson
}

# Skip certificate validation for self-signed certs
add-type @"
    using System.Net;
    using System.Security.Cryptography.X509Certificates;
    public class TrustAllCertsPolicy : ICertificatePolicy {
        public bool CheckValidationResult(
            ServicePoint srvPoint, X509Certificate certificate,
            WebRequest request, int certificateProblem) {
            return true;
        }
    }
"@
[System.Net.ServicePointManager]::CertificatePolicy = New-Object TrustAllCertsPolicy
[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12

# Deploy dashboard
try {
    $response = Invoke-RestMethod -Uri "$splunkUrl/servicesNS/admin/search/data/ui/views" `
        -Method Post `
        -Credential $credential `
        -Body $body `
        -ContentType "application/x-www-form-urlencoded"

    Write-Host "Dashboard deployed successfully!" -ForegroundColor Green
    Write-Host "Access it at: https://192.168.50.24:8000/app/search/makeitoffline_monitoring"
}
catch {
    Write-Host "Error deploying dashboard: $_" -ForegroundColor Red
    Write-Host "Details: $($_.Exception.Message)"
}
