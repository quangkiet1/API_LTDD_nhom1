param([string]$BaseUrl = 'http://127.0.0.1:5080')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$handler = New-Object System.Net.Http.HttpClientHandler
$handler.UseProxy = $false
$client = New-Object System.Net.Http.HttpClient($handler)
$client.Timeout = [TimeSpan]::FromSeconds(30)

function Send-AuthRequest($Method, $Path, $Payload = $null, $Token = $null) {
    $request = New-Object System.Net.Http.HttpRequestMessage(
        (New-Object System.Net.Http.HttpMethod($Method)), ($BaseUrl.TrimEnd('/') + $Path))
    try {
        if ($null -ne $Payload) {
            $json = $Payload | ConvertTo-Json -Compress
            $request.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')
        }
        if ($Token) {
            $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token)
        }
        return $client.SendAsync($request).GetAwaiter().GetResult()
    }
    finally {
        $request.Dispose()
    }
}

function Assert-AuthStatus($Name, $Response, [int]$Expected) {
    $actual = [int]$Response.StatusCode
    if ($actual -ne $Expected) {
        throw "$Name expected HTTP $Expected but received HTTP $actual."
    }
    Write-Output "PASS: $Name -> $actual"
}

function Read-AuthBody($Response) {
    return $Response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
}

function Assert-CurrentUser($Response, $RegisteredUser) {
    $body = Read-AuthBody $Response
    $fields = @($body.PSObject.Properties.Name | Sort-Object) -join ','
    if ($fields -ne 'displayName,email,userId' -or
        $body.userId -ne $RegisteredUser.userId -or
        $body.displayName -cne $RegisteredUser.displayName -or
        $body.email -cne $RegisteredUser.email) {
        throw 'Current-user response must contain only the authenticated user identity, name and email.'
    }
    Write-Output 'PASS: /me returns exactly the authenticated account'
}

try {
    $suffix = [Guid]::NewGuid().ToString('N')
    $password = [Guid]::NewGuid().ToString('N')
    $emailA = "auth.a.$suffix@example.invalid"
    $emailB = "auth.b.$suffix@example.invalid"

    $unknown = Send-AuthRequest POST '/api/auth/login' @{ email = "auth.missing.$suffix@example.invalid"; password = $password }
    Assert-AuthStatus 'Unknown email' $unknown 401
    $unknownBody = Read-AuthBody $unknown

    $missing = Send-AuthRequest GET '/api/auth/me'
    Assert-AuthStatus '/me without token' $missing 401

    $registeredA = Send-AuthRequest POST '/api/auth/register' @{ displayName = 'Authentication test A'; email = $emailA; password = $password }
    Assert-AuthStatus 'Register test account A' $registeredA 201
    $userA = Read-AuthBody $registeredA
    $registeredB = Send-AuthRequest POST '/api/auth/register' @{ displayName = 'Authentication test B'; email = $emailB; password = $password }
    Assert-AuthStatus 'Register test account B' $registeredB 201
    $userB = Read-AuthBody $registeredB

    $wrong = Send-AuthRequest POST '/api/auth/login' @{ email = $emailA; password = ($password + 'x') }
    Assert-AuthStatus 'Wrong password' $wrong 401
    $wrongBody = Read-AuthBody $wrong
    if ($wrongBody.title -cne $unknownBody.title -or $wrongBody.detail -cne $unknownBody.detail -or $wrongBody.status -ne $unknownBody.status) {
        throw 'Unknown email and wrong password must have identical error messages.'
    }
    Write-Output 'PASS: failed login uses the same message for unknown email and wrong password'

    $loginA = Send-AuthRequest POST '/api/auth/login' @{ email = ('  ' + $emailA.ToUpperInvariant() + '  '); password = $password }
    Assert-AuthStatus 'Valid login with case-variant trimmed email' $loginA 200
    $credentialsA = Read-AuthBody $loginA
    $fields = @($credentialsA.PSObject.Properties.Name | Sort-Object) -join ','
    if ($fields -ne 'accessToken,expiresAt,refreshExpiresAt,refreshToken' -or -not $credentialsA.accessToken -or
        [DateTimeOffset]::Parse($credentialsA.expiresAt) -le [DateTimeOffset]::UtcNow) {
        throw 'Login must return only an access token, a refresh token and their expiration times.'
    }
    Write-Output 'PASS: login response contains a token and future expiration (values hidden)'

    $meA = Send-AuthRequest GET '/api/auth/me' $null $credentialsA.accessToken
    Assert-AuthStatus '/me with valid token A' $meA 200
    Assert-CurrentUser $meA $userA

    $otherId = Send-AuthRequest GET ('/api/auth/me?userId=' + $userB.userId) $null $credentialsA.accessToken
    Assert-AuthStatus '/me ignores another account ID in query' $otherId 200
    Assert-CurrentUser $otherId $userA

    $loginB = Send-AuthRequest POST '/api/auth/login' @{ email = $emailB; password = $password }
    Assert-AuthStatus 'Valid login for account B' $loginB 200
    $credentialsB = Read-AuthBody $loginB
    $meB = Send-AuthRequest GET '/api/auth/me' $null $credentialsB.accessToken
    Assert-AuthStatus '/me with valid token B' $meB 200
    Assert-CurrentUser $meB $userB

    $invalidToken = Send-AuthRequest GET '/api/auth/me' $null 'invalid-token'
    Assert-AuthStatus '/me with malformed token' $invalidToken 401
    foreach ($path in @('/api/recipes', '/api/ingredients')) {
        $response = Send-AuthRequest GET $path
        Assert-AuthStatus "$path remains public" $response 200
    }

    Write-Output "Created test account: $emailA"
    Write-Output "Created test account: $emailB"
}
finally {
    $client.Dispose()
    $handler.Dispose()
}
