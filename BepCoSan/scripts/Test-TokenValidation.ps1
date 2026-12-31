param([string]$BaseUrl = 'http://127.0.0.1:5080')

# Reads the local signing key in memory to create validation fixtures.
# Never prints credentials, signing keys or tokens. Creates one fake account.
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$checkRoot = Join-Path ([IO.Path]::GetTempPath()) ('BepCoSanTokenChecks-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $checkRoot | Out-Null
$projectPath = Join-Path $projectRoot 'BepCoSan.csproj'
$escapedProjectPath = [Security.SecurityElement]::Escape($projectPath)
$project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="$escapedProjectPath" />
  </ItemGroup>
</Project>
"@
$source = @'
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BepCoSan.Authentication;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

try
{
    var config = new ConfigurationBuilder().SetBasePath(args[0])
        .AddJsonFile("appsettings.json")
        .AddJsonFile("appsettings.Development.json", optional: true)
        .AddUserSecrets(typeof(User).Assembly, optional: true)
        .AddEnvironmentVariables().Build();
    var settings = config.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
        ?? throw new InvalidOperationException("Missing JWT test settings.");
    using var handler = new HttpClientHandler { UseProxy = false };
    using var http = new HttpClient(handler) { BaseAddress = new Uri(args[1].TrimEnd('/') + "/") };
    var email = $"auth.tokencheck.{Guid.NewGuid():N}@example.invalid";
    var password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
    using var registered = await http.PostAsJsonAsync("api/auth/register", new
    {
        displayName = "Token validation test", email, password
    });
    if (registered.StatusCode != HttpStatusCode.Created)
        throw new InvalidOperationException("Test account registration failed.");
    var user = await registered.Content.ReadFromJsonAsync<RegisterResponse>()
        ?? throw new InvalidOperationException("Missing registered user.");
    using var login = await http.PostAsJsonAsync("api/auth/login", new { email, password });
    if (login.StatusCode != HttpStatusCode.OK)
        throw new InvalidOperationException("Test account login failed.");
    var credentials = await login.Content.ReadFromJsonAsync<LoginResponse>()
        ?? throw new InvalidOperationException("Missing login result.");
    var received = new JwtSecurityTokenHandler().ReadJwtToken(credentials.AccessToken);
    if (received.Subject != user.UserId.ToString() || received.Issuer != settings.Issuer ||
        !received.Audiences.Contains(settings.Audience) ||
        received.ValidTo != credentials.ExpiresAt.UtcDateTime)
        throw new InvalidOperationException("Token identity, issuer, audience or expiration is incorrect.");
    Console.WriteLine("PASS: login token uses UserId as sub and matches configured issuer, audience and response expiration.");

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
    var otherKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));
    var now = DateTime.UtcNow;
    string CreateFixture(string issuer, string audience, string subject, SecurityKey signingKey,
        DateTime notBefore, DateTime? expires)
    {
        var token = new JwtSecurityToken(issuer, audience,
            [new Claim(JwtRegisteredClaimNames.Sub, subject)], notBefore, expires,
            new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    async Task Check(string name, string token, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request);
        if (response.StatusCode != expected)
            throw new InvalidOperationException($"{name}: expected {(int)expected}, received {(int)response.StatusCode}.");
        if (expected == HttpStatusCode.OK)
        {
            var body = await response.Content.ReadFromJsonAsync<RegisterResponse>();
            if (body != user)
                throw new InvalidOperationException("Token resolved to the wrong account.");
        }
        else if (response.Headers.WwwAuthenticate.ToString().Contains("error_description", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Token validation details must not be exposed in the challenge.");
        }
        Console.WriteLine($"PASS: {name} -> {(int)response.StatusCode}");
    }

    await Check("valid access token", credentials.AccessToken, HttpStatusCode.OK);
    await Check("expired token signed with the configured key", CreateFixture(settings.Issuer,
        settings.Audience, user.UserId.ToString(), key, now.AddMinutes(-5), now.AddMinutes(-1)), HttpStatusCode.Unauthorized);
    await Check("different issuer", CreateFixture(settings.Issuer + ".other", settings.Audience,
        user.UserId.ToString(), key, now.AddMinutes(-1), now.AddMinutes(5)), HttpStatusCode.Unauthorized);
    await Check("different audience", CreateFixture(settings.Issuer, settings.Audience + ".other",
        user.UserId.ToString(), key, now.AddMinutes(-1), now.AddMinutes(5)), HttpStatusCode.Unauthorized);
    await Check("different signing key", CreateFixture(settings.Issuer, settings.Audience,
        user.UserId.ToString(), otherKey, now.AddMinutes(-1), now.AddMinutes(5)), HttpStatusCode.Unauthorized);
    await Check("token not valid yet", CreateFixture(settings.Issuer, settings.Audience,
        user.UserId.ToString(), key, now.AddMinutes(1), now.AddMinutes(5)), HttpStatusCode.Unauthorized);
    await Check("missing expiration", CreateFixture(settings.Issuer, settings.Audience,
        user.UserId.ToString(), key, now.AddMinutes(-1), null), HttpStatusCode.Unauthorized);
    await Check("non-Guid subject", CreateFixture(settings.Issuer, settings.Audience,
        "invalid-user-id", key, now.AddMinutes(-1), now.AddMinutes(5)), HttpStatusCode.Unauthorized);
    await Check("nonexistent account", CreateFixture(settings.Issuer, settings.Audience,
        Guid.NewGuid().ToString(), key, now.AddMinutes(-1), now.AddMinutes(5)), HttpStatusCode.Unauthorized);
    Console.WriteLine($"Created test account: {email}");
}
catch (Exception exception)
{
    // Do not print exception messages that might contain credential/token values.
    Console.Error.WriteLine($"FAIL: token validation checks ({exception.GetType().Name}).");
    Environment.ExitCode = 1;
}
'@
$encoding = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllText((Join-Path $checkRoot 'TokenChecks.csproj'), $project, $encoding)
[IO.File]::WriteAllText((Join-Path $checkRoot 'Program.cs'), $source, $encoding)
dotnet run --project (Join-Path $checkRoot 'TokenChecks.csproj') -- $projectRoot $BaseUrl
if ($LASTEXITCODE -ne 0) { throw 'Token validation checks failed; credential and token values are hidden.' }
