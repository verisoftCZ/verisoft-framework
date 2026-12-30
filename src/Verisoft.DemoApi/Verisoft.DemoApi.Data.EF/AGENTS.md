# DemoApi persistence
## Purpose
Mapování entit, dotazy a ukládání změn.
## Ownership
src/Verisoft.DemoApi/Verisoft.DemoApi.Data.EF/
## Local Contracts
Použij `BaseRepository<TEntity,TKey>` spolu s doménovým rozhraním. Pro běžné operace použij EF a sdílené metody. Vlastní SQL, trigger nebo obcházení báze vyžaduje doložený důvod a explicitní review. Samotný úspěch SQL testu nestačí.
## Work Guidance
Běžná cesta vede přes [BlobRepository](Repositories/BlobRepository.cs) a [BaseRepository](Repositories/BaseRepository.cs). Vlastní vyhledávání viz [ClientRepository](Repositories/ClientRepository.cs). Mapování viz [ClientConfiguration](Configurations/ClientConfiguration.cs). U specializované projekce bez vlastní entity zdokumentuj výjimku, rozsah, alternativy a dopad na transakce, audit a izolaci dat.
## Verification
Při review vypiš skutečný řetězec rozhraní a bází, typ klíče, mapování a DI. Bez shody nebo schválené výjimky změnu vrať. Zkontroluj migraci na prázdné i existující databázi, indexy, přesnost, nullabilitu, souběh, opakování zápisu a přístup jiného uživatele.
## Child DOX Index
