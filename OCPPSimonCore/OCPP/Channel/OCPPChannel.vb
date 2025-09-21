Imports System.Buffers
Imports System.Net.WebSockets
Imports System.Threading
Imports Newtonsoft.Json
Imports Microsoft.Extensions.Logging
Imports System.Collections.Concurrent


Public Class OCPPChannel
    Inherits OCPPClientBase

    Private ReadOnly _OCPPlogger As OCPPTransactionLogger
    Private ReadOnly _log As ILogger


#Region "Properties"
    ''' <summary>
    ''' BoxId where channel owns
    ''' </summary>
    ''' <returns></returns>
    Public Property BoxId As String


    ''' <summary>
    ''' External pending commands transaction
    ''' </summary>
    Private ReadOnly _ExternalPendingCommands As New ConcurrentDictionary(Of String, IOCPPCommand)
    ''' <summary>
    ''' Internal pending commands transaction
    ''' </summary>
    Private ReadOnly _InternalPendingCommands As New ConcurrentDictionary(Of String, IOCPPCommand)

#End Region

#Region "Events"

    ''' <summary>
    ''' Raised on new request message received
    ''' </summary>
    ''' <param name="Sender"></param>
    ''' <param name="MessageType"></param>
    ''' <param name="OCPPObject"></param>
    'Public Event OnRequestReceived(Sender As Object, BoxId As String, OCPPObject As IOCPPCommand)
    Public OnInternalRequestReceived As Func(Of Object, String, IOCPPCommand, Task) = Nothing

    ''' <summary>
    ''' Raised on new response message received
    ''' </summary>
    ''' <param name="Sender"></param>
    ''' <param name="MessageType"></param>
    ''' <param name="OCPPObject"></param>
    'Public Event OnResponseReceived(Sender As Object, BoxId As String, OCPPObject As IOCPPCommand)
    Public OnInternalResponseReceived As Func(Of Object, String, IOCPPCommand, Task) = Nothing

    ''' <summary>
    ''' Raised on new external request message received
    ''' </summary>
    ''' <param name="Sender"></param>
    ''' <param name="MessageType"></param>
    ''' <param name="OCPPObject"></param>
    'Public Event OnRequestReceived(Sender As Object, BoxId As String, OCPPObject As IOCPPCommand)
    Public OnExternalRequestReceived As Func(Of Object, String, IOCPPCommand, Task) = Nothing

    ''' <summary>
    ''' Raised on new external response message received (from previous external command)
    ''' </summary>
    ''' <param name="Sender"></param>
    ''' <param name="MessageType"></param>
    ''' <param name="OCPPObject"></param>
    'Public Event OnResponseReceived(Sender As Object, BoxId As String, OCPPObject As IOCPPCommand)
    Public OnExternalResponseReceived As Func(Of Object, String, IOCPPCommand, Task) = Nothing
    ''' <summary>
    ''' Raised on external error receives (as reponse to previous external command)
    ''' </summary>
    ''' <param name="Sender"></param>
    ''' <param name="MessageType"></param>
    ''' <param name="OCPPObject"></param>
    ' Public Event OnSemanticErrorReceived(Sender As Object, OCPPMsgId As String, Type As IOCPPCommand.OCPP_ERRORS, Cause As String)
    Public OnExternalErrorReceived As Func(Of Object, String, IOCPPCommand.OCPP_ERRORS, String, Task)

    ''' <summary>
    ''' Raised on new error message received
    ''' </summary>
    ''' <param name="Sender"></param>
    ''' <param name="MessageType"></param>
    ''' <param name="OCPPObject"></param>
    'Public Event OnErrorReceived(Sender As Object, Type As IOCPPCommand.OCPP_ERRORS, Cause As String)
    Public OnErrorReceived As Func(Of Object, IOCPPCommand.OCPP_ERRORS, String, Task) = Nothing

    ''' <summary>
    ''' Raised on internal request error (Mandatory fields are missing)
    ''' </summary>
    ''' <param name="Sender"></param>
    ''' <param name="MessageType"></param>
    ''' <param name="OCPPObject"></param>
   ' Public Event OnSemanticErrorReceived(Sender As Object, OCPPMsgId As String, Type As IOCPPCommand.OCPP_ERRORS, Cause As String)
    Public OnInternalRequestError As Func(Of Object, String, IOCPPCommand.OCPP_ERRORS, String, Task)

    ''' <summary>
    ''' Raised on external response error (Mandatory fields are missing)
    ''' </summary>
    ''' <param name="Sender"></param>
    ''' <param name="MessageType"></param>
    ''' <param name="OCPPObject"></param>
   ' Public Event OnSemanticErrorReceived(Sender As Object, OCPPMsgId As String, Type As IOCPPCommand.OCPP_ERRORS, Cause As String)
    Public OnExternalResponseError As Func(Of Object, String, IOCPPCommand.OCPP_ERRORS, String, Task)


