# Core
## Purpose
Opakovaně použitelné balíčky řešení Verisoft.Core.sln.
## Ownership
src/Verisoft.Core/
## Local Contracts
Core nesmí záviset na DemoApi. Zachovej veřejné signatury, omezení generik, nullabilitu a chování existujících implementací. Před rozšířením sdíleného rozhraní ověř, zda jde o obecný požadavek více konzumentů.
## Work Guidance
Začni u Verisoft.Core.Common/Entities/IEntity.cs. Pro CRUD projdi i Verisoft.Core.AspNet/Services a datovou vrstvu. U rozhraní ověř skutečné umístění zdrojového souboru i namespace.
## Verification
Z kořene spusť `dotnet test src/Verisoft.Core.sln` a sestav konzumenta přes `dotnet build src/Verisoft.DemoApi.sln`. Rozliš chyby sestavení, přeskočené testy a selhání testů.
## Child DOX Index
- [ApplicationInsights](Verisoft.Core.ApplicationInsights/AGENTS.md) — Telemetrie a logování do Application Insights
- [AspNet.Concurency](Verisoft.Core.AspNet.Concurency/AGENTS.md) — Optimistické a pesimistické řízení souběhu
- [AspNet](Verisoft.Core.AspNet/AGENTS.md) — Sdílená infrastruktura ASP.NET Core a CRUD služby
- [Aspire.Hosting](Verisoft.Core.Aspire.Hosting/AGENTS.md) — Pomocné metody pro hostování v Aspire
- [Authentication.MicrosoftIdentity](Verisoft.Core.Authentication.MicrosoftIdentity/AGENTS.md) — Integrace Microsoft Identity a konfigurace přihlášení
- [Authentication.Permissions](Verisoft.Core.Authentication.Permissions/AGENTS.md) — Autorizace založená na oprávněních
- [Authentication](Verisoft.Core.Authentication/AGENTS.md) — Kontext uživatele a práce s claims
- [BlobStorage](Verisoft.Core.BlobStorage/AGENTS.md) — Ukládání a čtení binárních objektů
- [Codebooks.Common](Verisoft.Core.Codebooks.Common/AGENTS.md) — Společná metadata a serializace číselníků
- [Codebooks.SourceGenerator](Verisoft.Core.Codebooks.SourceGenerator/AGENTS.md) — Generování infrastruktury číselníků ze zdrojového kódu
- [Codebooks](Verisoft.Core.Codebooks/AGENTS.md) — Aplikační infrastruktura číselníků a kontrola rolí
- [Common.Test](Verisoft.Core.Common.Test/AGENTS.md) — Regresní testy řetězcových rozšíření Common
- [Common](Verisoft.Core.Common/AGENTS.md) — Sdílené entity, specifikace a pomocné typy
- [Configuration](Verisoft.Core.Configuration/AGENTS.md) — Vazba konfiguračních sekcí na typované options
- [ConfigurationStorage.Test](Verisoft.Core.ConfigurationStorage.Test/AGENTS.md) — Testy konfigurace komponent a jejího API
- [ConfigurationStorage](Verisoft.Core.ConfigurationStorage/AGENTS.md) — Perzistence konfigurace komponent
- [Contracts](Verisoft.Core.Contracts/AGENTS.md) — Sdílené kontrakty výsledků, chyb, filtrů a stránkování
- [Data.EF](Verisoft.Core.Data.EF/AGENTS.md) — EF Core, mapování a repository
- [Data.EntityFramework.Test](Verisoft.Core.Data.EntityFramework.Test/AGENTS.md) — Testy EF a kaskádových operací
- [Data](Verisoft.Core.Data/AGENTS.md) — Abstrakce jednotky práce a databázových providerů
- [Export.Excel.Test](Verisoft.Core.Export.Excel.Test/AGENTS.md) — Testy excelového exportu
- [Export](Verisoft.Core.Export/AGENTS.md) — Definice exportů, sloupců a formátů
- [HangFire](Verisoft.Core.HangFire/AGENTS.md) — Naplánované úlohy Hangfire a konfigurace CRON
- [KeyVault](Verisoft.Core.KeyVault/AGENTS.md) — Integrace Azure Key Vault do konfigurace
- [MassTransit](Verisoft.Core.MassTransit/AGENTS.md) — Konfigurace zpráv, filtrů a konzumentů MassTransit
- [OpenApi](Verisoft.Core.OpenApi/AGENTS.md) — Generování OpenAPI a úpravy schémat
- [Pdf](Verisoft.Core.Pdf/AGENTS.md) — Služba pro tvorbu PDF
- [Security](Verisoft.Core.Security/AGENTS.md) — Spuštění operace pod jinou identitou
- [Template.Test](Verisoft.Core.Template.Test/AGENTS.md) — Testy vykreslování šablon
- [Template](Verisoft.Core.Template/AGENTS.md) — Vykreslování šablon prostřednictvím ITemplateService
- [TypeMapper](Verisoft.Core.TypeMapper/AGENTS.md) — Adaptér mapování typů
- [Validation](Verisoft.Core.Validation/AGENTS.md) — Registrace a spouštění validací
