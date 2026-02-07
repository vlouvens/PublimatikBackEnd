# PowerShell script to generate self-signed SSL certificates for development
# This script generates SSL certificates for the Publimatik API development environment

param(
    [string]$CertPath = "nginx/ssl",
    [int]$DaysValid = 365,
    [string]$CommonName = "publimatik.local"
)

Write-Host "?? Generating self-signed SSL certificates for Publimatik development..." -ForegroundColor Cyan
Write-Host "Certificate will be valid for $DaysValid days" -ForegroundColor Gray
Write-Host ""

# Function to check if OpenSSL is available
function Test-OpenSSLAvailable {
    try {
        $null = Get-Command openssl -ErrorAction Stop
        return $true
    }
    catch {
        return $false
    }
}

# Function to generate certificate using Windows PowerShell (fallback)
function New-SelfSignedCertificateWindows {
    param(
        [string]$CertPath,
        [int]$DaysValid,
        [string]$CommonName
    )
    
    try {
        Write-Host "?? Using Windows PowerShell certificate generation..." -ForegroundColor Yellow
        
        # Create certificate with multiple DNS names
        $dnsNames = @($CommonName, "localhost", "127.0.0.1", "publimatik.local", "api.publimatik.local")
        
        # Generate certificate
        $cert = New-SelfSignedCertificate -DnsName $dnsNames -CertStoreLocation "Cert:\CurrentUser\My" -NotAfter (Get-Date).AddDays($DaysValid)
        
        # Export certificate
        $certFile = Join-Path $CertPath "publimatik.crt"
        $keyFile = Join-Path $CertPath "publimatik.key"
        
        # Export public certificate
        $certBytes = $cert.Export([System.Security.Cryptography.X509Certificates.X509ContentType]::Cert)
        $certPem = "-----BEGIN CERTIFICATE-----`n" + [System.Convert]::ToBase64String($certBytes, [System.Base64FormattingOptions]::InsertLineBreaks) + "`n-----END CERTIFICATE-----"
        $certPem | Out-File -FilePath $certFile -Encoding utf8
        
        Write-Host "? Certificate generated: $certFile" -ForegroundColor Green
        Write-Host "?? Note: Private key is stored in Windows Certificate Store" -ForegroundColor Yellow
        Write-Host "   To export private key, use Certificate Manager (certmgr.msc)" -ForegroundColor Yellow
        
        return $true
    }
    catch {
        Write-Host "? Failed to generate certificate using Windows PowerShell: $_" -ForegroundColor Red
        return $false
    }
}

# Function to generate certificate using OpenSSL
function New-SelfSignedCertificateOpenSSL {
    param(
        [string]$CertPath,
        [int]$DaysValid,
        [string]$CommonName
    )
    
    try {
        Write-Host "?? Using OpenSSL for certificate generation..." -ForegroundColor Yellow
        
        $certFile = Join-Path $CertPath "publimatik.crt"
        $keyFile = Join-Path $CertPath "publimatik.key"
        $subject = "/C=FR/ST=Ile-de-France/L=Paris/O=Publimatik/OU=Development/CN=$CommonName"
        
        # Generate private key and certificate in one command
        $opensslArgs = @(
            "req", "-x509", "-nodes", "-days", $DaysValid,
            "-newkey", "rsa:2048",
            "-keyout", $keyFile,
            "-out", $certFile,
            "-subj", $subject,
            "-addext", "subjectAltName=DNS:$CommonName,DNS:localhost,DNS:api.publimatik.local,DNS:publimatik.local,IP:127.0.0.1,IP:::1"
        )
        
        $process = Start-Process -FilePath "openssl" -ArgumentList $opensslArgs -NoNewWindow -PassThru -Wait
        
        if ($process.ExitCode -eq 0 -and (Test-Path $certFile) -and (Test-Path $keyFile)) {
            Write-Host "? SSL certificates generated successfully!" -ForegroundColor Green
            Write-Host "?? Certificate: $certFile" -ForegroundColor White
            Write-Host "?? Private Key: $keyFile" -ForegroundColor White
            
            # Display certificate details
            Write-Host ""
            Write-Host "?? Certificate Details:" -ForegroundColor Cyan
            $certDetails = & openssl x509 -in $certFile -noout -text 2>$null
            if ($certDetails) {
                $certDetails | Select-String -Pattern "(Subject:|Issuer:|Not Before|Not After|DNS:)" | ForEach-Object {
                    Write-Host "   $($_.Line.Trim())" -ForegroundColor Gray
                }
            }
            
            return $true
        }
        else {
            Write-Host "? OpenSSL failed to generate certificates" -ForegroundColor Red
            return $false
        }
    }
    catch {
        Write-Host "? Failed to generate certificate using OpenSSL: $_" -ForegroundColor Red
        return $false
    }
}

