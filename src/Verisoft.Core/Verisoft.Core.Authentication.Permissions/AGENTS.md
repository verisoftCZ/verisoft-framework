# Verisoft.Core.Authentication.Permissions
## Purpose
Autorizace založená na oprávněních.
## Ownership
[Projekt](Verisoft.Core.Authentication.Permissions.csproj)
## Local Contracts
Vyhodnocuj požadavky přes IPermissionService i při použití atributů.
## Work Guidance
Začni u [HasPermissionAttribute.cs](HasPermissionAttribute.cs) a [IPermissionService.cs](IPermissionService.cs).
## Verification
Ověř uživatele s oprávněním i bez něj. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.Authentication.Permissions/Verisoft.Core.Authentication.Permissions.csproj`.
## Child DOX Index
