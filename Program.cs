using System.Globalization;
using System.Reflection;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;

const string pageXaml = """
	<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml">
	  <VerticalStackLayout>
	    <Entry x:Name="PriceEntry" Text="{Binding Price}" />
	    <Entry x:Name="DueEntry" Text="{Binding Due}" />
	  </VerticalStackLayout>
	</ContentPage>
	""";

const string pageXamlWithStringFormat = """
	<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml">
	  <VerticalStackLayout>
	    <Entry x:Name="PriceEntry" Text="{Binding Price, StringFormat='{0}'}" />
	    <Entry x:Name="DueEntry" Text="{Binding Due, StringFormat='{0}'}" />
	  </VerticalStackLayout>
	</ContentPage>
	""";

const decimal price = 2.75m;
var due = new DateTime(2026, 3, 5);
var dueWithDayAndMonthSwapped = new DateTime(2026, 5, 3);

var mauiVersion = typeof(Entry).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0];
Console.WriteLine($"Microsoft.Maui.Controls {mauiVersion}, .NET {Environment.Version}");
Console.WriteLine($"The view model starts with Price {Describe(price)} and Due {Describe(due)}. Nothing is typed or edited.");

Console.WriteLine();
Console.WriteLine("BUG: CurrentCulture (region) and CurrentUICulture (display language) differ");
bool[] bugResults =
[
	BindPageAndCompare(pageXaml, "de-DE", "en-US", expectedPrice: 275m, expectedDue: dueWithDayAndMonthSwapped),
	BindPageAndCompare(pageXaml, "tr-TR", "en-US", expectedPrice: 275m, expectedDue: dueWithDayAndMonthSwapped),
	BindPageAndCompare(pageXaml, "en-GB", "en-US", expectedPrice: price, expectedDue: dueWithDayAndMonthSwapped),
];

Console.WriteLine();
Console.WriteLine("CONTROL: same page, both cultures equal");
bool[] controlResults =
[
	BindPageAndCompare(pageXaml, "de-DE", "de-DE", price, due),
	BindPageAndCompare(pageXaml, "tr-TR", "tr-TR", price, due),
	BindPageAndCompare(pageXaml, "en-GB", "en-GB", price, due),
];

Console.WriteLine();
Console.WriteLine("WORKAROUND: cultures differ, StringFormat='{0}' on both bindings");
bool[] workaroundResults =
[
	BindPageAndCompare(pageXamlWithStringFormat, "de-DE", "en-US", price, due),
	BindPageAndCompare(pageXamlWithStringFormat, "tr-TR", "en-US", price, due),
	BindPageAndCompare(pageXamlWithStringFormat, "en-GB", "en-US", price, due),
];

var isBugShown = bugResults.All(isAsExpected => isAsExpected);
var isControlClean = controlResults.All(isAsExpected => isAsExpected);
var isWorkaroundClean = workaroundResults.All(isAsExpected => isAsExpected);

Console.WriteLine();
Console.WriteLine($"RESULT: bug shown = {isBugShown}, control clean = {isControlClean}, workaround clean = {isWorkaroundClean}");

return isBugShown && isControlClean && isWorkaroundClean ? 0 : 1;

bool BindPageAndCompare(string xaml, string region, string displayLanguage, decimal expectedPrice, DateTime expectedDue)
{
	// Windows users can customize their own region's formats, which would change the results.
	CultureInfo.CurrentCulture = new CultureInfo(region, useUserOverride: false);
	CultureInfo.CurrentUICulture = new CultureInfo(displayLanguage, useUserOverride: false);

	var product = new Product { Price = price, Due = due };
	var page = new ContentPage().LoadFromXaml(xaml);
	page.BindingContext = product;

	Console.WriteLine($"  region {region}, display language {displayLanguage}");
	Console.WriteLine($"    Entry texts:    \"{page.FindByName<Entry>("PriceEntry").Text}\", \"{page.FindByName<Entry>("DueEntry").Text}\"");
	Console.WriteLine($"    view model now: Price {Describe(product.Price)}, Due {Describe(product.Due)}");

	return product.Price == expectedPrice && product.Due == expectedDue;
}

static string Describe(IFormattable value) => value.ToString(value is DateTime ? "yyyy-MM-dd" : null, CultureInfo.InvariantCulture);

sealed class Product
{
	public decimal Price { get; set; }
	public DateTime Due { get; set; }
}
