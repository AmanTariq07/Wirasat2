# Wirasat: inheritance shares, explained

A C# Windows Forms application that divides an estate among heirs, shows **why** each
person receives their share, and compares classical Hanafi rules with Pakistani statute.

> **Educational tool only.** It is not a fatwa or legal advice.

## Run it

Requirements: Windows, Visual Studio 2022 with the *.NET desktop development* workload, .NET 8 SDK.

1. Open `Wirasat.sln`.
2. Set **Wirasat.App** as the startup project if it is not already.
3. Press **F5**. The first demo case loads and calculates on its own.

Tests: **Test > Run All Tests**, or `dotnet test` in the solution folder.
The first build needs internet access to download the xUnit packages.

To use .NET 10 instead, change `WirasatFramework` in `Directory.Build.props` to `net10.0`.

## Try these demos

| Demo | What to look for |
|---|---|
| 1. Typical family | Wife 1/8, mother 1/6, the son gets twice each daughter |
| 2. Orphaned granddaughter | **Nothing** under classical rules, **half** under Section 4 |
| 3. 'Awl | Shares that exceed the estate are reduced together |
| 4. Radd | A surplus returns to sharers, but not to the wife |
| 5. Spouse with both parents | The mother takes a third of the remainder |
| 6. Daughter and sister | A will above one third is limited |

Click a card, a tree box or a table row to read the reason.

## The screen

- **Live results:** shares recalculate as you edit.
- **Overview:** headline figures, an animated ring chart (hover a slice) and a card per relative.
- **Family tree:** connected diagram with excluded relatives in grey.
- **How it works:** numbered walkthrough from total assets to each share.
- **Compare rules:** both rule sets side by side, with differences highlighted.
- The buttons above the views switch between Classical Hanafi and Pakistan law.

## Design

```
src/Wirasat.Core    business logic, no user interface
  Heirs/            Heir (abstract) and one class per relative, blocking rules
  Rules/            IInheritanceRules, HanafiRules, PakistanLawRules, ShareBalancer
  Persistence/      JSON case files
  Reports/          IReportWriter, HTML and CSV
src/Wirasat.App     Windows Forms screens; CanvasControl is the base of the self-drawn views
tests/Wirasat.Tests xUnit tests
data/               demo cases
```

| OOP principle | Where |
|---|---|
| Encapsulation | `Fraction` keeps itself reduced; `Estate.Settle` owns the payment order |
| Inheritance | `Heir` > `SpouseHeir` > `WifeHeir`; `HanafiRules` > `PakistanLawRules` |
| Polymorphism | Each `Heir` overrides `DecideShare`; each rule set overrides `Distribute` |
| Abstraction | `IInheritanceRules`, `IBlockingRule`, `ICaseRepository`, `IReportWriter` |
| Composition | `InheritanceCase` has a `Family` and an `Estate` |
| Template method | `Heir.Decide` checks exclusion, then asks the subclass |
| Exceptions | All derive from `WirasatException` |

## Calculation order

1. Funeral costs, then debts.
2. The will, limited to one third unless the heirs approve more.
3. Fixed shares, after exclusions.
4. The remainder to the closest residuary heirs (male to female 2:1).
5. *'Awl* if fixed shares exceed the whole; *radd* if a surplus has no residuary.

## Scope and limits

- Supported: husband, wives, sons, daughters, father, mother, full brothers and sisters,
  a son's children, and (Section 4) any predeceased child's children.
- Refused with an explanation when they would matter: grandparents, half-siblings,
  nephews, uncles, cousins, and cases only distant relatives could settle.
- Not covered: Shia (Jafari) rules, great-grandchildren, disqualified heirs, unborn or missing heirs.
- Section 4 has been challenged: the Federal Shariat Court ruled against it and an appeal is pending.
  Courts have not always interpreted it the same way. This program gives each line the
  predeceased child's share and splits it 2:1 among that child's children.
- Rupee amounts are rounded to two decimals, so a total can differ by a few paisa.
