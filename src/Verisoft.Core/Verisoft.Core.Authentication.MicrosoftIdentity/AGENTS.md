# Verisoft.Core.Authentication.MicrosoftIdentity
## Purpose
Integrace Microsoft Identity a konfigurace přihlášení.
## Ownership
[Projekt](Verisoft.Core.Authentication.MicrosoftIdentity.csproj)
## Local Contracts
Odděl validaci identity od aplikačních oprávnění.
## Work Guidance
Začni u [IdentityConfigurationBuilder.cs](Builders/IdentityConfigurationBuilder.cs) a [JwtTokenGeneratorConfigurationBuilder.cs](Builders/JwtTokenGeneratorConfigurationBuilder.cs).
## Verification
Ověř platnou a odmítnutou identitu. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.Authentication.MicrosoftIdentity/Verisoft.Core.Authentication.MicrosoftIdentity.csproj`.
## Child DOX Index
