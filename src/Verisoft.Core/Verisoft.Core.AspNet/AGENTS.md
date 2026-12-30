# Verisoft.Core.AspNet
## Purpose
Sdílená infrastruktura ASP.NET Core a CRUD služby.
## Ownership
[Projekt](Verisoft.Core.AspNet.csproj)
## Local Contracts
Zachovej mapování BusinessActionResult na HTTP a odděl službu od EF.
## Work Guidance
Začni u [ApplicationBuilderExtensions.cs](ApplicationBuilderExtensions.cs) a [HttpUserContext.cs](Authentication/HttpUserContext.cs).
## Verification
Ověř úspěch, validaci a zamítnutou akci. Z kořene spusť `dotnet build src/Verisoft.Core/Verisoft.Core.AspNet/Verisoft.Core.AspNet.csproj`.
## Child DOX Index
