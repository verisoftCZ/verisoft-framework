# Aplikační služby
## Purpose
Pravidla případů užití, validátory a mapování.
## Ownership
src/Verisoft.DemoApi/Verisoft.DemoApi.Application/
## Local Contracts
Pro standardní CRUD nejdřív prověř CrudService. Použij repository kontrakt a ITypeMapper. Zachovej BusinessActionResult a stránkování podle kontraktu služby. Vynucuj doménová omezení i při volání mimo HTTP.
## Work Guidance
Porovnej [ClientService](Services/ClientService.cs) s [validátorem](Validators/Client/ClientValidator.cs). Sleduj převod filtru na specifikaci a výsledek SatisfiedBy(). Zkontroluj registraci mapování v obou směrech, které operace používá.
## Verification
Testuj neplatný požadavek bez zápisu, nedostupnou entitu, úspěch a chybu persistence. Ověř hranici UnitOfWork a výslednou DTO projekci.
## Child DOX Index
