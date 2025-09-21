Public Class OCPPClientBase
    Public Enum OCPP_PROTOCOL_STATE
        IDLE
        REQUEST = 2
        RESPONSE = 3
        RESPONSE_ERROR = 4

    End Enum


    Public EncodedCommands As New List(Of String) From {
        "Heartbeat",
        "Authorize",
        "StartTransaction",
        "StopTransaction",
        "BootNotification",
        "DiagnosticsStatusNotification",
        "FirmwareStatusNotification",
        "MeterValues",
        "StatusNotification",
        "ChangeAvailability",
        "ChangeConfiguration",
        "RemoteStartTransaction",
        "RemoteStopTransaction",
        "Reset",
        "UnlockConnector",
        "TriggerMessage",
        "ReserveNow",
        "GetConfiguration",
        "CancelReservation",
        "SetChargingProfile",
        "ClearChargingProfile",
        "SendLocalList",
        "GetLocalListVersion",
        "GetDiagnostics",
        "UpdateFirmware",
        "ClearCache",
        "GetCompositeSchedule",
        "DataTransfer"
    }

    Public TextToOCPPCmd As New Dictionary(Of String, IOCPPCommand.COMMANDS) From
       {{"Heartbeat", IOCPPCommand.COMMANDS.HEARTBEAT},
       {"Authorize", IOCPPCommand.COMMANDS.AUTHORIZE},
       {"StartTransaction", IOCPPCommand.COMMANDS.START_TRANSACTION},
       {"StopTransaction", IOCPPCommand.COMMANDS.STOP_TRANSACTION},
       {"BootNotification", IOCPPCommand.COMMANDS.BOOT_NOTIFICATION},
       {"DiagnosticsStatusNotification", IOCPPCommand.COMMANDS.DIAGNOSTIC_STATUS},
       {"FirmwareStatusNotification", IOCPPCommand.COMMANDS.FIRMWARE_STATUS},
       {"MeterValues", IOCPPCommand.COMMANDS.METER_VALUES},
       {"StatusNotification", IOCPPCommand.COMMANDS.STATUS_NOTIFICATION},
       {"ChangeAvailability", IOCPPCommand.COMMANDS.CHANGE_AVAILABILITY},
       {"ChangeConfiguration", IOCPPCommand.COMMANDS.CHANGE_CONFIG},
       {"RemoteStartTransaction", IOCPPCommand.COMMANDS.REMOTE_START},
       {"RemoteStopTransaction", IOCPPCommand.COMMANDS.REMOTE_STOP},
       {"Reset", IOCPPCommand.COMMANDS.RESET},
       {"UnlockConnector", IOCPPCommand.COMMANDS.UNLOCK},
       {"TriggerMessage", IOCPPCommand.COMMANDS.TRIGGER_MESSAGE},
       {"ReserveNow", IOCPPCommand.COMMANDS.RESERVE_NOW},
       {"GetConfiguration", IOCPPCommand.COMMANDS.GET_CONFIGURATION},
       {"CancelReservation", IOCPPCommand.COMMANDS.CANCEL_RESERVATION},
       {"SetChargingProfile", IOCPPCommand.COMMANDS.SET_CHARGING_PROFILE},
       {"ClearChargingProfile", IOCPPCommand.COMMANDS.CLEAR_CHARGING_PROFILE},
       {"SendLocalList", IOCPPCommand.COMMANDS.SEND_LOCAL_LIST},
       {"GetLocalListVersion", IOCPPCommand.COMMANDS.GET_LOCAL_LIST_VERSION},
       {"GetDiagnostics", IOCPPCommand.COMMANDS.GET_DIAGNOSTICS},
       {"UpdateFirmware", IOCPPCommand.COMMANDS.UPDATE_FIRMWARE},
       {"ClearCache", IOCPPCommand.COMMANDS.CLEAR_CACHE},
       {"GetCompositeSchedule", IOCPPCommand.COMMANDS.GET_COMPOSITE_SCHEDULE},
       {"DataTransfer", IOCPPCommand.COMMANDS.DATA_TRANSFER}
       }

End Class
