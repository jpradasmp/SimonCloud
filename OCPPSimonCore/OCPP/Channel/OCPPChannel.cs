using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using OCPPCore;
using OCPPCore_v8.Commands.External;

namespace OCPPSimonCore
{


    public class OCPPChannel 
    {

        private readonly OCPPTransactionLogger _OCPPlogger;
        private readonly ILogger _log;


        #region Properties
        /// <summary>
    /// BoxId where channel owns
    /// </summary>
    /// <returns></returns>
        public string BoxId { get; set; }


        /// <summary>
    /// External pending commands transaction
    /// </summary>
        private readonly ConcurrentDictionary<string, IOCPPCommand> _ExternalPendingCommands = new ConcurrentDictionary<string, IOCPPCommand>();
        /// <summary>
    /// Internal pending commands transaction
    /// </summary>
        private readonly ConcurrentDictionary<string, IOCPPCommand> _InternalPendingCommands = new ConcurrentDictionary<string, IOCPPCommand>();

        #endregion

        #region Events

        /// <summary>
    /// Raised on new request message received
    /// </summary>
    /// <param name="Sender"></param>
    /// <param name="MessageType"></param>
    /// <param name="OCPPObject"></param>
        // Public Event OnRequestReceived(Sender As Object, BoxId As String, OCPPObject As IOCPPCommand)
        public Func<object, string, IOCPPCommand, Task> OnInternalRequestReceived = null;

        /// <summary>
    /// Raised on new response message received
    /// </summary>
    /// <param name="Sender"></param>
    /// <param name="MessageType"></param>
    /// <param name="OCPPObject"></param>
        // Public Event OnResponseReceived(Sender As Object, BoxId As String, OCPPObject As IOCPPCommand)
        public Func<object, string, IOCPPCommand, Task> OnInternalResponseReceived = null;

        /// <summary>
    /// Raised on new external request message received
    /// </summary>
    /// <param name="Sender"></param>
    /// <param name="MessageType"></param>
    /// <param name="OCPPObject"></param>
        // Public Event OnRequestReceived(Sender As Object, BoxId As String, OCPPObject As IOCPPCommand)
        public Func<object, string, IOCPPCommand, Task> OnExternalRequestReceived = null;

        /// <summary>
    /// Raised on new external response message received (from previous external command)
    /// </summary>
    /// <param name="Sender"></param>
    /// <param name="MessageType"></param>
    /// <param name="OCPPObject"></param>
        // Public Event OnResponseReceived(Sender As Object, BoxId As String, OCPPObject As IOCPPCommand)
        public Func<object, string, IOCPPCommand, Task> OnExternalResponseReceived = null;
        /// <summary>
    /// Raised on external error receives (as reponse to previous external command)
    /// </summary>
    /// <param name="Sender"></param>
    /// <param name="MessageType"></param>
    /// <param name="OCPPObject"></param>
        // Public Event OnSemanticErrorReceived(Sender As Object, OCPPMsgId As String, Type As IOCPPCommand.OCPP_ERRORS, Cause As String)
        public Func<object, string, IOCPPCommand.OCPP_ERRORS, string, Task> OnExternalErrorReceived;

        /// <summary>
    /// Raised on new error message received
    /// </summary>
    /// <param name="Sender"></param>
    /// <param name="MessageType"></param>
    /// <param name="OCPPObject"></param>
        // Public Event OnErrorReceived(Sender As Object, Type As IOCPPCommand.OCPP_ERRORS, Cause As String)
        public Func<object, IOCPPCommand.OCPP_ERRORS, string, Task> OnErrorReceived = null;

        /// <summary>
    /// Raised on internal request error (Mandatory fields are missing)
    /// </summary>
    /// <param name="Sender"></param>
    /// <param name="MessageType"></param>
    /// <param name="OCPPObject"></param>
        // Public Event OnSemanticErrorReceived(Sender As Object, OCPPMsgId As String, Type As IOCPPCommand.OCPP_ERRORS, Cause As String)
        public Func<object, string, IOCPPCommand.OCPP_ERRORS, string, Task> OnInternalRequestError;

