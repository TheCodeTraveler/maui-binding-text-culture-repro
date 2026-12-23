# maui-binding-text-culture-repro

In .NET MAUI, a two-way binding between text and a `decimal` or `DateTime` changes the value in the view model as soon as the page is bound. Nothing has to be typed. It happens when the region format (`CurrentCulture`) and the display language (`CurrentUICulture`) differ.

Reported in [dotnet/maui#42265](https://github.com/dotnet/maui/issues/42265).

## Run it

```shell
dotnet run -c Release
```

It needs a .NET 11 SDK (11.0.1xx), but no workload, device or emulator. It is a console app that loads a XAML page, sets its `BindingContext`, and prints what the view model holds afterwards:

```xml
<Entry Text="{Binding Price}" />
<Entry Text="{Binding Due}" />
```

The exit code is 0 only when the bug is shown and both the control and the workaround are clean. [CI](../../actions/workflows/repro.yml) runs the same command, so it turns red when it runs on a .NET MAUI version without the bug.

## Observed and expected

The view model starts with `Price` 2.75 and `Due` 2026-03-05. Expected: showing them never changes them.

| Case | `CurrentCulture` | `CurrentUICulture` | `Price` afterwards | `Due` afterwards |
|---|---|---|---|---|
| Bug | de-DE | en-US | **275** | **2026-05-03** |
| Bug | tr-TR | en-US | **275** | **2026-05-03** |
| Bug | en-GB | en-US | 2.75 | **2026-05-03** |
| Control | de-DE | de-DE | 2.75 | 2026-03-05 |
| Control | tr-TR | tr-TR | 2.75 | 2026-03-05 |
| Control | en-GB | en-GB | 2.75 | 2026-03-05 |
| Workaround, `StringFormat='{0}'` | all three regions | en-US | 2.75 | 2026-03-05 |

## Versions

- `Microsoft.Maui.Controls.Xaml` 11.0.20 on `net11.0`
- .NET SDK 11.0.100 or a later 11.0.1xx patch (`global.json`)

To try another version: `dotnet run -c Release -p:MauiVersion=10.0.130` (it shows the bug too). A version with the fix prints `bug shown = False` and exits with 1.

## Why it happens

At tag 11.0.20:

1. MAUI turns the value into text with `CurrentUICulture`: `2.75` ([`BindableProperty.cs`](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/BindableProperty.cs#L486-L490)).
2. Setting `Entry.Text` sends that text straight back to the view model ([`BindableObject.cs`](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/BindableObject.cs#L780-L785)).
3. MAUI reads the text with `CurrentCulture` ([`BindingExpressionHelper.cs`](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/BindingExpressionHelper.cs#L62)). In German, `.` separates thousands, so `2.75` is read as 275.

## Suggested fix

Use `CurrentCulture` in step 1 too. The patches include unit tests:

- [`fix/net11.patch`](fix/net11.patch) for .NET 11, made on tag 11.0.20
- [`fix/main.patch`](fix/main.patch) for .NET 12, made on `main` at `47cd64be349a5fc535339a9a2f9cb917c5d5faab`. It also changes the binding source generator, which has its own copy of step 1.
