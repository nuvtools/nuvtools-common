# NuvTools.Common

[![NuGet](https://img.shields.io/nuget/v/NuvTools.Common.svg)](https://www.nuget.org/packages/NuvTools.Common/)
[![License](https://img.shields.io/github/license/nuvtools/nuvtools-common.svg)](LICENSE)

A cross-platform utility library for .NET 8, 9, 10, and 11, designed to streamline development for Web, Desktop, and Mobile (MAUI) applications.

## Installation

Install via NuGet Package Manager:

```bash
dotnet add package NuvTools.Common
```

Or via Package Manager Console:

```powershell
Install-Package NuvTools.Common
```

## Overview

**NuvTools.Common** provides a rich set of reusable components, extension methods, and helpers that address frequent programming needs, focusing on consistency, safety, and productivity. The library follows modern .NET best practices with nullable reference types, async/await patterns, and minimal dependencies.

## Key Features

### 1. ResultWrapper - Railway-Oriented Programming

Standardize operation outcomes with a fluent result pattern supporting success, error, and validation states.

```csharp
using NuvTools.Common.ResultWrapper;

public IResult<User> GetUser(int id)
{
    if (id <= 0)
        return Result<User>.ValidationFail("Invalid user ID");

    var user = _repository.FindById(id);
    if (user == null)
        return Result<User>.FailNotFound("User not found");

    return Result<User>.Success(user, new MessageDetail("User retrieved successfully"));
}

// Usage
var result = GetUser(123);
if (result.Succeeded)
{
    Console.WriteLine($"Found user: {result.Data.Name}");
}
else
{
    Console.WriteLine($"Error: {result.Message}");
}
```

**Features:**
- Generic `Result<T>` and `Result<T, E>` for typed returns
- Factory methods: `Success()`, `Fail()`, `ValidationFail()`, `FailNotFound()`
- Structured messages with `MessageDetail` (code, severity, title, detail)
- Built-in logging integration with `ILogger`
- HTTP response conversion via `ToResultAsync()`

### 2. Timezone-Aware Date/Time Service

The clock comes from `System.TimeProvider`; the service adds a configured time zone for the time people live by.

```csharp
using NuvTools.Common.Dates;
using NuvTools.Common.Dates.Enumerations;

// Registers IDateTimeService and, if none is registered yet, TimeProvider.System
services.AddDateTimeService(TimeZoneRegion.Brasilia);

public class InvoiceService(IDateTimeService dateTime)
{
    public bool IsOverdue(DateOnly dueDate) => dueDate < dateTime.Today; // today in Brasília, not the server's UTC date

    public void Stamp(Invoice invoice)
    {
        invoice.IssuedAt = dateTime.UtcNowOffset;                        // store instants in UTC
        invoice.PrintedTime = dateTime.ConvertFromUtc(invoice.IssuedAt); // same instant at -03:00, for display
    }
}

// Extension methods for conversion
var localTime = DateTime.UtcNow.ToTimeZone(TimeZoneRegion.Tokyo, UtcDirection.FromUtc);
```

**Testing:** register a `FakeTimeProvider` (Microsoft.Extensions.TimeProvider.Testing) before `AddDateTimeService`,
or pass one to `new SystemDateTimeService(region, timeProvider)`, and move the clock with `Advance`.

**Features:**
- Instants (`UtcNowOffset`, `NowOffset`, the `DateTimeOffset` conversions) keep their offset; `Now` and the
  `DateTime` conversions are the region's wall-clock time
- `Today` (`DateOnly`) and `TimeZone` (`TimeZoneInfo`) for the configured region
- 20 predefined timezone regions (Brasilia, UTC, Tokyo, NYC, London, etc.), resolved once and cached
- Automatic Windows/IANA timezone ID mapping
- Custom UTC offset support

### 3. Enhanced Enum Support

Extract rich metadata from enums using `DisplayAttribute` and `DescriptionAttribute`.

```csharp
using NuvTools.Common.Enums;
using System.ComponentModel.DataAnnotations;

public enum Status
{
    [Display(Name = "Active", ShortName = "ACT", Description = "Currently active")]
    Active = 1,

    [Display(Name = "Inactive", ShortName = "INA", Description = "Not active")]
    Inactive = 2
}

public enum Priority
{
    Low = 1,
    Medium = 2,
    High = 3
}

// Extract metadata
var name = Status.Active.GetName();           // "Active"
var shortName = Status.Active.GetShortName(); // "ACT"
var description = Status.Active.GetDescription(); // "Currently active"

// Convert to list for dropdowns
var statusList = Enumeration.ToList<Status>();

// Find enum by metadata
var status = Enumeration.GetEnumByShortName<Status>("ACT"); // Status.Active

// Concatenate enum values into a composite integer
int composite = Enumeration.ConcatEnumValues(Status.Active, Priority.High);
// Result: 13 (concatenation of "1" + "3")

int multiValue = Enumeration.ConcatEnumValues(Status.Active, Status.Inactive, Priority.Medium);
// Result: 122 (concatenation of "1" + "2" + "2")
```

**Features:**
- Extract `Name`, `ShortName`, `Description`, `GroupName` from `DisplayAttribute`
- Fallback to `DescriptionAttribute` when `DisplayAttribute` is not present
- Convert enums to lists for UI dropdowns with sorting options
- Find enum values by metadata (name, short name, description)
- Concatenate multiple enum values into a single composite integer
- Support for different underlying types (int, byte, short, long)

### 4. String Extensions

Powerful string manipulation utilities.

```csharp
using NuvTools.Common.Strings;

// Extract substrings
string text = "Hello World";
text.Left(5);  // "Hello"
text.Right(5); // "World"

// Remove diacritics
"Olá, Mundo!".RemoveDiacritics(); // "Ola, Mundo!"

// Advanced formatting with named placeholders
var template = "Hello {name}, you have {count} messages";
template.Format(new Dictionary<string, object>
{
    { "name", "John" },
    { "count", 5 }
}); // "Hello John, you have 5 messages"

// Extract numbers
"ABC-123-XYZ-456".GetNumbersOnly(); // "123456"

// Validate JSON
string json = "{\"key\":\"value\"}";
bool isValid = json.IsValidJson(); // true
```

### 5. Safe Number Parsing

Parse strings to numeric types with null or zero fallback.

```csharp
using System.Globalization;
using NuvTools.Common.Numbers;

string value = "123";
long? number = value.ParseToLongOrNull(); // 123

string invalid = "abc";
long? nullResult = invalid.ParseToLongOrNull(); // null
long zeroResult = invalid.ParseToLongOrNull(returnZeroIsNull: true); // 0

// Also available for int, short, decimal and double
int? intValue = "42".ParseToIntOrNull();

// Without a provider the text is read in the current culture, which decides the decimal
// separator: on a pt-BR machine "3.14" is 314. Text written by a machine — a file, a database
// column, an API — has a fixed format, so pass the culture it was written in.
decimal? area = "1521.202".ParseToDecimalOrNull(CultureInfo.InvariantCulture); // 1521.202
double? latitude = "-23.56287".ParseToDoubleOrNull(CultureInfo.InvariantCulture); // -23.56287
```

### 6. Web Utilities

Generate and parse query strings from objects.

```csharp
using NuvTools.Common.Web;

public class SearchRequest
{
    public string Query { get; set; }
    public int Page { get; set; }
    public DateTime? StartDate { get; set; }
}

var request = new SearchRequest
{
    Query = "test",
    Page = 1,
    StartDate = DateTime.Now
};

// Convert to query string
string url = request.GetQueryString("https://api.example.com/search");
// Result: https://api.example.com/search?Query=test&Page=1&StartDate=2025-12-06T10:30:00

// Parse query string back
var dict = "?Query=test&Page=1".ParseQueryString();
```

### 7. Exception Utilities

Aggregate multi-level exception messages for better error reporting.

```csharp
using NuvTools.Common.Exceptions;

try
{
    // Code that throws nested exceptions
}
catch (Exception ex)
{
    // Get all inner exception messages
    string fullMessage = ex.AggregateExceptionMessages(level: 3);
    // Result: "Level 0: Outer exception -> Level 1: Inner exception -> Level 2: Root cause"
}
```

### 8. Stream Extensions

Convert streams to byte arrays with sync and async support.

```csharp
using NuvTools.Common.IO;

// Async
byte[] bytes = await stream.ToByteListAsync();

// Sync
byte[] bytes = stream.ToByteList();
```

### 9. Assembly Reflection

Extract metadata from assemblies.

```csharp
using NuvTools.Common.Reflection;

var assembly = Assembly.GetExecutingAssembly();
var info = assembly.ProgramInfo();

Console.WriteLine($"Name: {info.Name}");
Console.WriteLine($"Version: {info.Version}");
Console.WriteLine($"Description: {info.Description}");

// List all referenced assemblies
var components = assembly.ListComponent();
```

### 10. JSON Serialization

Deep cloning and serialization utilities.

```csharp
using NuvTools.Common.Serialization.Json;

var original = new MyObject { Name = "Test" };
var clone = original.Clone();

string json = original.Serialize();
var deserialized = json.Deserialize<MyObject>();
```

## Why NuvTools.Common?

✅ **Type-Safe** - Strong typing and generics throughout
✅ **Null-Safe** - Nullable reference types enabled with defensive coding
✅ **Async-First** - Modern async/await patterns with `ConfigureAwait(false)`
✅ **Minimal Dependencies** - Only depends on `Microsoft.Extensions.Logging.Abstractions`
✅ **Cross-Platform** - Works on Windows, Linux, and macOS
✅ **Well-Documented** - Complete XML documentation for IntelliSense
✅ **Battle-Tested** - Strong-named, production-ready code
✅ **Multi-Targeted** - Supports .NET 8, 9, 10, and 11

## Supported Frameworks

- .NET 8.0
- .NET 9.0
- .NET 10.0
- .NET 11.0

## Requirements

- No external dependencies (except `Microsoft.Extensions.Logging.Abstractions` for logging integration)
- Works with Web, Desktop, Console, and MAUI applications
- Building this repository requires the .NET 11 SDK (consuming the package works on any of .NET 8–11)

## Documentation

All public APIs include comprehensive XML documentation. IntelliSense will show detailed information about:
- Method purposes and usage
- Parameter descriptions
- Return values
- Exception scenarios
- Code examples

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## Releasing

Publishing to nuget.org is irreversible per version, so the workflow makes it the last and smallest
step.

The package has its own workflow, and the steps live in the reusable `package-publish.yml`, the
same layout as the other NuvTools repositories.

| Package | Workflow | Release tag |
|---|---|---|
| `NuvTools.Common` | `common-publish.yml` | `common-vX.Y.Z` |

1. Set the package's `<Version>` in its `.csproj` and merge it. That is the version that gets
   published; the workflow reads it and never computes one.
2. Run the library's workflow by hand (*Actions → Common Publish → Run workflow*) with *push*
   checked.
3. The workflow builds the solution with `-warnaserror`, runs the tests, takes **that package only**
   from the build output, verifies it carries its README, licence, icon, symbols and every target
   framework, and then waits for approval on the `nuget` GitHub Environment before pushing.
4. **After the push succeeds, the workflow tags the commit** with the tag in the table above. The tag is a
   record of what is on nuget.org, never what starts a release, so it cannot exist for a version
   that did not get there. A run whose tag already exists stops before building: the version has
   been released and `<Version>` needs a bump.

**Versions published by hand are refused.** Releases made before these workflows exist on nuget.org
with no tag. Pushing one again would skip the duplicate and then tag the current commit as a
release it is not, so a version that is already on nuget.org stops the run. The exception is a
re-run of the same run, which is how a push that succeeded and a tag that failed gets finished.

**No API key is stored.** The push uses nuget.org's trusted publishing: the job presents a GitHub
OIDC token, nuget.org checks it against the policy registered for this repository and answers with a
key that lives for one hour. The repository needs one secret, `NUGET_USER` — the nuget.org profile
name the policy belongs to — and the policy itself, registered under *Trusted Publishing* on
nuget.org with the owner `nuvtools`, the repository `nuvtools-common`, the workflow file and the
environment `nuget`.

Run a library's workflow by hand with *push* unchecked for a dry run that stops after the
verification.

## License

This project is licensed under the terms specified in the [LICENSE](LICENSE) file.

## Repository

- **GitHub**: [https://github.com/nuvtools/nuvtools-common](https://github.com/nuvtools/nuvtools-common)
- **NuGet**: [https://www.nuget.org/packages/NuvTools.Common/](https://www.nuget.org/packages/NuvTools.Common/)
- **Website**: [https://nuvtools.com](https://nuvtools.com)

---

Copyright © 2026 Nuv Tools