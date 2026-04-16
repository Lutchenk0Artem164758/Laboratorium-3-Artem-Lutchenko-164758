# OrderFlow

Projekt konsolowy `.NET 8` przygotowany do laboratoriów z przedmiotu **Programowanie zaawansowane**.

## Co zawiera

- Lab 1: model domenowy `Product`, `Customer`, `Order`, `OrderItem`, dane testowe, delegaty, `Action`, `Func`, `Predicate` i zapytania LINQ w method/query/mixed syntax.
- Lab 2: `OrderPipeline`, zdarzenia `StatusChanged` i `ValidationCompleted`, trzech subskrybentów, `async/await`, `Task.WhenAll`, `SemaphoreSlim` i thread-safe statystyki.
- Lab 3: zapis/odczyt JSON i XML, atrybuty serializacji, raport XML budowany przez LINQ to XML oraz `InboxWatcher` oparty na `FileSystemWatcher`.

## Uruchomienie

```bash
dotnet run --project OrderFlow.Console/OrderFlow.Console.csproj
```

Program sam pokazuje scenariusze demonstracyjne dla wszystkich trzech laboratoriów. Dane robocze powstają w katalogach `data/` i `inbox/`, które są dodane do `.gitignore`.
