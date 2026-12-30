# Verisoft.Core.OpenApi
## Purpose
Generování OpenAPI a úpravy schémat.
## Ownership
[Projekt](Verisoft.Core.OpenApi.csproj)
## Local Contracts
Slaď nullabilitu a viditelnost vlastností se skutečnou serializací.
## Work Guidance
Začni u [ExcludeDeclaredTypePropertySchemaFilter.cs](Filters/ExcludeDeclaredTypePropertySchemaFilter.cs) a [NullableObjectSchemaFilter.cs](Filters/NullableObjectSchemaFilter.cs).
## Verification
Ověř rozdíl schématu před a po změně. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.OpenApi/Verisoft.Core.OpenApi.csproj`.
## Child DOX Index
