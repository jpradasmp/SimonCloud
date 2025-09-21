
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Converters
Imports Newtonsoft.Json.Linq
Imports OCPPSimonCore.OCPPClientBase

''' <summary>
''' Manages Serialize/Deserialize to/from mqtt broker
''' </summary>
Public Class OCPPMqtt

    Public Shared Function ToJson(Obj As IOCPPCommand) As String
        Dim OCPPJson As String = ""

        Select Case Obj.OCPPCommand
            Case IOCPPCommand.COMMANDS.HEARTBEAT
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPHeartbeat))
            Case IOCPPCommand.COMMANDS.AUTHORIZE
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPAuthorize))
            Case IOCPPCommand.COMMANDS.START_TRANSACTION
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPStartTransaction))
            Case IOCPPCommand.COMMANDS.STOP_TRANSACTION
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPStopTransaction))
            Case IOCPPCommand.COMMANDS.BOOT_NOTIFICATION
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPBoot))
            Case IOCPPCommand.COMMANDS.DIAGNOSTIC_STATUS
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPDiagnosticsStatusNotification))
            Case IOCPPCommand.COMMANDS.FIRMWARE_STATUS
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPFirmwareStatusNotification))
            Case IOCPPCommand.COMMANDS.METER_VALUES
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPMeterValues))
            Case IOCPPCommand.COMMANDS.STATUS_NOTIFICATION
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPStatusNotification))
            Case IOCPPCommand.COMMANDS.CHANGE_AVAILABILITY
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPChangeAvailability))
            Case IOCPPCommand.COMMANDS.CHANGE_CONFIG
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPChangeConfiguration))
            Case IOCPPCommand.COMMANDS.REMOTE_START
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPRemoteStart))
            Case IOCPPCommand.COMMANDS.REMOTE_STOP
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPRemoteStop))
            Case IOCPPCommand.COMMANDS.RESET
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPReset))
            Case IOCPPCommand.COMMANDS.UNLOCK
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPUnlock))
            Case IOCPPCommand.COMMANDS.TRIGGER_MESSAGE
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPTriggerMessage))
            Case IOCPPCommand.COMMANDS.RESERVE_NOW
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPReserveNow))
            Case IOCPPCommand.COMMANDS.GET_CONFIGURATION
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPGetConfiguration))
            Case IOCPPCommand.COMMANDS.CANCEL_RESERVATION
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPCancelReservation))
            Case IOCPPCommand.COMMANDS.SET_CHARGING_PROFILE
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPSetChargingProfile))
            Case IOCPPCommand.COMMANDS.CLEAR_CHARGING_PROFILE
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPClearChargingProfile))
            Case IOCPPCommand.COMMANDS.SEND_LOCAL_LIST
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPSendLocalList))
            Case IOCPPCommand.COMMANDS.GET_LOCAL_LIST_VERSION
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPGetLocalListVersion))
            Case IOCPPCommand.COMMANDS.GET_DIAGNOSTICS
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPGetDiagnostics))
            Case IOCPPCommand.COMMANDS.UPDATE_FIRMWARE
                OCPPJson = JsonConvert.SerializeObject(CType(Obj, CPUpdateFirmware))
            Case IOCPPCommand.COMMANDS.CLEAR_CACHE
            Case IOCPPCommand.COMMANDS.GET_COMPOSITE_SCHEDULE
            Case IOCPPCommand.COMMANDS.DATA_TRANSFER
        End Select

        Return OCPPJson
    End Function

    Public Shared Function FromJson(Obj As String) As IOCPPCommand
        Dim Command As IOCPPCommand.COMMANDS
        Dim jsonObject As JObject = JObject.Parse(Obj)
        Dim OCPPObject As IOCPPCommand = Nothing
        Try


            If [Enum].TryParse(GetType(IOCPPCommand.COMMANDS), jsonObject("OCPPCommand").ToString(), Command) Then
                Select Case Command
                    Case IOCPPCommand.COMMANDS.HEARTBEAT
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPHeartbeat))
                    Case IOCPPCommand.COMMANDS.HEARTBEAT
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPHeartbeat))
                    Case IOCPPCommand.COMMANDS.AUTHORIZE
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPAuthorize))
                    Case IOCPPCommand.COMMANDS.START_TRANSACTION
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPStartTransaction))
                    Case IOCPPCommand.COMMANDS.STOP_TRANSACTION
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPStopTransaction))
                    Case IOCPPCommand.COMMANDS.BOOT_NOTIFICATION
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPBoot))
                    Case IOCPPCommand.COMMANDS.DIAGNOSTIC_STATUS
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPDiagnosticsStatusNotification))
                    Case IOCPPCommand.COMMANDS.FIRMWARE_STATUS
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPFirmwareStatusNotification))
                    Case IOCPPCommand.COMMANDS.METER_VALUES
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPMeterValues))
                    Case IOCPPCommand.COMMANDS.STATUS_NOTIFICATION
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPStatusNotification))
                    Case IOCPPCommand.COMMANDS.CHANGE_AVAILABILITY
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPChangeAvailability))
                    Case IOCPPCommand.COMMANDS.CHANGE_CONFIG
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPChangeConfiguration))
                    Case IOCPPCommand.COMMANDS.REMOTE_START
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPRemoteStart))
                    Case IOCPPCommand.COMMANDS.REMOTE_STOP
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPRemoteStop))
                    Case IOCPPCommand.COMMANDS.RESET
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPReset))
                    Case IOCPPCommand.COMMANDS.UNLOCK
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPUnlock))
                    Case IOCPPCommand.COMMANDS.TRIGGER_MESSAGE
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPTriggerMessage))
                    Case IOCPPCommand.COMMANDS.RESERVE_NOW
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPReserveNow))
                    Case IOCPPCommand.COMMANDS.GET_CONFIGURATION
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPGetConfiguration))
                    Case IOCPPCommand.COMMANDS.CANCEL_RESERVATION
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPCancelReservation))
                    Case IOCPPCommand.COMMANDS.SET_CHARGING_PROFILE
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPSetChargingProfile))
                    Case IOCPPCommand.COMMANDS.CLEAR_CHARGING_PROFILE
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPClearChargingProfile))
                    Case IOCPPCommand.COMMANDS.SEND_LOCAL_LIST
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPSendLocalList))
                    Case IOCPPCommand.COMMANDS.GET_LOCAL_LIST_VERSION
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPGetLocalListVersion))
                    Case IOCPPCommand.COMMANDS.GET_DIAGNOSTICS
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPGetDiagnostics))
                    Case IOCPPCommand.COMMANDS.UPDATE_FIRMWARE
                        OCPPObject = JsonConvert.DeserializeObject(Obj, GetType(CPUpdateFirmware))
                    Case IOCPPCommand.COMMANDS.CLEAR_CACHE
                    Case IOCPPCommand.COMMANDS.GET_COMPOSITE_SCHEDULE
                    Case IOCPPCommand.COMMANDS.DATA_TRANSFER
                End Select
            End If
        Catch ex As Exception
            Console.WriteLine(ex.Message)
            OCPPObject = Nothing
        End Try
        Return OCPPObject

    End Function

End Class
