# Verisoft.Core.ConfigurationStorage
## Purpose
Perzistence konfigurace komponent.
## Ownership
[Projekt](Verisoft.Core.ConfigurationStorage.csproj)
## Local Contracts
Zachovej identitu konfigurace, mapování a ochranu souběžných změn.
## Work Guidance
Začni u [ComponentConfiguration.cs](ComponentConfiguration.cs) a [ComponentConfigurationMapping.cs](ComponentConfigurationMapping.cs).
## Verification
Ověř oddělení dvou konfigurací a konflikt verze. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.ConfigurationStorage/Verisoft.Core.ConfigurationStorage.csproj`.
## Child DOX Index
