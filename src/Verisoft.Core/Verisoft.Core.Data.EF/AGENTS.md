# Core EF repository
## Purpose
Kontrakty úložiště, EF implementace, mapování a interceptory.
## Ownership
src/Verisoft.Core/Verisoft.Core.Data.EF/
## Local Contracts
Běžná entita vyžaduje `IRepository<TEntity,TKey>` a `EntityFrameworkRepositoryBase<TEntity,TKey>` přímo nebo přes projektovou bázi. Ověř celý řetězec dědičnosti. Samostatná třída s DbContext a vlastním rozhraním pro běžnou tabulku nevyhovuje.
## Work Guidance
V [IRepository](Repositories/IRepository.cs) je namespace Verisoft.Core.Common.Store. Porovnej [EF základ](Repositories/EntityFrameworkRepositoryBase.cs). Před vlastní metodou prověř GetAsync, GetProjectedAsync, GetPagedSortAsync a podporované filtry. Zohledni odlišné cesty pro detail, seznam a export.
## Verification
Ověř přiřaditelnost rozhraní a báze pro tutéž dvojici typů. Spusť `dotnet test src/Verisoft.Core/Verisoft.Core.Data.EntityFramework.Test/Verisoft.Core.Data.EntityFramework.Test.csproj` z kořene. Překlad dotazů a transakce ověř na podporovaném databázovém provideru.
## Child DOX Index
