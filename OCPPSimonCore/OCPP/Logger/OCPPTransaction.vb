Imports MongoDB.Bson
Imports MongoDB.Bson.Serialization.Attributes
Imports Newtonsoft.Json.Converters

Public Class OCPPTransaction

    Enum STATES
        PENDING
        COMPLETED
        TIMEOUT
        FAILED
    End Enum


    <BsonId>
    <BsonRepresentation(BsonType.ObjectId)>
    Public Property Id As String

    ''' <summary>
    ''' The Chargepoint BoxId
    ''' </summary>
    ''' <returns></returns>
    Public Property BoxId As String

    ''' <summary>
    ''' Request Timestamp
    ''' </summary>
    ''' <returns></returns>
    Public Property RequestTimestamp As DateTime

    ''' <summary>
    ''' Answer Timestamp
    ''' </summary>
    ''' <returns></returns>
    Public Property AnswerTimestamp As DateTime
    ''' <summary>
    ''' Request Content
    ''' </summary>
    ''' <returns></returns>
    Public Property Request As String
    ''' <summary>
    ''' Answer Content
    ''' </summary>
    ''' <returns></returns>
    Public Property Response As String
    ''' <summary>
    ''' Status of the transaction: Pending, Completed, Timeout, Failed
    ''' </summary>
    ''' <returns></returns>
    <BsonRepresentation(MongoDB.Bson.BsonType.String)> Public Property Status As STATES
    ''' <summary>
    ''' Tipo de Comando
    ''' </summary>
    ''' <returns></returns>
    <BsonRepresentation(MongoDB.Bson.BsonType.String)> Public Property OCPPCommand As IOCPPCommand.COMMANDS
End Class
