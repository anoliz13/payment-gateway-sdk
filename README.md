# PaymentGateway.Sdk

[![NuGet](https://img.shields.io/nuget/v/PaymentGateway.Sdk)](https://www.nuget.org/packages/PaymentGateway.Sdk)
[![Build](https://img.shields.io/github/actions/workflow/status/paymentgateway/paymentgateway-sdk/ci.yml?branch=main)](https://github.com/paymentgateway/paymentgateway-sdk/actions)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

**A unified .NET SDK for Indonesian payment gateways.**  
One interface, two providers — [Midtrans](https://midtrans.com) and [Xendit](https://xendit.co) — with built-in resilience, DI support, and strong typing.

## Why this SDK?

| Challenge | Solution |
|-----------|----------|
| Two different API shapes | Single `IPaymentGateway` interface |
| Manual retry logic | Polly retry + circuit breaker |
| Raw `HttpClient` management | `IHttpClientFactory` + typed clients |
| Webhook verification | `IWebhookValidator` with SHA-512 / token check |
| Configuration sprawl | Options pattern + `IServiceCollection` extensions |

## Supported Gateways & Features

| Feature | Midtrans | Xendit |
|---------|----------|--------|
| Create Transaction | ✅ Core API charge | ✅ Invoice API |
| Get Transaction Status | ✅ Status query | ✅ Invoice query |
| Refund | ✅ Refund API | ✅ Invoice refund |
| Bank Transfer | ✅ BCA/BNI/Mandarin | ✅ BCA/BNI/Mandiri |
| Credit Card | ✅ | ✅ |
| E-Wallet (GoPay/OVO/DANA) | ✅ | ✅ |
| Convenience Store | ✅ | ✅ (Alfamart) |
| QRIS | ✅ | ✅ |
| Paylater (Akulaku/Kredivo) | ✅ | ✅ |
| Webhook Validation | ✅ SHA-512 | ✅ Callback token |

## Quick Start

### Installation

```bash
dotnet add package PaymentGateway.Sdk
```

### Configuration

Add the following sections to your `appsettings.json`:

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

### Registration

```csharp
using PaymentGateway.Sdk.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Register gateways
builder.Services.AddMidtransGateway(builder.Configuration);
builder.Services.AddXenditGateway(builder.Configuration);

// Register factory for runtime provider resolution
builder.Services.AddPaymentGatewayFactory(builder.Configuration);

// Optional: register webhook validator
builder.Services.AddWebhookValidator(PaymentProvider.Midtrans);
```

### Usage

```csharp
using PaymentGateway.Sdk;
using PaymentGateway.Sdk.Factory;
using PaymentGateway.Sdk.Models;

public class PaymentService
{
    private readonly IPaymentGateway _gateway;

    public PaymentService(IPaymentGatewayFactory factory)
    {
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

## Webhook Setup

### Midtrans

```csharp
public async Task<IActionResult> HandleMidtransWebhook()
{
    using var reader = new StreamReader(Request.Body);
    var rawBody = await reader.ReadToEndAsync();

    var validator = HttpContext.RequestServices
        .GetRequiredService<IWebhookValidator>();

    if (!validator.Validate(Request.ToHttpRequestMessage(), rawBody))
        return Unauthorized();

    // Process notification...
    return Ok();
}
```

### Xendit

Ensure your `XenditOptions.CallbackToken` matches the token configured in your Xendit dashboard. The validator checks the `X-Callback-Token` header.

## Resilience

All HTTP calls are wrapped with Polly:

| Policy | Configuration |
|--------|---------------|
| **Timeout** | 30 seconds per attempt |
| **Retry** | 3 attempts with exponential backoff (200ms, 400ms, 800ms) |
| **Circuit Breaker** | Opens after 3 consecutive 5xx/timeout failures, breaks for 30s |

## Exceptions

| Exception | Thrown When |
|-----------|-------------|
| `PaymentGatewayException` | Non-success HTTP status (generic) |
| `AuthenticationException` | HTTP 401 / 403 |
| `ValidationException` | HTTP 400 / 422 |

## Contributing

1. Fork the repository.
2. Create a feature branch.
3. Run `./build.sh` or `.\build.ps1` to verify.
4. Submit a PR.

All contributions must include tests and follow the existing code style.

## License

[MIT](LICENSE)
