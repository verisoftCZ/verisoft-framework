# Verisoft.Core.Codebooks
## Purpose
Aplikační infrastruktura číselníků a kontrola rolí.
## Ownership
[Projekt](Verisoft.Core.Codebooks.csproj)
## Local Contracts
Odděl pravidla čtení a změny záznamů.
## Work Guidance
Začni u [CodebookRoleChecker.cs](Authorization/CodebookRoleChecker.cs) a [ICodebookAuthorizationChecker.cs](Authorization/ICodebookAuthorizationChecker.cs).
## Verification
Ověř povolenou a zamítnutou změnu. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.Codebooks/Verisoft.Core.Codebooks.csproj`.
## Child DOX Index
