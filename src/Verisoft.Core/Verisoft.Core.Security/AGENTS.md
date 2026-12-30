# Verisoft.Core.Security
## Purpose
Spuštění operace pod jinou identitou.
## Ownership
[Projekt](Verisoft.Core.Security.csproj)
## Local Contracts
Omez změnu identity na rozsah operace a obnov původní kontext.
## Work Guidance
Začni u [Impersonator.cs](Impersonator.cs).
## Verification
Ověř obnovení identity po výjimce. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.Security/Verisoft.Core.Security.csproj`.
## Child DOX Index
