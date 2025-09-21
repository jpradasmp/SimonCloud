Imports MongoDB.Bson
Imports MongoDB.Driver

Public Class OCPPTransactionLogger
    Private ReadOnly _client As IMongoClient
    Private ReadOnly _database As IMongoDatabase
    Private ReadOnly _PersistenceDays As Integer

    Public Sub New(client As IMongoClient, databaseName As String, PersistenceDays As Integer)
        _client = client
        _database = _client.GetDatabase(databaseName)
        _PersistenceDays = PersistenceDays
    End Sub
    ''' <summary>
    ''' Crea la transacció
    ''' </summary>
    ''' <param name="boxId"></param>
    ''' <param name="requestContent"></param>
    ''' <returns></returns>
    Public Async Function CreateRequestAsync(boxId As String, OCPPCmd As IOCPPCommand.COMMANDS, requestContent As String) As Task(Of String)
        Dim collectionName = boxId
        Await EnsureCollectionExistsAsync(collectionName)

        Dim collection = _database.GetCollection(Of OCPPTransaction)(collectionName)

        Dim transaction As New OCPPTransaction With {
            .BoxId = boxId,
            .RequestTimestamp = DateTime.UtcNow,
            .Request = requestContent,
            .Response = Nothing,
            .AnswerTimestamp = DateTime.MinValue,
            .Status = OCPPTransaction.STATES.PENDING,
            .OCPPCommand = OCPPCmd
        }

        Await collection.InsertOneAsync(transaction)
        Return transaction.Id
    End Function
    ''' <summary>
    ''' Actualitza la trransacció
    ''' </summary>
    ''' <param name="boxId"></param>
    ''' <param name="transactionId"></param>
    ''' <param name="responseContent"></param>
    ''' <returns></returns>
    Public Async Function UpdateResponseAsync(boxId As String, transactionId As String, responseContent As String) As Task
        Dim collection = _database.GetCollection(Of OCPPTransaction)(boxId)
        Dim filter = Builders(Of OCPPTransaction).Filter.Eq(Function(x) x.Id, transactionId)

        Dim update = Builders(Of OCPPTransaction).Update _
            .Set(Function(x) x.Response, responseContent) _
            .Set(Function(x) x.AnswerTimestamp, DateTime.UtcNow) _
            .Set(Function(x) x.Status, OCPPTransaction.STATES.COMPLETED)

        Await collection.UpdateOneAsync(filter, update)
    End Function
    ''' <summary>
    ''' Marca la transacció com a Timeout
    ''' </summary>
    ''' <param name="boxId"></param>
    ''' <param name="transactionId"></param>
    ''' <returns></returns>
    Public Async Function MarkAsTimeoutAsync(boxId As String, transactionId As String) As Task
        Dim collection = _database.GetCollection(Of OCPPTransaction)(boxId)
        Dim filter = Builders(Of OCPPTransaction).Filter.Eq(Function(x) x.Id, transactionId)

        Dim update = Builders(Of OCPPTransaction).Update _
            .Set(Function(x) x.Status, OCPPTransaction.STATES.TIMEOUT) _
            .Set(Function(x) x.AnswerTimestamp, DateTime.UtcNow)

        Await collection.UpdateOneAsync(filter, update)
    End Function
    ''' <summary>
    ''' Comprova si existeix la col·lecció
    ''' </summary>
    ''' <param name="collectionName"></param>
    ''' <returns></returns>
    Private Async Function EnsureCollectionExistsAsync(collectionName As String) As Task
        Dim filter = New BsonDocument("name", collectionName)
        Dim options = New ListCollectionNamesOptions With {.Filter = filter}
        Dim collections = Await _database.ListCollectionNamesAsync(options)

        If Not Await collections.AnyAsync() Then
            Await _database.CreateCollectionAsync(collectionName)
            Await EnsureTTLIndexAsync(collectionName)
        End If
    End Function

    ''' <summary>
    ''' Crea un controlador per eliminar les dades antigues. Directament executat per Mongo.
    ''' </summary>
    ''' <param name="boxId"></param>
    ''' <returns></returns>
    Public Async Function EnsureTTLIndexAsync(boxId As String) As Task
        Dim collection = _database.GetCollection(Of OCPPTransaction)(boxId)

        Dim indexOptions = New CreateIndexOptions With {
            .ExpireAfter = TimeSpan.FromDays(_PersistenceDays)
        }

        Dim indexKeys = Builders(Of OCPPTransaction).IndexKeys.Ascending(Function(t) t.RequestTimestamp)

        Dim indexModel = New CreateIndexModel(Of OCPPTransaction)(indexKeys, indexOptions)

        Await collection.Indexes.CreateOneAsync(indexModel)
    End Function


End Class