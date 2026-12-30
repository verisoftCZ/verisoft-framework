# Verisoft.Core.Codebooks.SourceGenerator
## Purpose
Generování infrastruktury číselníků ze zdrojového kódu.
## Ownership
[Projekt](Verisoft.Core.Codebooks.SourceGenerator.csproj)
## Local Contracts
Měň generátor a vstupní atributy, ruční změny výstupu se při překladu ztratí.
## Work Guidance
Začni u [CodebookInfrastructureGenerator.cs](CodebookInfrastructureGenerator.cs) a [Constants.cs](Constants.cs).
## Verification
Ověř kompilaci konzumenta se dvěma číselníky. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.Codebooks.SourceGenerator/Verisoft.Core.Codebooks.SourceGenerator.csproj`.
## Child DOX Index
