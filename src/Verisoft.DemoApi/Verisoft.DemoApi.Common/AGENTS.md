# Doména a rozhraní
## Purpose
Entity, kontrakty repository, specifikace a řazení.
## Ownership
src/Verisoft.DemoApi/Verisoft.DemoApi.Common/
## Local Contracts
Pro běžnou entitu odvoď kontrakt od IRepository<TEntity,TKey>. Nepřidávej vlastní kopie CRUD ani závislost na konkrétním DbContext. Specifikace musí zůstat přeložitelná providerem.
## Work Guidance
Porovnej [IBlobRepository](Repositories/IBlobRepository.cs) a [IClientRepository](Repositories/IClientRepository.cs). Filtry skládej podle [ClientSpecification](Specifications/ClientSpecification.cs), podporovaná pole řazení podle [ClientSort](Sorts/ClientSort.cs).
## Verification
Zkontroluj shodu klíče s entitou a implementací. Otestuj prázdný filtr, kombinace podmínek, neplatné řazení a hranice stránek.
## Child DOX Index
