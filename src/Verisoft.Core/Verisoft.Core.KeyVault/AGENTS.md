# Verisoft.Core.KeyVault
## Purpose
Integrace Azure Key Vault do konfigurace.
## Ownership
[Projekt](Verisoft.Core.KeyVault.csproj)
## Local Contracts
Zachovej pořadí zdrojů podle KeyVaultOverridePolicy a neloguj hodnoty.
## Work Guidance
Začni u [AzureKeyVaultExtensionsBase.cs](AzureKeyVaultExtensionsBase.cs) a [KeyVaultOverridePolicy.cs](KeyVaultOverridePolicy.cs).
## Verification
Ověř kolizi klíčů s testovacím zdrojem. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.KeyVault/Verisoft.Core.KeyVault.csproj`.
## Child DOX Index
