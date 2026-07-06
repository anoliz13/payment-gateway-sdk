using System;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PaymentGateway.Sdk.Configuration;
using PaymentGateway.Sdk.Factory;
using PaymentGateway.Sdk.Gateways;
using Xunit;

namespace PaymentGateway.Sdk.Tests.FactoryTests
{
    public class PaymentGatewayFactoryTests
    {
        [Fact]
        public void GetGateway_ShouldReturnMidtransGateway_WhenMidtransConfigured()
        {
            var services = new ServiceCollection();
            services.AddTransient(_ => new MidtransGateway(
                new System.Net.Http.HttpClient(),
                Options.Create(new MidtransOptions { ServerKey = "test" }),
                NullLogger<MidtransGateway>.Instance));

            var sp = services.BuildServiceProvider();

            var factory = new PaymentGatewayFactory(
                sp,
                Options.Create(new PaymentGatewayOptions { Provider = PaymentProvider.Midtrans }));

            var gateway = factory.GetGateway();

            gateway.Should().BeOfType<MidtransGateway>();
        }

        [Fact]
        public void GetGateway_ShouldReturnXenditGateway_WhenXenditConfigured()
        {
            var services = new ServiceCollection();
            services.AddTransient(_ => new XenditGateway(
                new System.Net.Http.HttpClient(),
                Options.Create(new XenditOptions { ApiKey = "test" }),
                NullLogger<XenditGateway>.Instance));

            var sp = services.BuildServiceProvider();

            var factory = new PaymentGatewayFactory(
                sp,
                Options.Create(new PaymentGatewayOptions { Provider = PaymentProvider.Xendit }));

            var gateway = factory.GetGateway();

            gateway.Should().BeOfType<XenditGateway>();
        }

        [Fact]
        public void GetGateway_WithExplicitProvider_ShouldReturnCorrectGateway()
        {
            var services = new ServiceCollection();
            services.AddTransient(_ => new MidtransGateway(
                new System.Net.Http.HttpClient(),
                Options.Create(new MidtransOptions { ServerKey = "test" }),
                NullLogger<MidtransGateway>.Instance));
            services.AddTransient(_ => new XenditGateway(
                new System.Net.Http.HttpClient(),
                Options.Create(new XenditOptions { ApiKey = "test" }),
                NullLogger<XenditGateway>.Instance));

            var sp = services.BuildServiceProvider();

            var factory = new PaymentGatewayFactory(
                sp,
                Options.Create(new PaymentGatewayOptions { Provider = PaymentProvider.Midtrans }));

            var midtrans = factory.GetGateway(PaymentProvider.Midtrans);
            var xendit = factory.GetGateway(PaymentProvider.Xendit);

            midtrans.Should().BeOfType<MidtransGateway>();
            xendit.Should().BeOfType<XenditGateway>();
        }

        [Fact]
        public void GetGateway_ShouldThrowArgumentOutOfRangeException_ForUnknownProvider()
        {
            var services = new ServiceCollection();
            var sp = services.BuildServiceProvider();

            var factory = new PaymentGatewayFactory(
                sp,
                Options.Create(new PaymentGatewayOptions { Provider = (PaymentProvider)999 }));

            Action act = () => factory.GetGateway();

            act.Should().Throw<ArgumentOutOfRangeException>();
        }
    }
}
