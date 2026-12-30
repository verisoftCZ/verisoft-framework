# Verisoft.Core.Data.EntityFramework.Test
## Purpose
Testy EF a kaskádových operací.
## Ownership
[Projekt](Verisoft.Core.Data.EntityFramework.Test.csproj)
## Local Contracts
Rozliš chování Cascade a Restrict a ověř vedlejší účinky.
## Work Guidance
Začni u [CascadeWalkerCascadeTests.cs](Walkers/CascadeWalkerCascadeTests.cs) a [CascadeWalkerRestrictTests.cs](Walkers/CascadeWalkerRestrictTests.cs).
## Verification
Ověř povolené i blokované mazání vazeb. Z kořene spusť `dotnet test src/Verisoft.Core/Verisoft.Core.Data.EntityFramework.Test/Verisoft.Core.Data.EntityFramework.Test.csproj`.
## Child DOX Index
