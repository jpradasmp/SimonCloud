Public Interface IOCPPMessageManager

    Event OnOCPPCommandReceived As EventHandler(Of OCPPCommandReceivedEventArgs)
    Function EncodeInternalResponse(OCPPObject As IOCPPCommand) As Task(Of String)
    Function EncodeExternalRequest(OCPPObject As IOCPPCommand) As Task(Of String)
    Function EncodeError(TicketId As String, Er As IOCPPCommand.OCPP_ERRORS, Description As String) As String
End Interface
