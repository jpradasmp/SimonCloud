Imports System.ComponentModel.Design
Imports System.Runtime.InteropServices
Imports MongoDB.Driver

Public Class OCPPTransactionService
    Implements IOCPPTransactionService

    Private ReadOnly _database As IMongoDatabase
    Private ReadOnly _client As IMongoClient

    Public Sub New(client As IMongoClient, databaseName As String)
        _client = client
        _database = _client.GetDatabase(databaseName) ' Cambiar si es necesario
    End Sub
    ''' <summary>
    ''' Recupera les transaccions per data
    ''' </summary>
    ''' <param name="startDate"></param>
    ''' <param name="endDate"></param>
    ''' <param name="boxId"></param>
    ''' <returns></returns>
    Public Async Function GetTransactionsAsync(startDate As DateTime, endDate As DateTime, boxId As String, Command As String) As Task(Of List(Of OCPPTransaction)) Implements IOCPPTransactionService.GetTransactionsAsync
        Dim result As New List(Of OCPPTransaction)
        Dim collections = Await _database.ListCollectionNames().ToListAsync()

        If collections.Contains(boxId) Then
            Dim collection = _database.GetCollection(Of OCPPTransaction)(boxId)

            ' Construcción del filtro
            Dim builder = Builders(Of OCPPTransaction).Filter
            Dim Filter As FilterDefinition(Of OCPPTransaction)
            Dim OCommand As IOCPPCommand.COMMANDS

            If Command IsNot Nothing Then
                [Enum].TryParse(GetType(IOCPPCommand.COMMANDS), Command, OCommand)
                Filter = builder.And(
                builder.Gte(Function(t) t.RequestTimestamp, startDate),
                builder.Lte(Function(t) t.RequestTimestamp, endDate),
                builder.Eq(Function(t) t.BoxId, boxId),
                builder.Eq(Function(t) t.OCPPCommand, OCommand))
            Else
                Filter = builder.And(
                builder.Gte(Function(t) t.RequestTimestamp, startDate),
                builder.Lte(Function(t) t.RequestTimestamp, endDate),
                builder.Eq(Function(t) t.BoxId, boxId))
            End If

            Dim found = Await collection.Find(filter).ToListAsync()
            result.AddRange(found)
        End If

        Return result.OrderByDescending(Function(x) x.RequestTimestamp).ToList()
    End Function
End Class

