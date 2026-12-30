# DemoApi
## Purpose
Referenční průchod požadavku od HTTP k databázi.
## Ownership
src/Verisoft.DemoApi/
## Local Contracts
Host řeší transport, oprávnění a registrace. Contracts definuje přenášená data. Application koordinuje pravidla. Common obsahuje doménu a rozhraní. Data.EF implementuje perzistenci. Přímý DbContext ani SQL nepatří do controlleru či aplikační služby.
## Work Guidance
Pro změnu klienta sleduj ClientController → IClientService → ClientService → IClientRepository → ClientRepository → ClientConfiguration. Pro běžnou entitu porovnej Blob. Při implementaci i QA načti pravidla obou stran každého změněného rozhraní.
## Verification
Spusť `dotnet build src/Verisoft.DemoApi.sln` z kořene. Ověř aktivaci přes DI, kontrakt HTTP, zamítnutí přístupu a zápis i následné čtení v oddělené DB.
## Child DOX Index
- [Doména a rozhraní](Verisoft.DemoApi.Common/AGENTS.md)
- [DemoApi persistence](Verisoft.DemoApi.Data.EF/AGENTS.md)
- [Aplikační služby](Verisoft.DemoApi.Application/AGENTS.md)
- [HTTP a DI](Verisoft.DemoApi.Host/AGENTS.md)
- [API Contracts](Verisoft.DemoApi.Contracts/AGENTS.md)