# Main execution
try {
    # Create directory if it doesn't exist
    if (!(Test-Path $CertPath)) {
        New-Item -ItemType Directory -Path $CertPath -Force | Out-Null
        Write-Host "?? Created directory: $CertPath" -ForegroundColor Gray
    }
    
    # Check if certificates already exist
    $certFile = Join-Path $CertPath "publimatik.crt"
    $keyFile = Join-Path $CertPath "publimatik.key"
    
    if ((Test-Path $certFile) -and (Test-Path $keyFile)) {
        Write-Host "??  SSL certificates already exist!" -ForegroundColor Yellow
        $response = Read-Host "Do you want to regenerate them? (y/N)"
        if ($response -ne 'y' -and $response -ne 'Y') {
            Write-Host "? Using existing certificates" -ForegroundColor Green
            exit 0
        }
        else {
            Write-Host "???  Removing existing certificates..." -ForegroundColor Yellow
            Remove-Item $certFile -Force -ErrorAction SilentlyContinue
            Remove-Item $keyFile -Force -ErrorAction SilentlyContinue
        }
    }
    
    # Try OpenSSL first, then fallback to Windows PowerShell
    $success = $false
    
    if (Test-OpenSSLAvailable) {
        Write-Host "?? Found OpenSSL, using it for certificate generation..." -ForegroundColor Green
        $success = New-SelfSignedCertificateOpenSSL -CertPath $CertPath -DaysValid $DaysValid -CommonName $CommonName
    }
    
    if (-not $success) {
        Write-Host "?? Trying Windows PowerShell certificate generation..." -ForegroundColor Yellow
        $success = New-SelfSignedCertificateWindows -CertPath $CertPath -DaysValid $DaysValid -CommonName $CommonName
    }
    
    if ($success) {
        Write-Host ""
        Write-Host "?? SSL certificate generation completed!" -ForegroundColor Green
        Write-Host ""
        Write-Host "?? Next Steps:" -ForegroundColor Cyan
        Write-Host "   1. Add 'publimatik.local' to your hosts file:" -ForegroundColor White
        Write-Host "      Windows: C:\Windows\System32\drivers\etc\hosts" -ForegroundColor Gray
        Write-Host "      Add line: 127.0.0.1 publimatik.local" -ForegroundColor Gray
        Write-Host "   2. Start Docker services: docker-compose up -d" -ForegroundColor White
        Write-Host "   3. Access API at: https://publimatik.local or https://localhost:5001" -ForegroundColor White
        Write-Host ""
        Write-Host "??  NOTE: This is a self-signed certificate for development only." -ForegroundColor Yellow
        Write-Host "         Browsers will show a security warning that you can safely ignore." -ForegroundColor Yellow
    }
    else {
        Write-Host "? Failed to generate SSL certificates" -ForegroundColor Red
        Write-Host ""
        Write-Host "?? Manual alternatives:" -ForegroundColor Cyan
        Write-Host "   1. Install OpenSSL: https://slproweb.com/products/Win32OpenSSL.html" -ForegroundColor White
        Write-Host "   2. Use mkcert: https://github.com/FiloSottile/mkcert" -ForegroundColor White
        Write-Host "   3. Run API without HTTPS: docker-compose up -d --profile http-only" -ForegroundColor White
        exit 1
    }
}
catch {
    Write-Host "? An unexpected error occurred: $_" -ForegroundColor Red
    exit 1
}

# Final validation
if ((Test-Path $certFile) -and (Test-Path $keyFile)) {
    $certInfo = Get-ChildItem $certFile
    $keyInfo = Get-ChildItem $keyFile
    
    Write-Host ""
    Write-Host "?? File Information:" -ForegroundColor Cyan
    Write-Host "   Certificate: $($certInfo.FullName) ($($certInfo.Length) bytes)" -ForegroundColor Gray
    Write-Host "   Private Key: $($keyInfo.FullName) ($($keyInfo.Length) bytes)" -ForegroundColor Gray
    
    # Test certificate validity
    if (Test-OpenSSLAvailable) {
        Write-Host ""
        Write-Host "?? Testing certificate validity..." -ForegroundColor Cyan
        $validity = & openssl x509 -in $certFile -noout -checkend 0 2>$null
        if ($LASTEXITCODE -eq 0) {
            Write-Host "? Certificate is valid and not expired" -ForegroundColor Green
        }
        else {
            Write-Host "??  Certificate validation failed" -ForegroundColor Yellow
        }
    }
}

Write-Host ""
Write-Host "?? Ready for HTTPS development with Publimatik API!" -ForegroundColor Magenta