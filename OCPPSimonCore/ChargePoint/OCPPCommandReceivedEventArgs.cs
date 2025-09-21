using System;
using OCPPCore;

namespace OCPPSimonCore
{
    public class OCPPCommandReceivedEventArgs : EventArgs
    {

        public Guid ClientId { get; private set; }
        public IOCPPCommand Command { get; private set; }

        public OCPPCommandReceivedEventArgs(Guid clientId, IOCPPCommand command)
        {
            ClientId = clientId;
            Command = command;
        }
    }
}