#End Region

    Sub New(BoxId As String, log As ILogger, OCPPlogger As OCPPTransactionLogger)
        _log = log
        _OCPPlogger = OCPPlogger
        Me.BoxId = BoxId
    End Sub


    ''' <summary>
    ''' Decode a Request/Reponse from Charge Point
    ''' </summary>
    ''' <returns></returns>
    Public Async Function Decode(Message As String) As Task(Of Boolean)

        Dim Exception As Boolean = False


        Dim WsMsg = DecodeWebSocketMessage(Message)

        If WsMsg Is Nothing Then
            'Message can't be decoded. Register to log and ignore it.
            _log.LogError($"BoxId {BoxId}: Bad message received on decode {Message}")
            Return False
        End If


        Select Case WsMsg.ProtocolState
            Case OCPP_PROTOCOL_STATE.REQUEST

                Return Await DecodeRequest(WsMsg)

            Case OCPP_PROTOCOL_STATE.RESPONSE
                'External Command Responses
                Return Await DecodeResponse(WsMsg)

            Case OCPP_PROTOCOL_STATE.RESPONSE_ERROR
                'External Command Error
                If OnExternalErrorReceived IsNot Nothing Then
                    Await OnExternalErrorReceived(Me, WsMsg.OCPPCommandId, [Enum].Parse(GetType(IOCPPCommand.OCPP_ERRORS), WsMsg.OCPPCommandText), WsMsg.Json)
                End If
                Return True

            Case Else
                'Ignore message 
                Return False
        End Select

    End Function
    ''' <summary>
    ''' Encode Request (External Command)
    ''' </summary>
    ''' <param name="OCPPObject"></param>
    ''' <returns></returns>
    Public Async Function EncodeExternalRequest(OCPPObject As IOCPPCommand) As Task(Of String)
        Dim OCPPRequest As String = ""

        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.REQUEST
        Select Case OCPPObject.OCPPCommand
            Case IOCPPCommand.COMMANDS.CANCEL_RESERVATION
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPCancelReservation).Request)
            Case IOCPPCommand.COMMANDS.CHANGE_AVAILABILITY
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPChangeAvailability).Request)
            Case IOCPPCommand.COMMANDS.CHANGE_CONFIG
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPChangeConfiguration).Request)
            Case IOCPPCommand.COMMANDS.REMOTE_START
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPRemoteStart).Request)
            Case IOCPPCommand.COMMANDS.REMOTE_STOP
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPRemoteStop).Request)
            Case IOCPPCommand.COMMANDS.RESERVE_NOW
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPReserveNow).Request)
            Case IOCPPCommand.COMMANDS.RESET
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPReset).Request)
            Case IOCPPCommand.COMMANDS.TRIGGER_MESSAGE
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPTriggerMessage).Request)
            Case IOCPPCommand.COMMANDS.UNLOCK
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPUnlock).Request)
            Case IOCPPCommand.COMMANDS.SET_CHARGING_PROFILE
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPSetChargingProfile).Request)
            Case IOCPPCommand.COMMANDS.CLEAR_CHARGING_PROFILE
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPClearChargingProfile).Request)
            Case IOCPPCommand.COMMANDS.SEND_LOCAL_LIST
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPSendLocalList).Request)
            Case IOCPPCommand.COMMANDS.GET_LOCAL_LIST_VERSION
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPGetLocalListVersion).Request)
            Case IOCPPCommand.COMMANDS.GET_CONFIGURATION
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPGetConfiguration).Request)
            Case IOCPPCommand.COMMANDS.UPDATE_FIRMWARE
                OCPPRequest = JsonConvert.SerializeObject(CType(OCPPObject, CPUpdateFirmware).Request)
        End Select

        _log.LogInformation($"Encoding Request {OCPPObject.OCPPCommand} to {BoxId}")

        Dim JSONOCPP As String = $"[{CInt(OCPP_PROTOCOL_STATE.REQUEST)},""{OCPPObject.OCPPCommandId}"",""{EncodedCommands(OCPPObject.OCPPCommand)}"",{OCPPRequest}]"
        OCPPObject.ServerObjectId = Await _OCPPlogger.CreateRequestAsync(BoxId, OCPPObject.OCPPCommand, JSONOCPP)
        Return JSONOCPP

    End Function
    ''' <summary>
    ''' Encode Response
    ''' </summary>
    ''' <param name="OCPPObject"></param>
    ''' <returns></returns>
    Public Async Function EncodeInternalResponse(OCPPObject As IOCPPCommand) As Task(Of String)
        Dim OCPPResponse As String = ""

        _log.LogInformation($"Send internal response {OCPPObject.OCPPCommand} - {OCPPObject.OCPPCommandId}")

        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
        Select Case OCPPObject.OCPPCommand
            Case IOCPPCommand.COMMANDS.AUTHORIZE
                OCPPResponse = JsonConvert.SerializeObject(CType(OCPPObject, CPAuthorize).Response)
            Case IOCPPCommand.COMMANDS.BOOT_NOTIFICATION
                OCPPResponse = JsonConvert.SerializeObject(CType(OCPPObject, CPBoot).Response)
            Case IOCPPCommand.COMMANDS.HEARTBEAT
                OCPPResponse = JsonConvert.SerializeObject(CType(OCPPObject, CPHeartbeat).Response)
            Case IOCPPCommand.COMMANDS.START_TRANSACTION
                OCPPResponse = JsonConvert.SerializeObject(CType(OCPPObject, CPStartTransaction).Response)
            Case IOCPPCommand.COMMANDS.STOP_TRANSACTION
                OCPPResponse = JsonConvert.SerializeObject(CType(OCPPObject, CPStopTransaction).Response)
            Case IOCPPCommand.COMMANDS.STATUS_NOTIFICATION
                OCPPResponse = JsonConvert.SerializeObject(CType(OCPPObject, CPStatusNotification).Response)
            Case IOCPPCommand.COMMANDS.METER_VALUES
                OCPPResponse = JsonConvert.SerializeObject(CType(OCPPObject, CPMeterValues).Response)
            Case IOCPPCommand.COMMANDS.FIRMWARE_STATUS
                OCPPResponse = JsonConvert.SerializeObject(CType(OCPPObject, CPFirmwareStatusNotification).Response)
            Case IOCPPCommand.COMMANDS.DIAGNOSTIC_STATUS
                OCPPResponse = JsonConvert.SerializeObject(CType(OCPPObject, CPDiagnosticsStatusNotification).Response)

        End Select

        _log.LogInformation($"Encoding Response {OCPPObject.OCPPCommand} to {BoxId}")

        Dim JSONOCPP As String = $"[{CInt(OCPP_PROTOCOL_STATE.RESPONSE)},""{OCPPObject.OCPPCommandId}"",{OCPPResponse}]"

        Await _OCPPlogger.UpdateResponseAsync(BoxId, OCPPObject.ServerObjectId, JSONOCPP)

        _InternalPendingCommands.TryRemove(OCPPObject.OCPPCommandId, OCPPObject)
        _log.LogInformation($"BORRA INTERNAL {OCPPObject.OCPPCommand}")

        Return JSONOCPP

    End Function
    ''' <summary>
    ''' Error on decoding. Answer applies on request decoding
    ''' </summary>
    ''' <param name="OCPPCommandId"></param>
    ''' <param name="Er"></param>
    ''' <param name="Description"></param>
    ''' <returns></returns>
    Public Function EncodeError(OCPPCommandId As String, Er As IOCPPCommand.OCPP_ERRORS, Description As String) As String
        Dim JSONOCPP As String = $"[{CInt(OCPP_PROTOCOL_STATE.RESPONSE_ERROR)},""{OCPPCommandId}"",""{Er}"",""{Description}"",""{{}}""]"
        Return JSONOCPP
    End Function

    ''' <summary>
    ''' Decode a Request/Reponse from Charge Point
    ''' </summary>
    ''' <returns></returns>
    Public Async Function DecodeFromMQTT(OCPPObject As IOCPPCommand) As Task

        Select Case OCPPObject.ProtocolState
            Case OCPP_PROTOCOL_STATE.REQUEST
                'Request External Commands
                If OnExternalRequestReceived IsNot Nothing Then
                    _ExternalPendingCommands.TryAdd(OCPPObject.OCPPCommandId, OCPPObject)
                    _log.LogInformation($"AÑADE EXTERNAL {OCPPObject.OCPPCommand}")
                    Await OnExternalRequestReceived(Me, BoxId, OCPPObject)
                End If
            Case OCPP_PROTOCOL_STATE.RESPONSE
                'Response to Internal Command
                If OCPPObject.OCPPCommand = IOCPPCommand.COMMANDS.TRIGGER_MESSAGE Then
                    Return
                End If
                If OnInternalResponseReceived IsNot Nothing Then
                    Await OnInternalResponseReceived(Me, BoxId, OCPPObject)
                End If
            Case OCPP_PROTOCOL_STATE.RESPONSE_ERROR

        End Select

    End Function

    Private Function DecodeWebSocketMessage(Message As String) As OCPPWebsocketMessage
        Try
            Dim Wsmsg As New OCPPWebsocketMessage
            Wsmsg.Message = Message

            Dim Data = Message.Substring(1, Message.Length - 2)
            Wsmsg.Json = Data.Substring(Data.IndexOf("{"))
            Dim Fields() As String = Data.Split(New Char() {","c})

            'Try to convert to protocol state
            Dim Prot As OCPP_PROTOCOL_STATE
            If Not [Enum].TryParse(GetType(OCPP_PROTOCOL_STATE), Fields(0), Prot) Then
                Prot = OCPP_PROTOCOL_STATE.IDLE
            End If
            Wsmsg.ProtocolState = Prot


            Wsmsg.OCPPCommandId = Fields(1).Replace(Chr(34), "")

            If Wsmsg.ProtocolState = OCPP_PROTOCOL_STATE.REQUEST Then
                Wsmsg.OCPPCommandText = Fields(2).Replace(Chr(34), "")

                'Try to get a valid command
                Try
                    Wsmsg.OCPPCommand = TextToOCPPCmd(Wsmsg.OCPPCommandText)
                Catch ex As Exception
                    Wsmsg.OCPPCommand = IOCPPCommand.COMMANDS.NONE
                End Try

            End If

            Return Wsmsg

        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    ''' <summary>
    ''' Decode Request
    ''' </summary>
    ''' <param name="WsMsg"></param>
    ''' <returns></returns>
    Private Async Function DecodeRequest(WsMsg As OCPPWebsocketMessage) As Task(Of Boolean)
        Dim Exception As Boolean = False

        Try

            Select Case WsMsg.OCPPCommand

                Case IOCPPCommand.COMMANDS.AUTHORIZE
                    Dim RequestObject As CPAuthorize.AuthorizeRequest = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPAuthorize.AuthorizeRequest))
                    Dim OCPPObject As CPAuthorize = New CPAuthorize()
                    OCPPObject.OCPPCommandId = WsMsg.OCPPCommandId
                    OCPPObject.Request = RequestObject
                    Await NotifyRequestReceived(OCPPObject, WsMsg.Message)

                Case IOCPPCommand.COMMANDS.BOOT_NOTIFICATION
                    Dim RequestObject As CPBoot.BootRequest = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPBoot.BootRequest))
                    Dim OCPPObject As CPBoot = New CPBoot()
                    OCPPObject.OCPPCommandId = WsMsg.OCPPCommandId
                    OCPPObject.Request = RequestObject
                    Await NotifyRequestReceived(OCPPObject, WsMsg.Message)

                Case IOCPPCommand.COMMANDS.HEARTBEAT
                    Dim RequestObject As CPHeartbeat.HeartbeatRequest = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPHeartbeat.HeartbeatRequest))
                    Dim OCPPObject As CPHeartbeat = New CPHeartbeat()
                    OCPPObject.OCPPCommandId = WsMsg.OCPPCommandId
                    OCPPObject.Request = RequestObject
                    Await NotifyRequestReceived(OCPPObject, WsMsg.Message)

                Case IOCPPCommand.COMMANDS.START_TRANSACTION
                    Dim RequestObject As CPStartTransaction.StartTransactionRequest = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPStartTransaction.StartTransactionRequest))
                    Dim OCPPObject As CPStartTransaction = New CPStartTransaction()
                    OCPPObject.OCPPCommandId = WsMsg.OCPPCommandId
                    OCPPObject.Request = RequestObject
                    Await NotifyRequestReceived(OCPPObject, WsMsg.Message)

                Case IOCPPCommand.COMMANDS.STOP_TRANSACTION
                    Dim RequestObject As CPStopTransaction.StopTransactionRequest = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPStopTransaction.StopTransactionRequest))
                    Dim OCPPObject As CPStopTransaction = New CPStopTransaction()
                    OCPPObject.OCPPCommandId = WsMsg.OCPPCommandId
                    OCPPObject.Request = RequestObject
                    Await NotifyRequestReceived(OCPPObject, WsMsg.Message)

                Case IOCPPCommand.COMMANDS.STATUS_NOTIFICATION
                    Dim RequestObject As CPStatusNotification.StatusNotificationRequest = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPStatusNotification.StatusNotificationRequest))
                    Dim OCPPObject As CPStatusNotification = New CPStatusNotification()
                    OCPPObject.OCPPCommandId = WsMsg.OCPPCommandId
                    OCPPObject.Request = RequestObject
                    Await NotifyRequestReceived(OCPPObject, WsMsg.Message)

                Case IOCPPCommand.COMMANDS.METER_VALUES
                    WsMsg.Json = ToolTypes.Untranslate(WsMsg.Json)
                    Dim RequestObject As CPMeterValues.MeterValuesRequest = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPMeterValues.MeterValuesRequest))
                    Dim OCPPObject As CPMeterValues = New CPMeterValues()
                    OCPPObject.OCPPCommandId = WsMsg.OCPPCommandId
                    OCPPObject.Request = RequestObject
                    Await NotifyRequestReceived(OCPPObject, WsMsg.Message)

                Case IOCPPCommand.COMMANDS.FIRMWARE_STATUS
                    Dim RequestObject As CPFirmwareStatusNotification.FirmwareStatusNotificationRequest = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPFirmwareStatusNotification.FirmwareStatusNotificationRequest))
                    Dim OCPPObject As CPFirmwareStatusNotification = New CPFirmwareStatusNotification()
                    OCPPObject.OCPPCommandId = WsMsg.OCPPCommandId
                    OCPPObject.Request = RequestObject
                    Await NotifyRequestReceived(OCPPObject, WsMsg.Message)

                Case IOCPPCommand.COMMANDS.DIAGNOSTIC_STATUS
                    Dim RequestObject As CPDiagnosticsStatusNotification.DiagnosticsStatusNotificationRequest = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPDiagnosticsStatusNotification.DiagnosticsStatusNotificationRequest))
                    Dim OCPPObject As CPDiagnosticsStatusNotification = New CPDiagnosticsStatusNotification()
                    OCPPObject.OCPPCommandId = WsMsg.OCPPCommandId
                    OCPPObject.Request = RequestObject
                    Await NotifyRequestReceived(OCPPObject, WsMsg.Message)

                Case Else
                    If OnInternalRequestError IsNot Nothing Then
                        Await OnInternalRequestError(Me, WsMsg.OCPPCommandId, IOCPPCommand.OCPP_ERRORS.NotImplemented, WsMsg.Message)
                    End If
            End Select
        Catch ex As Exception
            Exception = True
        End Try

        If Exception Then
            If OnInternalRequestError IsNot Nothing Then
                Await OnInternalRequestError(Me, WsMsg.OCPPCommandId, IOCPPCommand.OCPP_ERRORS.FormationViolation, WsMsg.Message)
            End If
            Return False
        End If

        Return True
    End Function

    ''' <summary>
    ''' Decode Request
    ''' </summary>
    ''' <param name="WsMsg"></param>
    ''' <returns></returns>
    Private Async Function DecodeResponse(WsMsg As OCPPWebsocketMessage) As Task(Of Boolean)

        Dim OCPPObject As IOCPPCommand = _ExternalPendingCommands(WsMsg.OCPPCommandId)

        If OCPPObject IsNot Nothing Then
            Try

                Select Case OCPPObject.OCPPCommand
                    Case IOCPPCommand.COMMANDS.CANCEL_RESERVATION
                        Dim ResponseObject As CPCancelReservation.CancelReservationResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPCancelReservation.CancelReservationResponse))
                        CType(OCPPObject, CPCancelReservation).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.CHANGE_AVAILABILITY
                        Dim ResponseObject As CPChangeAvailability.ChangeAvailabilityResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPChangeAvailability.ChangeAvailabilityResponse))
                        CType(OCPPObject, CPChangeAvailability).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.GET_CONFIGURATION
                        Dim ResponseObject As CPGetConfiguration.GetConfigurationResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPGetConfiguration.GetConfigurationResponse))
                        CType(OCPPObject, CPGetConfiguration).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.CHANGE_CONFIG
                        Dim ResponseObject As CPChangeConfiguration.ChangeConfigurationResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPChangeConfiguration.ChangeConfigurationResponse))
                        CType(OCPPObject, CPChangeConfiguration).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.REMOTE_START
                        Dim ResponseObject As CPRemoteStart.RemoteStartResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPRemoteStart.RemoteStartResponse))
                        CType(OCPPObject, CPRemoteStart).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.REMOTE_STOP
                        Dim ResponseObject As CPRemoteStop.RemoteStopResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPRemoteStop.RemoteStopResponse))
                        CType(OCPPObject, CPRemoteStop).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.RESERVE_NOW
                        Dim ResponseObject As CPReserveNow.ReserveNowResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPReserveNow.ReserveNowResponse))
                        CType(OCPPObject, CPReserveNow).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.RESET
                        Dim ResponseObject As CPReset.ResetResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPReset.ResetResponse))
                        CType(OCPPObject, CPReset).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.TRIGGER_MESSAGE
                        Dim ResponseObject As CPTriggerMessage.TriggerMessageResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPTriggerMessage.TriggerMessageResponse))
                        CType(OCPPObject, CPTriggerMessage).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.UNLOCK
                        Dim ResponseObject As CPUnlock.UnlockResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPUnlock.UnlockResponse))
                        CType(OCPPObject, CPUnlock).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.SET_CHARGING_PROFILE
                        Dim ResponseObject As CPSetChargingProfile.SetChargingProfileResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPSetChargingProfile.SetChargingProfileResponse))
                        CType(OCPPObject, CPSetChargingProfile).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.CLEAR_CHARGING_PROFILE
                        Dim ResponseObject As CPClearChargingProfile.ClearChargingProfileResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPClearChargingProfile.ClearChargingProfileResponse))
                        CType(OCPPObject, CPClearChargingProfile).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.SEND_LOCAL_LIST
                        Dim ResponseObject As CPSendLocalList.SendLocalListResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPSendLocalList.SendLocalListResponse))
                        CType(OCPPObject, CPSendLocalList).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.GET_LOCAL_LIST_VERSION
                        Dim ResponseObject As CPGetLocalListVersion.GetLocalListVersionResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPGetLocalListVersion.GetLocalListVersionResponse))
                        CType(OCPPObject, CPGetLocalListVersion).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                    Case IOCPPCommand.COMMANDS.UPDATE_FIRMWARE
                        Dim ResponseObject As CPUpdateFirmware.UpdateFirmwareResponse = JsonConvert.DeserializeObject(WsMsg.Json, GetType(CPUpdateFirmware.UpdateFirmwareResponse))
                        CType(OCPPObject, CPUpdateFirmware).Response = ResponseObject
                        OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.RESPONSE
                        Await NotifyResponseReceived(OCPPObject, WsMsg.Message)

                End Select
                Return True
            Catch ex As Exception
                Return False
            Finally
                'Clear processed command
                _ExternalPendingCommands.TryRemove(OCPPObject.OCPPCommandId, OCPPObject)
                _log.LogInformation($"BORRA EXTERNAL {OCPPObject.OCPPCommand}")
            End Try
        Else
            Return False
        End If
    End Function
    ''' <summary>
    ''' Return true if OCPPCommand is an internal command
    ''' </summary>
    ''' <param name="OCPPObject"></param>
    ''' <returns></returns>
    Public Function IsInternalCommand(OCPPObject As IOCPPCommand) As Boolean
        Select Case OCPPObject.OCPPCommand
            Case IOCPPCommand.COMMANDS.AUTHORIZE, IOCPPCommand.COMMANDS.BOOT_NOTIFICATION,
                IOCPPCommand.COMMANDS.HEARTBEAT, IOCPPCommand.COMMANDS.START_TRANSACTION,
                IOCPPCommand.COMMANDS.STOP_TRANSACTION, IOCPPCommand.COMMANDS.STATUS_NOTIFICATION,
                IOCPPCommand.COMMANDS.METER_VALUES, IOCPPCommand.COMMANDS.FIRMWARE_STATUS, IOCPPCommand.COMMANDS.DIAGNOSTIC_STATUS
                Return True
            Case Else
                Return False
        End Select
    End Function

    ''' <summary>
    ''' Notifies internal command Request received or bad format
    ''' </summary>
    ''' <param name="OCPPObject"></param>
    Private Async Function NotifyRequestReceived(OCPPObject As IOCPPCommand, Request As String) As Task

        _log.LogInformation($"New internal request {OCPPObject.OCPPCommand} - {OCPPObject.OCPPCommandId}")

        OCPPObject.ServerObjectId = Await _OCPPlogger.CreateRequestAsync(BoxId, OCPPObject.OCPPCommand, Request)

        If OCPPObject.IsRequestValid Then
            OCPPObject.ProtocolState = OCPP_PROTOCOL_STATE.REQUEST

            _InternalPendingCommands.TryAdd(OCPPObject.OCPPCommandId, OCPPObject)
            _log.LogInformation($"ADD INTERNAL {OCPPObject.OCPPCommand}")
            If OnInternalRequestReceived IsNot Nothing Then
                Await OnInternalRequestReceived(Me, BoxId, OCPPObject)
            End If
        Else
            If OnInternalRequestError IsNot Nothing Then
                Await OnInternalRequestError(Me, OCPPObject.OCPPCommandId, IOCPPCommand.OCPP_ERRORS.FormationViolation, OCPPObject.RequestError)
                'Register Error
                Await _OCPPlogger.UpdateResponseAsync(BoxId, OCPPObject.ServerObjectId, EncodeError(OCPPObject.OCPPCommandId, IOCPPCommand.OCPP_ERRORS.FormationViolation, OCPPObject.RequestError))

            End If
        End If

    End Function

    ''' <summary>
    ''' Notifies Response to external command received
    ''' </summary>
    ''' <param name="OCPPObject"></param>
    Private Async Function NotifyResponseReceived(OCPPObject As IOCPPCommand, Response As String) As Task
        If OCPPObject.IsResponseValid Then
            If OnExternalResponseReceived IsNot Nothing Then
                Await OnExternalResponseReceived(Me, BoxId, OCPPObject)
            End If
        Else
            If OnExternalResponseError IsNot Nothing Then
                Await OnExternalResponseError(Me, OCPPObject.OCPPCommandId, IOCPPCommand.OCPP_ERRORS.FormationViolation, OCPPObject.RequestError)
            End If
        End If
        'Register Response
        Await _OCPPlogger.UpdateResponseAsync(BoxId, OCPPObject.ServerObjectId, Response)

    End Function

End Class
