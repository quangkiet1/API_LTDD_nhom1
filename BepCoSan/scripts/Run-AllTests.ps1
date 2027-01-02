# Chạy toàn bộ kiểm thử trên một database tạm, xong thì xóa. Không đụng tới BepCoSanDb.
# Cách dùng: mở PowerShell ở thư mục BepCoSan rồi chạy  powershell -ExecutionPolicy Bypass -File scripts\Run-AllTests.ps1
# Cần có: .NET SDK 10, SQL Server, sqlcmd, dotnet-ef
param([string]$Server = 'localhost\SQLEXPRESS', [int]$Port = 5099)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$database = 'BepCoSan_test_' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$url = "http://127.0.0.1:$Port"
$logs = Join-Path ([IO.Path]::GetTempPath()) $database
$results = @()
$api = $null
$created = $false
$names = 'ConnectionStrings__DefaultConnection', 'Jwt__SigningKey', 'ASPNETCORE_ENVIRONMENT'
$old = @{}
foreach ($name in $names) { $old[$name] = [Environment]::GetEnvironmentVariable($name) }

# Chạy một lệnh, dừng lại nếu lệnh báo lỗi
function Invoke-Step([string]$Title, [scriptblock]$Command) {
    Write-Host "== $Title"
    & $Command | Out-File (Join-Path $logs 'chuan_bi.txt') -Append -Encoding utf8
    if ($LASTEXITCODE -ne 0) { throw "$Title bị lỗi. Xem $logs\chuan_bi.txt" }
}

# Chạy các bộ test cùng lúc, mỗi bộ ghi ra một file. Trả: bộ nào đạt, bộ nào không
function Invoke-Suites([string[]]$Suites) {
    $jobs = foreach ($suite in $Suites) {
        $arguments = if ($suite -like '*.ps1') { "-NoProfile -ExecutionPolicy Bypass -File `"$PSScriptRoot\$suite`" -BaseUrl $url" } else { "`"$checks`" $suite $url" }
        $program = if ($suite -like '*.ps1') { 'powershell' } else { 'dotnet' }
        $process = Start-Process $program $arguments -WorkingDirectory $root -PassThru -WindowStyle Hidden `
            -RedirectStandardOutput "$logs\$suite.txt" -RedirectStandardError "$logs\$suite.loi.txt"
        $null = $process.Handle   # giữ lại để đọc được ExitCode sau khi chạy xong
        [pscustomobject]@{ Suite = $suite; Process = $process }
    }
    foreach ($job in $jobs) {
        $job.Process.WaitForExit()
        $ok = $job.Process.ExitCode -eq 0
        Write-Host ("   {0,-28} {1}" -f $job.Suite, $(if ($ok) { 'DAT' } else { 'KHONG DAT' }))
        [pscustomobject]@{ Suite = $job.Suite; Passed = $ok }
    }
}

New-Item -ItemType Directory -Path $logs | Out-Null
Push-Location $root
try {
    if (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) { throw "Cổng $Port đang có chương trình khác dùng. Chạy lại với -Port khác." }
    Write-Host "Commit: $(git rev-parse --short HEAD)   File chưa commit: $(@(git status --porcelain -- .).Count)"

    $bytes = New-Object byte[] 32
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    $random.GetBytes($bytes)
    $env:Jwt__SigningKey = [BitConverter]::ToString($bytes) -replace '-'
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ConnectionStrings__DefaultConnection = "Server=$Server;Database=$database;Trusted_Connection=True;TrustServerCertificate=True"

    Invoke-Step 'Build' { dotnet build tests/BepCoSan.ApiChecks -v q -nologo }
    $checks = Join-Path $root 'tests\BepCoSan.ApiChecks\bin\Debug\net10.0\BepCoSan.ApiChecks.dll'
    $created = $true
    Invoke-Step "Tạo database tạm $database" { dotnet ef database update --project BepCoSan.csproj }
    foreach ($round in 1, 2) {   # nạp hai lần để chắc là chạy lại không lỗi
        foreach ($file in Get-ChildItem DuLieu -Filter '?_*.sql' | Sort-Object Name) {
            Invoke-Step "Nạp $($file.Name), lần $round" { sqlcmd -S $Server -E -b -f 65001 -d $database -i "DuLieu\$($file.Name)" }
        }
    }

    Write-Host '== Chạy API'
    # Chạy từ bản sao để không khóa thư mục bin của dự án
    Copy-Item 'bin\Debug\net10.0' "$logs\api" -Recurse
    $api = Start-Process dotnet "`"$logs\api\BepCoSan.dll`" --urls $url --contentRoot `"$root`"" -WorkingDirectory "$logs\api" -PassThru -WindowStyle Hidden `
        -RedirectStandardOutput "$logs\api.txt" -RedirectStandardError "$logs\api.loi.txt"
    $ready = $false
    for ($i = 0; $i -lt 60 -and -not $ready; $i++) {
        try { $ready = (Invoke-WebRequest "$url/api/health" -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200 } catch { Start-Sleep -Milliseconds 500 }
    }
    if (-not $ready) { throw "API không chạy được. Xem $logs\api.txt" }

    Write-Host '== Kiểm thử'
    $results += Invoke-Suites 'N15', 'N16', 'N17', 'MAM', 'BUOINAU'
    # Hai bộ này chạy sau: KHACH đếm cả danh sách món, LICH đo thời gian nên không chạy chung với bộ khác
    $results += Invoke-Suites 'KHACH'
    $results += Invoke-Suites 'Test-Registration.ps1', 'Test-Authentication.ps1', 'Test-TokenValidation.ps1'
    $results += Invoke-Suites 'LICH'
}
finally {
    if ($api -and -not $api.HasExited) { Stop-Process -Id $api.Id -Force; $api.WaitForExit() }
    if ($created) { sqlcmd -S $Server -E -Q "IF DB_ID(N'$database') IS NOT NULL BEGIN ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database]; END" | Out-Null }
    foreach ($name in $names) { [Environment]::SetEnvironmentVariable($name, $old[$name]) }
    Remove-Item "$logs\api" -Recurse -Force -ErrorAction SilentlyContinue
    Pop-Location
}

$failed = @($results | Where-Object { -not $_.Passed })
Write-Host "`nĐạt $($results.Count - $failed.Count)/$($results.Count) bộ. Chi tiết từng ca: $logs"
if ($failed.Count -gt 0) { exit 1 }
