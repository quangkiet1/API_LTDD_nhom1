param([string]$BaseUrl = 'http://127.0.0.1:5080')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$handler = New-Object System.Net.Http.HttpClientHandler
$handler.UseProxy = $false
$client = New-Object System.Net.Http.HttpClient($handler)
$client.Timeout = [TimeSpan]::FromSeconds(30)
$endpoint = $BaseUrl.TrimEnd('/') + '/api/auth/register'

function New-RegistrationContent($DisplayName, $Email, $Password) {
    $json = @{ displayName = $DisplayName; email = $Email; password = $Password } | ConvertTo-Json -Compress
    return New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')
}

function Send-Registration($DisplayName, $Email, $Password) {
    $content = New-RegistrationContent $DisplayName $Email $Password
    try {
        return $client.PostAsync($endpoint, $content).GetAwaiter().GetResult()
    }
    finally {
        $content.Dispose()
    }
}

function Assert-Status($Name, $Response, [int]$Expected) {
    $actual = [int]$Response.StatusCode
    if ($actual -ne $Expected) {
        throw "$Name expected HTTP $Expected but received HTTP $actual."
    }
    Write-Output "PASS: $Name -> $actual"
}

function Assert-PublicUser($Response, $Email) {
    $body = $Response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
    $fields = @($body.PSObject.Properties.Name | Sort-Object) -join ','
    if ($fields -ne 'displayName,email,userId' -or $body.email -cne $Email -or $body.displayName -cne 'Registration smoke test') {
        throw 'Created response must contain only userId, trimmed displayName and trimmed email.'
    }
    $parsedId = [Guid]::Empty
    if (-not [Guid]::TryParse($body.userId, [ref]$parsedId) -or $parsedId -eq [Guid]::Empty) {
        throw 'Created response must contain a non-empty userId.'
    }
    Write-Output 'PASS: public response fields and trimmed values'
}

try {
    $suffix = [Guid]::NewGuid().ToString('N')
    $email = "register.$suffix@example.invalid"
    $raceEmail = "register.race.$suffix@example.invalid"
    $password = [Guid]::NewGuid().ToString('N').Substring(0, 8)
    $racePassword = -join (1..4 | ForEach-Object { [Guid]::NewGuid().ToString('N') })

    $created = Send-Registration '  Registration smoke test  ' "  $email  " $password
    Assert-Status 'Valid registration (8-character password)' $created 201
    Assert-PublicUser $created $email
    $created.Dispose()

    $duplicate = Send-Registration 'Registration smoke test' $email $password
    Assert-Status 'Duplicate email' $duplicate 409
    $duplicate.Dispose()

    $caseDuplicate = Send-Registration 'Registration smoke test' ('  ' + $email.ToUpperInvariant() + '  ') $password
    Assert-Status 'Duplicate email with different case and surrounding spaces' $caseDuplicate 409
    $caseDuplicate.Dispose()

    $invalidCases = @(
        @{ Name = '7-character password'; DisplayName = 'Registration smoke test'; Email = $raceEmail; Password = $password.Substring(0, 7) },
        @{ Name = '129-character password'; DisplayName = 'Registration smoke test'; Email = $raceEmail; Password = $racePassword + 'x' },
        @{ Name = 'Blank display name'; DisplayName = '   '; Email = $raceEmail; Password = $password },
        @{ Name = 'Display name exceeding 100 characters'; DisplayName = ('x' * 101); Email = $raceEmail; Password = $password },
        @{ Name = 'Invalid email'; DisplayName = 'Registration smoke test'; Email = 'invalid-email'; Password = $password },
        @{ Name = 'Missing password'; DisplayName = 'Registration smoke test'; Email = $raceEmail; Password = $null }
    )
    foreach ($case in $invalidCases) {
        $response = Send-Registration $case.DisplayName $case.Email $case.Password
        Assert-Status $case.Name $response 400
        $response.Dispose()
    }

    $contentA = New-RegistrationContent 'Registration smoke test' $raceEmail $racePassword
    $contentB = New-RegistrationContent 'Registration smoke test' ('  ' + $raceEmail.ToUpperInvariant() + '  ') $racePassword
    try {
        $taskA = $client.PostAsync($endpoint, $contentA)
        $taskB = $client.PostAsync($endpoint, $contentB)
        $responseA = $taskA.GetAwaiter().GetResult()
        $responseB = $taskB.GetAwaiter().GetResult()
        $statuses = @([int]$responseA.StatusCode, [int]$responseB.StatusCode) | Sort-Object
        if (($statuses -join ',') -ne '201,409') {
            throw "Concurrent registrations expected HTTP 201,409 but received $($statuses -join ',')."
        }
        # The successful request may have used either email casing.
        $winner = if ([int]$responseA.StatusCode -eq 201) { $responseA } else { $responseB }
        $winnerEmail = if ([int]$responseA.StatusCode -eq 201) { $raceEmail } else { $raceEmail.ToUpperInvariant() }
        Assert-PublicUser $winner $winnerEmail
        Write-Output 'PASS: concurrent case-variant registrations (128-character password) -> 201,409'
        $responseA.Dispose()
        $responseB.Dispose()
    }
    finally {
        $contentA.Dispose()
        $contentB.Dispose()
    }

    Write-Output "Created test account: $email"
    Write-Output "Created test account: $raceEmail"
}
finally {
    $client.Dispose()
    $handler.Dispose()
}
