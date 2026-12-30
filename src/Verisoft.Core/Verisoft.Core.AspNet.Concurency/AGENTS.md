# Verisoft.Core.AspNet.Concurency
## Purpose
Optimistické a pesimistické řízení souběhu.
## Ownership
[Projekt](Verisoft.Core.AspNet.Concurency.csproj)
## Local Contracts
Rozliš konflikt verze od chyby zámku a neměň jejich HTTP význam.
## Work Guidance
Začni u [OptimisticConcurrencyInterceptor.cs](DataInterceptors/OptimisticConcurrencyInterceptor.cs) a [PesimisticConcurencyIterceptor.cs](DataInterceptors/PesimisticConcurencyIterceptor.cs).
## Verification
Ověř dva zápisy nad stejnou verzí a uvolnění zámku. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.AspNet.Concurency/Verisoft.Core.AspNet.Concurency.csproj`.
## Child DOX Index
