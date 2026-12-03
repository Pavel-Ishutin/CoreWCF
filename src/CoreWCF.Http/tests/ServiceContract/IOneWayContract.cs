using System;
using CoreWCF;
using System.Threading.Tasks;

namespace ServiceContract
{
    [ServiceContract]
    public interface IOneWayContract
    {
        // Token: 0x06000864 RID: 2148
        [OperationContract(AsyncPattern = true, IsOneWay = true)]
        Task OneWay(string s);

        //[OperationContract(AsyncPattern = true, Name = "TestVoid", IsOneWay = true)]
        //IAsyncResult BeginTestVoid(string s, AsyncCallback callback, object state);

        ///// <summary>
        ///// 
        ///// </summary>
        ///// <param name="result"></param>
        ///// <returns></returns>
        //void EndTestVoid(IAsyncResult result);


        [OperationContract(AsyncPattern = false, IsOneWay = true)]
        void TestVoid(string s);


        [OperationContract(AsyncPattern = true)]
        Task<string> TestTaskString(string s);
    }
}
