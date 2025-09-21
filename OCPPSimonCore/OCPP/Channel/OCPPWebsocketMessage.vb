Public Class OCPPWebsocketMessage
    ''' <summary>
    ''' The whole message
    ''' </summary>
    ''' <returns></returns>
    Public Property Message As String

    ''' <summary>
    ''' OCPP Command Id
    ''' </summary>
    ''' <returns></returns>
    Public Property OCPPCommandId As String

    ''' <summary>
    ''' OCPP Command Kind
    ''' </summary>
    ''' <returns></returns>
    Public Property OCPPCommandText As String

    ''' <summary>
    ''' Json Content
    ''' </summary>
    ''' <returns></returns>
    Public Property Json As String

    ''' <summary>
    ''' Enumeration command
    ''' </summary>
    ''' <returns></returns>
    Public Property OCPPCommand As IOCPPCommand.COMMANDS

    ''' <summary>
    ''' The Protocol State (Request / Response)
    ''' </summary>
    ''' <returns></returns>
    Public Property ProtocolState As OCPPClientBase.OCPP_PROTOCOL_STATE


End Class
