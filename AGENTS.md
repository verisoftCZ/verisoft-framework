# Verisoft Framework
## Purpose
Sdílené .NET knihovny, referenční API a Angular komponenty.
## Ownership
Verisoft Framework
## Local Contracts
Při změně frameworku ověř dopad na veřejné kontrakty a DemoApi. V konzumentském projektu použij jeho připnutou revizi a lokální adaptéry. Nepřenášej automaticky API z main. Pro entitní repository vyžaduj společné rozhraní i odpovídající základní třídu včetně shody entity a klíče.
## Work Guidance
Před návrhem načti kořen a všechny nadřazené AGENTS.md cílové cesty. Při práci mimo tento repozitář vyber odpovídající větev indexu ručně. Pro persistence načti současně Core/Data.EF, DemoApi/Common a DemoApi/Data.EF. Stejná pravidla a vzor předej autorovi i nezávislému reviewerovi. Podrobnosti viz [repository](docs/backend/03-Data/Databaze/Repository-pattern.md) a [architektura](docs/backend/01-Architektura/Backend.md).
## Verification
Dolož revizi, použitý vzor, rozdíly, výsledky testů a neověřené scénáře. Při změně kontraktu aktualizuj vlastníka pravidla, příklad a index. Nové testy přidávej podle potřeby. Existující uprav nebo odstraň pouze při změně testovaného chování a v changelogu vysvětli proč a jak.
## Child DOX Index
- [Core](src/Verisoft.Core/AGENTS.md)
- [DemoApi](src/Verisoft.DemoApi/AGENTS.md)
- [Angular a Nx](src/Verisoft.Frontend/AGENTS.md)
