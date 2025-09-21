Public Class OCPPCommandReceivedEventArgs
    Inherits EventArgs

    Public ReadOnly Property ClientId As Guid
    Public ReadOnly Property Command As IOCPPCommand

    Public Sub New(clientId As Guid, command As IOCPPCommand)
        Me.ClientId = clientId
        Me.Command = command
    End Sub
End Class