        /// <summary>
    /// Raised on external response error (Mandatory fields are missing)
    /// </summary>
    /// <param name="Sender"></param>
    /// <param name="MessageType"></param>
    /// <param name="OCPPObject"></param>
        // Public Event OnSemanticErrorReceived(Sender As Object, OCPPMsgId As String, Type As IOCPPCommand.OCPP_ERRORS, Cause As String)
        public Func<object, string, IOCPPCommand.OCPP_ERRORS, string, Task> OnExternalResponseError;


        #endregion

        public OCPPChannel(string BoxId, ILogger log, OCPPTransactionLogger OCPPlogger)
        {
            _log = log;
            _OCPPlogger = OCPPlogger;
            this.BoxId = BoxId;
        }


        /// <summary>
    /// Decode a Request/Reponse from Charge Point
    /// </summary>
    /// <returns></returns>
        public async Task<bool> Decode(string Message)
        {
                    

            var WsMsg = DecodeWebSocketMessage(Message);

            if (WsMsg is null)
            {
               
                return false;
            }


            switch (WsMsg.ProtocolState)
            {
                case IOCPPCommand.OCPP_PROTOCOL_STATE.REQUEST:
                    {

                        return await DecodeRequest(WsMsg);
                    }

                case IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE:
                    {
                        // External Command Responses
                        return await DecodeResponse(WsMsg);
                    }

                case IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE_ERROR:
                    {
                        // External Command Error
                        if (OnExternalErrorReceived is not null)
                        {
                            await OnExternalErrorReceived(this, WsMsg.OCPPCommandId, (IOCPPCommand.OCPP_ERRORS)Enum.Parse(typeof(IOCPPCommand.OCPP_ERRORS), WsMsg.OCPPCommandText), WsMsg.Json);
                        }
                        return true;
                    }

                default:
                    {
                        // Ignore message 
                        return false;
                    }
            }

        }
        /// <summary>
    /// Encode Request (External Command)
    /// </summary>
    /// <param name="OCPPObject"></param>
    /// <returns></returns>
        public async Task<string> EncodeExternalRequest(IOCPPCommand OCPPObject)
        {
            string OCPPRequest = "";

            OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.REQUEST;
            switch (OCPPObject.Command)
            {
                case IOCPPCommand.COMMANDS.CANCEL_RESERVATION:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPCancelReservation)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.CHANGE_AVAILABILITY:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPChangeAvailability)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.CHANGE_CONFIG:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPChangeConfiguration)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.REMOTE_START:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPRemoteStart)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.REMOTE_STOP:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPRemoteStop)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.RESERVE_NOW:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPReserveNow)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.RESET:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPReset)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.TRIGGER_MESSAGE:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPTriggerMessage)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.UNLOCK:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPUnlock)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.SET_CHARGING_PROFILE:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPSetChargingProfile)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.CLEAR_CHARGING_PROFILE:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPClearChargingProfile)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.SEND_LOCAL_LIST:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPSendLocalList)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.GET_LOCAL_LIST_VERSION:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPGetLocalListVersion)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.GET_CONFIGURATION:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPGetConfiguration)OCPPObject).Request);
                        break;
                    }
                case IOCPPCommand.COMMANDS.UPDATE_FIRMWARE:
                    {
                        OCPPRequest = JsonConvert.SerializeObject(((CPUpdateFirmware)OCPPObject).Request);
                        break;
                    }
            }

            _log.LogInformation($"Encoding Request {OCPPObject.Command} to {BoxId}");

            string JSONOCPP = $"[{(int)IOCPPCommand.OCPP_PROTOCOL_STATE.REQUEST},\"{OCPPObject.OCPPObjectId}\",\"{OCPPCommand.EncodedCommands[(int)OCPPObject.Command]}\",{OCPPRequest}]";
            OCPPObject.ServerObjectId = await _OCPPlogger.CreateRequestAsync(BoxId, OCPPObject.Command, JSONOCPP);
            return JSONOCPP;

        }
        /// <summary>
    /// Encode Response
    /// </summary>
    /// <param name="OCPPObject"></param>
    /// <returns></returns>
        public async Task<string> EncodeInternalResponse(IOCPPCommand OCPPObject)
        {
            string OCPPResponse = "";

            _log.LogInformation($"Server send internal response to {OCPPObject.Command} - Id:{OCPPObject.OCPPObjectId}");

            OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
            switch (OCPPObject.Command)
            {
                case IOCPPCommand.COMMANDS.HEARTBEAT:
                    {
                        OCPPResponse = JsonConvert.SerializeObject(((CPHeartbeat)OCPPObject).Response);
                        break;
                    }
                case IOCPPCommand.COMMANDS.AUTHORIZE:
                    {
                        OCPPResponse = JsonConvert.SerializeObject(((CPAuthorize)OCPPObject).Response);
                        break;
                    }
                case IOCPPCommand.COMMANDS.START_TRANSACTION:
                    {
                        OCPPResponse = JsonConvert.SerializeObject(((CPStartTransaction)OCPPObject).Response);
                        break;
                    }
                case IOCPPCommand.COMMANDS.STOP_TRANSACTION:
                    {
                        OCPPResponse = JsonConvert.SerializeObject(((CPStopTransaction)OCPPObject).Response);
                        break;
                    }
                case IOCPPCommand.COMMANDS.BOOT_NOTIFICATION:
                    {
                        OCPPResponse = JsonConvert.SerializeObject(((CPBoot)OCPPObject).Response);
                        break;
                    }
                case IOCPPCommand.COMMANDS.DIAGNOSTIC_STATUS:
                    {
                        OCPPResponse = JsonConvert.SerializeObject(((CPDiagnosticsStatusNotification)OCPPObject).Response);
                        break;
                    }
                case IOCPPCommand.COMMANDS.FIRMWARE_STATUS:
                    {
                        OCPPResponse = JsonConvert.SerializeObject(((CPFirmwareStatusNotification)OCPPObject).Response);
                        break;
                    }
                case IOCPPCommand.COMMANDS.METER_VALUES:
                    {
                        OCPPResponse = JsonConvert.SerializeObject(((CPMeterValues)OCPPObject).Response);
                        break;
                    }
                case IOCPPCommand.COMMANDS.STATUS_NOTIFICATION:
                    {
                        OCPPResponse = JsonConvert.SerializeObject(((CPStatusNotification)OCPPObject).Response);
                        break;
                    }

            }

            _log.LogInformation($"Encoding Response {OCPPObject.Command} to {BoxId}");

            string JSONOCPP = $"[{(int)IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE},\"{OCPPObject.OCPPObjectId}\",{OCPPResponse}]";

            await _OCPPlogger.UpdateResponseAsync(BoxId, OCPPObject.ServerObjectId, JSONOCPP);

            _InternalPendingCommands.TryRemove(OCPPObject.OCPPObjectId, out OCPPObject);
          
            return JSONOCPP;

        }
        /// <summary>
    /// Error on decoding. Answer applies on request decoding
    /// </summary>
    /// <param name="OCPPCommandId"></param>
    /// <param name="Er"></param>
    /// <param name="Description"></param>
    /// <returns></returns>
        public string EncodeError(string OCPPCommandId, IOCPPCommand.OCPP_ERRORS Er, string Description)
        {
            string JSONOCPP = $"[{(int)IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE_ERROR},\"{OCPPCommandId}\",\"{Er}\",\"{Description}\",\"{{}}\"]";
            return JSONOCPP;
        }

        /// <summary>
    /// Decode a Request/Reponse from Charge Point
    /// </summary>
    /// <returns></returns>
        public async Task DecodeFromMQTT(IOCPPCommand OCPPObject)
        {

            switch (OCPPObject.ProtocolState)
            {
                case IOCPPCommand.OCPP_PROTOCOL_STATE.REQUEST:
                    {
                        // Request External Commands
                        if (OnExternalRequestReceived is not null)
                        {
                            _ExternalPendingCommands.TryAdd(OCPPObject.OCPPObjectId, OCPPObject);
                            //_log.LogInformation($"AÑADE EXTERNAL {OCPPObject.Command}");
                            await OnExternalRequestReceived(this, BoxId, OCPPObject);
                        }

                        break;
                    }
                case IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE:
                    {                       
                        if (OnInternalResponseReceived is not null)
                        {
                            await OnInternalResponseReceived(this, BoxId, OCPPObject);
                        }

                        break;
                    }
                case IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE_ERROR:
                    {
                        break;
                    }

            }

        }

        private OCPPWebsocketMessage DecodeWebSocketMessage(string Message)
        {
            try
            {
                var Wsmsg = new OCPPWebsocketMessage();
                Wsmsg.Message = Message;

                string Data = Message.Substring(1, Message.Length - 2);
                Wsmsg.Json = Data.Substring(Data.IndexOf("{"));
                string[] Fields = Data.Split(new char[] { ',' });

                // Try to convert to protocol state
                
                if (!Enum.TryParse(typeof(IOCPPCommand.OCPP_PROTOCOL_STATE), Fields[0],out var Prot))
                {
                    Prot = IOCPPCommand.OCPP_PROTOCOL_STATE.IDLE;
                }
                Wsmsg.ProtocolState = (IOCPPCommand.OCPP_PROTOCOL_STATE)Prot;


                Wsmsg.OCPPCommandId = Fields[1].Replace("\"", "");

                switch (Wsmsg.ProtocolState)
                {
                    case IOCPPCommand.OCPP_PROTOCOL_STATE.REQUEST:
                        Wsmsg.OCPPCommandText = Fields[2].Replace("\"", "");

                        // Try to get a valid command
                        try
                        {
                            Wsmsg.OCPPCommand = OCPPCommand.TextToOCPPCmd[Wsmsg.OCPPCommandText];
                        }
                        catch (Exception)
                        {
                            Wsmsg.OCPPCommand = IOCPPCommand.COMMANDS.NONE;
                        }
                        break;
                    case IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE_ERROR:
                        if (!Enum.TryParse(typeof(IOCPPCommand.OCPP_ERRORS), Fields[2], out var Er)) 
                        {
                            Er = IOCPPCommand.OCPP_ERRORS.GenericError;
                        }
                        Wsmsg.OCPPErrorCode = (IOCPPCommand.OCPP_ERRORS)Er;
                        Wsmsg.OCPPErrorDescription = Fields[3].Replace("\"", "");
                        break;
                }

                return Wsmsg;
            }

            catch (Exception ex)
            {
                // Message can't be decoded. Register to log and ignore it.
                _log.LogError(ex, $"BoxId {BoxId}: Bad message received on decode {Message}. Cause: {ex.Message}");
                return null;
            }
        }

        /// <summary>
    /// Decode Request
    /// </summary>
    /// <param name="WsMsg"></param>
    /// <returns></returns>
        private async Task<bool> DecodeRequest(OCPPWebsocketMessage WsMsg)
        {
           
            try
            {

                switch (WsMsg.OCPPCommand)
                {

                    case IOCPPCommand.COMMANDS.AUTHORIZE:
                        {
                            CPAuthorize.AuthorizeRequest RequestObject = (CPAuthorize.AuthorizeRequest)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPAuthorize.AuthorizeRequest));
                            var OCPPObject = new CPAuthorize();
                            OCPPObject.OCPPObjectId = WsMsg.OCPPCommandId;
                            OCPPObject.Request = RequestObject;
                            await NotifyRequestReceived(OCPPObject, WsMsg.Message);
                            break;
                        }

                    case IOCPPCommand.COMMANDS.BOOT_NOTIFICATION:
                        {
                            CPBoot.BootRequest RequestObject = (CPBoot.BootRequest)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPBoot.BootRequest));
                            var OCPPObject = new CPBoot();
                            OCPPObject.OCPPObjectId = WsMsg.OCPPCommandId;
                            OCPPObject.Request = RequestObject;
                            await NotifyRequestReceived(OCPPObject, WsMsg.Message);
                            break;
                        }

                    case IOCPPCommand.COMMANDS.HEARTBEAT:
                        {
                            CPHeartbeat.HeartbeatRequest RequestObject = (CPHeartbeat.HeartbeatRequest)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPHeartbeat.HeartbeatRequest));
                            var OCPPObject = new CPHeartbeat();
                            OCPPObject.OCPPObjectId = WsMsg.OCPPCommandId;
                            OCPPObject.Request = RequestObject;
                            await NotifyRequestReceived(OCPPObject, WsMsg.Message);
                            break;
                        }

                    case IOCPPCommand.COMMANDS.START_TRANSACTION:
                        {
                            CPStartTransaction.StartTransactionRequest RequestObject = (CPStartTransaction.StartTransactionRequest)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPStartTransaction.StartTransactionRequest));
                            var OCPPObject = new CPStartTransaction();
                            OCPPObject.OCPPObjectId = WsMsg.OCPPCommandId;
                            OCPPObject.Request = RequestObject;
                            await NotifyRequestReceived(OCPPObject, WsMsg.Message);
                            break;
                        }

                    case IOCPPCommand.COMMANDS.STOP_TRANSACTION:
                        {
                            CPStopTransaction.StopTransactionRequest RequestObject = (CPStopTransaction.StopTransactionRequest)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPStopTransaction.StopTransactionRequest));
                            var OCPPObject = new CPStopTransaction();
                            OCPPObject.OCPPObjectId = WsMsg.OCPPCommandId;
                            OCPPObject.Request = RequestObject;
                            await NotifyRequestReceived(OCPPObject, WsMsg.Message);
                            break;
                        }

                    case IOCPPCommand.COMMANDS.STATUS_NOTIFICATION:
                        {
                            CPStatusNotification.StatusNotificationRequest RequestObject = (CPStatusNotification.StatusNotificationRequest)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPStatusNotification.StatusNotificationRequest));
                            var OCPPObject = new CPStatusNotification();
                            OCPPObject.OCPPObjectId = WsMsg.OCPPCommandId;
                            OCPPObject.Request = RequestObject;
                            await NotifyRequestReceived(OCPPObject, WsMsg.Message);
                            break;
                        }

                    case IOCPPCommand.COMMANDS.METER_VALUES:
                        {
                            WsMsg.Json = ToolTypes.Untranslate(WsMsg.Json);
                            CPMeterValues.MeterValuesRequest RequestObject = (CPMeterValues.MeterValuesRequest)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPMeterValues.MeterValuesRequest));
                            var OCPPObject = new CPMeterValues();
                            OCPPObject.OCPPObjectId = WsMsg.OCPPCommandId;
                            OCPPObject.Request = RequestObject;
                            await NotifyRequestReceived(OCPPObject, WsMsg.Message);
                            break;
                        }

                    case IOCPPCommand.COMMANDS.FIRMWARE_STATUS:
                        {
                            CPFirmwareStatusNotification.FirmwareStatusNotificationRequest RequestObject = (CPFirmwareStatusNotification.FirmwareStatusNotificationRequest)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPFirmwareStatusNotification.FirmwareStatusNotificationRequest));
                            var OCPPObject = new CPFirmwareStatusNotification();
                            OCPPObject.OCPPObjectId = WsMsg.OCPPCommandId;
                            OCPPObject.Request = RequestObject;
                            await NotifyRequestReceived(OCPPObject, WsMsg.Message);
                            break;
                        }

                    case IOCPPCommand.COMMANDS.DIAGNOSTIC_STATUS:
                        {
                            CPDiagnosticsStatusNotification.DiagnosticsStatusNotificationRequest RequestObject = (CPDiagnosticsStatusNotification.DiagnosticsStatusNotificationRequest)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPDiagnosticsStatusNotification.DiagnosticsStatusNotificationRequest));
                            var OCPPObject = new CPDiagnosticsStatusNotification();
                            OCPPObject.OCPPObjectId = WsMsg.OCPPCommandId;
                            OCPPObject.Request = RequestObject;
                            await NotifyRequestReceived(OCPPObject, WsMsg.Message);
                            break;
                        }

                    default:
                        {
                            if (OnInternalRequestError is not null)
                            {
                                await OnInternalRequestError(this, WsMsg.OCPPCommandId, IOCPPCommand.OCPP_ERRORS.NotImplemented, WsMsg.Message);
                            }
                            return false;                          
                        }
                }
            }
            catch (Exception)
            {                
                if (OnInternalRequestError is not null)
                {
                    await OnInternalRequestError(this, WsMsg.OCPPCommandId, IOCPPCommand.OCPP_ERRORS.FormationViolation, WsMsg.Message);
                }
                return false;
            }

            return true;
        }

        /// <summary>
    /// Decode Request
    /// </summary>
    /// <param name="WsMsg"></param>
    /// <returns></returns>
        private async Task<bool> DecodeResponse(OCPPWebsocketMessage WsMsg)
        {

            var OCPPObject = _ExternalPendingCommands[WsMsg.OCPPCommandId];

            if (OCPPObject is not null)
            {
                try
                {

                    switch (OCPPObject.Command)
                    {
                       

                        case IOCPPCommand.COMMANDS.CHANGE_AVAILABILITY:
                            {
                                CPChangeAvailability.ChangeAvailabilityResponse ResponseObject = (CPChangeAvailability.ChangeAvailabilityResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPChangeAvailability.ChangeAvailabilityResponse));
                                ((CPChangeAvailability)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.CHANGE_CONFIG:
                            {
                                CPChangeConfiguration.ChangeConfigurationResponse ResponseObject = (CPChangeConfiguration.ChangeConfigurationResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPChangeConfiguration.ChangeConfigurationResponse));
                                ((CPChangeConfiguration)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.REMOTE_START:
                            {
                                CPRemoteStart.RemoteStartResponse ResponseObject = (CPRemoteStart.RemoteStartResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPRemoteStart.RemoteStartResponse));
                                ((CPRemoteStart)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.REMOTE_STOP:
                            {
                                CPRemoteStop.RemoteStopResponse ResponseObject = (CPRemoteStop.RemoteStopResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPRemoteStop.RemoteStopResponse));
                                ((CPRemoteStop)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.RESET:
                            {
                                CPReset.ResetResponse ResponseObject = (CPReset.ResetResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPReset.ResetResponse));
                                ((CPReset)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.UNLOCK:
                            {
                                CPUnlock.UnlockResponse ResponseObject = (CPUnlock.UnlockResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPUnlock.UnlockResponse));
                                ((CPUnlock)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.TRIGGER_MESSAGE:
                            {
                                CPTriggerMessage.TriggerMessageResponse ResponseObject = (CPTriggerMessage.TriggerMessageResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPTriggerMessage.TriggerMessageResponse));
                                ((CPTriggerMessage)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.RESERVE_NOW:
                            {
                                CPReserveNow.ReserveNowResponse ResponseObject = (CPReserveNow.ReserveNowResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPReserveNow.ReserveNowResponse));
                                ((CPReserveNow)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.GET_CONFIGURATION:
                            {
                                CPGetConfiguration.GetConfigurationResponse ResponseObject = (CPGetConfiguration.GetConfigurationResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPGetConfiguration.GetConfigurationResponse));
                                ((CPGetConfiguration)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.CANCEL_RESERVATION:
                            {
                                CPCancelReservation.CancelReservationResponse ResponseObject = (CPCancelReservation.CancelReservationResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPCancelReservation.CancelReservationResponse));
                                ((CPCancelReservation)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.SET_CHARGING_PROFILE:
                            {
                                CPSetChargingProfile.SetChargingProfileResponse ResponseObject = (CPSetChargingProfile.SetChargingProfileResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPSetChargingProfile.SetChargingProfileResponse));
                                ((CPSetChargingProfile)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.CLEAR_CHARGING_PROFILE:
                            {
                                CPClearChargingProfile.ClearChargingProfileResponse ResponseObject = (CPClearChargingProfile.ClearChargingProfileResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPClearChargingProfile.ClearChargingProfileResponse));
                                ((CPClearChargingProfile)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.SEND_LOCAL_LIST:
                            {
                                CPSendLocalList.SendLocalListResponse ResponseObject = (CPSendLocalList.SendLocalListResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPSendLocalList.SendLocalListResponse));
                                ((CPSendLocalList)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.GET_LOCAL_LIST_VERSION:
                            {
                                CPGetLocalListVersion.GetLocalListVersionResponse ResponseObject = (CPGetLocalListVersion.GetLocalListVersionResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPGetLocalListVersion.GetLocalListVersionResponse));
                                ((CPGetLocalListVersion)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                        case IOCPPCommand.COMMANDS.UPDATE_FIRMWARE:
                            {
                                CPUpdateFirmware.UpdateFirmwareResponse ResponseObject = (CPUpdateFirmware.UpdateFirmwareResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPUpdateFirmware.UpdateFirmwareResponse));
                                ((CPUpdateFirmware)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }
                        case IOCPPCommand.COMMANDS.CLEAR_CACHE:
                            {
                                CPClearCache.ClearCacheResponse ResponseObject = (CPClearCache.ClearCacheResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPClearCache.ClearCacheResponse));
                                ((CPClearCache)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }
                        case IOCPPCommand.COMMANDS.DATA_TRANSFER:
                            {
                                CPDataTransfer.DataTransferResponse ResponseObject = (CPDataTransfer.DataTransferResponse)JsonConvert.DeserializeObject(WsMsg.Json, typeof(CPDataTransfer.DataTransferResponse));
                                ((CPDataTransfer)OCPPObject).Response = ResponseObject;
                                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.RESPONSE;
                                await NotifyResponseReceived(OCPPObject, WsMsg.Message);
                                break;
                            }

                    }
                    return true;
                }
                catch (Exception)
                {
                    return false;
                }
                finally
                {
                    // Clear processed command
                    _ExternalPendingCommands.TryRemove(OCPPObject.OCPPObjectId, out OCPPObject);
                  
                }
            }
            else
            {
                return false;
            }
        }
        /// <summary>
    /// Return true if OCPPCommand is an internal command
    /// </summary>
    /// <param name="OCPPObject"></param>
    /// <returns></returns>
        public bool IsInternalCommand(IOCPPCommand OCPPObject)
        {
            switch (OCPPObject.Command)
            {
                case IOCPPCommand.COMMANDS.AUTHORIZE:
                case IOCPPCommand.COMMANDS.BOOT_NOTIFICATION:
                case IOCPPCommand.COMMANDS.HEARTBEAT:
                case IOCPPCommand.COMMANDS.START_TRANSACTION:
                case IOCPPCommand.COMMANDS.STOP_TRANSACTION:
                case IOCPPCommand.COMMANDS.STATUS_NOTIFICATION:
                case IOCPPCommand.COMMANDS.METER_VALUES:
                case IOCPPCommand.COMMANDS.FIRMWARE_STATUS:
                case IOCPPCommand.COMMANDS.DIAGNOSTIC_STATUS:
                    {
                        return true;
                    }

                default:
                    {
                        return false;
                    }
            }
        }

        /// <summary>
    /// Notifies internal command Request received or bad format
    /// </summary>
    /// <param name="OCPPObject"></param>
        private async Task NotifyRequestReceived(IOCPPCommand OCPPObject, string Request)
        {

            _log.LogInformation($"{BoxId}->{OCPPObject.Command} - Id:{OCPPObject.OCPPObjectId}");

            OCPPObject.ServerObjectId = await _OCPPlogger.CreateRequestAsync(BoxId, OCPPObject.Command, Request);

            if (OCPPObject.IsRequestValid())
            {
                OCPPObject.ProtocolState = IOCPPCommand.OCPP_PROTOCOL_STATE.REQUEST;

                _InternalPendingCommands.TryAdd(OCPPObject.OCPPObjectId, OCPPObject);
               
                if (OnInternalRequestReceived is not null)
                {
                    await OnInternalRequestReceived(this, BoxId, OCPPObject);
                }
            }
            else if (OnInternalRequestError is not null)
            {
                await OnInternalRequestError(this, OCPPObject.OCPPObjectId, IOCPPCommand.OCPP_ERRORS.FormationViolation, OCPPObject.RequestError);
                // Register Error
                await _OCPPlogger.UpdateResponseAsync(BoxId, OCPPObject.ServerObjectId, EncodeError(OCPPObject.OCPPObjectId, IOCPPCommand.OCPP_ERRORS.FormationViolation, OCPPObject.RequestError));

            }

        }

        /// <summary>
    /// Notifies Response to external command received
    /// </summary>
    /// <param name="OCPPObject"></param>
        private async Task NotifyResponseReceived(IOCPPCommand OCPPObject, string Response)
        {
            if (OCPPObject.IsResponseValid())
            {
                if (OnExternalResponseReceived is not null)
                {
                    await OnExternalResponseReceived(this, BoxId, OCPPObject);
                }
            }
            else if (OnExternalResponseError is not null)
            {
                await OnExternalResponseError(this, OCPPObject.OCPPObjectId, IOCPPCommand.OCPP_ERRORS.FormationViolation, OCPPObject.RequestError);
            }
            // Register Response
            await _OCPPlogger.UpdateResponseAsync(BoxId, OCPPObject.ServerObjectId, Response);

        }

    }
}