# PaymentGateway.Sdk

![.NET Standard](https://img.shields.io/badge/.NET_Standard-2.1-512BD4)
![NuGet](https://img.shields.io/nuget/v/PaymentGateway.Sdk)
![Build](https://img.shields.io/github/actions/workflow/status/anoliz13/payment-gateway-sdk/ci.yml?branch=main)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

**SDK pembayaran terpadu untuk Indonesia** — Satu interface, dua provider (Midtrans & Xendit). Dibangun dengan **builder pattern**, **dependency injection**, **Polly resilience**, dan **strong typing**.

---

## Daftar Isi

- [Fitur](#fitur)
- [Arsitektur](#arsitektur)
- [Teknologi](#teknologi)
- [Cara Install](#cara-install)
- [Konfigurasi](#konfigurasi)
- [Usage](#usage)
- [Webhook Setup](#webhook-setup)
- [Resilience](#resilience)
- [Exceptions](#exceptions)
- [Testing](#testing)
- [Struktur Folder](#struktur-folder)
- [Screenshot](#screenshot)
- [Lisensi](#lisensi)

---

## Fitur

| Fitur | Midtrans | Xendit |
|-------|----------|--------|
| **Create Transaction** | ✅ Core API charge | ✅ Invoice API |
| **Get Transaction Status** | ✅ Status query | ✅ Invoice query |
| **Refund** | ✅ Refund API | ✅ Invoice refund |
| **Bank Transfer** | ✅ BCA/BNI/Mandarin | ✅ BCA/BNI/Mandiri |
| **Credit Card** | ✅ | ✅ |
| **E-Wallet (GoPay/OVO/DANA)** | ✅ | ✅ |
| **Convenience Store** | ✅ | ✅ (Alfamart) |
| **QRIS** | ✅ | ✅ |
| **Paylater (Akulaku/Kredivo)** | ✅ | ✅ |
| **Webhook Validation** | ✅ SHA-512 signature | ✅ X-Callback-Token |
| **Auto Retry** | ✅ Polly 3x exponential backoff | ✅ Polly 3x exponential backoff |
| **Circuit Breaker** | ✅ 3 failures → 30s break | ✅ 3 failures → 30s break |
| **Logging** | ✅ ILogger request/response | ✅ ILogger request/response |
| **DI Support** | ✅ IServiceCollection | ✅ IServiceCollection |

### Feature Detail

| Fitur | Keterangan |
|-------|-----------|
| **Unified Interface** | `IPaymentGateway` dengan 3 method: Create, GetStatus, Refund |
| **Factory Pattern** | `IPaymentGatewayFactory` resolve provider runtime dari config |
| **Options Pattern** | `MidtransOptions`, `XenditOptions`, `PaymentGatewayOptions` bind dari `appsettings.json` |
| **Signature Validation** | Midtrans verifikasi notifikasi pakai SHA512(order_id + status_code + gross_amount + server_key) |
| **Callback Token** | Xendit verifikasi header `X-Callback-Token` |
| **Typed Exceptions** | `PaymentGatewayException`, `AuthenticationException` (401/403), `ValidationException` (400/422) |
| **Request Logging** | Log di level Information untuk request, Debug untuk payload (sensitive data di-mask) |
| **XML Documentation** | Semua public type dan method memiliki dokumentasi XML lengkap |

---

## Arsitektur

```
┌──────────────────────────────────────────────────────────────────────────┐
│                           Your Application                               │
│   Program.cs  │  Startup.cs  │  Controllers  │  Services                 │
└──────────────────────────────┬───────────────────────────────────────────┘
                               │ DI (IServiceCollection)
                               ▼
┌──────────────────────────────────────────────────────────────────────────┐
│                      PaymentGateway.Sdk                                  │
│                                                                          │
│  ┌─────────────┐   ┌──────────────────────┐   ┌──────────────────────┐  │
│  │IPaymentGateway│   │  MidtransGateway     │   │  XenditGateway       │  │
│  │  (Interface)  │◄──│  (Internal)          │   │  (Internal)          │  │
│  └─────────────┘   └──────────┬───────────┘   └──────────┬───────────┘  │
│                               │                           │              │
│  ┌────────────────────────────┴───────────────────────────┴──────────┐  │
│  │                    HttpClientFactory + Polly                       │  │
│  │  Retry (3x)  │  Circuit Breaker  │  Timeout (30s)                 │  │
│  └───────────────────────────────────────────────────────────────────┘  │
│                                                                          │
│  ┌──────────────────────┐  ┌──────────────────────┐  ┌──────────────┐  │
│  │  MidtransWebhook     │  │  XenditWebhook       │  │ Factory      │  │
│  │  Validator           │  │  Validator            │  │ + DI Ext     │  │
│  └──────────────────────┘  └──────────────────────┘  └──────────────┘  │
└──────────────────────────────────────────────────────────────────────────┘
                               │
                               ▼
┌──────────────────────┐  ┌──────────────────────┐
│  Midtrans Core API   │  │  Xendit Invoice API  │
│  api.midtrans.com/v2 │  │  api.xendit.co/v2    │
└──────────────────────┘  └──────────────────────┘
```

---

## Teknologi

| Teknologi | Versi | Fungsi |
|-----------|-------|--------|
| .NET Standard | 2.1 | Target framework |
| C# | 12 (latest) | Language |
| Microsoft.Extensions.Http | 8.0 | HttpClientFactory |
| Microsoft.Extensions.DependencyInjection | 8.0 | DI Container |
| Microsoft.Extensions.Options | 8.0 | Options pattern |
| Microsoft.Extensions.Logging.Abstractions | 8.0 | Logging |
| Polly | 8.5 | Resilience (retry, circuit breaker) |
| Newtonsoft.Json | 13.0 | JSON serialization |

---

## Cara Install

### Prasyarat

| Tools | Versi |
|-------|-------|
| .NET SDK | 6.0+ / 8.0+ |
| IDE | Visual Studio 2022 / Rider / VS Code |

### Install via NuGet

```bash
dotnet add package PaymentGateway.Sdk
```

Atau via Package Manager:

```powershell
Install-Package PaymentGateway.Sdk
```

### Build dari Source

```bash
git clone https://github.com/anoliz13/payment-gateway-sdk.git
cd payment-gateway-sdk

# Restore & Build
dotnet restore
dotnet build --configuration Release

# Test
dotnet test --configuration Release

# Pack NuGet
.\build.ps1
```

---

## Konfigurasi

### appsettings.json

```json
{
  "PaymentGateway": {
    "Provider": "Midtrans"
  },
  "Midtrans": {
    "ServerKey": "SB-Mid-server-your-key",
    "ClientKey": "SB-Mid-client-your-key",
    "IsProduction": false
  },
  "Xendit": {
    "ApiKey": "xnd_development_your_key",
    "IsProduction": false,
    "CallbackToken": "your-callback-token"
  }
}
```

### Environment Variables (.env)

```env
PaymentGateway__Provider=Midtrans
Midtrans__ServerKey=SB-Mid-server-your-key
Midtrans__ClientKey=SB-Mid-client-your-key
Midtrans__IsProduction=false
Xendit__ApiKey=xnd_development_your_key
Xendit__IsProduction=false
Xendit__CallbackToken=your-callback-token
```

---

## Usage

### DI Registration

```csharp
using PaymentGateway.Sdk.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Register gateways dengan HttpClientFactory + Polly
builder.Services.AddMidtransGateway(builder.Configuration);
builder.Services.AddXenditGateway(builder.Configuration);

// Register factory untuk runtime provider resolution
builder.Services.AddPaymentGatewayFactory(builder.Configuration);

// Register webhook validator (optional)
builder.Services.AddWebhookValidator(PaymentProvider.Midtrans);
```

### Basic Usage

```csharp
using PaymentGateway.Sdk;
using PaymentGateway.Sdk.Factory;
using PaymentGateway.Sdk.Models;

public class PaymentService
{
    private readonly IPaymentGateway _gateway;

    public PaymentService(IPaymentGatewayFactory factory)
    {
        // Auto-resolve dari config (Midtrans / Xendit)
        _gateway = factory.GetGateway();
    }

    public async Task<TransactionResponse> CreatePaymentAsync()
    {
        var request = new TransactionRequest
        {
            OrderId = $"ORDER-{Guid.NewGuid():N}",
            GrossAmount = 50000,
            CustomerDetails = new CustomerDetails
            {
                Name = "John Doe",
                Email = "john@example.com",
                Phone = "08123456789"
            },
            PaymentMethod = PaymentMethod.GoPay
        };

        return await _gateway.CreateTransactionAsync(request);
    }
}
```

### Check Transaction Status

```csharp
var status = await _gateway.GetTransactionStatusAsync("ORDER-12345");
// status.TransactionId, status.Status, status.PaymentUrl
```

### Process Refund

```csharp
var refund = await _gateway.RefundAsync(new RefundRequest
{
    OrderId = "ORDER-12345",
    RefundAmount = 25000,
    Reason = "Customer request"
});
// refund.RefundId, refund.Status
```

---

## Webhook Setup

### Midtrans

```csharp
[HttpPost("webhook/midtrans")]
public async Task<IActionResult> HandleMidtransWebhook()
{
    using var reader = new StreamReader(Request.Body);
    var rawBody = await reader.ReadToEndAsync();

    var validator = HttpContext.RequestServices
        .GetRequiredService<IWebhookValidator>();

    if (!validator.Validate(Request.ToHttpRequestMessage(), rawBody))
        return Unauthorized();

    // Process notification (update order status, etc.)
    return Ok();
}
```

### Xendit

```csharp
[HttpPost("webhook/xendit")]
public async Task<IActionResult> HandleXenditWebhook()
{
    using var reader = new StreamReader(Request.Body);
    var rawBody = await reader.ReadToEndAsync();

    var validator = HttpContext.RequestServices
        .GetRequiredService<IWebhookValidator>();

    if (!validator.Validate(Request.ToHttpRequestMessage(), rawBody))
        return Unauthorized();

    return Ok();
}
```

> **Catatan:** Pastikan `XenditOptions.CallbackToken` cocok dengan token yang dikonfigurasi di dashboard Xendit.

---

## Resilience

Seluruh HTTP call dibungkus dengan **Polly** policies:

| Policy | Konfigurasi |
|--------|-------------|
| **Timeout** | ⏱ 30 detik per attempt |
| **Retry** | 🔄 3 kali dengan exponential backoff (200ms → 400ms → 800ms) |
| **Circuit Breaker** | ⚡ Open setelah 3 failure 5xx/timeout, break selama 30 detik |

```csharp
// Logging retry otomatis
logger.LogInformation("Retry {Attempt} after {Delay}ms due to {StatusCode}",
    attempt, delay, statusCode);

// Circuit breaker events
logger.LogWarning("Circuit breaker opened for {Delay}s");
logger.LogInformation("Circuit breaker reset");
```

---

## Exceptions

| Exception | Kode HTTP | Penyebab |
|-----------|-----------|----------|
| `PaymentGatewayException` | Any non-success | Generic gateway error |
| `AuthenticationException` | 401 / 403 | Invalid API key / Server key |
| `ValidationException` | 400 / 422 | Missing/invalid request fields |

```csharp
try
{
    var response = await gateway.CreateTransactionAsync(request);
}
catch (AuthenticationException ex)
{
    // Handle invalid API key
    logger.LogError(ex, "Authentication failed");
}
catch (ValidationException ex)
{
    // Handle validation errors
    logger.LogError(ex, "Validation failed: {Errors}", string.Join(", ", ex.ValidationErrors ?? []));
}
catch (PaymentGatewayException ex)
{
    // Handle generic gateway error
    logger.LogError(ex, "Gateway error: HTTP {StatusCode}", ex.HttpStatusCode);
}
```

---

## Testing

### Test Coverage

| Test File | Jumlah Test | Cakupan |
|-----------|-------------|---------|
| `MidtransGatewayTests.cs` | 7 | Success, 401, 400, status query, refund, signature valid/invalid |
| `XenditGatewayTests.cs` | 7 | Success, 401, 422, status query, refund, invoice not found |
| `MidtransWebhookValidatorTests.cs` | 5 | Signature valid, invalid, empty body, missing fields, invalid JSON |
| `XenditWebhookValidatorTests.cs` | 4 | Token match, mismatch, missing header, not configured |
| `PaymentGatewayFactoryTests.cs` | 4 | Midtrans resolve, Xendit resolve, explicit provider, unknown provider |
| `RetryPolicyTests.cs` | 4 | Transient retry, no failure, succeed after retry, construction |

### Run Tests

```bash
cd tests/PaymentGateway.Sdk.Tests
dotnet test

# atau dari root
.\build.ps1
```

---

## Struktur Folder

```
payment-gateway-sdk/
├── src/
│   └── PaymentGateway.Sdk/              # Library Utama
│       ├── Configuration/
│       │   ├── MidtransOptions.cs        # Config Midtrans (ServerKey, ClientKey, IsProduction)
│       │   ├── XenditOptions.cs          # Config Xendit (ApiKey, IsProduction, CallbackToken)
│       │   └── PaymentGatewayOptions.cs  # Config global (Provider enum)
│       ├── Exceptions/
│       │   ├── PaymentGatewayException.cs # Base exception
│       │   ├── AuthenticationException.cs # 401/403
│       │   └── ValidationException.cs     # 400/422
│       ├── Extensions/
│       │   └── ServiceCollectionExtensions.cs  # AddMidtransGateway, AddXenditGateway, AddPaymentGatewayFactory
│       ├── Factory/
│       │   ├── IPaymentGatewayFactory.cs  # Interface factory
│       │   └── PaymentGatewayFactory.cs   # Resolve gateway dari DI
│       ├── Gateways/
│       │   ├── MidtransGateway.cs         # Implementasi Midtrans Core API
│       │   └── XenditGateway.cs           # Implementasi Xendit Invoice API
│       ├── Models/
│       │   ├── TransactionRequest.cs      # Request DTO
│       │   ├── TransactionResponse.cs     # Response DTO
│       │   ├── RefundRequest.cs           # Refund request
│       │   ├── RefundResponse.cs          # Refund response
│       │   ├── CustomerDetails.cs         # Customer info
│       │   ├── Item.cs                    # Line item
│       │   ├── PaymentMethod.cs           # Enum payment methods
│       │   └── TransactionStatus.cs       # Enum status
│       ├── Polly/
│       │   └── PolicyBuilder.cs           # Retry + CircuitBreaker + Timeout
│       ├── Validation/
│       │   ├── IWebhookValidator.cs       # Interface webhook validator
│       │   ├── MidtransWebhookValidator.cs # SHA-512 signature verification
│       │   └── XenditWebhookValidator.cs  # X-Callback-Token verification
│       ├── IPaymentGateway.cs             # Unified interface
│       └── PaymentGateway.Sdk.csproj
│
├── tests/
│   └── PaymentGateway.Sdk.Tests/
│       ├── GatewayTests/
│       │   ├── MidtransGatewayTests.cs
│       │   └── XenditGatewayTests.cs
│       ├── ValidationTests/
│       │   ├── MidtransWebhookValidatorTests.cs
│       │   └── XenditWebhookValidatorTests.cs
│       ├── FactoryTests/
│       │   └── PaymentGatewayFactoryTests.cs
│       ├── ResilienceTests/
│       │   └── RetryPolicyTests.cs
│       └── PaymentGateway.Sdk.Tests.csproj
│
├── Directory.Build.props                # Common metadata (MIT, version 1.0.0)
├── PaymentGateway.sln
├── build.ps1                            # Build script (Windows)
├── build.sh                             # Build script (Linux/macOS)
├── appsettings.example.json             # Contoh konfigurasi
├── LICENSE                              # MIT License
├── .gitignore
└── README.md
```

---

## Screenshot

| Package | Test Results |
|---------|-------------|
| ![NuGet](https://img.shields.io/nuget/v/PaymentGateway.Sdk) | `dotnet test` — 31 passing |

*(Screenshot akan ditambahkan setelah deploy)*

---

## Environment Variables

### PaymentGateway.Sdk

| Variable | Default | Deskripsi |
|----------|---------|-----------|
| `PaymentGateway__Provider` | `Midtrans` | Provider aktif (Midtrans / Xendit) |
| `Midtrans__ServerKey` | — | Midtrans server key (wajib) |
| `Midtrans__ClientKey` | — | Midtrans client key |
| `Midtrans__IsProduction` | `false` | `true` = production API |
| `Xendit__ApiKey` | — | Xendit API key (wajib) |
| `Xendit__IsProduction` | `false` | `true` = production API |
| `Xendit__CallbackToken` | — | Token verifikasi webhook Xendit |

---

## Kontributor

- **anoliz13** — Developer

---

## Lisensi

[MIT](LICENSE)

Hak Cipta © 2026 PaymentGateway Contributors. Semua hak dilindungi.
