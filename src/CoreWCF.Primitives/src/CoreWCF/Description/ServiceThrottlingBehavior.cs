// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.ObjectModel;
using CoreWCF.Channels;
using CoreWCF.Dispatcher;

namespace CoreWCF.Description
{
    public class ServiceThrottlingBehavior : IServiceBehavior
    {
        #region Fields

        internal static int DefaultMaxConcurrentInstances = ServiceThrottle.DefaultMaxConcurrentCallsCpuCount + ServiceThrottle.DefaultMaxConcurrentSessionsCpuCount;
        private int _calls = ServiceThrottle.DefaultMaxConcurrentCallsCpuCount;
        private int _sessions = ServiceThrottle.DefaultMaxConcurrentSessionsCpuCount;
        private int _instances = int.MaxValue;
        private bool _maxInstanceSetExplicitly;

        #endregion

        #region Methods

        void IServiceBehavior.AddBindingParameters(ServiceDescription description, ServiceHostBase serviceHostBase, Collection<ServiceEndpoint> endpoints, BindingParameterCollection parameters)
        {
        }

        void IServiceBehavior.ApplyDispatchBehavior(ServiceDescription description, ServiceHostBase serviceHostBase)
        {
            if (serviceHostBase == null)
                throw new ArgumentNullException(nameof(serviceHostBase));

            var serviceThrottle = serviceHostBase.ServiceThrottle;
            serviceThrottle.MaxConcurrentCalls = _calls;
            serviceThrottle.MaxConcurrentSessions = _sessions;
            serviceThrottle.MaxConcurrentInstances = MaxConcurrentInstances;

            for (int i = 0; i < serviceHostBase.ChannelDispatchers.Count; i++)
            {
                ChannelDispatcher dispatcher = serviceHostBase.ChannelDispatchers[i] as ChannelDispatcher;

                if (dispatcher != null)
                {
                    if (ReferenceEquals(serviceThrottle, dispatcher.ServiceThrottle) || dispatcher.ServiceThrottle == null) // || !dispatcher.IsServiceThrottleReplaced)
                    {
                        dispatcher.ServiceThrottle = serviceThrottle;
                    }
                    else
                    {
                        var newThrottle = new ServiceThrottle(serviceHostBase)
                        {
                            MaxConcurrentCalls = _calls,
                            MaxConcurrentSessions = _sessions,
                            MaxConcurrentInstances = MaxConcurrentInstances
                        };
                        dispatcher.ServiceThrottle = newThrottle;
                    }
                }
            }
        }

        void IServiceBehavior.Validate(ServiceDescription description, ServiceHostBase serviceHostBase)
        {
        }

        #endregion

        #region Properties

        public int MaxConcurrentCalls
        {
            get => _calls;
            set
            {
                if (value <= 0)
                    throw new InvalidOperationException();
                _calls = value;
            }
        }

        public int MaxConcurrentSessions
        {
            get => _sessions;
            set
            {
                if (value <= 0)
                    throw new InvalidOperationException();
                _sessions = value;
            }
        }

        public int MaxConcurrentInstances
        {
            get
            {
                if (!_maxInstanceSetExplicitly)
                {
                    _instances = _calls + _sessions;
                    if (_instances < 0)                    
                        _instances = int.MaxValue;                    
                }
                return _instances;
            }
            set
            {
                if (value <= 0)
                    throw new InvalidOperationException();

                _instances = value;
                _maxInstanceSetExplicitly = true;
            }
        }

        #endregion
    }
}
