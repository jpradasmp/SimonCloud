using System;
using System.Threading.Tasks;
using OCPPCore;

namespace OCPPSimonCore
{
    public interface IOCPPMessageManager
    {

        event EventHandler<OCPPCommandReceivedEventArgs> OnOCPPCommandReceived;
        Task<string> EncodeInternalResponse(IOCPPCommand OCPPObject);
        Task<string> EncodeExternalRequest(IOCPPCommand OCPPObject);
        string EncodeError(string TicketId, IOCPPCommand.OCPP_ERRORS Er, string Description);
        Task<bool> Decode(string Message);
    }
}