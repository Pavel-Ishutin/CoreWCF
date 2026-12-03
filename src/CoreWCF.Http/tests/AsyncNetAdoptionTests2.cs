using CoreWCF.Configuration;
using Helpers;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Description;
using CoreWCF.Dispatcher;
using CoreWCF.IdentityModel.Selectors;
using CoreWCF.Security;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Xunit;
using Xunit.Abstractions;
using System.Collections.ObjectModel;

namespace CoreWCF.Http.Tests
{
    public class AsyncNetAdoptionTests2
    {
        private ITestOutputHelper _output;

        public AsyncNetAdoptionTests2(ITestOutputHelper output)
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
                var httpBinding = GetStreamedResponseModeCustomBinding(); // GetBufferedModeCustomBinding(); // 
                var factory = new System.ServiceModel.ChannelFactory<ClientContract.IOneWayContract>(httpBinding,
                                                                                                     new System.ServiceModel.EndpointAddress(new Uri("http://prog253:8006/OneWayPatternTest/basichttp.svc")));
                EnsureCredentials(factory.Endpoint);
                var channel = factory.CreateChannel();

                // await Task.Factory.FromAsync((callback, state) => channel.BeginTestVoid("Hello", callback, state), channel.EndTestVoid, null);


                //try
                //{
                //    await channel.OneWay("Hello");
                //}
                //catch (Exception ex)
                //{
                //    Console.WriteLine(ex.Message);
                //}

                Task<string> t1;
                Task<string> t2;

                try
                {
                      var uuu = await channel.TestTaskString("Hello1");
                    var uuu2 = await channel.TestTaskString("Hello8");


                    //await Task.Delay(TimeSpan.FromSeconds(5));

                    // t2 = channel.TestTaskString("Hello2");

                    // await Task.WhenAll(new[] { t1, t2 });
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }
                

                //await channel.OneWay("Hello");

                //CountdownEvent countdownEvent = host.Services.GetService<CountdownEvent>();
                //countdownEvent.Wait(TimeSpan.FromSeconds(30));
                //Assert.Contains("Hello", host.Services.GetService<ConcurrentBag<string>>());


                ((System.ServiceModel.IClientChannel)channel).Abort();

                //// rest of the code omitted for brevity
                //var dnsService = new DnsService();
                //var googleHostResult = await Task.Factory.FromAsync((callback, stateObject) => dnsService.BeginGetHostEntry(GoogleHost, callback, stateObject), dnsService.EndGetHostEntry, null);
                //Console.WriteLine($"Result from async/await: {GoogleHost} - {FormatHostEntry(googleHostResult)}");

