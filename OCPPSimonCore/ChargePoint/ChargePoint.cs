using System;
using OCPPCore;

namespace OCPPSimonCore
{
    /// <summary>
/// Manages OCPP Objects to complete reponses
/// </summary>
    public class ChargePoint
    {
        private readonly IOCPPMessageManager _receiver;

        private int _heartbeatInterval = 300;

        public ChargePoint(IOCPPMessageManager receiver, int heartbeatInterval)
        {
            _receiver = receiver;
            _heartbeatInterval = heartbeatInterval; 
            _receiver.OnOCPPCommandReceived += AnswerInternalOCPPCommand;
            _heartbeatInterval = heartbeatInterval;
        }

        private void AnswerInternalOCPPCommand(object sender, OCPPCommandReceivedEventArgs e)
        {
            switch (e.Command.Command)
            {
                case IOCPPCommand.COMMANDS.BOOT_NOTIFICATION:
                    {
                        // Manage Messages
                        CPBoot Boot = e.Command as CPBoot;
                        Boot.Response.CurrentTime = DateTime.Now;
                        Boot.Response.Interval = (ushort)_heartbeatInterval;
                        Boot.Response.Status = CPBoot.BootResponse.BOOT_STATUS.Accepted;
                        break;
                    }
                case IOCPPCommand.COMMANDS.STATUS_NOTIFICATION:
                    {
                        CPStatusNotification Status = e.Command as CPStatusNotification;
                        break;
                    }
                case IOCPPCommand.COMMANDS.HEARTBEAT:
                    {
                        CPHeartbeat Hb = e.Command as CPHeartbeat;
                        Hb.Response.CurrentTime = DateTime.Now;
                        break;
                    }
            }
            e.Command.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
        }
    }
}