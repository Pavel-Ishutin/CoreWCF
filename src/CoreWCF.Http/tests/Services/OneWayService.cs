using System;
using System.Collections.Concurrent;
using System.Net;
using System.Threading;
using CoreWCF;
using ServiceContract;
using System.Threading.Tasks;
using CoreWCF.Channels;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using Microsoft.AspNetCore.Http;

namespace Services
{
    [ServiceBehavior(ConcurrencyMode = ConcurrencyMode.Multiple,
        InstanceContextMode = InstanceContextMode.Single)]
    public class OneWayService : IOneWayContract
    {
        private readonly ConcurrentBag<string> _inputs;
        private readonly CountdownEvent _countdownEvent;

        public OneWayService(ConcurrentBag<string> inputs, CountdownEvent countdownEvent)
        {
            _inputs = inputs;
            _countdownEvent = countdownEvent;
        }

        private static Task RunInternal(string s)
        {
            return Task.Factory.StartNew(state =>
                                          {
                                              Console.WriteLine(Thread.CurrentThread.ManagedThreadId);
                                              var s = (string)state;
                                              var u = s.Split('a');
                                              Console.WriteLine(u.Length);
                                              Thread.Sleep(TimeSpan.FromSeconds(20));
                                              Console.WriteLine("End");
                                              Console.WriteLine(Thread.CurrentThread.ManagedThreadId);
                                          }, s, CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);

            //return o;

            //var u = Task.Run(() =>
            //                {
            //                    Console.WriteLine(Thread.CurrentThread.ManagedThreadId);
            //                    var u = s.Split('a');
            //                    Console.WriteLine(u.Length);
            //                    Thread.Sleep(TimeSpan.FromSeconds(20));
            //                    Console.WriteLine("End");
            //                    Console.WriteLine(Thread.CurrentThread.ManagedThreadId);
            //                });

            //return u;
        }

        public Task OneWay(string s)
        {
            Console.WriteLine(Thread.CurrentThread.ManagedThreadId);


            OperationContext.Current.IncomingMessageProperties.TryGetValue("Microsoft.AspNetCore.Http.HttpContext", out HttpContext httpContext);

            httpContext.Response.StatusCode = 202;
            //httpContext.Response.ContentLength = "test".Length;
            //httpContext.Response.WriteAsync("test");



            var u = Task.Factory.StartNew(() =>
                                         {
                                             Console.WriteLine(Thread.CurrentThread.ManagedThreadId);
                                             return RunInternal(s);
                                         }, TaskCreationOptions.RunContinuationsAsynchronously);

            return u;

            return Task.Factory.StartNew(async () =>
                                         {
                                             //_countdownEvent.Signal();

                                             //await OperationContext.Current.RequestContext.ReplyAsync(CreateAskMessage(HttpStatusCode.Accepted, null));

                                             _inputs.Add(s);
                                             //await Task.Delay(TimeSpan.FromSeconds(20));

                                             var curT1 = Thread.CurrentThread.ManagedThreadId;

                                             await RunInternal(s);

                                             //Thread.Sleep(TimeSpan.FromSeconds(20));

                                             var curT2 = Thread.CurrentThread.ManagedThreadId;

                                             //_countdownEvent.Signal();
                                             Console.WriteLine("Test ended");

                                             Console.WriteLine($"{curT1}  {curT2}");
                                         }, TaskCreationOptions.RunContinuationsAsynchronously);


            //return Task.Run(async () =>
            //                {
            //                    Console.WriteLine(Thread.CurrentThread.ManagedThreadId);
            //                    await RunInternal(s);
            //                    Console.WriteLine(Thread.CurrentThread.ManagedThreadId);
            //                });


            // Print($"WithAsync. Options: {options}");
            //var tcs = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);

            //var setTask = Task.Run(
            //                       () => {
            //                           //Sleep(100);
            //                           //Print("Setting task's result");

            //                           var curT1 = Thread.CurrentThread.ManagedThreadId;
            //                           Console.WriteLine(curT1);
            //                           Thread.Sleep(TimeSpan.FromSeconds(20));
            //                           tcs.SetResult(null);
            //                           //Print("Set task's result");
            //                       });
            //await Task.Yield();

            //return tcs.Task;

            //Print("After task await");
            //await setTask;




            //var tsc = new TaskCompletionSource<>()

            //return Task.Factory.StartNew(async () =>
            //                             {
            //                                 //_countdownEvent.Signal();

            //                                 //await OperationContext.Current.RequestContext.ReplyAsync(CreateAskMessage(HttpStatusCode.Accepted, null));

            //                                 _inputs.Add(s);
            //                                 //await Task.Delay(TimeSpan.FromSeconds(20));

            //                                 var curT1 = Thread.CurrentThread.ManagedThreadId;

            //                                 await RunInOtherTask();

            //                                 //Thread.Sleep(TimeSpan.FromSeconds(20));

            //                                 var curT2 = Thread.CurrentThread.ManagedThreadId;

            //                                 //_countdownEvent.Signal();
            //                                 Console.WriteLine("Test ended");

            //                                 Console.WriteLine($"{curT1}  {curT2}");
            //                             }, TaskCreationOptions.RunContinuationsAsynchronously);

            //return Task.Factory.StartNew( o =>
            //                             {
            //                                 //_countdownEvent.Signal();

            //                                 //await OperationContext.Current.RequestContext.ReplyAsync(CreateAskMessage(HttpStatusCode.Accepted, null));

            //                                 _inputs.Add((string)o);
            //                                 //await Task.Delay(TimeSpan.FromSeconds(20));

            //                                 var t =  RunInOtherTask();

            //                                 Thread.Sleep(TimeSpan.FromSeconds(20));

            //                                 //_countdownEvent.Signal();
            //                                 Console.WriteLine("Test ended");

            //                                 return t;
            //                             },
            //                              s,
            //                              CancellationToken.None,
            //                              TaskCreationOptions.DenyChildAttach,
            //                              TaskScheduler.Default);
        }