                //var yahooHostResult = await Task.Factory.FromAsync((callback, stateObject) => dnsService.BeginGetHostEntry(YahooHost, callback, stateObject), dnsService.EndGetHostEntry, null);
                //Console.WriteLine($"Result from async/await: {YahooHost} - {FormatHostEntry(yahooHostResult)}");
                //// rest of the code omitted for brevity
            }
        }

        private static void EnsureCredentials(System.ServiceModel.Description.ServiceEndpoint endpoint)
        {
            endpoint.EndpointBehaviors.Remove(typeof(System.ServiceModel.Description.ClientCredentials));
            var credentials = new System.ServiceModel.Description.ClientCredentials { UserName = { UserName = "test", Password = "test" } };
            endpoint.EndpointBehaviors.Add(credentials);
        }

        private static System.ServiceModel.Channels.Binding GetBufferedModeCustomBinding()
        {
            var securityElement = System.ServiceModel.Channels.SecurityBindingElement.CreateUserNameOverTransportBindingElement();
            securityElement.LocalClientSettings.MaxClockSkew = TimeSpan.FromHours(5);
            securityElement.LocalClientSettings.TimestampValidityDuration = TimeSpan.FromHours(5);
            
            //var encodingElement = new System.ServiceModel.Channels.TextMessageEncodingBindingElement(System.ServiceModel.Channels.MessageVersion.Soap11, Encoding.UTF8);
            var encodingElement = new System.ServiceModel.Channels.BinaryMessageEncodingBindingElement();
            var transportElement = new System.ServiceModel.Channels.HttpTransportBindingElement { AuthenticationScheme = AuthenticationSchemes.Anonymous, DecompressionEnabled = false, AllowCookies = false, BypassProxyOnLocal = false, KeepAliveEnabled = true, TransferMode = System.ServiceModel.TransferMode.Buffered };
            var binding = new System.ServiceModel.Channels.CustomBinding(securityElement, encodingElement, transportElement);
            ApplyDebugTimeouts(binding);
            return binding;
        }

        private static System.ServiceModel.Channels.Binding GetStreamedResponseModeCustomBinding()
        {
            var securityElement = System.ServiceModel.Channels.SecurityBindingElement.CreateUserNameOverTransportBindingElement();
            securityElement.LocalClientSettings.MaxClockSkew = TimeSpan.FromHours(5);
            securityElement.LocalClientSettings.TimestampValidityDuration = TimeSpan.FromHours(5);

            //var encodingElement = new System.ServiceModel.Channels.TextMessageEncodingBindingElement(System.ServiceModel.Channels.MessageVersion.Soap11, Encoding.UTF8);
            var encodingElement = new System.ServiceModel.Channels.BinaryMessageEncodingBindingElement();
            var transportElement = new System.ServiceModel.Channels.HttpTransportBindingElement { AuthenticationScheme = AuthenticationSchemes.Anonymous, DecompressionEnabled = false, AllowCookies = false, BypassProxyOnLocal = false, KeepAliveEnabled = true, TransferMode = System.ServiceModel.TransferMode.StreamedResponse };
            var binding = new System.ServiceModel.Channels.CustomBinding(securityElement, encodingElement, transportElement);
            ApplyDebugTimeouts(binding);
            return binding;
        }

        private static void ApplyDebugTimeouts(System.ServiceModel.Channels.Binding binding)
        {
            if (Debugger.IsAttached)
            {
                binding.OpenTimeout =
                        binding.CloseTimeout =
                                binding.SendTimeout =
                                        binding.ReceiveTimeout = TimeSpan.FromMinutes(200);
            }
        }

        internal class AsyncNetAdoptionOneWayServiceStartup
        {
            public void ConfigureServices(IServiceCollection services)
            {
                services.Configure<KestrelServerOptions>(o =>
                                                         {
                                                             //o.Limits.MaxRequestBodySize = 130 * 1024 * 1024; //Default 30 000 000, а в ЛО принимаем запросы из МФЦ до 128Мб
                                                             o.AllowSynchronousIO = true;
                                                         });

#if !NET472
                
                // If using IIS:
                services.Configure<IISServerOptions>(o =>
                                                     {
                                                         //o.MaxRequestBodySize *= 5; //30,000,000 by default, а в ЛО принимаем запросы из МФЦ до 128Мб
                                                         o.AllowSynchronousIO = true;
                                                     });

#endif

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

                                        //var onewayElement = new OneWayBindingElement();

                                        var securityElement = SecurityBindingElement.CreateUserNameOverTransportBindingElement();

                                        securityElement.AllowInsecureTransport = true;
                                        securityElement.EnableUnsecuredResponse = false;

                                        //var encodingElement = new TextMessageEncodingBindingElement(MessageVersion.Soap11, Encoding.UTF8);
                                        var encodingElement = new BinaryMessageEncodingBindingElement();
                                        var transportElement = new HttpTransportBindingElement { AuthenticationScheme = AuthenticationSchemes.Anonymous, KeepAliveEnabled = true, TransferMode = TransferMode.StreamedResponse }; //.Buffered };
                                        var binding = new CustomBinding(/* onewayElement */ securityElement, encodingElement, transportElement);
                                        ApplyDebugTimeouts(binding);

                                        builder.AddServiceEndpoint<Services.OneWayService, ServiceContract.IOneWayContract>(binding,  "/OneWayPatternTest/basichttp.svc");

                                        builder.ConfigureServiceHostBase<Services.OneWayService>(host =>
                                                                                                 {
                                                                                                     var serviceBehaviorAttribute = host.Description.Behaviors.Find<ServiceBehaviorAttribute>();
                                                                                                     serviceBehaviorAttribute.InstanceContextMode = InstanceContextMode.Single;
                                                                                                     serviceBehaviorAttribute.IncludeExceptionDetailInFaults = true;
                                                                                                     serviceBehaviorAttribute.ConcurrencyMode = ConcurrencyMode.Multiple;
                                                                                                     serviceBehaviorAttribute.AddressFilterMode = AddressFilterMode.Exact;

                                                                                                     // TODO:
                                                                                                     //host.Authorization.PrincipalPermissionMode = PrincipalPermissionMode.Custom;

                                                                                                     var serviceCredentials = host.Description.Behaviors.Find<ServiceCredentials>();

                                                                                                     if (serviceCredentials != null)
                                                                                                     {
                                                                                                         serviceCredentials.UserNameAuthentication.UserNamePasswordValidationMode = UserNamePasswordValidationMode.Custom;
                                                                                                         serviceCredentials.UserNameAuthentication.CustomUserNamePasswordValidator = new DomainUserNamePasswordValidator();
                                                                                                     }
                                                                                                     else
                                                                                                     {
                                                                                                         serviceCredentials = new ServiceCredentials { UserNameAuthentication = { UserNamePasswordValidationMode = UserNamePasswordValidationMode.Custom, CustomUserNamePasswordValidator = new DomainUserNamePasswordValidator() } };
                                                                                                         host.Description.Behaviors.Add(serviceCredentials);
                                                                                                     }

                                                                                                     host.Description.Behaviors.Add(new TestServerErrorBehavior());

                                                                                                     //var throttlingBehavior = new ServiceThrottlingBehavior {  MaxConcurrentCalls = 1 };
                                                                                                     //host.Description.Behaviors.Add(throttlingBehavior);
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

    public sealed class OneWayBindingElement : BindingElement
    {
        #region Ctor

        /// <summary>
        /// 
        /// </summary>
        [DebuggerNonUserCode]
        public OneWayBindingElement()
        {
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="elementToBeCloned"></param>
        [DebuggerNonUserCode]
        private OneWayBindingElement(OneWayBindingElement elementToBeCloned) : base(elementToBeCloned)
        {
        }

        #endregion

        /// <inheritdoc />
        public override IServiceDispatcher BuildServiceDispatcher<TChannel>(BindingContext context, IServiceDispatcher innerDispatcher)
        {
            //return base.BuildServiceDispatcher<TChannel>(context, innerDispatcher);

            //Guard.Argument.IsNotNull(context, nameof(context));

            if (typeof(TChannel) != typeof(IInputChannel))
                throw new ArgumentException($"The channel of type '{typeof(TChannel).Name}' is not supported.");

            //if (context.CanBuildNextServiceDispatcher<IReplyChannel>())
            //    return (IChannelListener<TChannel>)(object)new ReplyOneWayChannelListener(context);


            IApplicationBuilder app = context.BindingParameters.Find<IApplicationBuilder>();
            if (app == null)
            {
                throw new ArgumentNullException("sdfasdf"); //DiagnosticUtility.ExceptionUtility.ThrowHelperArgument(nameof(IApplicationBuilder));
            }

            // Wire up inner dispatcher to ServiceModelHttpMiddleware so that incoming requests get dispatched
            //ServiceModelHttpMiddleware.ConfigureDispatcher(app, innerDispatcher);
            // Return the previous inner dispatcher as we don't create a wrapping dispatcher here.
            return innerDispatcher;

            //throw new InvalidOperationException($"Binding '{context.Binding.Name}' is not configured properly. OneWayBindingElement requires an inner binding element that supports IRequestChannel/IReplyChannel.");
        }

        /// <inheritdoc />
        public override bool CanBuildServiceDispatcher<TChannel>(BindingContext context)
        {
            //Guard.Argument.IsNotNull(context, nameof(context));

            if (typeof(TChannel) == typeof(IInputChannel))
                return true;

            return base.CanBuildServiceDispatcher<IReplyChannel>(context);
        }

        /// <inheritdoc />
        public override BindingElement Clone()
        {
            return new OneWayBindingElement(this);
        }

        /// <inheritdoc />
        public override T GetProperty<T>(BindingContext context)
        {
            //Guard.Argument.IsNotNull(context, nameof(context));
            return context.GetInnerProperty<T>();
        }
    }

    [DataContract]
    public class RequestFault
    {
        [DataMember]
        public string ErrorMessage
        {
            get;
            set;
        }

        [DataMember]
        public string StackTrace
        {
            get;
            set;
        }
    }

    public class TestErrorHandler : IErrorHandler
    {
        public bool HandleError(Exception error)
        {
            return error is FaultException<RequestFault>;
        }

        public void ProvideFault(Exception error, MessageVersion version, ref Message fault)
        {
            if (fault == null && !(error is FaultException))
            {
                var requestFault = new RequestFault { ErrorMessage = error.Message, StackTrace = error.StackTrace };

                var faultException = new FaultException<RequestFault>(requestFault, new FaultReason(new FaultReasonText(error.Message)), FaultCode.CreateReceiverFaultCode(new FaultCode("InternalServerFault", "http://schemas.katharsis.ru/2009/01/Messaging")));
                fault = Message.CreateMessage(version, faultException.CreateMessageFault(), null);
                fault.Properties.Add(HttpResponseMessageProperty.Name, new HttpResponseMessageProperty { StatusCode = HttpStatusCode.InternalServerError });
                var current = OperationContext.Current;

                Debug.Write(current != null);
            }
        }
    }

    internal sealed class TestServerErrorBehavior : IServiceBehavior
    {
        public void AddBindingParameters(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase, Collection<ServiceEndpoint> endpoints, BindingParameterCollection bindingParameters)
        {

        }

        public void ApplyDispatchBehavior(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase)
        {
            var handler = new TestErrorHandler();

            foreach (var channelDispatcherBase in serviceHostBase.ChannelDispatchers)
            {
                var channelDispatcher = (ChannelDispatcher)channelDispatcherBase;
                channelDispatcher.ErrorHandlers.Add(handler);
            }
        }

        public void Validate(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase)
        {

        }
    }
}
