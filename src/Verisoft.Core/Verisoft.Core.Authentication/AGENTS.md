# Verisoft.Core.Authentication
## Purpose
Kontext uživatele a práce s claims.
## Ownership
[Projekt](Verisoft.Core.Authentication.csproj)
## Local Contracts
Respektuj rozdíl mezi nepřihlášeným uživatelem a chybějícím claimem.
## Work Guidance
Začni u [HeaderConstants.cs](HeaderConstants.cs) a [IUserContext.cs](IUserContext.cs).
## Verification
Ověř prázdný principal a více identit. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.Authentication/Verisoft.Core.Authentication.csproj`.
## Child DOX Index