        private async Task RunInOtherTask()
        {
            for (var i = 0; i < 10000; i++)
            {
                if (i == 9999)
                    Console.WriteLine("i");
            }

            await Task.Delay(TimeSpan.FromSeconds(20));
        }

        public void TestVoid(string s)
        {
            _inputs.Add(s);
            _countdownEvent.Signal();

            Thread.Sleep(TimeSpan.FromSeconds(30));
            Console.WriteLine("Test ended");
        }


        public  async Task<string> TestTaskString(string s)
        {
            //throw new NotImplementedException();
            await Task.Delay(TimeSpan.FromSeconds(1));
            return s;

            //return Task.Factory.StartNew(async () =>
            //                             {
            //                                 //_countdownEvent.Signal();

            //                                 //await OperationContext.Current.RequestContext.ReplyAsync(CreateAskMessage(HttpStatusCode.Accepted, null));

            //                                 _inputs.Add(s);
            //                                 await Task.Delay(TimeSpan.FromMinutes(2));

            //                                 _countdownEvent.Signal();
            //                                 Console.WriteLine("Test ended");

            //                                 return s;
            //                             }).Unwrap();


            //return Task.Run(async () =>
            //                {

            //                    _inputs.Add(s);
            //                    await Task.Delay(TimeSpan.FromSeconds(20));

            //                    _countdownEvent.Signal();
            //                    Console.WriteLine("Test ended");
            //                    return s;
            //                });
        }


        //public IAsyncResult BeginTestVoid(string s, AsyncCallback callback, object state)
        //{
        //    _inputs.Add(s);
        //    _countdownEvent.Signal();

        //    Thread.Sleep(TimeSpan.FromSeconds(30));
        //    return null;
        //}

        ///// <summary>
        ///// 
        ///// </summary>
        ///// <param name="result"></param>
        ///// <returns></returns>
        //public void EndTestVoid(IAsyncResult result)
        //{

        //}



        protected Message CreateAskMessage(HttpStatusCode statusCode, string statusDescription)
        {
            var property = new HttpResponseMessageProperty
                           {
                                   StatusCode = statusCode,
                                   SuppressEntityBody = true
                           };

            if (!string.IsNullOrEmpty(statusDescription))
                property.StatusDescription = statusDescription;

            var replyMessage = Message.CreateMessage(MessageVersion.None, string.Empty);

            if (!replyMessage.Properties.TryGetValue(HttpResponseMessageProperty.Name, out HttpResponseMessageProperty existing))
            {
                replyMessage.Properties.Add(HttpResponseMessageProperty.Name, property);
            }
            else
            {
                existing.StatusCode = statusCode;
                existing.StatusDescription = statusDescription;
                existing.SuppressEntityBody = true;
            }
            return replyMessage;
        }

        //
        //static async Task WithAsync()
        //{
        //    var task = Task.Run(() => { Sleep(100); });
        //    await task;
        //    Console.WriteLine("After task await");
        //}

