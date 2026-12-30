# Verisoft.Core.HangFire
## Purpose
Naplánované úlohy Hangfire a konfigurace CRON.
## Ownership
[Projekt](Verisoft.Core.HangFire.csproj)
## Local Contracts
Při registraci zachovej identitu úlohy a zkontroluj časové pásmo.
## Work Guidance
Začni u [AspNetCoreLog.cs](AspNetCoreLog.cs) a [BaseCronConfig.cs](Config/BaseCronConfig.cs).
## Verification
Ověř opakovanou registraci a vypnutou úlohu. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.HangFire/Verisoft.Core.HangFire.csproj`.
## Child DOX Index
