using CoreWCF.Configuration;
using Helpers;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Description;
using CoreWCF.IdentityModel.Selectors;
using CoreWCF.Security;
using Xunit;
using Xunit.Abstractions;

namespace BasicHttp
{
    public class AsyncNetAdoptionTests
    {
        private ITestOutputHelper _output;

        public AsyncNetAdoptionTests(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public async Task OneWayPatternTest()
        {
            var host = ServiceHelper.CreateWebHostBuilder<AsyncNetAdoptionOneWayServiceStartup>(_output).Build();
            using (host)
            {
                host.Start();
                var httpBinding = ClientHelper.GetBufferedModeBinding();
                var factory = new System.ServiceModel.ChannelFactory<ClientContract.IOneWayContract>(httpBinding,
                    new System.ServiceModel.EndpointAddress(new Uri("http://localhost:8080/OneWayPatternTest/basichttp.svc")));
                var channel = factory.CreateChannel();
                await channel.OneWay("Hello");
                CountdownEvent countdownEvent = host.Services.GetService<CountdownEvent>();
                countdownEvent.Wait(TimeSpan.FromSeconds(30));
                Assert.Contains("Hello", host.Services.GetService<ConcurrentBag<string>>());
            }
        }


        [Fact]
        public async Task OneWayPatternTest2()
        {
            var host = ServiceHelper.CreateWebHostBuilder<AsyncNetAdoptionOneWayServiceStartup2>(_output).Build();
            using (host)
            {
                host.Start();
                var httpBinding = ClientHelper.GetBufferedModeCustomBinding();
                var factory = new System.ServiceModel.ChannelFactory<ClientContract.IOneWayContract>(httpBinding,
                                                                                                     new System.ServiceModel.EndpointAddress(new Uri("http://localhost:8080/OneWayPatternTest/basichttp.svc")));
                EnsureCredentials(factory.Endpoint);
                var channel = factory.CreateChannel();
                await channel.OneWay("Hello");
                CountdownEvent countdownEvent = host.Services.GetService<CountdownEvent>();
                countdownEvent.Wait(TimeSpan.FromSeconds(30));
                Assert.Contains("Hello", host.Services.GetService<ConcurrentBag<string>>());
            }
        }

        [Theory]
        [InlineData(2)]
        [InlineData(100)]
        [InlineData(1000)]
        public async Task OneWayPatternTest_Parallel(int callCount)
        {
            var inputs = Enumerable.Range(0, callCount).Select(x => x.ToString()).ToArray();
            var host = ServiceHelper.CreateWebHostBuilder<AsyncNetAdoptionOneWayServiceStartup>(_output).Build();
            using (host)
            {
                host.Start();
                CountdownEvent countdownEvent = host.Services.GetService<CountdownEvent>();
                countdownEvent.AddCount(inputs.Length - 1);
                var httpBinding = ClientHelper.GetBufferedModeBinding();
                var factory = new System.ServiceModel.ChannelFactory<ClientContract.IOneWayContract>(httpBinding,
                    new System.ServiceModel.EndpointAddress(new Uri("http://localhost:8080/OneWayPatternTest/basichttp.svc")));
                var channel = factory.CreateChannel();
                var tasks = inputs.AsParallel().Select(x => channel.OneWay(x)).ToList();
                await Task.WhenAll(tasks);
                countdownEvent.Wait(TimeSpan.FromSeconds(30));
                var bag = host.Services.GetService<ConcurrentBag<string>>();
                foreach (string input in inputs)
                {
                    Assert.Contains(input, bag);
                }
            }
        }

        [Theory]
        [InlineData(1)]
        public async Task OneWayPatternTest_Parallel2(int callCount)
        {
            var inputs = Enumerable.Range(0, callCount).Select(x => x.ToString()).ToArray();
            var host = ServiceHelper.CreateWebHostBuilder<AsyncNetAdoptionOneWayServiceStartup2>(_output).Build();
            using (host)
            {
                host.Start();
                var httpBinding = ClientHelper.GetBufferedModeCustomBinding();
                var factory = new System.ServiceModel.ChannelFactory<ClientContract.IOneWayContract>(httpBinding,
                                                                                                     new System.ServiceModel.EndpointAddress(new Uri("http://localhost:8080/OneWayPatternTest/basichttp.svc")));
                EnsureCredentials(factory.Endpoint);
                var channel = factory.CreateChannel();
                var tasks = inputs.AsParallel().Select(x => channel.OneWay(x)).ToList();
                await Task.WhenAll(tasks);
                var bag = host.Services.GetService<ConcurrentBag<string>>();
                foreach (string input in inputs)
                {
                    Assert.Contains(input, bag);
                }
            }
        }

        private static void EnsureCredentials(System.ServiceModel.Description.ServiceEndpoint endpoint)
        {
            endpoint.EndpointBehaviors.Remove(typeof(System.ServiceModel.Description.ClientCredentials));
            var credentials = new System.ServiceModel.Description.ClientCredentials { UserName = { UserName = "test", Password = "test" } };
            endpoint.EndpointBehaviors.Add(credentials);
        }

        internal class AsyncNetAdoptionOneWayServiceStartup
        {
            public void ConfigureServices(IServiceCollection services)
            {
                services.AddSingleton<ConcurrentBag<string>>();
                services.AddSingleton(_ => new CountdownEvent(1));
                services.AddTransient<Services.OneWayService>();
                services.AddServiceModelServices();
            }

            public void Configure(IApplicationBuilder app)
            {
                app.UseServiceModel(builder =>
                {
                    builder.AddService<Services.OneWayService>();
                    builder.AddServiceEndpoint<Services.OneWayService, ServiceContract.IOneWayContract>(new CoreWCF.BasicHttpBinding(), "/OneWayPatternTest/basichttp.svc");
                });
            }
        }

        internal class AsyncNetAdoptionOneWayServiceStartup2
        {
            public void ConfigureServices(IServiceCollection services)
            {
                services.AddSingleton<ConcurrentBag<string>>();
                services.AddSingleton(_ => new CountdownEvent(1));
                services.AddTransient<Services.OneWayService>();
                services.AddServiceModelServices();
            }

            public void Configure(IApplicationBuilder app)
            {
                app.UseServiceModel(builder =>
                                    {
                                        builder.AddService<Services.OneWayService>();

                                        var securityElement = SecurityBindingElement.CreateUserNameOverTransportBindingElement();
                                        var encodingElement = new TextMessageEncodingBindingElement(MessageVersion.Soap11, Encoding.UTF8);
                                        var transportElement = new HttpTransportBindingElement { AuthenticationScheme = AuthenticationSchemes.Anonymous, KeepAliveEnabled = true, TransferMode = TransferMode.Buffered };
                                        var binding = new CustomBinding(securityElement, encodingElement, transportElement);
                                        ApplyDebugTimeouts(binding);

                                        builder.AddServiceEndpoint<Services.OneWayService, ServiceContract.IOneWayContract>(binding, "/OneWayPatternTest/basichttp.svc");

                                        builder.ConfigureServiceHostBase<Services.OneWayService>(host =>
                                                                                                 {
                                                                                                     var serviceBehaviorAttribute = host.Description.Behaviors.Find<ServiceBehaviorAttribute>();
                                                                                                     serviceBehaviorAttribute.InstanceContextMode = InstanceContextMode.Single;
                                                                                                     serviceBehaviorAttribute.IncludeExceptionDetailInFaults = true;
                                                                                                     serviceBehaviorAttribute.ConcurrencyMode = ConcurrencyMode.Multiple;
                                                                                                     serviceBehaviorAttribute.AddressFilterMode = AddressFilterMode.Exact;

                                                                                                     var serviceCredentials = host.Description.Behaviors.Find<ServiceCredentials>() ?? new ServiceCredentials();

                                                                                                     serviceCredentials.UserNameAuthentication.UserNamePasswordValidationMode = UserNamePasswordValidationMode.Custom;
                                                                                                     serviceCredentials.UserNameAuthentication.CustomUserNamePasswordValidator = new DomainUserNamePasswordValidator();
                                                                                                     host.Description.Behaviors.Add(serviceCredentials);
                                                                                                 });
                                    });
            }

            private static void ApplyDebugTimeouts(Binding binding)
            {
                if (Debugger.IsAttached)
                {
                    binding.OpenTimeout =
                            binding.CloseTimeout =
                                    binding.SendTimeout =
                                            binding.ReceiveTimeout = TimeSpan.FromMinutes(20);
                }
            }

            private sealed class DomainUserNamePasswordValidator : UserNamePasswordValidator
            {
                public override ValueTask ValidateAsync(string userName, string password)
                {
#if NET6_0_OR_GREATER
                    if (userName == "test" && password == "test")
                        return ValueTask.CompletedTask;
                    return ValueTask.FromException(new InvalidCredentialException());
#else
                    if (userName == "test" && password == "test")
                        return new ValueTask();
                    throw new InvalidCredentialException();
#endif
                }
            }
        }
    }
}
