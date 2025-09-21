''' <summary>
''' Manages OCPP Objects to complete reponses
''' </summary>
Public Class ChargePoint
    Private ReadOnly _receiver As IOCPPMessageManager

    Public Sub New(receiver As IOCPPMessageManager)
        _receiver = receiver
        AddHandler _receiver.OnOCPPCommandReceived, AddressOf AnswerInternalOCPPCommand
    End Sub

    Private Sub AnswerInternalOCPPCommand(sender As Object, e As OCPPCommandReceivedEventArgs)
        Select Case e.Command.OCPPCommand
            Case IOCPPCommand.COMMANDS.BOOT_NOTIFICATION
                'Manage Messages
                Dim Boot = TryCast(e.Command, CPBoot)
                Boot.Response.CurrentTime = Date.Now
                Boot.Response.Interval = 90
                Boot.Response.Status = CPBoot.BootResponse.BOOT_STATUS.Accepted
            Case IOCPPCommand.COMMANDS.STATUS_NOTIFICATION
                Dim Status = TryCast(e.Command, CPStatusNotification)
            Case IOCPPCommand.COMMANDS.HEARTBEAT
                Dim Hb = TryCast(e.Command, CPHeartbeat)
                Hb.Response.CurrentTime = Date.Now
        End Select
        e.Command.ProtocolState = OCPPClientBase.OCPP_PROTOCOL_STATE.RESPONSE
    End Sub
End Class