        //static Task WithContinueWith()
        //{
        //    var task = Task.Run(() => { Sleep(100); });
        //    return task.ContinueWith(
        //                             t => { Console.WriteLine("Inside ContinueWith"); },
        //                             TaskContinuationOptions.OnlyOnRanToCompletion);
        //}


    }


    /// <summary>Provides a reusable object that can be awaited by a consumer and manually completed by a producer.</summary>
    /// <typeparam name="TResult">The type of data being passed from producer to consumer.</typeparam>
    internal class RendezvousAwaitable<TResult> : ICriticalNotifyCompletion
    {
        /// <summary>Sentinel object indicating that the operation has completed prior to OnCompleted being called.</summary>
        private static readonly Action s_completionSentinel = static () => Debug.Fail("Completion sentinel should never be invoked");

        /// <summary>
        /// The continuation to invoke when the operation completes, or <see cref="s_completionSentinel"/> if the operation
        /// has completed before OnCompleted is called.
        /// </summary>
        private Action? _continuation;
        /// <summary>The exception representing the failed async operation, if it failed.</summary>
        private ExceptionDispatchInfo? _error;
        /// <summary>The result of the async operation, if it succeeded.</summary>
        private TResult? _result;
#if DEBUG
        private bool _resultSet;
#endif

        /// <summary>true if the producer should invoke the continuation asynchronously; otherwise, false.</summary>
        public bool RunContinuationsAsynchronously { get; set; } = true;

        /// <summary>Gets this instance as an awaiter.</summary>
        public RendezvousAwaitable<TResult> GetAwaiter() => this;

        /// <summary>Whether the operation has already completed.</summary>
        public bool IsCompleted
        {
            get
            {
                Action? c = Volatile.Read(ref _continuation);
                Debug.Assert(c == null || c == s_completionSentinel);
                return c != null;
            }
        }

        public TResult GetResult()
        {
            AssertResultConsistency(expectedCompleted: true);

            // Clear out the continuation to prepare for another use
            Debug.Assert(_continuation != null);
            _continuation = null;

            // Propagate any error if there is one, clearing it out first to prepare for reuse.
            // We don't need to clear a result, as result and error are mutually exclusive.
            ExceptionDispatchInfo? error = _error;
            if (error != null)
            {
                _error = null;
                error.Throw();
            }

            // The operation completed successfully.  Clear and return the result.
            TResult result = _result!;
            _result = default(TResult);
#if DEBUG
            _resultSet = false;
#endif
            return result;
        }

        /// <summary>Set the result of the operation.</summary>
        public void SetResult(TResult result)
        {
            AssertResultConsistency(expectedCompleted: false);
            _result = result;
#if DEBUG
            _resultSet = true;
#endif
            NotifyAwaiter();
        }

        /// <summary>Set that the operation was canceled.</summary>
        public void SetCanceled(CancellationToken token = default(CancellationToken))
        {
            SetException(token.IsCancellationRequested ? new OperationCanceledException(token) : new OperationCanceledException());
        }

        /// <summary>Set the failure for the operation.</summary>
        public void SetException(Exception exception)
        {
            Debug.Assert(exception != null);
            AssertResultConsistency(expectedCompleted: false);

            _error = ExceptionDispatchInfo.Capture(exception);
            NotifyAwaiter();
        }

        /// <summary>Alerts any awaiter that the operation has completed.</summary>
        private void NotifyAwaiter()
        {
            Action? c = _continuation ?? Interlocked.CompareExchange(ref _continuation, s_completionSentinel, null);
            if (c != null)
            {
                Debug.Assert(c != s_completionSentinel);

                if (RunContinuationsAsynchronously)
                {
                    Task.Run(c);
                }
                else
                {
                    c();
                }
            }
        }

        /// <summary>Register the continuation to invoke when the operation completes.</summary>
        public void OnCompleted(Action continuation)
        {
            Debug.Assert(continuation != null);

            Action? c = _continuation ?? Interlocked.CompareExchange(ref _continuation, continuation, null);
            if (c != null)
            {
                Debug.Assert(c == s_completionSentinel);
                Task.Run(continuation);
            }
        }

        /// <summary>Register the continuation to invoke when the operation completes.</summary>
        public void UnsafeOnCompleted(Action continuation) => OnCompleted(continuation);

#pragma warning disable CA1822
        [Conditional("DEBUG")]
        private void AssertResultConsistency(bool expectedCompleted)
        {
#if DEBUG
            if (expectedCompleted)
            {
                Debug.Assert(_resultSet ^ (_error != null));
            }
            else
            {
                Debug.Assert(!_resultSet && _error == null);
            }
#endif
        }
#pragma warning restore CA1822
    }
}
